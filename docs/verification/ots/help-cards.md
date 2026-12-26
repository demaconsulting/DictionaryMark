## HelpCards

### Verification Approach

DemaConsulting.HelpCards is a runtime OTS item used by the `DictionaryMarkHelp` unit of the DictionaryMarkCore library,
which provides the library help cards, and by the `HelpCommand` unit of the DictionaryMark tool, which imports them,
extends them with overlays, and answers the `dictionarymark help` command from the cards embedded in the library and
tool assemblies; its catalog checks and example runner are used by the tests of the tool and the library. It has no
self-validation mode, so it is verified through evidence that CI already produces:

- **Integration tests of the tool**: tests in `IntegrationTests.cs` run the built tool as a process with the cards that
  ship. They ask for the topic index and an unknown topic, run every command example of the cards (including
  `dictionarymark help dictionary-files` and `dictionarymark --help`, whose output must hold the help pointer), and
  run options that the help command must leave unanswered.
- **The test that uses the catalog checks**: `HelpCommand_CreateOptions_ShippedCatalog_PassesValidation` validates the
  shipped catalog, with its expected root topics and tag vocabulary, with warnings treated as errors. Like a test
  framework, these helpers are verified by the test run that uses them.

Each OTS requirement in `docs/reqstream/ots/help-cards.yaml` names one feature and links these tests. When this OTS
dependency is updated, the linked tests must pass before the update is accepted.

### Test Environment

The integration tests run the built tool in a temporary folder; the example runner creates a scratch folder per card
under the system temporary folder. No network access is needed.

### Acceptance Criteria

The OTS item is accepted when every linked test passes on every platform and target framework of the CI run.

### Test Scenarios

**Topic index**: `help` alone is answered with exit code 0 and lists every root topic of the shipped cards, which the
package reads from the tool assembly. This scenario is tested by `DictionaryMark_HelpTopics_HelpVerb_ListsTopics`.

**Embedded cards**: the built tool, which ships no loose card files, lists its topics and answers every command example
from the cards embedded in its assembly. This scenario is tested by `DictionaryMark_HelpTopics_HelpVerb_ListsTopics`
and `DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**Overlays**: the tool source imports the library source, and its overlays add the options and command examples of the
tool to the library cards: the topic index lists the library topics and the tool topics, and every command example of
an overlay runs with the source examples of the library card it extends. This scenario is tested by
`DictionaryMark_HelpTopics_HelpVerb_ListsTopics` and `DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**Topic card**: `help dictionary-files` is answered with exit code 0 and prints the card of the topic. This scenario is
tested by `DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**Unknown topic**: `help no-such-topic` is answered with exit code 2 and a message that names the topic. This scenario
is tested by `DictionaryMark_HelpTopics_UnknownTopic_ReturnsUsageError`.

**Other arguments**: `--version` and `--help` are left to the option parser of the tool, which prints the version and
the usage text. This scenario is tested by `DictionaryMark_VersionFlag_Provided_OutputsVersion` and
`DictionaryMark_HelpFlag_Provided_OutputsUsageInformation`.

**Footer**: the usage text printed by `--help` holds the sentence that points to `dictionarymark help`. This
scenario is tested by `DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults`.

**Validator**: the shipped catalog passes validation with warnings treated as errors, including its expected root
topics and its closed tag vocabulary. This scenario is tested by
`HelpCommand_CreateOptions_ShippedCatalog_PassesValidation`.

**Example runner**: the runner runs every command example of the shipped cards against the built tool and compares
each exit code and output with what its card states. This scenario is tested by
`DictionaryMark_HelpExamples_AllCommandExamples_GiveStatedResults`.

### Supplemental Evidence

These tests use the real package with the cards that ship and are verified as part of the tool:
`HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero` (the `HelpCommand` unit),
`CliSubsystem_HelpCommand_TopicRequested_PrintsTopic` (the Cli subsystem), and the tests of the
`DictionaryMarkHelp` unit and the system scenario `DictionaryMarkCore_HelpCards_HostImportsAndExtendsLibraryCards`
of the library.
