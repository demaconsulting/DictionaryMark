## ApiMark

### Verification Approach

ApiMark (`DemaConsulting.ApiMark.MSBuild`, a build-time package referenced only by the DictionaryMarkCore library
project with `PrivateAssets="All"`, so it never ships) generates the Markdown API reference of the library from its
assembly and XML documentation after every build: the landing page `api.md` (with the text of `api-overview.md`), one
page per public namespace (with the namespace descriptions of `api-namespaces/`), and one page per public type and
member, written to `src/DemaConsulting.DictionaryMark.Core/generated/api/`. With `ApiMarkEnforceDocs=Public` and
`ApiMarkEnforceDocsSeverity=Error` it fails the build when a public member has no XML documentation.

ApiMark has no self-validation, so it is verified by the evidence of its CI run. The build itself is the first layer:
a passing Release build proves that ApiMark ran and found every public member documented. The second layer is an
assertion on its output: after the Build step, the CI build job runs
`dotnet fileassert --results artifacts/fileassert-apimark-{os}.trx apimark`, which executes the FileAssert test
`ApiMark_GeneratesApiReference` from `.fileassert.yaml` against the generated reference and records the result for
ReqStream. When this OTS dependency is updated, the full CI pipeline is re-executed and the build and the assertion
must continue to pass before the update is accepted.

### Test Environment

The CI build job on Windows, Ubuntu, and macOS, after the Release build of the solution (ApiMark generates the
reference for the first target framework of the library). The package is restored from NuGet with the rest of the
solution; no tool manifest entry or network service is needed.

### Acceptance Criteria

- The Release build succeeds with ApiMark's documentation enforcement at error severity.
- `ApiMark_GeneratesApiReference` passes, which requires all of the following:
  - exactly one `api.md`, containing `DemaConsulting.DictionaryMark.Configuration`,
    `DemaConsulting.DictionaryMark.Dictionary`, `DemaConsulting.DictionaryMark.Files` and
    `DemaConsulting.DictionaryMark.Paths`;
  - exactly one namespace page for each of the four namespaces
    (`DemaConsulting.DictionaryMark.{Configuration,Dictionary,Files,Paths}.md`);
  - exactly one `DemaConsulting.DictionaryMark.Dictionary/DictionaryGenerator.md`, containing `GenerateJob`;
  - at least 130 Markdown pages in the reference;
  - no page whose name contains `GlobMatcher`, `FileReferenceResolver`, `FileAccessRequest` or `RealPath`, proving
    that internal types are not documented.
- The requirement `DictionaryMark-OTS-ApiMark` is linked to `ApiMark_GeneratesApiReference` in the ReqStream trace
  matrix.

### Test Scenarios

**ApiMark_GeneratesApiReference**: After the build, FileAssert checks the generated API reference of the
DictionaryMarkCore library. The landing page is expected to name the four public namespaces, each namespace to have
its page, the generator page to document `GenerateJob`, the reference to hold at least 130 pages, and no page to exist
for an internal type. This scenario is tested by `ApiMark_GeneratesApiReference`.
