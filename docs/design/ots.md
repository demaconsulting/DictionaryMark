# OTS Dependencies

The two local systems depend on four runtime OTS packages. The DictionaryMarkCore library uses
YamlDotNet, DemaConsulting.FileScope (a public dependency, because its `ScopeOptions` appears in
the library's API), and DemaConsulting.HelpCards (a public dependency, because the library help cards are
exposed as its `HelpSource` and `HelpCatalog`); the DictionaryMark tool uses DemaConsulting.TestResults and
DemaConsulting.HelpCards, and receives the library dependencies transitively through DictionaryMarkCore (it also uses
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
`Validation`; and DemaConsulting.HelpCards in the DictionaryMarkCore unit `DictionaryMarkHelp` (the library help cards)
and the tool unit `HelpCommand` (which imports them and adds its overlays). Each unit declares its dependency in the
SysML2 model, so a future replacement or upgrade affects only the units listed there. No YamlDotNet type crosses the
public API of DictionaryMarkCore: its `YamlException` is wrapped in `DictionaryFormatException` by
`YamlDictionaryLoader` and in `InvalidOperationException` by `ConfigFile`, with the parser's exception as the inner
exception, and the tool neither references YamlDotNet nor treats `YamlException` as an expected error. FileScope's
`ScopeOptions` and `LinkMode` are part of the public API of DictionaryMarkCore on purpose, but no FileScope message or
exception crosses its result API: the faults are mapped to `GenerationErrorKind` values by `JobFileAccess`. The test
project of the tool also uses the test helpers of DemaConsulting.HelpCards to validate the help cards and run their
examples.

## Qualification Strategy

Runtime OTS items are verified through evidence that CI already produces for the tool that ships them, with the
package versions that ship, rather than by a separate test project:

- **Self-validation** (`dictionarymark --validate --results`), which every CI integration job runs with the packaged
  tool on every operating system and .NET version. `DictionaryMark_YamlParsing` and the generation self-tests read real
  dictionary and configuration files through YamlDotNet; `DictionaryMark_ResultsFormats` serializes a passed and a
  failed result through DemaConsulting.TestResults with the code that writes the results file; and the file-access
  self-tests run real table jobs through DemaConsulting.FileScope.
- **Integration tests of the tool**, which run the built tool as a process: the help tests and the help-example run
  for DemaConsulting.HelpCards, the results-file tests for DemaConsulting.TestResults, the YAML error and ordering
  tests for YamlDotNet, and the letter-case containment test, recorded from the Linux CI runs, for FileScope.
- **The test that uses the HelpCards catalog checks**, which validates the shipped catalog; like a test framework, these
  helpers are verified by the test run that uses them.

The OTS requirements of each item link these self-tests and tests. A self-test or integration test passes only when
the tool works, so a broken OTS feature fails it even though the test also runs the rules that DictionaryMark adds.
A guarantee that no self-test or integration test can set up is not claimed as an OTS requirement. DictionaryMarkCore
keeps its own never list for network paths because FileScope does not classify a `//host` path as a network path on
Linux and macOS.

The unit tests of the consuming units, in `test/DemaConsulting.DictionaryMark.Core.Tests/` and
`test/DemaConsulting.DictionaryMark.Tests/`, exercise each OTS item through the production path. They are supplemental
evidence of the integration and are linked to the requirements of the consuming units, not to the OTS requirements.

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
