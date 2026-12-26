# OTS Dependencies

DictionaryMark depends on four runtime OTS packages: YamlDotNet,
Microsoft.Extensions.FileSystemGlobbing, DemaConsulting.TestResults, and DemaConsulting.HelpCards.
Each is covered by a dedicated integration design file in the `ots/` sub-folder. The OTS tools
that build and document DictionaryMark are listed under *OTS Tools* below.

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
integration code minimal and direct. Each integration point is contained within a few units: YamlDotNet in
`YamlDictionaryLoader` and `ConfigFile` (parsing), with `DictionaryGenerator` and `Program` only catching its
`YamlException`; Microsoft.Extensions.FileSystemGlobbing in `GlobMatcher`; DemaConsulting.TestResults in `Validation`;
and DemaConsulting.HelpCards in `HelpCommand`. Each unit declares its dependency in the SysML2 model, so a future
replacement or upgrade affects only the units listed there. Exceptions surfaced by OTS calls are either re-thrown as-is
or wrapped in an `InvalidOperationException` with a descriptive message before propagating to the caller. The test
project also uses the test helpers of DemaConsulting.HelpCards to validate the help cards and run their examples.

## Qualification Strategy

OTS items are qualified through integration tests in the DictionaryMark test suite located in
`test/DemaConsulting.DictionaryMark.Tests/`. These tests exercise each OTS item through the
consuming unit and constitute the primary qualification evidence. The self-validation mode
(`--validate`) further exercises each OTS item in the deployment environment at run time. No
separate OTS qualification test project is maintained.

## OTS Tools

OTS tools build, test, lint, and document DictionaryMark but never ship. They are parts of the
`Toolchain` in `docs/sysml2/model/tools.sysml`, and their design documents are in `ots/tools/`:

![OTS Tools](ToolchainView.svg)

- ApiMark (*apimark.md*) — Markdown API reference generator of the library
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
