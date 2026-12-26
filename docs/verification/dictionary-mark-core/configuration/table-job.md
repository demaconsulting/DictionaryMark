### TableJob

The `TableJob` unit and its supporting `FormattingSettings` type are verified with unit tests in `TableJobTests.cs`.
Tests build formatting layers in memory, create jobs with the public factories `TableJob.ForInputs`, `TableJob.Create`
and `TableJob.FromConfigFile`, and assert on the resulting options, label, paths, trusted configuration folder, judged
paths and errors.

#### Verification Approach

`TableJob` is a pure function of its arguments: it performs no I/O, and its only collaborators are the
`FormattingSettings`, `MarkdownOptions` and enum value types, which are used directly. No mocking is needed. The
first formatting layer passed to `TableJob.Create` is the caller's override layer (the command-line options of the
tool), followed by the table layer and the defaults layer. `FormattingSettings.Over` is verified in the same test
class because it is the merge step that `TableJob.Create` relies on. The tests of `TableJob.FromConfigFile` with a
real configuration file are in the Configuration subsystem tests.

#### Test Environment

N/A - standard test environment. No files are created; paths are built from a fixed base directory.

#### Acceptance Criteria

- All unit tests in `TableJobTests.cs` pass with zero failures.
- All requirements linked to the `TableJob` unit have at least one passing test scenario.
- No tests may be skipped or marked as expected failures.

#### Test Scenarios

**TableJob_ForInputs_SettingsAndOutput_CreatesTrustedJob**: `ForInputs` with table settings, alphabetical sort and an
output file must create a trusted job: no index, label or configuration folder, the input patterns and output as
written, the base directory as both `BaseDirectory` and `BaseDirectoryText`, no judged paths, and the given settings
in its options. This scenario is tested by `TableJob_ForInputs_SettingsAndOutput_CreatesTrustedJob`.

**TableJob_ForInputs_NoSettings_UsesBuiltInDefaults**: `ForInputs` without settings and output must have no output
file (the Markdown is only returned), the bullets format and the `Term` header. This scenario is tested by
`TableJob_ForInputs_NoSettings_UsesBuiltInDefaults`.

**TableJob_ForInputs_NoInputs_Throws** and **TableJob_Create_NoInputs_Throws**: An empty input list must be rejected
with `ArgumentException` by both factories. These scenarios are tested by the tests of the same names.

**TableJob_Create_NullInputList_ThrowsArgumentNullException**: A null input list must be rejected with
`ArgumentNullException` naming `inputPatterns`. This scenario is tested by
`TableJob_Create_NullInputList_ThrowsArgumentNullException`.

**TableJob_Create_NullInputPattern_ThrowsArgumentException**: An input list holding a null pattern must be rejected
with `ArgumentException` naming `inputPatterns`, by both `Create` and `ForInputs`. This scenario is tested by
`TableJob_Create_NullInputPattern_ThrowsArgumentException`.

**TableJob_Create_IndexBelowOne_ThrowsArgumentOutOfRangeException**: An index of 0 or -1 must be rejected with
`ArgumentOutOfRangeException` naming `index`. This scenario is tested by
`TableJob_Create_IndexBelowOne_ThrowsArgumentOutOfRangeException`.

**TableJob_Create_ColumnWidths_AreCopied**: Changing the caller's width list after building a layer and a job must
change neither the layer's `ColumnWidths` nor the job's `Options.ColumnWidths`. This scenario is tested by
`TableJob_Create_ColumnWidths_AreCopied`.

**FormattingSettings_Equals_SameColumnWidthsContent_AreEqual**: Two layers built from separate lists with the same
widths must be equal and have the same hash code, while layers with different or missing widths must not be equal.
This scenario is tested by `FormattingSettings_Equals_SameColumnWidthsContent_AreEqual`.

**TableJob_Create_ConfigDirectory_IsKept**: The trusted configuration folder passed to `Create` must be kept as
`ConfigDirectory`. This scenario is tested by `TableJob_Create_ConfigDirectory_IsKept`.

**TableJob_Create_InputList_IsCopied**: Adding a pattern to the caller's list after `Create` must not change the job's
input patterns. This scenario is tested by `TableJob_Create_InputList_IsCopied`.

**TableJob_FromConfigFile_NullConfig_ThrowsArgumentNullException**: A null configuration must be rejected with
`ArgumentNullException`. This scenario is tested by `TableJob_FromConfigFile_NullConfig_ThrowsArgumentNullException`.

