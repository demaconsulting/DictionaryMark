# Introduction

DictionaryMark is a .NET command-line application that reads YAML dictionary files and generates
formatted Markdown output as bullet lists or tables. Its dictionary generation is the .NET library DictionaryMark Core,
which other .NET programs can also call in-process.

## Purpose

This document defines the software design of DictionaryMark. It covers architectural design for the
system and its subsystems, and detailed design for each software unit, including data models,
algorithms, key methods, and inter-unit interactions. For off-the-shelf (OTS) components it covers
integration and usage design only. The document does not restate requirements; it explains how they
are realized.

The intended audience is code reviewers, compliance auditors, and future maintainers.

## Scope

Local items:

- **DictionaryMark**: system, subsystem, and unit design.
- **DictionaryMark Core**: system, subsystem, and unit design.

OTS items:

- **YamlDotNet**: integration and usage design.
- **Microsoft.Extensions.FileSystemGlobbing**: integration and usage design.
- **DemaConsulting.TestResults**: integration and usage design.
- **DemaConsulting.HelpCards**: integration and usage design.
- **OTS tools** (the `Toolchain`): integration and usage design of the build, test, lint, and documentation
  tools, none of which ships.

Out of scope: test projects, build pipeline configuration, deployment and packaging, and external
library internals.

## Software Structure

The software structure is modeled in SysML2 under `docs/sysml2/` and rendered to the
diagram below by SysML2Tools as part of the build pipeline. AI agents should query the
SysML2 model directly (see the `sysml2tools-query` skill) rather than parsing this
diagram or the prose below.

![Software Structure](SoftwareStructureView.svg)

The diagram below complements the structure view by showing how data flows at run time:
`Program` dispatches the parsed command line, and the Dictionary subsystem loads the YAML files,
checks for conflicts, and formats the Markdown output. An optional YAML configuration file, read by
the Cli subsystem, can supply formatting defaults, a root directory and several table jobs. The Files subsystem reads
the inputs of those table jobs for the loader only when the file-access policy allows them, and judges their outputs
before they are written; inputs named with `--input` go to the loader directly.

![DictionaryMark architecture: the dictionarymark command drives Program, which uses the Cli, SelfTest,
Utilities, Dictionary and Files subsystems to turn YAML dictionary files, and an optional YAML configuration file of
table jobs, into one or more Markdown bullet lists or tables written to files or stdout, with an optional log file;
the FileReferenceResolver of the Files subsystem asks the FileAccessPolicy and uses RealPath to read config-job
inputs and judge config-job outputs](architecture.svg)

## Folder Layout

- **src/** - source files and projects
  - **DemaConsulting.DictionaryMark/** - DictionaryMark system source (the tool)
    - **Cli/** - Cli subsystem, including the built-in `help` command (`HelpCommand.cs`)
    - **SelfTest/** - SelfTest subsystem
    - **Utilities/** - Utilities subsystem
    - **Help/** - built-in help cards (Markdown with front matter), embedded in the assembly
  - **DemaConsulting.DictionaryMark.Core/** - DictionaryMark Core system source (the library), with the
    `ConfigFile`, `TableJob` and `FormattingSettings` units at its root
    - **Dictionary/** - Dictionary subsystem
    - **Files/** - Files subsystem
    - **Utilities/** - Utilities subsystem
- **test/** - test projects
  - **DemaConsulting.DictionaryMark.Tests/** - DictionaryMark test source
    - **Cli/** - Cli subsystem tests
    - **Dictionary/** - Dictionary subsystem and `DictionaryGenerator` tests, driven through the tool's `Context`
    - **Files/** - link test support of the tool tests
    - **SelfTest/** - SelfTest subsystem tests
    - **Utilities/** - Utilities subsystem tests
    - **TestData/HelpExamples/** - input files that the help-card examples read
  - **DemaConsulting.DictionaryMark.Core.Tests/** - DictionaryMark Core test source, with the system tests
    (`DictionaryMarkCoreTests.cs`) and the `ConfigFile` and `TableJob` unit tests at its root
    - **Dictionary/** - Dictionary subsystem and unit tests, calling the library directly
    - **Files/** - Files subsystem tests
    - **Utilities/** - Utilities subsystem tests

## Companion Artifact Structure

Each local software item has corresponding artifacts in parallel directory trees:

- Requirements: `docs/reqstream/{system}.yaml`,
  `docs/reqstream/{system}/{subsystem}/{item}.yaml`, and `docs/reqstream/{system}/{item}.yaml` for a unit at the
  system root
- Design: `docs/design/{system}.md`,
  `docs/design/{system}/{subsystem}/{item}.md`, and `docs/design/{system}/{item}.md` for a unit at the system root
- Verification design: `docs/verification/{system}.md`,
  `docs/verification/{system}/{subsystem}/{item}.md`, and `docs/verification/{system}/{item}.md` for a unit at the
  system root
- Source code: `src/DemaConsulting.DictionaryMark/{Subsystem}/{Item}.cs` (tool) and
  `src/DemaConsulting.DictionaryMark.Core/{Subsystem}/{Item}.cs` (library); a unit at the system root has its source
  at the project root (`Program.cs`; `ConfigFile.cs`, `TableJob.cs`, `FormattingSettings.cs`)
- Tests: `test/DemaConsulting.DictionaryMark.Tests/{Subsystem}/{Item}Tests.cs` and
  `test/DemaConsulting.DictionaryMark.Core.Tests/{Subsystem}/{Item}Tests.cs`; the tests of a unit at the system root
  and the system tests are at the test project root (`ProgramTests.cs` and `IntegrationTests.cs`;
  `ConfigFileTests.cs`, `TableJobTests.cs` and `DictionaryMarkCoreTests.cs`)

where `{system}` is `dictionary-mark` (the tool) or `dictionary-mark-core` (the library).

Runtime OTS items have integration and usage design documentation in parallel OTS folders:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`
- Design: `docs/design/ots/{ots-name}.md`
- Verification design: `docs/verification/ots/{ots-name}.md`

OTS tools have the same artifacts in `ots/tools/` sub-folders:

- Requirements: `docs/reqstream/ots/tools/{tool-name}.yaml`
- Design: `docs/design/ots/tools/{tool-name}.md`
- Verification design: `docs/verification/ots/tools/{tool-name}.md`

Review-sets are defined in `.reviewmark.yaml`.

## References

- [REF-1] YAML 1.2 Specification — <https://yaml.org/spec/1.2.2/>
- [REF-2] .NET SDK Documentation — <https://learn.microsoft.com/dotnet/>
- [REF-3] CommonMark Specification — <https://spec.commonmark.org/>
