## SbomMark

### Verification Approach

SbomMark embeds a CycloneDX 1.6 and an SPDX 2.3 SBOM in each DictionaryMark package during `dotnet pack` - the tool
package `DemaConsulting.DictionaryMark` and the library package `DemaConsulting.DictionaryMark.Core` - and its
`sbommark` command verifies that the SBOMs describe the files of each package and checks them against a conformance
profile. SbomMark is verified by three complementary layers of evidence. First, the CI build job runs
`dotnet sbommark --validate --results artifacts/sbommark-self-validation-{os}.trx`, exercising SbomMark's built-in
self-validation suite and recording the results for ReqStream.

Second, after `dotnet pack` the CI build job loops over the packages in `packages/*.nupkg` (the library and the
tool package) and, for each package it just built, runs
`dotnet sbommark verify <package>` and `dotnet sbommark check <package> --profile ntia-2021`. Either
command exits with an error on any finding, so a package whose SBOMs do not match its files, or that lacks
an NTIA 2021 minimum element, fails the build. An informational step also runs
`dotnet sbommark check <package> --profile bsi-tr-03183-2` for each package; it reports the BSI TR-03183-2
status and never fails the job.

Third, the CI build job runs `dotnet fileassert --results artifacts/fileassert-sbommark-{os}.trx sbommark`,
which asserts that both packages contain exactly one CycloneDX 1.6 and one SPDX 2.3 SBOM at their standard
paths.

### Test Scenarios

**SbomMarkTool_GenerateBothFormats**: SbomMark self-validation generates the SBOMs of a package. SbomMark
is expected to write both a CycloneDX and an SPDX document.
This scenario is tested by `SbomMarkTool_GenerateBothFormats`.

**SbomMarkTool_VerifyPackage**: SbomMark self-validation verifies a package against its embedded SBOMs.
SbomMark is expected to report that the package matches its SBOMs.
This scenario is tested by `SbomMarkTool_VerifyPackage`.

**SbomMark_PackageSboms**: After `dotnet pack`, FileAssert checks the entries of both packages, the library and the tool
package. Each package is expected to contain one `_manifest/cyclonedx_1.6/manifest.cdx.json` entry that names CycloneDX
and one `_manifest/spdx_2.3/manifest.spdx.json` entry that names SPDX-2.3. This scenario is tested by
`SbomMark_PackageSboms`.
