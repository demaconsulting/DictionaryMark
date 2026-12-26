## Cli

![Cli Subsystem Structure](CliView.svg)

### Overview

The Cli subsystem handles command-line argument parsing, program output, and the built-in `help`
command for DictionaryMark. It contains two units:

- `Context` encapsulates all argument-parsing logic, selects the root (base) directory, builds the
  file-access scope options of the run (DemaConsulting.FileScope `ScopeOptions`) and the generation jobs
  with the public API of the DictionaryMarkCore library, and owns both output channels (console and log file).
- `HelpCommand` answers the built-in `help` command from the help cards embedded in the assembly.

Boundaries: parsing `string[]` args into typed properties, mapping the options to the library's
configuration types (a `FormattingSettings` layer, a trusted root, FileScope `ScopeOptions`), loading the
configuration file and building the jobs through the library, opening an optional log file, routing
normal output through `WriteLine`, routing errors through `WriteError`, exposing the derived
`ExitCode`, and answering the `help` command. The configuration file schema (`ConfigFile`), the jobs
(`TableJob`) and the formatting layers (`FormattingSettings`) belong to the Configuration subsystem of
DictionaryMarkCore (see *Configuration Design*); the Cli subsystem only uses them.

### Interfaces

**Context**: The command-line context object that the other subsystems consume.

- *Type*: In-process .NET internal API
- *Role*: Provider — `Program` and `Validation` consume this unit
- *Contract*: `Context.Create(string[] args)` factory method; parsed boolean flags `Version`,
  `Help`, `Silent`, `Validate`; option properties `InputPatterns`, `OutputFile`, `Format`,
  `SortBy`, `SectionHeading`, `TermHeader`, `DefinitionHeader`, `HeadingDepth`, `ResultsFile`,
  `Kind`, `UseHeader`, `WhereHeader`, `TermHeaderSpecified`, `ColumnWidths`, `ConfigFilePath`,
  `RootDirectory`, `CommandLineFormatting`, `FileAccess` (the file-access `ScopeOptions`); the generation jobs `Jobs`
  and the flag `UsesConfigTables`; output methods `WriteLine(string)`, `WriteError(string)` and
  `WriteWarning(string)`; derived property `ExitCode` (0 or 1).
- *Constraints*: `Context` implements `IDisposable`; callers must dispose to release the log file `StreamWriter`. Throws
  `ArgumentException` for unknown flags, invalid option values, repeated `--config` or `--root`, `--input`/`--output`
  combined with configuration tables, and a column-width count that does not match the table, and for invalid
  file-access options (an unknown mode, `--allow-root` with `any`, `--accept-reduced-guarantees` without a contained
  mode, an `--allow-root` folder that does not exist or is a network location, and, without
  `--accept-reduced-guarantees`, an allowed folder that is not on a file system known to be local or a contained mode on
  a platform without race-safe file operations). Throws `InvalidOperationException` for an invalid or missing `--root`
  directory, an invalid configuration file (including a `root` key that is malformed, has wildcards or an undefined
  variable; the key is never probed), and an unopenable log file.

**HelpCommand.TryRun(string[] args, out int exitCode)**: Answers the `help` command from the
built-in help cards.

- *Type*: In-process .NET instance method (on the shared `HelpCommand.Default` instance).
- *Role*: Provider — `Program.Main` calls it before `Context.Create`.
- *Contract*: Returns `false`, writing nothing, when the first argument is not `help`. Otherwise
  writes the answer to the console, returns `true`, and sets the exit code (see *Help Command* in
  the system design).
- *Constraints*: Does not throw for user input; does not use `Context`.

**HelpCommand.Footer**: The sentence that points a reader of the usage text to the help command.

- *Type*: In-process .NET instance property.
- *Role*: Provider — `Program.PrintHelp` ends the usage text with it.
- *Contract*: Returns the one-line pointer that HelpCards supplies.
- *Constraints*: Reading it never builds the help catalog.

**ConfigFile**, **TableJob** and **FormattingSettings**: The configuration types of the
DictionaryMarkCore library.

- *Type*: In-process .NET public API (DictionaryMarkCore, Configuration subsystem)
- *Role*: Consumer — `Context` loads the configuration file with
  `ConfigFile.Load(path, allowEnvironmentVariables)`, records the formatting options as a
  `FormattingSettings` layer, and builds the jobs with `TableJob.FromConfigFile(config, commandLine,
  commandLineRoot)` or `TableJob.Create(...)`
- *Contract*: see *ConfigFile Design* and *TableJob Design*
- *Constraints*: Configuration and column-width errors are thrown before any job runs.

**OutputFormat**, **SortOrder**, **InputKind** and **MarkdownOptions**: Types from the
DictionaryMarkCore Dictionary subsystem.

- *Type*: In-process .NET public API (DictionaryMarkCore)
- *Role*: Consumer — `Context` holds the effective top-level values with these types
- *Contract*: `OutputFormat` is `Bullets` (default) or `Table`; `SortOrder` is `FileOrder`
  (default) or `Alphabetical`; `InputKind` is `Terms` (default) or `Deprecated`; `MarkdownOptions`
  holds the effective formatting of one job, including `ColumnWidths`.
- *Constraints*: N/A

**PathResolver**: Public path resolution from the DictionaryMarkCore Paths subsystem.

