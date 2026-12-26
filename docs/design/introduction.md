# Introduction

DictionaryMark reads YAML dictionary files and generates formatted Markdown output as bullet lists
or tables. It consists of the `DemaConsulting.DictionaryMark.Core` .NET library, which owns all
dictionary logic behind a documented public API, and the `dictionarymark` .NET command-line tool,
a thin front end over that API.

## Purpose

This document defines the software design of DictionaryMark. It covers architectural design for the
systems and their subsystems, and detailed design for each software unit, including data models,
algorithms, key methods, and inter-unit interactions. For off-the-shelf (OTS) components it covers
integration and usage design only. The document does not restate requirements; it explains how they
are realized.

The intended audience is code reviewers, compliance auditors, and future maintainers.

## Scope

Local items:

- **DictionaryMarkCore**: the `DemaConsulting.DictionaryMark.Core` library; system, subsystem, and unit
  design, including its public API.
- **DictionaryMark**: the `dictionarymark` tool (package `DemaConsulting.DictionaryMark`); system,
  subsystem, and unit design.

OTS items:

- **YamlDotNet**: integration and usage design.
- **DemaConsulting.FileScope**: integration and usage design.
- **DemaConsulting.TestResults**: integration and usage design.
- **DemaConsulting.HelpCards**: integration and usage design.
- **OTS tools** (the `Toolchain`): integration and usage design of the build, test, lint, and documentation
  tools, none of which ships, including ApiMark, which generates the API reference of the library.

Out of scope: test projects, build pipeline configuration, deployment and packaging, the generated API
reference itself, and external library internals.

## Software Structure

The software structure is modeled in SysML2 under `docs/sysml2/` and rendered to the
diagram below by SysML2Tools as part of the build pipeline. AI agents should query the
SysML2 model directly (see the `sysml2tools-query` skill) rather than parsing this
diagram or the prose below.

![Software Structure](SoftwareStructureView.svg)

The software consists of two local systems. **DictionaryMarkCore** is the library: its Dictionary, Configuration and
Paths subsystems load and validate dictionary and configuration files, detect conflicts, format Markdown, run table jobs
with every file access confined through DemaConsulting.FileScope scope options, and resolve paths, and it returns
results and errors as data without writing to the console; its DictionaryMarkHelp unit provides the library help cards.
**DictionaryMark** is the tool: its Program unit and its Cli, SelfTest and Utilities subsystems parse the command line,
build the table jobs and the file-access scope options of a run with the public API of the library, and print the
returned results. The tool depends on the library; the library does not depend on the tool and grants it no access to
its internals.

The diagram below complements the structure view by showing how data flows at run time:
the `dictionarymark` command drives the tool, which parses the command line, builds table jobs and
the file-access scope options with the public API of the DictionaryMarkCore library, and prints the
returned results to the console and an optional log file. Inside the library the Configuration
subsystem loads an optional YAML configuration file into table jobs, the Dictionary subsystem loads
the YAML dictionary files, detects conflicts and formats Markdown bullet lists or tables that it
writes to files or returns, reading, listing and writing the files of each job through FileScope
(its `JobFileAccess` unit judges the inputs and outputs of configuration jobs with the caller's
`ScopeOptions`), and the Paths subsystem expands and resolves the paths a user wrote.

![DictionaryMark architecture: the dictionarymark command drives the DemaConsulting.DictionaryMark
tool (Program, Cli, SelfTest and Utilities), which parses the command line, builds table jobs and
the file-access scope options with the public API of the DemaConsulting.DictionaryMark.Core library,
and prints the returned results to the console and an optional log file; inside the library the
Configuration subsystem loads an optional YAML configuration file into table jobs, the Dictionary
subsystem loads YAML dictionary files, detects conflicts and formats Markdown bullet lists or tables
that it writes to files or returns, reading, listing and writing the files of each job through
DemaConsulting.FileScope, and the Paths subsystem expands and resolves
paths](architecture.svg)

## Folder Layout

