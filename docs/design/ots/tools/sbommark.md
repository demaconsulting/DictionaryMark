## SbomMark

This document describes the integration and usage design for the `SbomMark` OTS software item.

### Purpose

SbomMark (`DemaConsulting.SbomMark.MSBuild` and `DemaConsulting.SbomMark.Tool`) is chosen to give the
DictionaryMark tool package and the DictionaryMark.Core library package their software bills of materials (SBOMs):
a CycloneDX 1.6 and an SPDX 2.3 document that describe each package, the components it contains, and the files it
ships. Consumers of the package can use them to inventory its dependencies and match them against vulnerability
data. The tool ships the runtime packages it references (HelpCards, TestResults, YamlDotNet, and the file-globbing
library) together with their transitive dependencies, and the DictionaryMark.Core assembly that it bundles, so its
SBOMs list each of them; the build-time packages are listed only as components that do not ship.

### Features Used

- Generation of the SBOMs during `dotnet pack`, embedded in the package at
  `_manifest/cyclonedx_1.6/manifest.cdx.json` and `_manifest/spdx_2.3/manifest.spdx.json`
- Package verification (`sbommark verify`), which compares every file of the package with the files
  that the SBOM lists
- Conformance checking (`sbommark check --profile ntia-2021`), which evaluates the SBOM against the
  NTIA 2021 minimum elements
- Informational conformance checking (`sbommark check --profile bsi-tr-03183-2`), which reports the
  BSI TR-03183-2 status without failing the build
- Extraction (`sbommark extract`), which writes the embedded SBOMs as standalone files that carry the
  SHA-512 of the package, for the release assets
- The dependency report (`sbommark report`), which lists the shipped and the build-time components for
  the Build Notes
- Built-in self-validation suite (`--validate`)

### Integration Pattern

The MSBuild extension is a build-time package reference of both packable projects (`PrivateAssets="all"`), so it
never becomes a dependency of a package. The SBOM settings that both packages share are in
`src/Directory.Build.props`: `SbomMarkConformance` is `ntia-2021`, so that `dotnet pack` evaluates the same
conformance profile as the CI gate; `SbomMarkRandomIdentity` is `true` and `SbomMarkNamespaceBaseUri` is
`https://github.com/demaconsulting/DictionaryMark/sbom`, so that every pack gives its SBOMs a random SPDX document
namespace and CycloneDX serial number under a namespace base that the project owns (the default identity, derived
from the package name and version, would be shared by the packages of the three CI operating systems and by every
rebuild of a version); and `SBM3046` and `SBM3049` are in `WarningsNotAsErrors`, so that a stale license review stays
a visible warning and does not fail a dependency bump. The identity of each package in its SBOM comes from the nuspec
of the package, and its supplier defaults to the package authors. The same file states the reviewed license
conclusions of the shipped third-party packages with `SbomMarkConclude` items (package, reviewed version range,
declared license, concluded license, and reason), so a changed license or a version outside the reviewed range (the
next major version, or the next minor version for 0.x packages) surfaces as a build warning until it is reviewed
again. Each project points `SbomMarkDecorationFile` at its own `sbom-decoration.yaml`, which credits the author of
Polyfill as its supplier and manufacturer, whose nuspec names only "Polyfill" as its author, and records the source
repository and a description of that source-only package.

The tool is multi-targeted, so the package ships one runtime folder per target framework, and every shipped binary is
recorded under the component that brought it. The tool project references the DictionaryMark.Core library project; a
dotnet tool package carries every assembly it runs, so the tool package bundles the library assembly, and
`sbommark verify` confirms that every file of the package, including that assembly, is listed in the SBOM.

The `sbommark` command is also consumed as a dotnet tool restored from the tool manifest. The CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx` before the build. CI packs the
library and then the tool into one flat `packages` folder, then loops over `packages/*.nupkg` (both packages, not the
symbols packages) and, for each one, runs `dotnet sbommark verify <package>` and
`dotnet sbommark check <package> --profile ntia-2021`, which fail the build on any finding. A further informational
step runs `dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package and never fails the job. The
build job then runs `dotnet sbommark extract <package> --output packages` for each package, and
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`, which asserts that each package
contains both SBOMs and that the extraction wrote one `<package>.<version>.cdx.json` and one `.spdx.json` per package,
and stores the results as OTS evidence. The job uploads the standalone files with the packages, so that the release
attaches them as assets. The documentation job runs
`dotnet sbommark report <package> --depth 1 --dependencies all --group license --build-dependencies` on each package
of the Windows build and includes the two reports in the Build Notes; its FileAssert `build-notes` assertions check
that each report lists the build-time components. Each invocation is a single process call with no persistent state.
