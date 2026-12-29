## Cli

![Cli Subsystem Structure](CliView.svg)

### Overview

The Cli subsystem handles command-line argument parsing, configuration files, generation jobs,
program output, and the built-in `help` command for DictionaryMark. It contains two units:

- `Context` encapsulates all argument-parsing logic, selects the root (base) directory, builds the
  file access of the run and the generation jobs, and owns both output channels (console and log file).
- `HelpCommand` answers the built-in `help` command from the help cards embedded in the assembly.

`Context` loads the configuration file with the library's `ConfigFile` and builds the jobs as library `TableJob`
instances, with `FormattingSettings` layers (see *DictionaryMark Core*).

Boundaries: parsing `string[]` args into typed properties, reading the configuration file,
turning the command line and the file into a list of jobs, opening an optional log file, routing
normal output through `WriteLine`, routing errors through `WriteError`, exposing the derived
`ExitCode`, and answering the `help` command. All other subsystems communicate with the rest of
the system through a `Context` instance and the `TableJob` instances it exposes.

### Interfaces

**Context**: The command-line context object that all other subsystems consume.

- *Type*: In-process .NET public API
- *Role*: Provider — other subsystems consume this unit
- *Contract*: `Context.Create(string[] args)` factory method; parsed boolean flags `Version`,
  `Help`, `Silent`, `Validate`; option properties `InputPatterns`, `OutputFile`, `Format`,
  `SortBy`, `SectionHeading`, `TermHeader`, `DefinitionHeader`, `HeadingDepth`, `ResultsFile`,
  `Kind`, `UseHeader`, `WhereHeader`, `TermHeaderSpecified`, `ColumnWidths`, `ConfigFilePath`,
  `RootDirectory`, `CommandLineFormatting`, `FileAccess` (the library's `FileAccessOptions`); the generation jobs `Jobs`
  and the flag `UsesConfigTables`; output methods `WriteLine(string)` and `WriteError(string)`; derived
  property `ExitCode` (0 or 1).
- *Constraints*: `Context` implements `IDisposable`; callers must dispose to release the log file `StreamWriter`. Throws
  `ArgumentException` for unknown flags, invalid option values, repeated `--config` or `--root`, `--input`/`--output`
  combined with configuration tables, and a column-width count that does not match the table, and for invalid
  file-access options (an unknown mode, `--allow-root` with `any` or `no-symlinks`, an `--allow-root` folder that does
  not exist). Throws `InvalidOperationException` for an invalid or missing `--root` directory, an invalid configuration
  file (including a `root` key that is malformed, has wildcards or an undefined variable; the key is never probed),
  and an unopenable log file.

**TableJob**: One generation job of the library, which its `DictionaryGenerator` runs.

- *Type*: In-process .NET public API of the library
- *Role*: Consumer — `Context` builds the jobs with `TableJob.Create` and `TableJob.FromConfigFile`
- *Contract*: `InputPatterns` (as written), `OutputFile` (as written, or `null` for stdout),
  `BaseDirectory` (for relative inputs and output), `Label` (`table job {n} ('{output}')` or
  `null`), `Options` (`MarkdownOptions`).
- *Constraints*: Immutable.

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

**OutputFormat**, **SortOrder**, **InputKind** and **MarkdownOptions**: Types from the library's Dictionary
subsystem.

- *Type*: In-process .NET public API
- *Role*: Consumer — `Context` references these types defined in the library's Dictionary subsystem
- *Contract*: `OutputFormat` is `Bullets` (default) or `Table`; `SortOrder` is `FileOrder`
  (default) or `Alphabetical`; `InputKind` is `Terms` (default) or `Deprecated`; `MarkdownOptions`
  holds the effective formatting of one job, including `ColumnWidths`.
- *Constraints*: N/A

**PathResolver**: Path resolution from the library's Utilities subsystem.

- *Type*: In-process .NET public API of the library
- *Role*: Consumer — `Context` resolves `--config` and `--root`
- *Contract*: `ResolvePath` and `ResolveExistingDirectory` (for `--root`) (see *PathResolver Design*)
- *Constraints*: N/A

**FileAccessOptions**: The file access from the library's Files subsystem.

- *Type*: In-process .NET public API of the library
- *Role*: Consumer — `Context` builds the run's file access with `FileAccessOptions.Any`, `NoSymlinks` and `Roots`
- *Contract*: see *FileAccessPolicy Design*
- *Constraints*: `Roots` captures the real location of each folder when it is created, so the folders must
  exist before the run starts.

### Design

`Context` is created once per invocation by `Program.Main` calling `Context.Create(args)`. The
factory delegates to the private nested `ArgumentParser`, which processes `args` sequentially:
each recognized flag sets a property; unrecognized flags and invalid values throw
`ArgumentException`. Formatting options are recorded only when they are given, as the
command-line `FormattingSettings` layer. `Context.Create` then:

1. Resolves `--root` against the working directory (it must exist).
2. Resolves `--config` against the working directory (never the root), then builds the file-access policy from
   `--file-access` and `--allow-root` (`Context.FileAccess.cs`, see *Context Design*), so a mistake there is
   reported before any input is read, and then loads the configuration file with `ConfigFile.Load`, which also
   resolves the file's `root` key against the file's directory as text only: the key is untrusted content and is
   never probed, so a `root` that does not exist is left to the file-access resolver when the jobs run. The load is
   told to refuse `${VAR}` references in the file's `root`, `input` and `output` whenever the file access is not
   `FileAccessOptions.Any` (any mode but `any`, including the mode `--allow-root` implies), because the file's content
   is untrusted and must not read the process environment; command-line paths are expanded in every mode.
3. Selects the effective root: `--root`, else the configuration `root`, else none.
4. Builds the jobs. With configuration tables, `--input` and `--output` are rejected, and
   `TableJob.FromConfigFile` makes one `TableJob` per table, with formatting layers command line, job,
   configuration defaults, and base directory `--root`, else the configuration `root`, else the configuration
   file's directory. Without tables, when `--input` was
   given, one command-line `TableJob` with layers command line and configuration defaults, and
   base directory root, else the working directory; when no `--root` was given and the configuration
   file has a `root` key, the job is marked so that its relative paths are judged by the file-access
   policy (they are untrusted content moved by that key), and every other command-line job stays
   trusted.
5. Opens the log file if `--log` was specified.

The formatting precedence is therefore applied in one place, `TableJob.Create`:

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
(unless `Silent`), and writes to `_logWriter`. `WriteWarning` writes to `Console.Error` in yellow (unless `Silent`) and
to `_logWriter` without setting `_hasErrors`. `ExitCode` derives from `_hasErrors` only; it
cannot be reset once an error is recorded. `Context` implements `IDisposable` to close the log
`StreamWriter`.

`HelpCommand` answers the `help` command before any `Context` exists: `Program.Main` offers it the
arguments first, and when it answers, the invocation ends with its exit code and no `Context` is
created. `Context` and `HelpCommand` do not call each other. `HelpCommand` writes its answers to the
console itself; it is the one exception to `Context` owning all output, because the `help` command
is answered before a `Context` exists. It is the only unit that uses the HelpCards library, and it
reads the version from `Program.Version`.
