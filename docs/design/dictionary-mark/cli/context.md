### Context

![Cli Subsystem Structure](CliView.svg)

#### Purpose

`Context` is created once per tool invocation via the `Create` factory method. It parses the argument list using the
inner `ArgumentParser` helper, resolves the root directory, builds the file access of the run, loads the
configuration file, builds the generation jobs, opens any requested log file, and exposes the parsed flags as read-only
properties. It owns the two output channels — console and log file — through `WriteLine`, `WriteError` and
`WriteWarning`. It signals
errors both at construction time (exceptions) and at runtime (via `_hasErrors` flag).

#### Data Model

**\_logWriter**: `StreamWriter?` — Log file writer; `null` when logging is disabled. Disposed by
`Dispose()`.

**\_hasErrors**: `bool` — Set to `true` on the first `WriteError` call; never reset. Invariant:
once `true`, remains `true` for the lifetime of the instance.

**Version**: `bool` — `true` when `-v` or `--version` was passed; default `false`.

**Help**: `bool` — `true` when `-?`, `-h`, or `--help` was passed; default `false`.

**Silent**: `bool` — `true` when `--silent` was passed; default `false`. When `true`, none of
`WriteLine`, `WriteError` and `WriteWarning` writes to the console.

**Validate**: `bool` — `true` when `--validate` was passed; default `false`.

**ResultsFile**: `string?` — Path supplied after `--results` or `--result`; `null` when not
specified.

**HeadingDepth**: `int` — Heading depth for output; valid range 1–6; default 1; set via
`--depth` or the configuration file's top-level `depth` key.

**InputPatterns**: `List<string>` — Input file patterns specified via `-i` or `--input`
(repeatable); default empty list.

**OutputFile**: `string?` — Output file path via `-o` or `--output`; `null` means stdout.

**Format**: `OutputFormat` — Output format (`Bullets` or `Table`); set via `-f` or `--format`;
default `Bullets`.

**SectionHeading**: `string?` — Optional section heading text; set via `-s` or `--section`;
`null` when not specified.

**TermHeader**: `string` — Term column header; set via `--term-header`; default `"Term"`.

**DefinitionHeader**: `string` — Definition column header; set via `--def-header` or
`--definition-header`; default `"Definition"`.

**SortBy**: `SortOrder` — Sort order; set via `--sort`; default `FileOrder`.

**Kind**: `InputKind` — Input kind; set via `--kind <terms|deprecated>` (case-insensitive); default
`Terms`.

**TermHeaderSpecified**: `bool` — `true` when a term header was given by `--term-header` or the
configuration file's top-level `term-header` key.

**UseHeader**: `string` — Deprecated "use" column header; `--use-header`; default `"Use instead"`.

**WhereHeader**: `string` — Deprecated "where" column header; `--where-header`; default
`"Where it was used"`.

The formatting properties above (`HeadingDepth`, `Format`, `SectionHeading`, `TermHeader`,
`DefinitionHeader`, `SortBy`, `Kind`, `UseHeader`, `WhereHeader`) hold the effective top-level
value: the command line, else the configuration file's top-level default, else the built-in
default. Per-job values are in `Jobs`.

**ColumnWidths**: `IReadOnlyList<int>?` — Effective top-level relative column widths from
`--column-widths` or the configuration file's `column-widths` key; `null` when not given.

**ConfigFilePath**: `string?` — Full path of the configuration file given by `--config`, after
`${VAR}` expansion and resolution against the working directory; `null` when not given.

**RootDirectory**: `string?` — Effective root directory: the resolved `--root`, else the
configuration file's resolved `root` key, else `null`. A full path when set; it exists when it came
from `--root`, while a `root` key is resolved as text only and is never probed.

**CommandLineFormatting**: `FormattingSettings` — The formatting options given explicitly on the
command line; options not given are `null`. Highest-precedence formatting layer.

