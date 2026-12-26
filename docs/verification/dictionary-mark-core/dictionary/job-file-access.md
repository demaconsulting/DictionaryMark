### JobFileAccess

#### Verification Approach

`JobFileAccess` is an internal class of the Dictionary subsystem that handles the file access of one table job through
DemaConsulting.FileScope. The unit tests in `JobFileAccessTests.cs` call it directly through the library's
`InternalsVisibleTo` grant: `CheckPatterns`, `Open` followed by `ResolveInputs`, `Read` and `Write`, with jobs built by
`TableJob.Create` (an index makes every path judged) or `TableJob.ForInputs` (a trusted job). Each test collects the
reported errors with a recording callback and asserts the `GenerationErrorKind`, the exact message text where it is
part of the contract, and the files on disk.

FileScope is used with its real implementation against real folder trees, because the unit's purpose is to apply its
decisions on opened files; nothing is mocked or stubbed. The scope options come from the test helper `TestScopes`
(`Any` for the follow mode, `Within(roots)` and `Block(roots)` for the contained modes). The FileScope guarantees
themselves (link modes, hard-link refusal, atomic replacement) are qualified separately by the OTS tests (see
*FileScope Verification*); these tests prove DictionaryMark's own rules on top of them: the never list, the size
limit, the strict glob, the fault-to-error mapping and the written-path messages.

#### Test Environment

Tests write their files in a `TestDirectory` (deleted after each test) or, where a hard link is needed, in a FileScope
`ScratchDirectory`, whose `TryCreateLink(LinkKind.HardLink, ...)` creates the second link. Folder links are created with
`FileTestSupport.CreateDirectoryLinkOrSkip` (a symbolic link, or a junction on Windows, which needs no privilege) and
file links with `FileTestSupport.CreateFileLinkOrSkip`. The size-limit scenarios write YAML files of 16 MiB and 16 MiB
plus one byte. No environment variable, network access or current-directory change is needed.

#### Acceptance Criteria

- All unit tests in `JobFileAccessTests.cs` pass with zero failures on every platform and target framework of the CI
  run.
- All requirements linked to the `JobFileAccess` unit have at least one passing test scenario.
- No test is marked as an expected failure. A test may be skipped only when the host cannot create the link it needs,
  with the reason in the skip message:
  - `JobFileAccess_Read_HardLinkedInContainedMode_ReportsFileAccessDenied` and
    `JobFileAccess_Write_HardLinkAtOutput_ReplacedNotWrittenThrough` skip when the file system cannot hold a hard
    link; every CI machine can, so they run in CI.
  - `JobFileAccess_Read_ThroughLinkInBlockMode_ReportsFileAccessDenied` skips when no folder link can be created; every
    CI machine can (a junction on Windows), so it runs in CI.
  - `JobFileAccess_Write_SymbolicLinkAtOutput_ReplacedNotWrittenThrough` skips where symbolic links to files cannot be
    created (Windows without Developer Mode or administrator rights); it runs on the Linux and macOS CI machines.
  - `JobFileAccess_ResolveInputs_RefusedMatchInBlockMode_ReportsFileAccessDenied` skips when no folder link can be
    created; every CI machine can, so it runs in CI.
- The never-list cases of `JobFileAccess_CheckPatterns_NeverListPattern_RefusedWithReason` use forms that are refused on
  every platform (`//host`, `//./`, a colon, a control character). Only
  `JobFileAccess_CheckPatterns_ReservedDeviceNameOnWindows_Refused` is limited to Windows, where reserved device names
  exist; it is skipped elsewhere with the reason and runs on the Windows CI machine.
- `JobFileAccess_Open_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees` needs Linux's `/proc`, a real
  file system that FileScope does not treat as local and that exists on every Linux machine; it is skipped elsewhere
  with the reason, runs on the Linux CI machine, and is linked to its requirement with the `ubuntu@` source filter.

#### Test Scenarios

**JobFileAccess_CheckPatterns_NeverListPattern_RefusedWithReason**: Verifies that a judged pattern that is a network
path (`//dictionarymark-test.invalid/share/*.yaml`), contains a colon, contains a control character, or is a device
path (`//./pipe/*.yaml`) is refused before any folder is listed with an `InvalidPattern` error
`Failed to resolve input pattern '{p}': The path '{p}' is not allowed: {reason}.`, the control character shown as `?`.
This scenario is tested by `JobFileAccess_CheckPatterns_NeverListPattern_RefusedWithReason`.