**TableJob_Create_CommandLineLayer_OverridesJobAndDefaults**: Three layers all set the format and section heading; the
caller's override layer must win, and lower layers must fill the members it does not set (sort order from the table
layer, heading depth from the defaults). This scenario is tested by
`TableJob_Create_CommandLineLayer_OverridesJobAndDefaults`.

**TableJob_Create_JobLayer_OverridesDefaults**: With no override layer, the table's definition header must win over the
default, and the default must fill the use header. This scenario is tested by
`TableJob_Create_JobLayer_OverridesDefaults`.

**TableJob_Create_NoLayers_UsesBuiltInDefaults**: With no layers, every option must have its built-in default and no
column widths. This scenario is tested by `TableJob_Create_NoLayers_UsesBuiltInDefaults`.

**TableJob_Create_DeprecatedWithoutTermHeader_UsesNotUsed**: The deprecated kind must use `Not used` when no layer
sets a term header, and an explicit term header must still win. This scenario is tested by
`TableJob_Create_DeprecatedWithoutTermHeader_UsesNotUsed`.

**TableJob_Create_TermsWithThreeWidths_Throws** and **TableJob_Create_DeprecatedWithTwoWidths_Throws**: Mismatched
width counts for table output must be rejected with a message naming the job (when labeled) and the required count.
These scenarios are tested by the tests of the same names.

**TableJob_Create_BulletsWithMismatchedWidths_IgnoresWidths**: Bullet output with a mismatched width count must not
fail, and no widths must reach the options. This scenario is tested by
`TableJob_Create_BulletsWithMismatchedWidths_IgnoresWidths`.

**TableJob_Create_TableWithMatchingWidths_SetsColumnWidths**: Matching widths must reach the options unchanged. This
scenario is tested by `TableJob_Create_TableWithMatchingWidths_SetsColumnWidths`.

**TableJob_Create_NonPositiveColumnWidth_ThrowsNamingJob**: A table layer with the right count but a width of zero or
less (`0,100`, `0,0` and `25,-1` for terms, `1,0,1` for deprecated) must be rejected with an `ArgumentException` whose
message is exactly `table job 2 ('out.md'): Column widths must be positive integers, but {width} was given.`, naming the
job and the first offending width. This scenario is tested by `TableJob_Create_NonPositiveColumnWidth_ThrowsNamingJob`
(one case per width list).

**TableJob_Create_ColumnWidthOfOne_IsAccepted**: The smallest positive width is accepted at the boundary: a terms
table with the widths `1,1` must give a job whose options hold `1,1`. This scenario is tested by
`TableJob_Create_ColumnWidthOfOne_IsAccepted`.

**TableJob_InputPatterns_CannotBeChangedThroughTheExposedList**: The exposed `InputPatterns`, cast to `IList<string>`,
must throw `NotSupportedException` for an assignment and for `Add`, and the job must keep its pattern `a.yaml`. This
scenario is tested by `TableJob_InputPatterns_CannotBeChangedThroughTheExposedList`.

**TableJob_Create_Label_NamesIndexAndOutput**: A configuration-table job must be labeled `table job 3 ('docs/out.md')`
and keep its index and inputs; a caller's job without an index must have no label or index. This scenario is tested
by `TableJob_Create_Label_NamesIndexAndOutput`.

**TableJob_IsJudged_ConfigTableJob_JudgesEveryPath**: A configuration-table job must judge a relative and an absolute
path. This scenario is tested by `TableJob_IsJudged_ConfigTableJob_JudgesEveryPath`.

**TableJob_IsJudged_CommandLineJobUnderConfigRoot_JudgesRelativePathsOnly**: A caller's job whose base directory is
the configuration file's `root` key must judge a relative path, must not judge an absolute path, and must report
`RelativePathsJudged` and `HasJudgedPaths`. This scenario is tested by
`TableJob_IsJudged_CommandLineJobUnderConfigRoot_JudgesRelativePathsOnly`.

**TableJob_IsJudged_CommandLineJobWithoutConfigRoot_JudgesNothing**: A caller's job whose base directory is not the
configuration file's `root` key must judge no path and report no judged paths. This scenario is tested by
`TableJob_IsJudged_CommandLineJobWithoutConfigRoot_JudgesNothing`.

**FormattingSettings_Over_NonNullWins**: Merging must take the higher layer's non-null members and fill the rest from
the lower layer, leaving members unset by both as `null`. This scenario is tested by
`FormattingSettings_Over_NonNullWins`.