- **src/** - source files and projects
  - **DemaConsulting.DictionaryMark.Core/** - DictionaryMarkCore system source (the library)
    - **Configuration/** - Configuration subsystem
    - **Dictionary/** - Dictionary subsystem
    - **Paths/** - Paths subsystem
    - **Help/** - library help cards (Markdown with front matter, no command-line text), embedded in the assembly
    - **DictionaryMarkHelp.cs** - DictionaryMarkHelp unit (the help cards as a HelpCards source and catalog)
    - **api-overview.md** - landing text of the generated API reference
    - **api-namespaces/** - descriptions of the public namespaces in the generated API reference
  - **DemaConsulting.DictionaryMark/** - DictionaryMark system source (the tool)
    - **Cli/** - Cli subsystem, including the built-in `help` command (`HelpCommand.cs`)
    - **SelfTest/** - SelfTest subsystem
    - **Utilities/** - Utilities subsystem
    - **Help/** - built-in help cards and the overlays of the library cards (Markdown with front matter), embedded in
      the assembly
- **test/** - test projects
  - **DemaConsulting.DictionaryMark.Core.Tests/** - DictionaryMarkCore test source
    - **Configuration/** - Configuration subsystem tests
    - **Dictionary/** - Dictionary subsystem tests
    - **Paths/** - Paths subsystem tests
    - **TestSupport/** - test helpers (temporary folders, scope options, link and file fixtures, the help-card rule)
  - **DemaConsulting.DictionaryMark.Tests/** - DictionaryMark test source
    - **Cli/** - Cli subsystem tests
    - **Helpers/** - test helpers (running the tool, creating links)
    - **SelfTest/** - SelfTest subsystem tests
    - **Utilities/** - Utilities subsystem tests
    - **TestData/HelpExamples/** - input files that the help-card examples read

## Companion Artifact Structure

Each local software item has corresponding artifacts in parallel directory trees. For the
DictionaryMarkCore library:

- Requirements: `docs/reqstream/dictionary-mark-core.yaml`,
  `docs/reqstream/dictionary-mark-core/{subsystem}/{item}.yaml`
- Design: `docs/design/dictionary-mark-core.md`,
  `docs/design/dictionary-mark-core/{subsystem}/{item}.md`
- Verification design: `docs/verification/dictionary-mark-core.md`,
  `docs/verification/dictionary-mark-core/{subsystem}/{item}.md`
- Source code: `src/DemaConsulting.DictionaryMark.Core/{Subsystem}/{Item}.cs`
- Tests: `test/DemaConsulting.DictionaryMark.Core.Tests/{Subsystem}/{Item}Tests.cs`

For the DictionaryMark tool:

- Requirements: `docs/reqstream/dictionary-mark.yaml`,
  `docs/reqstream/dictionary-mark/{subsystem}/{item}.yaml`
- Design: `docs/design/dictionary-mark.md`,
  `docs/design/dictionary-mark/{subsystem}/{item}.md`
- Verification design: `docs/verification/dictionary-mark.md`,
  `docs/verification/dictionary-mark/{subsystem}/{item}.md`
- Source code: `src/DemaConsulting.DictionaryMark/{Subsystem}/{Item}.cs`
- Tests: `test/DemaConsulting.DictionaryMark.Tests/{Subsystem}/{Item}Tests.cs`

Runtime OTS items have integration and usage design documentation in parallel OTS folders. They have no test
project of their own: their evidence is the self-validation of the tool and its integration tests:

- Requirements: `docs/reqstream/ots/{ots-name}.yaml`
- Design: `docs/design/ots/{ots-name}.md`
- Verification design: `docs/verification/ots/{ots-name}.md`
- Tests: `src/DemaConsulting.DictionaryMark/SelfTest/Validation.cs` (self-tests) and`
  `test/DemaConsulting.DictionaryMark.Tests/IntegrationTests.cs`

OTS tools have the same artifacts in `ots/tools/` sub-folders:

- Requirements: `docs/reqstream/ots/tools/{tool-name}.yaml`
- Design: `docs/design/ots/tools/{tool-name}.md`
- Verification design: `docs/verification/ots/tools/{tool-name}.md`

Review-sets are defined in `.reviewmark.yaml`.

## References

- [REF-1] YAML 1.2 Specification — <https://yaml.org/spec/1.2.2/>
- [REF-2] .NET SDK Documentation — <https://learn.microsoft.com/dotnet/>
- [REF-3] CommonMark Specification — <https://spec.commonmark.org/>
