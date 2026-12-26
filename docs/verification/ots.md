# OTS Verification

This document describes the verification approach for Off-the-Shelf (OTS) software items
used by DictionaryMark: by the DictionaryMarkCore library and by the dictionarymark tool. The following OTS items are
covered.

Runtime OTS items, which ship with the library or the tool:

- **DemaConsulting.FileScope**: `docs/verification/ots/file-scope.md`
- **DemaConsulting.HelpCards**: `docs/verification/ots/help-cards.md`
- **DemaConsulting.TestResults**: `docs/verification/ots/test-results.md`
- **YamlDotNet**: `docs/verification/ots/yaml-dot-net.md`

OTS tools, which build, test, lint, and document the library and the tool but never ship:

- **ApiMark**: `docs/verification/ots/tools/apimark.md`
- **BuildMark**: `docs/verification/ots/tools/buildmark.md`
- **CanvasNet**: `docs/verification/ots/tools/canvasnet.md`
- **FileAssert**: `docs/verification/ots/tools/fileassert.md`
- **LintMark**: `docs/verification/ots/tools/lintmark.md`
- **Pandoc**: `docs/verification/ots/tools/pandoc.md`
- **ReqStream**: `docs/verification/ots/tools/reqstream.md`
- **ReviewMark**: `docs/verification/ots/tools/reviewmark.md`
- **SarifMark**: `docs/verification/ots/tools/sarifmark.md`
- **SbomMark**: `docs/verification/ots/tools/sbommark.md`
- **SonarMark**: `docs/verification/ots/tools/sonarmark.md`
- **SonarScanner**: `docs/verification/ots/tools/sonarscanner.md`
- **SysML2Tools**: `docs/verification/ots/tools/sysml2tools.md`
- **TextLint**: `docs/verification/ots/tools/textlint.md`
- **VersionMark**: `docs/verification/ots/tools/versionmark.md`
- **WeasyPrint**: `docs/verification/ots/tools/weasyprint.md`
- **xUnit**: `docs/verification/ots/tools/xunit.md`
- **YamlLint**: `docs/verification/ots/tools/yamllint.md`

## Verification Strategy

OTS items are verified by exercising their required functionality within the DictionaryMark
CI pipeline. Each OTS item has a dedicated requirements file and verification document: under
`docs/reqstream/ots/` and `docs/verification/ots/` for runtime OTS items, and under
`docs/reqstream/ots/tools/` and `docs/verification/ots/tools/` for OTS tools. Runtime OTS items are verified through
the evidence that CI already produces for the tool that ships them: the self-validation of the tool and its integration
tests (and, for the HelpCards catalog checks, the test that applies them to the shipped catalog). OTS tools are verified
by evidence drawn from CI pipeline execution logs, self-validation output, and artifact assertions.

Tools that ship with a built-in self-validation suite (BuildMark, CanvasNet, FileAssert, LintMark,
ReqStream, ReviewMark, SarifMark, SbomMark, SonarMark, SysML2Tools, TextLint, VersionMark, and YamlLint) are run with
`--validate --results <trx-file>` in CI. The CI pipeline chains tool outputs through
downstream validators (Pandoc → FileAssert → WeasyPrint → FileAssert → ReqStream), providing
transitive evidence that each tool in the chain produced correct output. xUnit is verified by
the CI test run itself; every test discovered, executed, and reported by xUnit provides
evidence that the framework is functioning correctly.

## Qualification Evidence

Evidence is collected for each OTS item through one or more of the following mechanisms:

- **Self-validation TRX results**: Tools that ship with a built-in self-validation suite (BuildMark, CanvasNet,
  FileAssert, LintMark, ReqStream, ReviewMark, SarifMark, SbomMark, SonarMark, SysML2Tools, TextLint, VersionMark,
  and YamlLint)
  are run with `--validate --results <trx-file>` in CI. The resulting TRX files are collected as CI artifacts and
  consumed by ReqStream to provide requirements coverage evidence.
