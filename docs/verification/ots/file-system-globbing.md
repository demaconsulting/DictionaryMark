## FileSystemGlobbing

### Verification Approach

Microsoft.Extensions.FileSystemGlobbing is a runtime OTS item used only by the `GlobMatcher` unit of the
DictionaryMarkCore library. It is qualified by the integration tests in
`test/OtsSoftwareTests/FileSystemGlobbingTests.cs`, which call the package directly, in the same way `GlobMatcher`
does: a default `Matcher`, one `Matcher.AddInclude`, and `Matcher.Execute` against a `DirectoryInfoWrapper` of a real
temporary folder tree, reading `PatternMatchingResult.Files` and `FilePatternMatch.Path`. No local code is involved and
nothing is mocked. Each OTS requirement in `docs/reqstream/ots/file-system-globbing.yaml` names one matcher feature and
links only these tests.

Literal paths, missing paths and base folders, sorting and de-duplication are handled by `GlobMatcher` without the
package, so they are not claimed as OTS behavior. The `GlobMatcher` tests, including those of the production
`GlobMatcher.Resolve` path that table jobs use, are supplemental evidence of the integration and are listed under
*Supplemental Evidence*. When this OTS dependency is updated, the version in the OTS test project is updated with it
and all scenarios must pass before the update is accepted.

### Test Environment

Each test creates its own folder tree under the system temporary folder (`a.yaml`, `b.yaml`, `ab.yaml`, `notes.txt`,
`sub/c.yaml` and `sub/deep/d.yaml`) and deletes it afterwards, so the tests are independent and can run in parallel.
They need no network access and run on every operating system and target framework of the CI matrix.

### Acceptance Criteria

The OTS item is accepted when every test in `FileSystemGlobbingTests.cs` passes with zero failures and zero skips on
every platform and target framework of the CI run.

### Test Scenarios

**Star wildcard within one name**: `*.yaml` matches the three YAML files of the base folder, and neither the text file
nor the YAML files of the subfolders. This scenario is tested by
`FileSystemGlobbing_Matcher_StarWildcard_MatchesNamesInBaseFolderOnly`.

**Recursive wildcard**: `**/*.yaml` matches the YAML files of the base folder and of both levels of subfolders. This
scenario is tested by `FileSystemGlobbing_Matcher_RecursiveWildcard_MatchesBaseFolderAndAllSubfolders`.

**Relative paths with forward slashes**: the match of `sub/deep/*.yaml` reports `sub/deep/d.yaml` on every platform,
and combining it with the base folder names the existing file. This scenario is tested by
`FileSystemGlobbing_Matcher_MatchInSubfolder_ReportsPathRelativeToBaseWithSlashes`.

**No match**: `*.json` gives an empty file collection, reports no match, and throws nothing. This scenario is tested by
`FileSystemGlobbing_Matcher_NoMatch_ReturnsEmptyResult`.

**Question mark is not a wildcard (pinned, no requirement)**: `?.yaml` matches neither `a.yaml` nor `b.yaml`, because
the matcher compares `?` as a literal character. This scenario is tested by
`FileSystemGlobbing_Matcher_QuestionMark_IsNotAWildcard`.

**Letter case ignored by the default matcher (pinned, no requirement)**: `*.yaml` also matches `UPPER.YAML` on every
platform. This scenario is tested by `FileSystemGlobbing_Matcher_DefaultMatcher_IgnoresLetterCase`.

**Parent segment after a wildcard (pinned, no requirement)**: adding `sub/*/../*.yaml` throws `ArgumentException`. This
scenario is tested by `FileSystemGlobbing_Matcher_ParentSegmentAfterWildcard_ThrowsArgumentException`.

### Supplemental Evidence

These `GlobMatcher` tests run the real matcher through the production path and are verified as part of the `GlobMatcher`
unit: `GlobMatcher_Resolve_LiteralAndGlob_ReturnsFiles`, `GlobMatcher_Resolve_GlobWithNoMatch_ThrowsNamingPattern`,
`GlobMatcher_Resolve_BaseDirectory_ResolvesRelativePatterns`,
`GlobMatcher_Resolve_LeadingParentSegmentGlob_ReturnsFiles`, `GlobMatcher_Resolve_NestedParentSegmentGlob_ReturnsFiles`,
`GlobMatcher_GetFiles_AbsolutePathGlobPattern_ReturnsMatchingFiles` and
`GlobMatcher_GetFiles_RelativeGlobPattern_ReturnsMatchingFiles`.
