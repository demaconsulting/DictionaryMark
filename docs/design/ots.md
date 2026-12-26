# OTS Dependencies

The two local systems depend on four runtime OTS packages. The DictionaryMarkCore library uses
YamlDotNet and DemaConsulting.FileScope (a public dependency, because its `ScopeOptions` appears in
the library's API); the DictionaryMark tool uses DemaConsulting.TestResults and DemaConsulting.HelpCards,
and receives the two library dependencies transitively through DictionaryMarkCore (it also uses
FileScope's types directly to build its scope options). All four ship in the tool package. Each is covered by a
dedicated integration design file in the `ots/` sub-folder. The OTS tools that build and document
both systems are listed under *OTS Tools* below.

## Selection Criteria

OTS items are selected when they provide well-established, actively maintained implementations of
standard functionality that would be costly to implement and maintain in-house. License
compatibility is required: MIT or Apache 2.0 licenses are preferred, and the license must permit
redistribution as a .NET global tool. Community support is evaluated by checking for active
maintenance, a documented public API, and an established user base. Security is assessed by
verifying that no known unpatched critical vulnerabilities exist at the time of selection.
Maturity is confirmed by a stable public API; breaking changes are handled through version
pinning and Dependabot alerts.

## Version Management Policy

Runtime dependency versions are declared in the project file and managed by Dependabot. Minor and
patch upgrades are merged when CI passes without additional review. Major version upgrades are
reviewed against the OTS integration design before merging, to confirm that the integration
pattern documented here remains accurate. No version numbers are recorded in this document; the
SBOM generated during each build is the authoritative source for currently pinned versions.

## General Integration Approach

All four OTS packages are consumed through their published NuGet APIs without wrapper or adapter layers, keeping
integration code minimal and direct. Each integration point is contained within a few units: YamlDotNet in the
DictionaryMarkCore units `YamlDictionaryLoader` and `ConfigFile` (parsing); DemaConsulting.FileScope in the
DictionaryMarkCore units `JobFileAccess` (every file access of a table job), `DictionaryGenerator` (`ScopeOptions` in
its public API), `YamlDictionaryLoader` and `ConfigFile` (trusted reads) and `PathResolver` (path validation), and in
the tool unit `Context` (building and validating the scope options); DemaConsulting.TestResults in the tool unit
`Validation`; and DemaConsulting.HelpCards in the tool unit `HelpCommand`. Each unit declares its dependency in the
SysML2 model, so a future replacement or upgrade affects only the units listed there. No YamlDotNet type crosses the
public API of DictionaryMarkCore: its `YamlException` is wrapped in `DictionaryFormatException` by
`YamlDictionaryLoader` and in `InvalidOperationException` by `ConfigFile`, with the parser's exception as the inner
exception, and the tool neither references YamlDotNet nor treats `YamlException` as an expected error. FileScope's
`ScopeOptions` and `LinkMode` are part of the public API of DictionaryMarkCore on purpose, but no FileScope message or
exception crosses its result API: the faults are mapped to `GenerationErrorKind` values by `JobFileAccess`. The test
project of the tool also uses the test helpers of DemaConsulting.HelpCards to validate the help cards and run their
examples.

## Qualification Strategy

Runtime OTS items are qualified by the integration tests of the repository-level project
`test/OtsSoftwareTests/`, which has one test file per item: `YamlDotNetTests.cs`, `TestResultsTests.cs` and
`HelpCardsTests.cs`. Each test calls the OTS API directly and proves one feature listed under *Features Used* in the
integration design of the item. The project references no local project, so its evidence does not depend on the
behavior of the consuming units, and it references the same package versions as the `src` projects, so it qualifies
the versions that ship; an upgrade of a runtime OTS package changes both. The OTS requirements of these items link
only these tests. DemaConsulting.FileScope is the exception: it is verified through the tool's self-validation, whose
file-access self-tests run real table jobs through FileScope, with the version that ships, on every CI platform, and
its OTS requirements link those self-tests (and, for the three guarantees self-validation cannot set up, the
DictionaryMarkCore tests that depend on them; see *FileScope Verification*). DictionaryMarkCore keeps its own never list
for network paths because FileScope does not classify a `//host` path as a network path on Linux and macOS.

The unit and integration tests of the consuming units, in `test/DemaConsulting.DictionaryMark.Core.Tests/` and
`test/DemaConsulting.DictionaryMark.Tests/`, exercise each OTS item through the production path. They are supplemental
evidence of the integration and are linked to the requirements of the consuming units, not to the OTS requirements.
The self-validation mode (`--validate`) further exercises the OTS items in the deployment environment at run time.

## OTS Tools

OTS tools build, test, lint, and document DictionaryMark and DictionaryMarkCore but never ship. They are parts of the
`Toolchain` in `docs/sysml2/model/tools.sysml`, and their design documents are in `ots/tools/`:

![OTS Tools](ToolchainView.svg)

- ApiMark (*apimark.md*) — API reference generation tool for the DictionaryMarkCore library
- BuildMark (*buildmark.md*) — build-notes documentation tool
- CanvasNet (*canvasnet.md*) — diagram and image rendering tool
- FileAssert (*fileassert.md*) — document assertion tool
- LintMark (*lintmark.md*) — Markdown lint and auto-fix tool
- Pandoc (*pandoc.md*) — Markdown-to-HTML conversion tool
- ReqStream (*reqstream.md*) — requirements traceability tool
- ReviewMark (*reviewmark.md*) — file review enforcement tool
- SarifMark (*sarifmark.md*) — SARIF report conversion tool
- SbomMark (*sbommark.md*) — package SBOM generation and checking tool
- SonarMark (*sonarmark.md*) — SonarCloud quality report tool
- SonarScanner (*sonarscanner.md*) — SonarCloud static analysis scanner
- SysML2Tools (*sysml2tools.md*) — architecture model validation and diagram rendering tool
- TextLint (*textlint.md*) — spell-checking tool
- VersionMark (*versionmark.md*) — tool-version documentation tool
- WeasyPrint (*weasyprint.md*) — HTML-to-PDF conversion tool
- xUnit (*xunit.md*) — unit-testing framework
- YamlLint (*yamllint.md*) — YAML lint and auto-fix tool
