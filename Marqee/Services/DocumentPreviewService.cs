using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Marqee.Services;

public sealed class DocumentPreviewService
{
    private const int MaxDocumentBytes = 25 * 1024 * 1024;
    private const int MaxTextFileBytes = 2 * 1024 * 1024;
    private const int MaxArchiveBytes = 500 * 1024 * 1024;
    private const int MaxArchiveEntries = 100;
    private const int MaxArchiveEntryBytes = 256 * 1024;
    private const int MaxArchivePreviewBytes = 2 * 1024 * 1024;
    private const int MaxPreviewCharacters = 40_000;
    private const int MaxPdfPages = 100;

    private static readonly HashSet<string> TextFileExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".md", ".html", ".htm", ".css", ".js", ".ts", ".cs", ".py",
        ".json", ".xml", ".sql", ".csv", ".yml", ".yaml", ".sh", ".java"
    };

    public async Task<DocumentPreview> PreviewAsync(
        string fileName,
        Stream source,
        bool allowArchive,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(source);

        var extension = Path.GetExtension(fileName);
        var isPdf = extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        var isDocx = extension.Equals(".docx", StringComparison.OrdinalIgnoreCase);
        var isText = extension.Equals(".txt", StringComparison.OrdinalIgnoreCase) ||
                     (allowArchive && TextFileExtensions.Contains(extension));
        var isArchive = allowArchive && extension.Equals(".zip", StringComparison.OrdinalIgnoreCase);

        if (!isPdf && !isDocx && !isText && !isArchive)
        {
            throw new DocumentPreviewException(
                allowArchive
                    ? "Choose a PDF, DOCX, text/code file, or ZIP archive."
                    : "Choose a PDF, DOCX, or TXT file.");
        }

        var maxBytes = isArchive
            ? MaxArchiveBytes
            : isText
                ? MaxTextFileBytes
                : MaxDocumentBytes;

        if (isArchive && source.CanSeek)
        {
            source.Position = 0;
            if (source.Length > maxBytes)
            {
                throw new DocumentPreviewException(
                    $"This file exceeds the {maxBytes / (1024 * 1024)} MB preview limit.");
            }

            return await Task.Run(
                () => PreviewArchive(source),
                cancellationToken);
        }

        var initialCapacity = 0;
        if (source.CanSeek)
        {
            var remainingBytes = source.Length - source.Position;
            if (remainingBytes > maxBytes)
            {
                throw new DocumentPreviewException(
                    $"This file exceeds the {maxBytes / (1024 * 1024)} MB preview limit.");
            }

            initialCapacity = (int)remainingBytes;
        }

        using var buffer = new MemoryStream(initialCapacity);
        await ReadLimitedAsync(source, buffer, maxBytes, cancellationToken);

        if (isArchive)
        {
            return await Task.Run(
                () => PreviewArchive(buffer),
                cancellationToken);
        }

        var bytes = buffer.ToArray();
        return await Task.Run(
            () => Preview(fileName, bytes, allowArchive),
            cancellationToken);
    }

    private static DocumentPreview Preview(string fileName, byte[] bytes, bool allowArchive)
    {
        var extension = Path.GetExtension(fileName);

        if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            return PreviewPdf(bytes);
        }

        if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase))
        {
            return PreviewDocx(bytes);
        }

        if (extension.Equals(".txt", StringComparison.OrdinalIgnoreCase) ||
            (allowArchive && TextFileExtensions.Contains(extension)))
        {
            return PreviewText(bytes);
        }

        throw new DocumentPreviewException("This file type cannot be previewed.");
    }

    private static DocumentPreview PreviewPdf(byte[] bytes)
    {
        try
        {
            using var document = PdfDocument.Open(bytes);
            var text = new StringBuilder();
            var pagesToRead = Math.Min(document.NumberOfPages, MaxPdfPages);

            for (var pageNumber = 1; pageNumber <= pagesToRead; pageNumber++)
            {
                var pageText = ContentOrderTextExtractor.GetText(document.GetPage(pageNumber));
                if (!string.IsNullOrWhiteSpace(pageText))
                {
                    text.AppendLine($"Page {pageNumber}");
                    text.AppendLine(pageText);
                }

                text.AppendLine();

                if (text.Length >= MaxPreviewCharacters)
                {
                    break;
                }
            }

            if (document.NumberOfPages > pagesToRead)
            {
                text.AppendLine($"Preview limited to the first {pagesToRead} pages.");
            }

            var preview = LimitText(text.ToString());
            if (string.IsNullOrWhiteSpace(preview))
            {
                throw new DocumentPreviewException(
                    "No selectable text was found. Scanned or image-only PDFs are not previewed yet.");
            }

            return new DocumentPreview("PDF", preview);
        }
        catch (PdfDocumentFormatException)
        {
            throw new DocumentPreviewException(
                "Marqee could not read this PDF. It may be damaged, encrypted, or unsupported.");
        }
        catch (ArgumentException)
        {
            throw new DocumentPreviewException(
                "Marqee could not read this PDF. It may be damaged, encrypted, or unsupported.");
        }
        catch (InvalidOperationException)
        {
            throw new DocumentPreviewException(
                "Marqee could not read this PDF. It may be damaged, encrypted, or unsupported.");
        }
        catch (IOException)
        {
            throw new DocumentPreviewException(
                "Marqee could not read this PDF. It may be damaged, encrypted, or unsupported.");
        }
    }

    private static DocumentPreview PreviewDocx(byte[] bytes)
    {
        try
        {
            using var documentStream = new MemoryStream(bytes, writable: false);
            using var archive = new ZipArchive(documentStream, ZipArchiveMode.Read);
            var documentEntry = archive.GetEntry("word/document.xml");

            if (documentEntry is null || documentEntry.Length > MaxDocumentBytes)
            {
                throw new DocumentPreviewException(
                    "This DOCX file is missing its document text or exceeds the preview limit.");
            }

            using var entryStream = documentEntry.Open();
            var xmlSettings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxDocumentBytes
            };
            using var reader = XmlReader.Create(entryStream, xmlSettings);
            var xml = XDocument.Load(reader);
            XNamespace wordNamespace = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

            var paragraphs = xml
                .Descendants(wordNamespace + "p")
                .Select(paragraph => string.Concat(
                    paragraph.Descendants(wordNamespace + "t").Select(text => text.Value)))
                .Where(paragraph => !string.IsNullOrWhiteSpace(paragraph));
            var preview = LimitText(string.Join(Environment.NewLine, paragraphs));

            if (string.IsNullOrWhiteSpace(preview))
            {
                throw new DocumentPreviewException("No readable document text was found in this DOCX file.");
            }

            return new DocumentPreview("DOCX", preview);
        }
        catch (InvalidDataException)
        {
            throw new DocumentPreviewException("This DOCX file is damaged or unreadable.");
        }
        catch (XmlException)
        {
            throw new DocumentPreviewException("The document text in this DOCX file is malformed.");
        }
    }

    private static DocumentPreview PreviewText(byte[] bytes)
    {
        string text;
        try
        {
            text = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true)
                .GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            throw new DocumentPreviewException("This file is not valid UTF-8 text and cannot be previewed.");
        }

        if (text.Contains('\0'))
        {
            throw new DocumentPreviewException("This appears to be a binary file, not a text or code file.");
        }

        text = text.TrimStart('\uFEFF');
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new DocumentPreviewException("This text file is empty.");
        }

        return new DocumentPreview("Text", LimitText(text));
    }

    private static DocumentPreview PreviewArchive(Stream archiveStream)
    {
        try
        {
            archiveStream.Position = 0;
            using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read, leaveOpen: true);
            var text = new StringBuilder();
            var entries = archive.Entries.Take(MaxArchiveEntries).ToList();
            var remainingPreviewBytes = MaxArchivePreviewBytes;

            text.AppendLine($"Archive contains {archive.Entries.Count} entries.");
            text.AppendLine("Files are listed and previewed in memory; nothing is extracted or executed.");
            text.AppendLine();

            foreach (var entry in entries)
            {
                var name = SanitizeEntryName(entry.FullName);
                text.AppendLine(name);

                if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
                {
                    continue;
                }

                var entryExtension = Path.GetExtension(entry.FullName);
                if (!TextFileExtensions.Contains(entryExtension))
                {
                    text.AppendLine("  Preview not available for this file type.");
                    continue;
                }

                if (entry.Length > MaxArchiveEntryBytes || entry.Length > remainingPreviewBytes)
                {
                    text.AppendLine("  Preview skipped because this file exceeds the preview limit.");
                    continue;
                }

                try
                {
                    using var entryStream = entry.Open();
                    var entryBytes = ReadLimited(entryStream, Math.Min(MaxArchiveEntryBytes, remainingPreviewBytes));
                    remainingPreviewBytes -= entryBytes.Length;

                    var content = new UTF8Encoding(false, true).GetString(entryBytes);
                    if (content.Contains('\0'))
                    {
                        text.AppendLine("  Preview skipped because this file is binary.");
                        continue;
                    }

                    text.AppendLine(Indent(LimitText(content, 4_000)));
                }
                catch (DocumentPreviewException)
                {
                    text.AppendLine("  Preview skipped because the file exceeds the preview limit.");
                }
                catch (DecoderFallbackException)
                {
                    text.AppendLine("  Preview skipped because the file is not valid UTF-8 text.");
                }

                text.AppendLine();

                if (text.Length >= MaxPreviewCharacters)
                {
                    break;
                }
            }

            if (archive.Entries.Count > MaxArchiveEntries)
            {
                text.AppendLine($"Listing limited to the first {MaxArchiveEntries} entries.");
            }

            return new DocumentPreview("ZIP archive", LimitText(text.ToString()));
        }
        catch (InvalidDataException)
        {
            throw new DocumentPreviewException("This ZIP archive is damaged or unreadable.");
        }
    }

    private static async Task ReadLimitedAsync(
        Stream source,
        MemoryStream destination,
        int maxBytes,
        CancellationToken cancellationToken)
    {
        var chunk = new byte[81920];
        var totalBytes = 0;

        while (true)
        {
            var readSize = Math.Min(chunk.Length, maxBytes - totalBytes + 1);
            var read = await source.ReadAsync(chunk.AsMemory(0, readSize), cancellationToken);
            if (read == 0)
            {
                break;
            }

            totalBytes += read;
            if (totalBytes > maxBytes)
            {
                throw new DocumentPreviewException(
                    $"This file exceeds the {maxBytes / (1024 * 1024)} MB preview limit.");
            }

            await destination.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }
    }

    private static byte[] ReadLimited(Stream source, int maxBytes)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[8192];
        var totalBytes = 0;

        while (true)
        {
            var readSize = Math.Min(chunk.Length, maxBytes - totalBytes + 1);
            var read = source.Read(chunk, 0, readSize);
            if (read == 0)
            {
                break;
            }

            totalBytes += read;
            if (totalBytes > maxBytes)
            {
                throw new DocumentPreviewException("This file exceeds the preview limit.");
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }

    private static string LimitText(string text, int maxCharacters = MaxPreviewCharacters)
    {
        if (text.Length <= maxCharacters)
        {
            return text;
        }

        return string.Concat(text.AsSpan(0, maxCharacters), $"{Environment.NewLine}[Preview truncated]");
    }

    private static string Indent(string text) =>
        string.Join(Environment.NewLine, text.Split(Environment.NewLine).Select(line => $"  {line}"));

    private static string SanitizeEntryName(string name)
    {
        var safeName = new string(name.Where(character => !char.IsControl(character)).ToArray());
        return safeName.Length <= 180 ? safeName : $"{safeName[..180]}…";
    }
}

public sealed record DocumentPreview(string Format, string Text);

public sealed class DocumentPreviewException(string message) : Exception(message);