**Jobs**: `IReadOnlyList<TableJob>` — The generation jobs: one per configuration table, or one
command-line job when `--input` was given, or none.

**UsesConfigTables**: `bool` — `true` when `Jobs` come from the configuration file's `tables`.

**FileAccess**: `FileAccessOptions` — The library's file access that judges the inputs and outputs of
configuration-table jobs and the relative command-line paths a configuration `root` key moves, built
from `--file-access` and `--allow-root`; default
`FileAccessOptions.Any`. One instance per run, shared by every job; it builds its policy when it is created.

**ExitCode**: `int` — Computed property: returns `1` if `_hasErrors` is `true`, otherwise `0`.

#### Key Methods

**Create**: Factory method. The steps are, in order:

1. Delegate to the private `ArgumentParser` helper to parse `args`. Formatting options are
   recorded only when given, as the command-line `FormattingSettings` layer. A second `--config`
   or `--root` throws `ArgumentException`; so does an empty or whitespace `--root` value.
2. If `--root` was given, resolve it with `PathResolver.ResolveExistingDirectory` against the
   working directory (description `--root option`).
3. If `--config` was given, resolve it with `PathResolver.ResolvePath` against the working
   directory (never the root).
4. Build the file access with `ReadFileAccess` (see below), with the configuration file as
   the only input whose folder joins the default roots. A mistake is reported here, before the
   configuration file or any input is read.
5. If `--config` was given, load it with
   `ConfigFile.Load(path, allowEnvironmentVariables: ReferenceEquals(fileAccess, FileAccessOptions.Any))`. The
   configuration file's content is untrusted, so `${VAR}` references in its `root`, `input` and `output` are
   refused (see *ConfigFile Design*) whenever a file-access mode other than `any` is in effect. `ReadFileAccess`
   returns exactly the `Any` instance for no options and for `--file-access any`, and a different instance for
   `roots`, `no-symlinks`, `roots,no-symlinks` and `--allow-root` (which implies `roots`), so this is the precise
   test for "anything other than `any`", with no second parse of the mode. The paths typed on the command line
   (`--config`, `--root`, `--input`, `--output`, `--log`, `--results`) are trusted and are expanded in every mode;
   only the file is checked. The file is checked even when `--root` is given. The load also resolves its `root`
   key as text only.
6. Select the effective root: `--root`, else the configuration file's `RootDirectory`; and its text
   before normalization: `--root`, else the configuration file's `RootText`.
7. Build the jobs (private `BuildJobs`). When the configuration file has tables, `--input` or
   `--output` throws `ArgumentException` naming the file; otherwise
   `TableJob.FromConfigFile(config, command line, --root)` makes each table
   `TableJob.Create(index, inputs, output, base, [command line, job, config defaults], baseText)`,
   where `base` is `--root`, else the configuration `root`, else the configuration file's directory, and `baseText`
   is the root's text (or the configuration file's directory) chosen the same way. A
   column-width error from `TableJob.Create` is re-thrown with the `Config file '{path}': `
   prefix. Without tables, when `--input` was given, one command-line job
   `TableJob.Create(null, inputs, output, base, [command line, config defaults], baseText, rootFromConfig)`
   is created, where `baseText` is the root's text (or the working directory) and `rootFromConfig`
   is `true` when no `--root` was given and the configuration file has a `root` key; the job's
   relative paths are then judged by the file-access policy (see *TableJob Design*), whereas with
   `--root`, without a `root` key or without a configuration file the job stays trusted.
   The base directory comes from the private `SelectBaseDirectory(root, originDefault)`, which
   returns the root when set and otherwise the origin default (the configuration file's
   directory for table jobs, the working directory for the command-line job).
8. Open the log file if `--log` was supplied. `OpenLogFile` first calls `PathHelpers.CreateParentDirectory`, so a
   log file in a folder that does not exist yet can be written.

