# Introduction

This document describes how each software item in DictionaryMark is verified.

## Purpose

This document describes how each software item in DictionaryMark is verified — local items
(systems, subsystems, and units) and OTS software items. For each item, it names the
verification approach, identifies the test scenarios (including boundary conditions and error
paths), and describes what is mocked or stubbed. Requirements-to-test coverage is tracked by the
ReqStream trace matrix; a reviewer should be able to judge from this document whether the named
scenarios prove each item without reading test code. The document does not restate design; it
explains how the design is proven correct.

## Scope

This document covers the verification design for the following software items.

Local items of the **DictionaryMarkCore** system, the `DemaConsulting.DictionaryMark.Core` library
that owns all dictionary logic behind a documented public API:

- **DictionaryMarkCore**: system, subsystem, and unit verification.
  - **Dictionary**: dictionary processing subsystem, with its data types (`DictionaryEntry`,
    `DeprecatedEntry`, `MarkdownOptions` and the option enumerations).
    - **YamlDictionaryLoader**: loads YAML approved-term and deprecated-term files and reports invalid
      content as `DictionaryFormatException`.
    - **ConflictDetector**: detects term conflicts across files.
    - **MarkdownFormatter**: formats entries as Markdown.
    - **DictionaryGenerator**: runs table jobs and returns the outcome as data (`GenerationResult`,
      `JobResult`, `GenerationError`, `GenerationErrorKind`).
  - **Configuration**: configuration subsystem, with the `FormattingSettings` layer type.
    - **ConfigFile**: YAML configuration file loader and validator, with its `ConfigTable` records.
    - **TableJob**: resolved table generation job with merged formatting settings.
  - **Files**: file-access confinement subsystem (adapted from CanvasNet).
    - **FileReferenceResolver**: reads judged files and checks output paths.
    - **FileAccessPolicy**: the closed set of file-access policies.
    - **RealPath**: operating-system facts of an open file.
  - **Paths**: path resolution subsystem.
    - **GlobMatcher**: file matching via glob patterns (internal to the library).
    - **PathResolver**: public path resolution against a base directory, with `..` and `${VAR}` support.

Local items of the **DictionaryMark** system, the `dictionarymark` command-line tool, a thin front end
over the public API of the DictionaryMarkCore library:

- **DictionaryMark**: system, subsystem, and unit verification.
  - **Program**: entry point and execution orchestrator.
  - **Cli**: command-line interface subsystem.
    - **Context**: argument parser, file-access option reader and I/O owner.
    - **HelpCommand**: built-in help command.
  - **SelfTest**: self-validation subsystem.
    - **Validation**: self-validation test runner.
  - **Utilities**: tool utility subsystem.
    - **PathHelpers**: safe path combination utilities.
    - **TemporaryDirectory**: disposable temporary directory helper.

Runtime OTS items:

- **DemaConsulting.HelpCards**: built-in help library (used by the tool).
- **DemaConsulting.TestResults**: TRX and JUnit XML test results library (used by the tool).
- **Microsoft.Extensions.FileSystemGlobbing**: glob pattern matching for file system paths (used by the library).
- **YamlDotNet**: YAML parsing library (used by the library).

OTS tools:

- **ApiMark**: API reference generation tool for the library.
- **BuildMark**: build-notes documentation tool.
- **CanvasNet**: diagram and image rendering tool.
- **FileAssert**: document assertion tool.
- **LintMark**: Markdown lint and auto-fix tool.
- **Pandoc**: Markdown-to-HTML conversion tool.
- **ReqStream**: requirements traceability tool.
- **ReviewMark**: file review enforcement tool.
- **SarifMark**: SARIF report conversion tool.
- **SbomMark**: package SBOM generation and checking tool.
- **SonarMark**: SonarCloud quality report tool.
- **SonarScanner**: SonarCloud static analysis scanner.
- **SysML2Tools**: architecture model validation and diagram rendering tool.
- **TextLint**: spell-checking tool.
- **VersionMark**: tool-version documentation tool.
- **WeasyPrint**: HTML-to-PDF conversion tool.
- **xUnit**: unit-testing framework.
- **YamlLint**: YAML lint and auto-fix tool.

The following topics are out of scope:

- Test infrastructure (xUnit framework internals, the test support of the library tests, the test
  helpers and Runner utility of the tool tests); their role is described as test-only infrastructure.
- Build pipeline and CI/CD configuration.
- Deployment and packaging.

## Companion Artifact Structure

Each local item has parallel artifacts. For the DictionaryMarkCore library system:

- Requirements: `docs/reqstream/dictionary-mark-core.yaml`,
  `docs/reqstream/dictionary-mark-core[/{subsystem-name}...]/{item}.yaml`
- Design: `docs/design/dictionary-mark-core.md`,
  `docs/design/dictionary-mark-core[/{subsystem-name}...]/{item}.md`
- Verification: `docs/verification/dictionary-mark-core.md`,
  `docs/verification/dictionary-mark-core[/{subsystem-name}...]/{item}.md`
- Source: `src/DemaConsulting.DictionaryMark.Core[/{SubsystemName}...]/{Item}.cs`
- Tests: `test/DemaConsulting.DictionaryMark.Core.Tests/DictionaryMarkCoreTests.cs` (system) and
  `test/DemaConsulting.DictionaryMark.Core.Tests[/{SubsystemName}...]/{Item}Tests.cs`

For the DictionaryMark tool system:

- Requirements: `docs/reqstream/dictionary-mark.yaml`,
  `docs/reqstream/dictionary-mark[/{subsystem-name}...]/{item}.yaml`
- Design: `docs/design/dictionary-mark.md`,
  `docs/design/dictionary-mark[/{subsystem-name}...]/{item}.md`
- Verification: `docs/verification/dictionary-mark.md`,
  `docs/verification/dictionary-mark[/{subsystem-name}...]/{item}.md`
- Source: `src/DemaConsulting.DictionaryMark[/{SubsystemName}...]/{Item}.cs`
- Tests: `test/DemaConsulting.DictionaryMark.Tests/IntegrationTests.cs` (system) and
  `test/DemaConsulting.DictionaryMark.Tests[/{SubsystemName}...]/{Item}Tests.cs`

OTS items have integration/usage design documentation parallel to system folders, and runtime OTS
items have one integration test file each in the repository-level OTS test project:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`
- Design: `docs/design/ots/{ots-name}.md`
- Verification: `docs/verification/ots/{ots-name}.md`
- Tests: `test/OtsSoftwareTests/{OtsName}Tests.cs`

OTS tools have the same artifacts in `ots/tools/` sub-folders:

- Requirements: `docs/reqstream/ots/tools/{tool-name}.yaml`
- Design: `docs/design/ots/tools/{tool-name}.md`
- Verification: `docs/verification/ots/tools/{tool-name}.md`

Shared Packages have integration/usage design documentation parallel to system and OTS folders:

- Requirements: `docs/reqstream/shared/{package-name}.yaml`
- Design: `docs/design/shared/{package-name}.md`
- Verification: `docs/verification/shared/{package-name}.md`

Review-sets: defined in `.reviewmark.yaml`

## References

- [DictionaryMark releases](https://github.com/demaconsulting/DictionaryMark/releases) —
  compiled verification design, design, and requirements documents are published as release
  artifacts on this page.
