## SbomMark

This document describes the integration and usage design for the `SbomMark` OTS software item.

### Purpose

SbomMark (`DemaConsulting.SbomMark.MSBuild` and `DemaConsulting.SbomMark.Tool`) is chosen to give the
DictionaryMark tool package its software bill of materials (SBOM): a CycloneDX 1.6 and an SPDX 2.3
document that describe the package, the components it contains, and the files it ships. Consumers of the
package can use them to inventory its dependencies and match them against vulnerability data.

### Features Used

- Generation of the SBOMs during `dotnet pack`, embedded in the package at
  `_manifest/cyclonedx_1.6/manifest.cdx.json` and `_manifest/spdx_2.3/manifest.spdx.json`
- Package verification (`sbommark verify`), which compares every file of the package with the files
  that the SBOM lists
- Conformance checking (`sbommark check --profile ntia-2021`), which evaluates the SBOM against the
  NTIA 2021 minimum elements
- Informational conformance checking (`sbommark check --profile bsi-tr-03183-2`), which reports the
  BSI TR-03183-2 status without failing the build
- Built-in self-validation suite (`--validate`)

### Integration Pattern

The MSBuild extension is a build-time package reference of the tool project (`PrivateAssets="all"`), so it
never becomes a dependency of the tool package. The tool project sets no SBOM identity or supplier
properties: the identity of the SBOM comes from the nuspec of the package, and its supplier defaults to the
package authors. It sets `SbomMarkConformance` to `ntia-2021`, so that `dotnet pack` evaluates the
same conformance profile as the CI gate. It also lists `SBM3046` and `SBM3049` in `WarningsNotAsErrors`, so that
a stale license review stays a visible warning instead of failing the build. The decoration file
`sbom-decoration.yaml` (`SbomMarkDecorationFile`) credits the author of Polyfill as its supplier and manufacturer, whose
nuspec names only "Polyfill" as its author, and records the source repository and a description of that
source-only package. The
tool is multi-targeted, so the
package ships one runtime folder per target framework, and every shipped binary is recorded under the component
that brought it. The
tool project references the DictionaryMarkCore library project, which is not published as a package of its own
yet, so the tool package bundles the library assembly; `sbommark verify` confirms that every file of the package,
including that assembly, is listed in the SBOM, and no list of published projects is needed. The library project
carries the same SbomMark configuration (`SbomMarkConformance` `ntia-2021`, the same `WarningsNotAsErrors`, and its
own license conclusions for YamlDotNet and Microsoft.Extensions.FileSystemGlobbing), so the library package that
`dotnet pack` builds is ready to be checked the same way once it is published.

The `sbommark` command is also consumed as a dotnet tool restored from the tool manifest. The CI build job
runs `dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx` before the build.
After `dotnet pack` it loops over the packages in `src/DemaConsulting.DictionaryMark/bin/Release/*.nupkg`
and, for each one, runs `dotnet sbommark verify <package>` and
`dotnet sbommark check <package> --profile ntia-2021`, which fail the build on any finding. A further
informational step runs `dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package and
never fails the job. The build job also runs
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`, which asserts that the
package contains both SBOMs and stores the results as OTS evidence. Each invocation is a single process
call with no persistent state.

The shipped third-party packages carry reviewed concluded licenses in the SBOMs: the tool project states each
review with a `SbomMarkConclude` item (package, reviewed version range, declared license, concluded license,
and reason), so a changed license or a version outside the reviewed range (the next major version, or the
next minor version for 0.x packages) surfaces as a build warning until it is reviewed again.

The two SbomMark features that the project relies on are separate OTS requirements, each with its own evidence.
Embedding both SBOM formats in the package (`DictionaryMark-OTS-SbomMark`) is evidenced by the self-test
`SbomMarkTool_GenerateBothFormats` and by the FileAssert test `SbomMark_PackageSboms` on the package that CI built.
Verifying the package against its SBOMs (`DictionaryMark-OTS-SbomMark-Verify`) is evidenced by the self-test
`SbomMarkTool_VerifyPackage`; the `sbommark verify` and `sbommark check` steps of the build job apply the same feature
to every package CI builds and fail the build on any finding.
