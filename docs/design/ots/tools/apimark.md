## ApiMark

This document describes the integration and usage design for the `ApiMark` OTS software item.

### Purpose

ApiMark (`DemaConsulting.ApiMark.MSBuild`) is chosen to give the DictionaryMarkCore library a Markdown reference of
its public API, generated from the compiled assembly and its XML documentation comments. The reference is gradually
disclosed (an `api.md` index, then one page per namespace, then one page per type and member), so library callers and
coding agents can read the API without the source code. It never ships in the library itself; its output is the
reference.

The completeness of the reference does not rest on ApiMark. The library builds with `GenerateDocumentationFile` and
`TreatWarningsAsErrors`, so the compiler's missing-documentation warning CS1591 is an error: a public member without
XML documentation fails the compilation on every build, before ApiMark runs.

### Features Used

- Generation of the API reference after each build from the assembly and its XML documentation file
- Generation of pages for the public API only: no page for an internal type
- A landing text for `api.md` read from a file (`ApiMarkLibraryDescriptionFile`)
- Per-namespace descriptions read from files (`ApiMarkNamespaceDocs` items)
- Packing of the generated reference into the NuGet package (`ApiMarkPackDocs`)

### Integration Pattern

The MSBuild extension is a build-time package reference of the DictionaryMarkCore project only
(`src/DemaConsulting.DictionaryMark.Core/DemaConsulting.DictionaryMark.Core.csproj`, `PrivateAssets="All"`), so it
never becomes a dependency of the library package; the tool project and the test projects do not reference it. The
library project sets `GenerateDocumentationFile`, which ApiMark needs, and these properties:

- `ApiMarkOutputDir` = `$(MSBuildProjectDirectory)/generated/api`, so the reference is written to
  `src/DemaConsulting.DictionaryMark.Core/generated/api/`; the folder is git-ignored and excluded from linting and
  review, and is regenerated on every build.
- `ApiMarkEnforceDocs` = `Public` and `ApiMarkEnforceDocsSeverity` = `Error` are configured as well. This ApiMark
  check is not claimed as verified OTS behavior and no requirement relies on it: CI never builds an undocumented
  public member, so its failure path is not exercised. Documentation completeness is gated by CS1591 under
  `GenerateDocumentationFile` and `TreatWarningsAsErrors`, as described under *Purpose*.
- `ApiMarkLibraryDescriptionFile` = `api-overview.md`, the landing text of `api.md`: the purpose of the library, its
  main scenarios as code snippets that must keep compiling, the error model, side effects and thread safety. A file is
  used rather than an inline description, which ApiMark limits in length.
- `ApiMarkNamespaceDocs` items, one per public namespace (the root `DemaConsulting.DictionaryMark` and its child
  namespaces `Configuration`, `Dictionary`, `Paths`, whose pages ApiMark nests in the root namespace folder), each with
  its description file in `src/DemaConsulting.DictionaryMark.Core/api-namespaces/` and its `Namespace` metadata.
- `ApiMarkPackDocs` = `true`, so `dotnet pack` ships the generated reference in the `api/` folder of the library's
  NuGet package. CI packs the library package into the flat `packages` folder before the tool package, and the
  release publishes both.

Generation runs after each build, once, for the first target framework only (`net10.0`); the public surface is
identical across the target frameworks. No initialization or disposal is needed, and packing is not needed to
generate the reference. The output folder can be redirected for a review with
`-p:ApiMarkOutputDir=<folder>` on the build command line.

ApiMark has no self-validation suite, so its OTS evidence is produced by FileAssert in CI: after the build step, the
build job runs `dotnet fileassert --results artifacts/fileassert-apimark-{os}.trx apimark`, which runs two tests.
`ApiMark_GeneratesApiReference` asserts that `api.md` exists and names the three child namespaces, that each namespace
page exists (the root namespace page listing `DictionaryMarkHelp`), that the `DictionaryGenerator` page documents
`GenerateJob`, and that at least 130 pages were generated. `ApiMark_DocumentsOnlyPublicApi` asserts that the `Paths`
namespace page exists (so the check cannot pass on an empty folder) and that no page exists for an internal type of the
library, such as `JobFileAccess`. The build job also captures the version of the package (`apimark-msbuild`) with
VersionMark. The package version is managed by Dependabot like the other NuGet references.