**JobFileAccess_NeverListReason_EmptyPath_IsRefused**: Verifies that an empty or white-space path text breaks the
first never-list rule, `the path is empty`. This scenario is tested by
`JobFileAccess_NeverListReason_EmptyPath_IsRefused`.

**JobFileAccess_CheckPatterns_ReservedDeviceNameOnWindows_Refused**: Verifies that on Windows a judged pattern with a
reserved device name in any segment (`NUL`, `glossary/con.yaml`, `COM1/*.yaml`) is refused before any folder is listed
with the reason `the path names a device`. This scenario is tested by
`JobFileAccess_CheckPatterns_ReservedDeviceNameOnWindows_Refused`.

**JobFileAccess_ResolveInputs_RefusedMatchInBlockMode_ReportsFileAccessDenied**: Verifies that a glob whose walk meets a
folder link that the block mode refuses fails with a `FileAccessDenied` error naming the link as written
(`The path 'alias' was denied ...`) instead of skipping it. This scenario is tested by
`JobFileAccess_ResolveInputs_RefusedMatchInBlockMode_ReportsFileAccessDenied`.

**JobFileAccess_CheckPatterns_TrustedPattern_NotChecked**: Verifies that the pattern of a trusted job (no index) is not
checked against the never list, even when it names a network share. This scenario is tested by
`JobFileAccess_CheckPatterns_TrustedPattern_NotChecked`.

**JobFileAccess_ResolveInputs_QuestionMarkAndCharacterClass_AreWildcards**: Verifies that `a?.yaml` selects exactly
`a1.yaml` and `a2.yaml` (not `a10.yaml`) and `[ab]1.yaml` selects `a1.yaml` and `b1.yaml`, each shown relative to the
base folder. This scenario is tested by `JobFileAccess_ResolveInputs_QuestionMarkAndCharacterClass_AreWildcards`.

**JobFileAccess_ResolveInputs_WildcardPattern_IgnoresLetterCase**: Verifies that `terms.*` matches `TERMS.YAML` on
every operating system. This scenario is tested by `JobFileAccess_ResolveInputs_WildcardPattern_IgnoresLetterCase`.

**JobFileAccess_ResolveInputs_LeadingExclamationMark_IsOrdinaryName**: Verifies that a pattern starting with `!`
(`!draft*.yaml`) matches the file `!draft.yaml` instead of being treated as an exclusion. This scenario is tested by
`JobFileAccess_ResolveInputs_LeadingExclamationMark_IsOrdinaryName`.

**JobFileAccess_ResolveInputs_GlobWithoutMatch_ReportsInputNotFound**: Verifies that a wildcard pattern that matches no
file fails with exactly one `InputNotFound` error `Input pattern 'none*.yaml' matched no files.` This scenario is tested
by `JobFileAccess_ResolveInputs_GlobWithoutMatch_ReportsInputNotFound`.

**JobFileAccess_ResolveInputs_InvalidGlob_ReportsInvalidPattern**: Verifies that a pattern FileScope rejects (`**` that
is not a whole segment) fails with an `InvalidPattern` error starting `Invalid input pattern: `. This scenario is
tested by `JobFileAccess_ResolveInputs_InvalidGlob_ReportsInvalidPattern`.

**JobFileAccess_Read_InputOfExactlyMaxSize_IsRead**: Verifies the boundary value: a judged input of exactly
`MaxInputBytes` (16 MiB) is read whole in a contained mode. This scenario is tested by
`JobFileAccess_Read_InputOfExactlyMaxSize_IsRead`.

**JobFileAccess_Read_InputOneByteOverMaxSize_ReportsReadFailed**: Verifies that a judged input one byte larger is
refused with the `ReadFailed` error `Failed to read file 'big.yaml': The file 'big.yaml' is larger than the allowed
size.` This scenario is tested by `JobFileAccess_Read_InputOneByteOverMaxSize_ReportsReadFailed`.

