## ApiMark

### Verification Approach

ApiMark (`DemaConsulting.ApiMark.MSBuild`, a build-time package referenced only by the DictionaryMark Core library
project with `PrivateAssets="All"`, so it never ships) generates the Markdown API reference of the library from its
assembly and XML documentation after every build, written to `src/DemaConsulting.DictionaryMark.Core/generated/api/`.

ApiMark has no self-validation, so it is verified by assertions on the output of its CI run: after the Build step, the
CI build job runs `dotnet fileassert --results artifacts/fileassert-apimark-{os}.trx apimark`, which executes the
FileAssert tests `ApiMark_GeneratesApiReference` and `ApiMark_DocumentsOnlyPublicApi` from `.fileassert.yaml` against
the generated reference and records the results for ReqStream. When this OTS dependency is updated, the full CI
pipeline is re-executed and both assertions must continue to pass before the update is accepted.

### Test Environment

The CI build job on Windows, Ubuntu, and macOS, after the Release build of the solution. The package is restored from
NuGet with the rest of the solution; no tool manifest entry or network service is needed.

### Acceptance Criteria

- `ApiMark_GeneratesApiReference` passes: exactly one `api.md` naming `DemaConsulting.DictionaryMark.Dictionary`,
  `DemaConsulting.DictionaryMark.Files` and `DemaConsulting.DictionaryMark.Utilities`; exactly one root namespace page
  (`DemaConsulting.DictionaryMark.md`) containing `ConfigFile`; exactly one page for each child namespace
  (`DemaConsulting.DictionaryMark/{Dictionary,Files,Utilities}.md`); and exactly one
  `DemaConsulting.DictionaryMark/Dictionary/DictionaryGenerator.md` containing `Generate`.
- `ApiMark_DocumentsOnlyPublicApi` passes: no page whose name contains `FileAccessPolicy` or `GlobMatcher`, internal
  types of the library.

### Test Scenarios

**ApiMark_GeneratesApiReference**: After the build, FileAssert checks the generated API reference of the library: the
landing page names the child namespaces, the root namespace page lists `ConfigFile`, each child namespace has its page,
and the generator page documents `Generate`. This scenario is tested by `ApiMark_GeneratesApiReference`.

**ApiMark_DocumentsOnlyPublicApi**: After the build, FileAssert checks that the generated reference holds no page for
the internal types `FileAccessPolicy` and `GlobMatcher`, so only the public API is documented. This scenario is tested
by `ApiMark_DocumentsOnlyPublicApi`.
