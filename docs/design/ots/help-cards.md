## DemaConsulting.HelpCards

DemaConsulting.HelpCards is an OTS package produced by DemaConsulting that turns Markdown help cards
embedded in an assembly into built-in command-line help. DictionaryMark uses it in two units:
`DictionaryMarkHelp` (DictionaryMarkCore) provides the library help cards, and `HelpCommand`
(DictionaryMark) imports them, adds the tool's cards and overlays, and answers the
`dictionarymark help` command.

### Purpose

`DemaConsulting.HelpCards` provides the built-in help of DictionaryMark: it turns the Markdown help
cards embedded in the library and tool assemblies into a validated catalog, serves `dictionarymark help` from that
catalog for people and AI agents, and supplies the test helpers that prove the cards are valid and
that their examples work.

### Classification

Like the other DEMA Consulting tools that DictionaryMark uses, `DemaConsulting.HelpCards` is
produced by another repository with its own requirements and release lifecycle, and DictionaryMark
does not change it. It is therefore classified as an OTS software item.

### Features Used

| Feature | Usage in DictionaryMark |
| --- | --- |
| `HelpSource.FromAssembly` | Exposes the `Help` folder that the package build targets embed in each assembly |
| `HelpSource.Imports` | Lets the tool source extend (`extends:` overlays) and link to the library cards |
| `HelpCli`, `HelpCliOptions` | Answer the `help` command (see the list below) |
| `HelpCli.Footer` | Supplies the usage-text pointer sentence to the help command |
| `HelpCliOptions.GetCatalogConfiguration` | Gives the tests the catalog composition that the tool ships |
| `HelpCatalogBuilder` | `AddSource`, `TagVocabulary`, and `ExpectedRoots` fix the cards, tags, and topics |
| `HelpCardValidator` | Test helper that validates the shipped cards with warnings treated as errors |
| `HelpExampleRunner` | Test helper that runs every command example against the built tool |
| `HelpCatalog.Create` | Builds the catalog of the library cards alone (`DictionaryMarkHelp.Catalog`) |
| MSBuild targets | Embed `Help/**` as resources of the library and the tool assemblies |

The command-line helper answers `help` with the index of the root topics, `help <topic>` with the
card of the topic (the `{{tool}}` token replaced by the tool name), and an unknown topic with exit
code 2 and an error message, and it leaves a command line that does not start with `help`
unanswered. The help pointer of the usage text comes from `HelpCli.Footer`. The test suite of the
tool validates the shipped catalog with its expected root topics and tag vocabulary, and runs every
command example of the cards against the built tool through the example runner.

These features are verified by the integration tests of the tool, which run the built tool with the
cards that ship, and by the test that validates the shipped catalog (see *HelpCards Verification*).
The helper also offers `help --search <words>`, rejects an unknown help option with exit code 2, and
answers over a defective catalog with exit code 70, which the validation of the shipped catalog
keeps from happening. No OTS requirement claims these three behaviors, because no self-test or
integration test of the tool exercises them.

### Integration Pattern

`DictionaryMarkHelp` (DictionaryMarkCore) exposes the library cards as a `HelpSource` and a lazily built `HelpCatalog`,
and `Configure` adds the source with the closed purpose-tag vocabulary to a catalog builder. The library cards carry no
command-line text. `HelpCommand` (Cli subsystem) is the only tool unit that uses the package: its source imports the
library source, its overlays (`extends:`) add the options and command examples of the tool to the library cards, and its
catalog adds the library source first, because an imported source must be added before the source that imports it.
The cards are read from the embedded resources when the catalog is created, and the sources and the `HelpCli` need no
disposal. `Program.Main` calls
`HelpCommand.Default.TryRun` before `Context.Create`, and the package builds the catalog only when the first argument is
`help`.

The library and the tool projects each reference the package directly, because only a project with its own package
reference embeds cards; the library reference is a public dependency of the library package. Each test project receives
the test helpers through its project reference. The package version is set in the project file; upgrading it requires
re-running the help tests and the integration tests of the tool, and a review of this design.

### Error Handling

`HelpCli.TryRun` does not throw for user input: it writes an error, with an optional hint, to the
error writer and returns exit code 2 for an unknown topic or a wrong help argument. It does not throw
for a defective card catalog either: it catches the catalog exception, writes an error to the error
writer and returns exit code 70. The validation test reports every card defect at build time, so a
defective catalog is not shipped.
