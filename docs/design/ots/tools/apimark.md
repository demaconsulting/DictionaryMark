## ApiMark

This document describes the integration and usage design for the `ApiMark` OTS software item.

### Purpose

ApiMark (`DemaConsulting.ApiMark.MSBuild`) is chosen to give the DictionaryMark Core library a Markdown reference of
its public API, generated from the compiled assembly and its XML documentation comments. The reference is gradually
disclosed (an `api.md` index, then one page per namespace, then one page per type and member), so library callers and
coding agents can read the API without the source code.

### Features Used

- Generation of the API reference after each build from the assembly and its XML documentation file
- Generation of pages for the public API only: no page for an internal type
- An inline landing text for `api.md` (`ApiMarkLibraryDescription`)
- Packing of the generated reference into the NuGet package (`ApiMarkPackDocs`)
- Failing the build on a public member without XML documentation (`ApiMarkEnforceDocs`)

### Integration Pattern

The MSBuild extension is a build-time package reference of the library project only
(`src/DemaConsulting.DictionaryMark.Core/DemaConsulting.DictionaryMark.Core.csproj`, `PrivateAssets="All"`), so it
never becomes a dependency of the library package; the tool project and the test projects do not reference it. The
library project sets `GenerateDocumentationFile`, which ApiMark needs, and these properties:

- `ApiMarkOutputDir` = `$(MSBuildProjectDirectory)/generated/api`, so the reference is written to
  `src/DemaConsulting.DictionaryMark.Core/generated/api/`; the folder is git-ignored and excluded from linting and
  review, and is regenerated on every build.
- `ApiMarkLibraryDescription`, a short landing text for `api.md` that names the main types of the library.
- `ApiMarkEnforceDocs` = `Public` and `ApiMarkEnforceDocsSeverity` = `Error`, so a public member without XML
  documentation fails the build.
- `ApiMarkPackDocs` = `true`, so `dotnet pack` ships the generated reference in the `api/` folder of the library's
  NuGet package.

The root namespace `DemaConsulting.DictionaryMark` has public types (`ConfigFile`, `TableJob`, `FormattingSettings`),
so ApiMark writes its page as `DemaConsulting.DictionaryMark.md` and nests the pages of the child namespaces
`Dictionary`, `Files` and `Utilities` in the `DemaConsulting.DictionaryMark/` folder.

ApiMark has no self-validation suite, so its OTS evidence is produced by FileAssert in CI: after the build step, the
build job runs `dotnet fileassert --results artifacts/fileassert-apimark-{os}.trx apimark`, which runs two tests.
`ApiMark_GeneratesApiReference` asserts that `api.md` exists and names the three child namespaces, that the root
namespace page lists `ConfigFile`, that each child namespace page exists, and that the `DictionaryGenerator` page
documents `Generate`. `ApiMark_DocumentsOnlyPublicApi` asserts that no page exists for the internal types
`FileAccessPolicy` and `GlobMatcher`. The build job also captures the version of the package (`apimark-msbuild`)
with VersionMark. The package version is managed by Dependabot like the other NuGet references.