- *Type*: In-process .NET public API (DictionaryMarkCore)
- *Role*: Consumer — `Context` resolves `--config` and `--root` against the working directory
- *Contract*: `ResolvePath` (for `--config`) and `ResolveExistingDirectory` (for `--root`) (see
  *PathResolver Design*)
- *Constraints*: Throws `InvalidOperationException` for an undefined variable, a malformed path or a
  missing `--root` directory.

**ScopeOptions** and **Scope**: The file-access options of the runtime OTS item DemaConsulting.FileScope, which the
DictionaryMarkCore API takes.

- *Type*: In-process .NET public API (NuGet package, received through DictionaryMarkCore)
- *Role*: Consumer — `Context` builds the run's `ScopeOptions` (`BaseDirectory`, `LinkMode`, `Roots`), creates a
  contained `Scope` once to validate them, and uses `FsPath.IsUnder` and `FsPath.Classify` for the default and network
  roots
- *Contract*: see *FileScope* and *Context Design*
- *Constraints*: `Scope.Create` opens each root, so the allowed folders must exist, be local and be supported by the
  platform when the run starts.

### Design

`Context` is created once per invocation by `Program.Main` calling `Context.Create(args)`. The
factory delegates to the private nested `ArgumentParser`, which processes `args` sequentially:
each recognized flag sets a property; unrecognized flags and invalid values throw
`ArgumentException`. Formatting options are recorded only when they are given, as the
command-line `FormattingSettings` layer. `Context.Create` then:

1. Resolves `--root` against the working directory with `PathResolver.ResolveExistingDirectory` (it must exist).
2. Resolves `--config` against the working directory (never the root) with `PathResolver.ResolvePath`, then builds the
   file-access scope options from `--file-access`, `--allow-root` and `--accept-reduced-guarantees`
   (`Context.FileAccess.cs`, see *Context Design*), so a mistake there is reported before any input is read, and then
   loads the configuration file with `ConfigFile.Load`, which also resolves the file's `root` key against the file's
   directory as text only. The load is told to refuse `${VAR}` references in the file's `root`, `input` and `output`
   whenever the link mode is not `LinkMode.Follow` (any mode but `any`, including the mode `--allow-root` implies),
   because the file's content is untrusted and must not read the process environment; the `--config`, `--root`,
   `--input` and `--output` values typed on the command line are expanded in every mode, and `--log` and `--results` are
   used as typed.
3. Selects the effective root: `--root`, else the configuration `root`, else none.
4. Builds the jobs. With configuration tables, `TableJob.FromConfigFile(config, commandLine, commandLineRoot)` makes
   one judged job per table, with formatting layers command line, job and configuration defaults, and base directory
   `--root`, else the configuration `root`, else the configuration file's directory; `--input` and `--output` are
   rejected. Without tables, when `--input` was given, `TableJob.Create` makes one command-line job with layers
   command line and configuration defaults, and base directory root, else the working directory; when no `--root` was
   given and the configuration file has a `root` key, the job is created with `baseIsConfigRoot` so that its relative
   paths are judged by the file-access scope options (they are untrusted content moved by that key), and every other
   command-line job stays trusted. A trusted path goes through FileScope's trusted scope, which makes no locality
   checks, so command-line paths are read on a container's overlay file system or a WSL `/mnt` drive under every mode;
   `--accept-reduced-guarantees` relaxes only the contained scope of the judged paths.
5. Opens the log file if `--log` was specified.

The formatting precedence is applied in one place, the library's `TableJob.Create`:

```mermaid
flowchart LR
    CLI[Command-line options] --> JOB[Table job keys]
    JOB --> DEF[Config file defaults]
    DEF --> BUILTIN[Built-in defaults]
```

The base directory for relative input patterns and output paths follows this precedence:

| Path origin | 1st | 2nd | 3rd (default) |
| :--- | :--- | :--- | :--- |
| Configuration table job `input` / `output` | `--root` | config `root` | configuration file directory |
| Command-line `--input` / `--output` | `--root` | config `root` | working directory |
| `--config`, `--log`, `--results` | not rooted | not rooted | working directory |

Configuration validation and root validation are fail-fast: they stop the run before any job runs.

Output routing: `WriteLine` writes to `Console.Out` (unless `Silent`) and to `_logWriter` (if
open). `WriteError` additionally sets `_hasErrors = true`, writes to `Console.Error` in red
(unless `Silent`), and writes to `_logWriter`. `WriteWarning` writes to `Console.Error` in yellow (unless `Silent`)
and to `_logWriter`, and records the warning separately from `_hasErrors`. `ExitCode` derives from `_hasErrors`
only; it
cannot be reset once an error is recorded. `Context` implements `IDisposable` to close the log
`StreamWriter`. The library writes nothing to the console, so the generation results reach the user
only through these two methods (see *Program Design*).

`HelpCommand` answers the `help` command before any `Context` exists: `Program.Main` offers it the
arguments first, and when it answers, the invocation ends with its exit code and no `Context` is
created. `Context` and `HelpCommand` do not call each other. `HelpCommand` writes its answers to the
console itself; it is the one exception to `Context` owning all output, because the `help` command
is answered before a `Context` exists. It is the only unit that uses the HelpCards library, and it
reads the version from `Program.Version`.
