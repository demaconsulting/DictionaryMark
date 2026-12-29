# Pull Request

## Description

Two changes for 0.3.0-beta.3.

**Structured problems (#126).** `JobResult` and `GenerationResult` gain a `Problems` list of `GenerationProblem`
records next to the `Errors` strings, which are unchanged and now derived from the records. A record has a stable
`Code` (the documented set in `GenerationProblemCodes`), a `Severity`, the `Message`, the `Files` (a conflict lists both),
the one-based `Line` and `Column` of a YAML error, and the `Term` of a conflict or an invalid entry. One internal
factory, `GenerationProblems`, creates every problem. The loader throws the new public `InvalidEntryException` (an
`InvalidOperationException` that carries the term) for an invalid entry that names a term. The tool writes the one warning
as `Warning: ...` on standard error without changing the exit code (`Context.WriteWarning`).

**Case-distinct inputs (#120).** Input files that differ only in letter case, such as `Terms.yaml` and `terms.yaml`, were
silently reduced to one on case-sensitive file systems, because the matched files were kept in a case-insensitive set. The
new `InputFileSet` merges two spellings only when the file system stores them as one file (decided per file with
`RealPath.GetExactPathName`, not from the name of the operating system), and reports each merge as a `duplicate-input`
warning, which stays in `Problems` even when a later input fails. Message redaction compares paths ordinally.

## Type of Change

- [ ] Bug fix (non-breaking change which fixes an issue)
- [x] New feature (non-breaking change which adds functionality)
- [ ] Breaking change (fix or feature that would cause existing functionality to not work as expected)
- [ ] Documentation update
- [ ] Code quality improvement

The exact exception type of an invalid dictionary entry is now `InvalidEntryException` (still an
`InvalidOperationException`); this is a beta change.

## Related Issues

Closes #126
Closes #120

## Pre-Submission Checklist

Before submitting this pull request, ensure you have completed the following:

### Build and Test

- [x] Code builds successfully and all tests pass: `pwsh ./build.ps1 -All`
- [x] Code produces zero warnings

### Code Quality

- [x] New code has appropriate XML documentation comments
- [x] Static analyzer warnings have been addressed

### Quality Checks

Please run the following checks before submitting:

- [x] **All linters pass**: `pwsh ./lint.ps1 -All`

### Testing

- [x] Added unit tests for new functionality
- [x] Updated existing tests if behavior changed
- [x] All tests follow the AAA (Arrange, Act, Assert) pattern
- [x] Test coverage is maintained or improved

### Documentation

- [x] Updated README.md (if applicable)
- [x] Updated docs/ documentation (if applicable)
- [x] Added code examples for new features (if applicable)
- [x] Updated requirements.yaml (if applicable)

## Additional Notes

The case-sensitivity tests probe the file system under their temporary folder and skip with a reason where they do not
apply. Their requirement evidence uses source filters: `ubuntu@` for the case-sensitive scenarios, and `windows@` and
`macos@` for the merge scenarios, so the full ReqStream enforcement only passes in CI. I also ran both test projects on
Ubuntu (WSL) and Windows locally.
