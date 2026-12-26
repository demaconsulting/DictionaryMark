## DemaConsulting.HelpCards

DemaConsulting.HelpCards is an OTS package produced by DemaConsulting that turns Markdown help cards
embedded in an assembly into built-in command-line help. DictionaryMark uses it exclusively in
`HelpCommand` to answer the `dictionarymark help` command.

### Purpose

`DemaConsulting.HelpCards` provides the built-in help of DictionaryMark: it turns the Markdown help
cards embedded in the tool assembly into a validated catalog, serves `dictionarymark help` from that
catalog for people and AI agents, and supplies the test helpers that prove the cards are valid and
that their examples work.

### Classification

Like the other DEMA Consulting tools that DictionaryMark uses, `DemaConsulting.HelpCards` is
produced by another repository with its own requirements and release lifecycle, and DictionaryMark
does not change it. It is therefore classified as an OTS software item.

### Features Used

| Feature | Usage in DictionaryMark |
| --- | --- |
| `HelpSource.FromAssembly` | Exposes the `Help` folder that the package build targets embed in the tool assembly |
| `HelpCli`, `HelpCliOptions` | Answer the `help` command (see the list below) |
| `HelpCli.Footer` | Supplies the usage-text pointer sentence to the help command |
| `HelpCliOptions.GetCatalogConfiguration` | Gives the tests the catalog composition that the tool ships |
| `HelpCatalogBuilder` | `AddSource`, `TagVocabulary`, and `ExpectedRoots` fix the cards, tags, and topics |
| `HelpCardValidator` | Test helper that validates the shipped cards with warnings treated as errors |
| `HelpExampleRunner` | Test helper that runs every command example against the built tool |
| MSBuild targets | Embed `Help/**` as resources of the tool assembly |

The command-line helper answers `help` with the index of the root topics, `help <topic>` with the
card of the topic (the `{{tool}}` token replaced by the tool name), an unknown topic or an unknown
help option with exit code 2 and an error message, a command over a defective catalog with exit
code 70 and an error message, and `help --search <words>` with the cards that match one or more of
the words and no other card; it leaves a command line that does not start with `help` unanswered.
The catalog reports a tag outside the vocabulary and a missing or extra root topic as defects, and
the example runner runs every command example and reports each one whose exit code or output
differs from what its card states.

Each feature is qualified by `test/OtsSoftwareTests/HelpCardsTests.cs` (see *OTS Dependencies*),
which uses stand-in cards that the package build targets embed from the `Help` folder of the OTS test
project, and in-memory cards for the defects that must not be embedded.

### Integration Pattern

`HelpCommand` (Cli subsystem) is the only unit that uses the package in the shipped tool; creating
its `HelpSource` and `HelpCli` performs no I/O and needs no disposal. `Program.Main` calls
`HelpCommand.Default.TryRun` before `Context.Create`, and the package builds the catalog only when
the first argument is `help`.

The tool project references the package directly, because only a project with its own package
reference embeds cards; the test project receives the test helpers through its project reference to
the tool. The package version is set in the project file; upgrading it requires the same version in
`test/OtsSoftwareTests/`, re-running the help tests and a review of this design.

### Error Handling

`HelpCli.TryRun` does not throw for user input: it writes an error, with an optional hint, to the
error writer and returns exit code 2 for an unknown topic or a wrong help argument. It does not throw
for a defective card catalog either: it catches the catalog exception, writes an error to the error
writer and returns exit code 70. The validation test reports every card defect at build time, so a
defective catalog is not shipped.