**JobFileAccess_Read_OutsideRoots_ReportsFileAccessDenied**: Verifies that a judged input `../other/terms.yaml` outside
the only root of a `Within` scope fails with the exact `FileAccessDenied` text `file-access-denied: The file
'../other/terms.yaml' was denied by the file-access settings: it is outside the allowed folders. Allow the file in the
file-access settings, or reference a file they allow.`, which names the input as written and no host path. This
scenario is tested by `JobFileAccess_Read_OutsideRoots_ReportsFileAccessDenied`.

**JobFileAccess_Read_ThroughLinkInBlockMode_ReportsFileAccessDenied**: Verifies that in the `Block` mode a judged input
reached through a folder link inside the root fails with a `FileAccessDenied` error giving the reason `it is reached
through a symbolic link or junction`. This scenario is tested by
`JobFileAccess_Read_ThroughLinkInBlockMode_ReportsFileAccessDenied`.

**JobFileAccess_Read_HardLinkedInContainedMode_ReportsFileAccessDenied**: Verifies that in a contained mode a judged
input with a second hard link fails with a `FileAccessDenied` error giving the reason `it has more than one hard link`.
This scenario is tested by `JobFileAccess_Read_HardLinkedInContainedMode_ReportsFileAccessDenied`.

**JobFileAccess_Read_Folder_ReportsNotRegularFile**: Verifies that an input naming a folder fails with the `ReadFailed`
error `Failed to read file 'glossary': The file 'glossary' is not a regular file.` This scenario is tested by
`JobFileAccess_Read_Folder_ReportsNotRegularFile`.

**JobFileAccess_Read_MissingLiteral_ReportsInputNotFound**: Verifies that a judged literal input that does not exist
fails with the `InputNotFound` error `Input file 'missing.yaml' was not found.`, decided by the scope when the file is
opened. This scenario is tested by `JobFileAccess_Read_MissingLiteral_ReportsInputNotFound`.

**JobFileAccess_Open_MissingRoot_ReportsFileAccessDenied**: Verifies that scope options with a root that does not exist
fail the job when its file access is opened, with a `FileAccessDenied` error starting `file-access-denied: The
file-access settings cannot be applied: an allowed folder does not exist` that does not name the folder. This scenario
is tested by `JobFileAccess_Open_MissingRoot_ReportsFileAccessDenied`.

**JobFileAccess_Write_MissingFolders_CreatedAndWritten**: Verifies that writing `docs/out/terms.md` creates the missing
folders and writes the exact text. This scenario is tested by `JobFileAccess_Write_MissingFolders_CreatedAndWritten`.

**JobFileAccess_Write_HardLinkAtOutput_ReplacedNotWrittenThrough**: Verifies that an output path that is a second hard
link of another file is replaced by a new file, so the other file keeps its content. This scenario is tested by
`JobFileAccess_Write_HardLinkAtOutput_ReplacedNotWrittenThrough`.

**JobFileAccess_Write_SymbolicLinkAtOutput_ReplacedNotWrittenThrough**: Verifies that an output path holding a symbolic
link becomes a regular file with the new text, while the link's target keeps its content. This scenario is tested by
`JobFileAccess_Write_SymbolicLinkAtOutput_ReplacedNotWrittenThrough`.

**JobFileAccess_Write_NeverListOutput_RefusedWithoutWriting**: Verifies that a judged output `terms.md:stream` is
refused with the `OutputFailed` error
`Failed to write output file 'terms.md:stream': The path 'terms.md:stream' is not allowed: the path contains a colon.`
and that the folder stays empty. This scenario is tested by `JobFileAccess_Write_NeverListOutput_RefusedWithoutWriting`.

**JobFileAccess_Write_OutsideRoots_ReportsFileAccessDeniedAndCreatesNothing**: Verifies that a judged output
`../out/terms.md` outside the root of a `Within` scope fails with a `FileAccessDenied` error naming the output as
written and that the `out` folder is not created. This scenario is tested by
`JobFileAccess_Write_OutsideRoots_ReportsFileAccessDeniedAndCreatesNothing`.

**JobFileAccess_Open_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees**: Verifies, on Linux, that a
judged job opened with a `Within` scope over the root `/proc` and `AcceptReducedGuarantees` opens without an error and
reports `ReducedGuarantees`, while the same job over a local temporary root reports none. This scenario is tested by
`JobFileAccess_Open_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees`.
