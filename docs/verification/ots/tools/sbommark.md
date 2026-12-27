## SbomMark

### Verification Approach

SbomMark embeds a CycloneDX 1.6 and an SPDX 2.3 SBOM in each DictionaryMark package during `dotnet pack` - the tool
package `DemaConsulting.DictionaryMark` and the library package `DemaConsulting.DictionaryMark.Core` - and its
`sbommark` command verifies that the SBOMs describe the files of each package and checks them against a conformance
profile. It also extracts the SBOMs as standalone files for the release assets, and writes the dependency report,
including the build-time components, for the Build Notes. SbomMark is verified by three complementary layers of
evidence. First, the CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`, exercising SbomMark's built-in
self-validation suite and recording the results for ReqStream.

Second, after `dotnet pack` the CI build job loops over the packages in `packages/*.nupkg` (the library and the
tool package) and, for each package it just built, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`. Either
command exits with an error on any finding, so a package whose SBOMs do not match its files, or that lacks
an NTIA 2021 minimum element, fails the build. An informational step also runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package; it reports the BSI TR-03183-2
status and never fails the job. The job then runs `dotnet sbommark extract <package> --output packages`, which fails
the build if a package embeds no SBOM.

Third, FileAssert checks the outputs. The CI build job runs
`dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark` after the extraction, which asserts that
both packages contain exactly one CycloneDX 1.6 and one SPDX 2.3 SBOM at their standard paths, that the CycloneDX SBOM
lists the runtime packages that each package ships, and that the extraction wrote one standalone SBOM of each format
per package, named after the package, before the job uploads them for the release. The documentation job runs
`dotnet fileassert --results artifacts/fileassert-build-notes.trx build-notes`, which asserts that the dependency
reports generated with `--build-dependencies` list the build-time components.

### Test Scenarios

**SbomMarkTool_GenerateBothFormats**: SbomMark self-validation generates the SBOMs of a package. SbomMark
is expected to write both a CycloneDX and an SPDX document.
This scenario is tested by `SbomMarkTool_GenerateBothFormats`.

**SbomMarkTool_VerifyPackage**: SbomMark self-validation verifies a package against its embedded SBOMs.
SbomMark is expected to report that the package matches its SBOMs.
This scenario is tested by `SbomMarkTool_VerifyPackage`.

**SbomMarkTool_ExtractSidecars**: SbomMark self-validation extracts the embedded SBOMs of a package as standalone
files. SbomMark is expected to write the standalone CycloneDX and SPDX SBOMs of the package.
This scenario is tested by `SbomMarkTool_ExtractSidecars`.

**SbomMarkTool_ReportDependencies**: SbomMark self-validation writes the dependency report of a package. SbomMark is
expected to write the dependency report of the package as Markdown.
This scenario is tested by `SbomMarkTool_ReportDependencies`.

**SbomMark_PackageSboms**: After `dotnet pack`, FileAssert checks the entries of both packages, the library and the tool
package. Each package is expected to contain one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names CycloneDX
and the packages that it ships, and one `_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3. This
scenario is tested by `SbomMark_PackageSboms`.

**SbomMark_ExtractedSboms**: After `sbommark extract`, FileAssert checks the standalone SBOMs that the release attaches
as assets. The package folder is expected to contain exactly two `*.cdx.json` files that name CycloneDX and exactly two
`*.spdx.json` files that name SPDX-2.3 (one of each per package), and one pair named after the library package.
This scenario is tested by `SbomMark_ExtractedSboms`.

**SbomMark_ReportBuildDependencies**: After `sbommark report --build-dependencies`, FileAssert checks the dependency
reports that the Build Notes include. Each report is expected to contain the Dependency Report title, the Shipped
Components section, the Build-Time and Development Dependencies section, and the build-time component
`Microsoft.SourceLink.GitHub`. This scenario is tested by `SbomMark_ReportBuildDependencies`.