- *Parameters*: `string[] args` — command-line arguments to parse.
- *Returns*: `Context` — a fully initialized instance.
- *Preconditions*: None.
- *Postconditions*: Returns a fully initialized `Context`; all parsed properties are set; every
  job has been created and validated; log file is open if `--log` was specified.

Throws `ArgumentException` when an argument is unknown, invalid, repeated or missing its value,
when `--input`/`--output` is combined with configuration tables, or when a column-width count does
not match the table. Throws `InvalidOperationException` when the `--root` directory is invalid or
missing, the `--root` or `--config` path is malformed (reported by `PathResolver` as
`Invalid --root option '...': ...` or `Invalid config file path '...': ...`), the configuration
file is invalid, or the folder of the log file cannot be created or the file cannot be opened
(`Failed to open log file '{path}': {detail}`).

Argument errors are created without a parameter name, so their messages are exactly the text shown
to the user, with no `(Parameter 'args')` suffix. A value option (for example `--log`, `--output`,
or `--section`) never takes one of the tool's own option names as its value: the private
`GetRequiredStringArgument` checks the next token against the exact list of known options
(`KnownOptions`) and reports it as a missing value (`{option} requires {description}`), so
`--log --silent` is an error rather than a log file named `--silent`. Any other value, including
one that starts with `-`, is accepted.

**ParseColumnWidths** (private, in `ArgumentParser`): splits the `--column-widths` value on `,`,
trims each item, and parses it with `NumberStyles.None` and the invariant culture, which rejects
signs, decimal points and blanks. Each value must be greater than 0, and there must be 2 or 3
values; otherwise it throws `ArgumentException("--column-widths requires 2 or 3 comma-separated
positive integers (e.g. 25,75)")`. The count is checked against the table shape later, in
`TableJob.Create`.

**WriteLine**: Writes `message` to `Console.Out` (unless `Silent` is `true`) and to `_logWriter`
(if open).

- *Parameters*: `string message` — text line to write.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Message written to console output and/or log file.

**WriteError**: Sets `_hasErrors = true`, writes `message` to `Console.Error` in red (unless
`Silent`), and to `_logWriter` (if open).

