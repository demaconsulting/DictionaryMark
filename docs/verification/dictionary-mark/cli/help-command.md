### HelpCommand

#### Verification Approach

`HelpCommand` is verified with unit tests defined in `HelpCommandTests.cs`. Each test creates a
help command with `HelpCommand.Create`, which writes to in-memory writers instead of the console.
No mocking is applied: the tests use the real help cards embedded in the tool and Core assemblies
(the tool cards and overlays, and the library cards of `DictionaryMarkHelp` they import) and the
real HelpCards library, documented dependencies of the unit.

#### Test Environment

Standard xUnit v3 test runner with `dotnet test`. No files, external services, or network access
are required; the cards are read from the tool and Core assemblies.

#### Acceptance Criteria

- All `HelpCommandTests` test methods pass with zero failures, confirming that the help verb
  prints the topic index, the shipped catalog passes validation with warnings treated as errors,
  every card prints in lines of at most 120 characters, and the prose of every card printed at
  width 80 fits 80 characters.
- All requirements linked to the `HelpCommand` unit have at least one passing test scenario.
- No tests are skipped or marked as expected failures.

#### Test Scenarios

**HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero**: Call `TryRun` with `["help"]`;
it must answer with exit code 0, and the output must contain the "Help topics (dictionarymark help <topic>):"
header followed by a row for every root topic, each with its id and description.
This scenario is tested by `HelpCommand_TryRun_HelpVerb_PrintsTopicIndexAndReturnsZero`.

**HelpCommand_CreateOptions_ShippedCatalog_PassesValidation**: Validate the catalog configuration
from `CreateOptions` with warnings treated as errors; no defect may be reported, which proves that
the root cards are exactly `RootCardIds`, that every card carries one purpose tag, that every
overlay extends a library card, and that every command example parses as a command line of the tool.
This scenario is tested by `HelpCommand_CreateOptions_ShippedCatalog_PassesValidation`.

**HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth**: Print every card of the shipped catalog with
its links and tokens expanded and a fixed, long prerelease version in place of the build's version;
each card must be answered with exit code 0 and have no line longer than 120 characters.
This scenario is tested by `HelpCommand_TryRun_EveryCard_FitsMaximumLineWidth`.

**HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth**: Print every card of the shipped
catalog in text format with `--width 80` and the same fixed version; each card must be answered with
exit code 0 and have no line outside a fenced code block longer than 80 characters.
This scenario is tested by `HelpCommand_TryRun_EveryCardAtTerminalWidth_ProseFitsTerminalWidth`.
