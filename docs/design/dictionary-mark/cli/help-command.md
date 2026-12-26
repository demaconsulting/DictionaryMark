### HelpCommand

![Cli Subsystem Structure](CliView.svg)

#### Purpose

`HelpCommand` answers the `dictionarymark help` command from the help cards that are embedded in the
tool assembly and the library cards of `DictionaryMarkHelp` that they import. It is the only tool unit
that references the HelpCards library.

#### Data Model

**ToolName**: `string` constant — `dictionarymark`, the name of the tool as the user types it. The
usage lines, the index preamble, and the `{{tool}}` token of the cards are derived from it.

**RootCardIds**: `string[]` — the ids of the root cards, which are the topics that
`dictionarymark help` lists: `DictionaryMarkHelp.RootIds` followed by `getting-started`,
`command-line`, and `self-validation`. It is the one list of topics; a missing or extra root card
fails the catalog. The library roots come first because HelpCards lists the roots source by source
and the imported library source must be added before the tool source.

**Cards**: `HelpSource` (private, static) — the cards embedded in the tool assembly, importing
`DictionaryMarkHelp.Source` so that the tool's overlays can extend library cards and its links can
name them. Creating the source reads nothing.

**Default**: `HelpCommand` (static) — the instance used by the tool; it writes to the console.

**_cli**: `HelpCli` — the command-line helper of HelpCards, created from `CreateOptions`. It is
immutable and keeps no state between calls.

**Help cards**: the Markdown files under `src/DemaConsulting.DictionaryMark/Help/`, embedded by the
HelpCards build targets: the tool topics `getting-started`, `command-line`, and
`self-validation`, and one overlay (`extends:`) for each library topic, which adds the options,
command examples, and exit codes of the tool to the library card. The closed purpose-tag vocabulary
comes from `DictionaryMarkHelp.Configure`. The rules for writing them are in the *Help Cards*
section of `CONTRIBUTING.md`.

#### Key Methods

**TryRun**: Runs the help command when the arguments start with the `help` verb.

- *Parameters*: `string[] args` — the command-line arguments of the tool; `out int exitCode` —
  receives the exit code when the command was answered.
- *Returns*: `bool` — `true` when the command was answered; `false` when the tool should continue
  with its own option parser.
- *Preconditions*: None.
- *Postconditions*: When `false` is returned, nothing was written.

Delegates to `HelpCli.TryRun`, which builds the catalog only after the verb was recognized.

**Footer**: Gets the one-line pointer to the help command that ends the usage text, without
building the catalog.

**CreateOptions**: Creates the options of the command-line helper.

- *Parameters*: optional `TextWriter` output and error writers (`null` for the console).
- *Returns*: `HelpCliOptions` — the tool name, the version from `Program.Version`, the catalog
  configuration (`DictionaryMarkHelp.Configure`, which adds the library cards and the purpose-tag
  vocabulary, then the tool cards and `RootCardIds`), the usage lines, the index preamble, and the
  writers.
- *Preconditions*: None.
- *Postconditions*: `GetCatalogConfiguration` of the options gives the tests the composition that
  the tool ships.

**Create**: Creates a help command that writes to the given writers; used by tests.

#### Error Handling

`TryRun` does not throw for user input; the library writes errors to the error writer and sets the
exit code (see *Help Command* in the system design). The validation test reports every card defect
at build time, so a defective catalog is not shipped.

The command is answered before the options are parsed, so no `Context` exists and the output and
error providers of HelpCards are not used: routing the answers through a `Context` would mean
parsing the options a second time just for help.

#### Dependencies

- **DemaConsulting.HelpCards** (OTS) — `HelpCli`, `HelpCliOptions`, `HelpSource`, and
  `HelpCatalogBuilder`; see *DemaConsulting.HelpCards*.
- **Program** — `Program.Version` supplies the version shown in the index and the `{{version}}`
  token.
- **DictionaryMarkHelp** (DictionaryMarkCore) — `Source`, `RootIds`, and `Configure`; see
  *DictionaryMarkHelp*.

#### Callers

- **Program** — `Program.Main` calls `HelpCommand.Default.TryRun` before `Context.Create`, and
  `Program.PrintHelp` ends the usage text with `HelpCommand.Default.Footer`.