- *Parameters*: `string message` — error message to write.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_hasErrors` is `true`; `ExitCode` will return `1`; message written to stderr
  and log.

**WriteWarning**: Writes `message` to `Console.Error` in yellow (unless `Silent`), and to `_logWriter` (if open),
without touching `_hasErrors`.

- *Parameters*: `string message` — warning to write.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `ExitCode` is unchanged; message written to stderr (never stdout, so it cannot mix into Markdown)
  and log.

**Dispose**: Disposes `_logWriter` and sets it to `null`.

- *Parameters*: N/A — parameterless.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: `_logWriter` is disposed and set to `null`.

The following flags are accepted by `Create`: `--version` (`-v`) → `Version`; `--help` (`-h`,
`-?`) → `Help`; `--silent` → `Silent`; `--validate` → `Validate`; `--log <file>` → log channel
(default disabled); `--results <file>` / `--result <file>` → `ResultsFile`; `--depth <n>` →
`HeadingDepth` (default 1); `--input <pattern>` (`-i`) → `InputPatterns` (repeatable);
`--output <file>` (`-o`) → `OutputFile`; `--format <table|bullets>` (`-f`) → `Format` (default
`Bullets`); `--section <heading>` (`-s`) → `SectionHeading`; `--term-header <text>` →
`TermHeader` (default `"Term"`); `--def-header <text>` / `--definition-header <text>` →
`DefinitionHeader` (default `"Definition"`); `--sort <file|alpha>` → `SortBy` (default
`FileOrder`); `--kind <terms|deprecated>` → `Kind` (invalid value throws `ArgumentException`);
`--use-header <text>` → `UseHeader`; `--where-header <text>` → `WhereHeader`;
`--column-widths <w1,w2[,w3]>` → `ColumnWidths`; `--config <file>` → `ConfigFilePath` (once
only); `--root <dir>` → `RootDirectory` (once only, non-empty); `--file-access <mode>` → the mode
of `FileAccess` (the last occurrence wins, as in CanvasNet); `--allow-root <dir>` → an allowed
folder of `FileAccess` (repeatable).

**ReadFileAccess** (internal static, `Context.FileAccess.cs`, ported from CanvasNet's
`RenderCommand.FileAccess.cs`): builds the `FileAccessOptions` from the last `--file-access` value, the
`--allow-root` values, the inputs whose folders join the default roots (the configuration file), and
the working directory. `--allow-root` alone implies `roots`; an explicit mode is parsed first
(`ParseFileAccessMode`), so a bad value is reported as such. `--allow-root` with `any` or
`no-symlinks` throws `ArgumentException` naming the conflict and how to fix it. Without `roots` the
result is `FileAccessOptions.Any` or `FileAccessOptions.NoSymlinks`. With `roots`, the folders are
the `--allow-root` values (each resolved against the working directory by `ResolveRoot`, which
throws `ArgumentException` for a folder that does not exist), or else `DefaultRoots`; the result is
`FileAccessOptions.Roots(folders, noSymlinks)`, which builds `UnderRoots(folders)`, combined with `NoSymlinks` for
`roots,no-symlinks`. The messages and hints are
CanvasNet's, joined into one `ArgumentException` message (`"{message} {hint}"`) because DictionaryMark
reports usage errors as `ArgumentException`.

**ParseFileAccessMode** (internal static): splits on `,`, trims and lower-cases each token; `any`
alone is neither rule; otherwise every token must be `roots` or `no-symlinks`, each at most once,
in either order. Anything else throws `ArgumentException("'{text}' is not a value of
--file-access. Use any (the default), roots, no-symlinks, or roots,no-symlinks.")`.

**DefaultRoots** (internal static): the working directory first, then the folder of each input that
is not the working directory or inside it (`IsSameOrUnder`, a lexical comparison under the platform's
case rule), without duplicates. An input whose path cannot be read is skipped.

- Construction errors: `Create` throws `ArgumentException` when an argument is unrecognized,
  invalid, repeated or missing its required value, when `--input`/`--output` is combined with
  configuration tables, when a column-width count does not match the table, or when the
  file-access options are invalid; throws
  `InvalidOperationException` when the `--root` directory is invalid or missing, the configuration
  file is invalid, or the log file cannot be opened. `Program.Main` is expected to catch both
  types. All of these stop the run before any job runs.
- Runtime errors: `WriteError` does not throw; it records the error message and sets
  `_hasErrors = true` so that `ExitCode` returns 1. No exception is raised at the point of the
  error.

#### Dependencies

- **OutputFormat** — Dictionary subsystem enum; type of the parsed `--format` flag value.
- **SortOrder** — Dictionary subsystem enum; type of the parsed `--sort` flag value.
- **InputKind** — Dictionary subsystem enum; type of the parsed `--kind` flag value.
- **ConfigFile** — library unit; loads the configuration file given by `--config`.
- **TableJob** and **FormattingSettings** — library unit and supporting type; the generation jobs and
  the formatting precedence layers.
- **PathResolver** — library Utilities unit; resolves `--config` and `--root`.
- **FileAccessOptions** — library Files unit (FileAccessPolicy); the file access built from `--file-access` and
  `--allow-root`.
- **PathHelpers** — Utilities unit; `CreateParentDirectory` creates the folder of the log file.

#### Callers

- **Program.Main** — creates `Context` via `Context.Create(args)` once per invocation and passes
  it to `Program.Run`.
- **Validation** — creates additional short-lived `Context` instances (with `--silent`) during
  each self-test.
- **DictionaryGenerator.Generate** and **Validation.Run** — receive `Context` as a parameter and
  call its methods throughout execution.