- **Transitive pipeline evidence**: The CI pipeline chains tool outputs through downstream
  validators (Pandoc → FileAssert → WeasyPrint → FileAssert → ReqStream). A passing pipeline
  run constitutes transitive evidence that each tool in the chain produced correct output at
  every stage.
- **FileAssert assertions on tool output**: SonarScanner has no self-validation, so FileAssert
  asserts after its `end` step that `.sonarqube/**/report-task.txt` records the submitted
  analysis task (`ceTaskId=`), FileAssert asserts after `dotnet pack` that the tool package carries the
  CycloneDX and SPDX SBOMs that SbomMark embeds, and FileAssert asserts that SysML2Tools rendered every declared view
  to a well-formed SVG file. ApiMark has no self-validation either, so FileAssert asserts after the build that it
  generated the API reference of the library (the landing page, one page per public namespace, the type pages, and no
  page for an internal type).
- **xUnit test-run results**: xUnit is verified by self-validation evidence embedded in the
  CI test run itself; every test discovered, executed, and reported by xUnit provides evidence
  that the framework is functioning correctly.
- **DictionaryMark self-validation for the runtime OTS items**: the tool's self-tests run in every CI integration job,
  with the packaged tool and the package versions that ship, and their `validation-{os}-dotnet{N}.trx` results feed
  ReqStream. `DictionaryMark_YamlParsing` and the generation self-tests read real dictionary and configuration files
  through YamlDotNet; `DictionaryMark_ResultsFormats` serializes a passed and a failed result through
  DemaConsulting.TestResults; and `DictionaryMark_FileAccessGlob`, `DictionaryMark_FileAccessRefusals`,
  `DictionaryMark_FileAccessLinks`, `DictionaryMark_FileAccessHardLinks`, `DictionaryMark_AtomicOutput`,
  `DictionaryMark_FileAccessRoots` and `DictionaryMark_ConfigTables` run real table jobs through
  DemaConsulting.FileScope (globs, refusals, folder links, hard links and atomic writes).
- **Integration tests of the tool**: tests in `IntegrationTests.cs` run the built tool as a process on every platform of
  the CI matrix. They are the evidence of DemaConsulting.HelpCards (the help verb, an unknown topic, the usage-text
  pointer and every command example of the shipped cards), and add evidence for YamlDotNet (ordering, flow sequences and
  syntax errors), DemaConsulting.TestResults (each results format) and DemaConsulting.FileScope (exact letter case on
  Linux). `HelpCommand_CreateOptions_ShippedCatalog_PassesValidation` is the evidence of the HelpCards catalog checks. A
  guarantee that neither self-validation nor these tests can set up is not claimed as an OTS requirement.
- **Supplemental evidence through the production path**: the unit tests of the consuming units (`YamlDictionaryLoader`
  and `ConfigFile` for YamlDotNet, `JobFileAccess`, `DictionaryGenerator` and `Context` for DemaConsulting.FileScope,
  `Validation` for DemaConsulting.TestResults, and `HelpCommand` for DemaConsulting.HelpCards) run the real OTS
  libraries through the production path. They prove the behavior that the consuming units add and are linked to the
  requirements of those units; each OTS verification document lists them separately from the OTS evidence.

## Regression Approach

On an OTS version upgrade the following steps are performed:

1. The CI pipeline is re-executed with the new version. All self-validation TRX files are
   reviewed for regressions against the previously passing baseline. For a runtime OTS item, the
   package version is updated in the `src` project, and the self-validation of every CI integration job and the
   integration tests of the tool must pass.
2. The transitive pipeline evidence chain (Pandoc → FileAssert → WeasyPrint → FileAssert →
   ReqStream) is verified to remain passing end-to-end.
3. The release notes for the upgraded tool are reviewed; new or changed features that affect
   documented requirements trigger a requirements review before the upgrade is accepted.
4. The per-item verification evidence documented in `docs/verification/ots/` and
   `docs/verification/ots/tools/` is re-confirmed
   against the new version's output.
