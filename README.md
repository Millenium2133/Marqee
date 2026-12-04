# Marqee

Marqee is a cross-platform desktop app for TAFE teachers reviewing student assessments. It aims to automate objective, repeatable checks and present their evidence in one place, while leaving assessment decisions to the teacher.

> **MVP status:** Marqee can select and preview local assessment documents and student files. Rubric extraction, assessment checks, and saving decisions are not implemented. Do not use it to assess real student work.

## Why Marqee

Marking repeated, checkable requirements takes time, and decisions can become less consistent across a large batch. Marqee is intended to make those checks repeatable and give teachers clear evidence to review.

## Design principles

- **No language model marking.** Checks are deterministic: the same inputs and check configuration should produce the same result.
- **Explain every automated result.** A verdict should include concrete evidence such as test output, a configuration value, or a missing required section.
- **Keep student work local.** Selected files are read in memory for preview and are not uploaded or saved by this workflow.
- **Leave judgement to the teacher.** The app cannot reliably decide whether an answer explains or demonstrates an idea. Such criteria are marked **Needs review**, with the student's response and relevant reference material shown side by side.
- **Keep the audit trail clear.** An automated verdict and the teacher's decision are separate. The teacher decides the final competent or not yet competent outcome.

## How it is intended to work

1. **Rubric:** An assessment is described in data, listing its criteria and the checks that can gather evidence for each one.
2. **Checkers:** Subject-specific checkers take a submission and return results through a shared contract. New subjects should add checkers, not subject-specific logic to the UI.
3. **Review:** The teacher sees each result and its evidence, records a decision for each criterion, and makes the final assessment decision.

Each check result has one of three states:

- **Pass** — the check found the requirement was met.
- **Fail** — the check found the requirement was not met.
- **Needs review** — the check cannot decide reliably; the teacher must review the relevant work.

## Planned checks

- **Programming:** Build and run code, test cases (including hidden cases), static analysis, linting, code-structure checks, git history, and similarity detection. Student code must run in an isolated sandbox with a timeout, no network access, and limited file access.
- **Networking:** Parse device configurations, recalculate subnetting and addressing answers, and check requirements such as VLANs and routes.
- **Cyber:** Parse tool output and logs, check unique per-student flags, and run checks against a known hardening checklist.
- **Written work:** Check structure, required sections, embedded screenshots, and file naming. Leave the quality and meaning of the writing to the teacher.

These checkers and the execution sandbox are planned; they are not implemented in the current MVP.

## Current status and next steps

The app has five navigable screens: landing, assessment setup, rubric review, submission intake, and results review. Assessment setup can select PDF, DOCX, and UTF-8 TXT files and preview extracted text. Submission intake can add multiple loose files and ZIP archives together, or append more in later batches. It previews supported document and text/code files and accepts ZIP archives up to 500 MB. ZIPs are inspected locally without extraction or execution; archive previews list at most 100 entries and read at most 2 MB of text.

Rubric extraction, checker execution, results persistence, and real teacher decisions are not connected. The rubric and results screens still use example data.

Next:

1. Validate the intake workflow and supported formats with teachers.
2. Define and review the rubric format and result contract.
3. Implement a teacher-reviewed rubric draft flow.
4. Build one safe, reviewable check.
5. Decide how results and decisions will be stored locally.
6. Validate results against previously marked work with the teacher's permission.
7. Add known-good submissions with one deliberate defect at a time to a regression suite.

## Technology

- .NET 11, Avalonia 12, and PdfPig for local PDF text extraction
- Fluent 2 theme and CommunityToolkit.Mvvm
- Desktop UI designed to run across platforms, including Debian/Linux and Windows
- Intended MVVM separation, with a UI-independent model/check contract
- Local processing and storage are design goals; storage is not yet implemented

## Getting started

Install the .NET 11 SDK, then run these commands from the repository root:

```sh
dotnet restore Marqee/Marqee.csproj
dotnet run --project Marqee/Marqee.csproj
```

To build without launching the app:

```sh
dotnet build Marqee/Marqee.csproj
```

## Open questions

- Do teachers receive work as a folder per student or as individual downloads from a learning management system?
- What TAFE policies apply to student work processed by a local marking tool, and who needs to approve a pilot?
- Which criteria can be automated reliably, and which should always be left for human review?
