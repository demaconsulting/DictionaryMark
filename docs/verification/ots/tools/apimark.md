## ApiMark

### Verification Approach

ApiMark (`DemaConsulting.ApiMark.MSBuild`, a build-time package referenced only by the DictionaryMarkCore library
project with `PrivateAssets="All"`, so it never ships) generates the Markdown API reference of the library from its
assembly and XML documentation after every build: the landing page `api.md` (with the text of `api-overview.md`), one
page per public namespace (with the namespace descriptions of `api-namespaces/`), and one page per public type and
member, written to `src/DemaConsulting.DictionaryMark.Core/generated/api/`.

ApiMark has no self-validation, so it is verified by assertions on the output of its CI run: after the Build step, the
CI build job runs `dotnet fileassert --results artifacts/fileassert-apimark-{os}.trx apimark`, which executes the
FileAssert tests `ApiMark_GeneratesApiReference` and `ApiMark_DocumentsOnlyPublicApi` from `.fileassert.yaml` against
the generated reference and records the results for ReqStream. Each requirement is linked to its own test:
`DictionaryMark-OTS-ApiMark` (generation of the reference) to `ApiMark_GeneratesApiReference`, and
`DictionaryMark-OTS-ApiMark-PublicOnly` (no page for a type that is not public) to `ApiMark_DocumentsOnlyPublicApi`.
When this OTS dependency is updated, the full CI pipeline is re-executed and both assertions must continue to pass
before the update is accepted.

ApiMark's own documentation check (`ApiMarkEnforceDocs=Public` with error severity) is configured but is not verified
here and no requirement claims it: CI never builds an undocumented public member, so its failure path is not
exercised. Documentation completeness is instead gated on every build by the compiler: the library sets
`GenerateDocumentationFile` and `TreatWarningsAsErrors`, so a public member without XML documentation (CS1591) is a
compile error and the Release build fails.

### Test Environment

The CI build job on Windows, Ubuntu, and macOS, after the Release build of the solution (ApiMark generates the
reference for the first target framework of the library). The package is restored from NuGet with the rest of the
solution; no tool manifest entry or network service is needed.

### Acceptance Criteria

- The Release build succeeds, which, under `GenerateDocumentationFile` and `TreatWarningsAsErrors`, means that no
  public member lacks XML documentation (CS1591).
- `ApiMark_GeneratesApiReference` passes, which requires all of the following:
  - exactly one `api.md`, containing `DemaConsulting.DictionaryMark.Configuration`,
    `DemaConsulting.DictionaryMark.Dictionary` and `DemaConsulting.DictionaryMark.Paths`;
  - exactly one page for the root namespace (`DemaConsulting.DictionaryMark.md`), containing `DictionaryMarkHelp`;
  - exactly one namespace page for each of the three child namespaces, which ApiMark nests in the folder of the root
    namespace (`DemaConsulting.DictionaryMark/{Configuration,Dictionary,Paths}.md`);
  - exactly one `DemaConsulting.DictionaryMark/Dictionary/DictionaryGenerator.md`, containing `GenerateJob`;
  - at least 130 Markdown pages in the reference.
- `ApiMark_DocumentsOnlyPublicApi` passes, which requires all of the following:
  - exactly one `DemaConsulting.DictionaryMark/Paths.md` namespace page, so the reference was generated;
  - no page whose name contains `JobFileAccess`, the internal unit of the library, proving that internal types are not
    documented.
- In the ReqStream trace matrix, `DictionaryMark-OTS-ApiMark` is linked to `ApiMark_GeneratesApiReference` and
  `DictionaryMark-OTS-ApiMark-PublicOnly` to `ApiMark_DocumentsOnlyPublicApi`.

### Test Scenarios

**ApiMark_GeneratesApiReference**: After the build, FileAssert checks the generated API reference of the
DictionaryMarkCore library. The landing page is expected to name the child namespaces, the root namespace page to list
`DictionaryMarkHelp`, each namespace to have its page, the generator page to document `GenerateJob`, and the reference
to hold at least 130 pages. This scenario is tested by `ApiMark_GeneratesApiReference`.

**ApiMark_DocumentsOnlyPublicApi**: After the build, FileAssert checks that the generated reference holds the `Paths`
namespace page and no page for the internal type `JobFileAccess`, so only the public API is documented. This scenario is
tested by `ApiMark_DocumentsOnlyPublicApi`.
