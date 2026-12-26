## HelpCards

### Verification Approach

DemaConsulting.HelpCards is a runtime OTS item used by the `HelpCommand` unit of the DictionaryMark tool to answer the
`dictionarymark help` command from cards embedded in the tool assembly; its catalog checks and test helpers are used by
the tests of the tool. It has no self-validation mode, so it is qualified by the integration tests in
`test/OtsSoftwareTests/HelpCardsTests.cs`, which call the package directly. They use stand-in cards in the `Help` folder
of the OTS test project, which the package build targets embed in the OTS test assembly as they embed the cards of the
tool, and in-memory cards (`HelpSource.FromFiles`) for defective cards that must not be embedded. The example runner is
given a stand-in for the tool that returns a fixed exit code and output. No local code is involved. Each OTS requirement
in `docs/reqstream/ots/help-cards.yaml` names one feature and links only these tests.

The `HelpCommand` tests and the integration tests of the tool, which use the real package with the cards that ship, are
supplemental evidence of the integration and are listed under *Supplemental Evidence*. When this OTS dependency is
updated, the version in the OTS test project is updated with it and all scenarios must pass before the update is
accepted.

### Test Environment

The tests read the cards embedded in the OTS test assembly and in memory, and write help output to in-memory writers.
They need no network access. The example runner creates a scratch folder per card under the system temporary folder.

### Acceptance Criteria

The OTS item is accepted when every test in `HelpCardsTests.cs` passes with zero failures and zero skips on every
platform and target framework of the CI run.

### Test Scenarios

**Embedded cards**: the catalog built from `HelpSource.FromAssembly` holds the two cards of the `Help` folder as its
root topics. This scenario is tested by `HelpCards_HelpSource_FromAssembly_ReadsEmbeddedCards`.

**Topic index**: `help` alone is answered with exit code 0, listing both topics and the index preamble. This scenario
is tested by `HelpCards_HelpCli_HelpVerb_PrintsTopicIndexAndReturnsZero`.

**Topic card**: `help getting-started` is answered with exit code 0 and prints the card with the `{{tool}}` token
replaced by the tool name. This scenario is tested by `HelpCards_HelpCli_Topic_PrintsCardWithToolTokenExpanded`.

**Unknown topic**: `help no-such-topic` is answered with exit code 2 and a message that names the topic. This scenario
is tested by `HelpCards_HelpCli_UnknownTopic_ReturnsTwoAndNamesTopic`.

**Search**: `help --search glossary` is answered with exit code 0 and lists the only card that holds the word. This
scenario is tested by `HelpCards_HelpCli_Search_ListsMatchingCard`.

**Other arguments**: a command line that does not start with `help` is not answered and nothing is written. This
scenario is tested by `HelpCards_HelpCli_OtherArguments_AreNotAnswered`.

**Footer**: the footer sentence names the help command of the tool. This scenario is tested by
`HelpCards_HelpCli_Footer_PointsToHelpCommand`.

**Validator**: with warnings treated as errors, the embedded cards give no problem and a card without a summary is
reported by its file. This scenario is tested by `HelpCards_HelpCardValidator_DefectiveCard_ReportsProblem`.

**Expected roots**: an expected root topic that no card provides is reported as `roots-mismatch`. This scenario is
tested by `HelpCards_HelpCatalogBuilder_ExpectedRootMissing_ReportsRootsMismatch`.

**Tag vocabulary**: a card with a tag outside the closed vocabulary is reported as `tag-unknown`. This scenario is
tested by `HelpCards_HelpCatalogBuilder_TagOutsideVocabulary_ReportsUnknownTag`.

**Example runner**: the runner runs the one command example of the cards with its arguments after the tool name and
succeeds when the stand-in gives the stated exit code and output, and reports a problem naming the card when the exit
code or the output differs. This scenario is tested by `HelpCards_HelpExampleRunner_StatedResults_Succeeds` and
`HelpCards_HelpExampleRunner_DifferentResult_ReportsProblem`.

### Supplemental Evidence

These tests use the real package with the cards that ship and are verified as part of the tool:
`HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero` and
`HelpCommand_CreateOptions_ShippedCatalog_PassesValidation` (the `HelpCommand` unit), and
`DictionaryMark_HelpTopics_HelpVerb_ListsTopics`, `DictionaryMark_HelpTopics_UnknownTopic_ReturnsUsageError` and
`DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults` (the integration tests of the tool).
