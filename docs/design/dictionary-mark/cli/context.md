### Context

![Cli Subsystem Structure](CliView.svg)

#### Purpose

`Context` is created once per tool invocation via the `Create` factory method. It parses the argument list using the
inner `ArgumentParser` helper, resolves the root directory, builds the file-access scope options of the run, loads the
configuration file, builds the generation jobs, opens any requested log file, and exposes the parsed flags as read-only
properties. Everything it builds for generation (the scope options, the configuration, the jobs) is built with the
public API of the DictionaryMarkCore library and the DemaConsulting.FileScope types that API takes; `Context` contains
no dictionary logic of its own. It owns the two output channels — console and log file — through `WriteLine` and
`WriteError`. It signals errors both at construction time (exceptions) and at runtime (via `_hasErrors` flag).

#### Data Model

**\_logWriter**: `StreamWriter?` — Log file writer; `null` when logging is disabled. Disposed by
`Dispose()`.

**\_hasErrors**: `bool` — Set to `true` on the first `WriteError` call; never reset. Invariant:
once `true`, remains `true` for the lifetime of the instance.

**Version**: `bool` — `true` when `-v` or `--version` was passed; default `false`.

**Help**: `bool` — `true` when `-?`, `-h`, or `--help` was passed; default `false`.

**Silent**: `bool` — `true` when `--silent` was passed; default `false`. When `true`, neither
`WriteLine` nor `WriteError` writes to the console.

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

**UsesConfigTables**: `bool` — `true` when `Jobs` come from the configuration file's `tables`. The library's
generator does not read it (it derives the same fact from `TableJob.Index`); it is kept for the tool's own checks and
tests.

**FileAccess**: `ScopeOptions` — The FileScope scope options that decide the inputs and outputs of
configuration-table jobs and the relative command-line paths a configuration `root` key moves, built
from `--file-access` and `--allow-root`; default `LinkMode.Follow` without roots, with the working
directory as base folder. Immutable; one value per run, shared by every job.

**ExitCode**: `int` — Computed property: returns `1` if `_hasErrors` is `true`, otherwise `0`.

#### Key Methods

**Create**: Factory method. The steps are, in order:

1. Delegate to the private `ArgumentParser` helper to parse `args`. Formatting options are
   recorded only when given, as the command-line `FormattingSettings` layer. A second `--config`
   or `--root` throws `ArgumentException`; so does an empty or whitespace `--root` value.
2. If `--root` was given, resolve it with the library's public `PathResolver.ResolveExistingDirectory` against the
   working directory (description `--root option`).
3. If `--config` was given, resolve it with the library's public `PathResolver.ResolvePath` against the working
   directory (never the root; description `config file path`).
4. Build the file-access scope options with `ReadFileAccess` (see below), with the configuration file as
   the only input whose folder joins the default roots. A mistake is reported here, before the
   configuration file or any input is read.
5. If `--config` was given, load it with
   `ConfigFile.Load(path, allowEnvironmentVariables: fileAccess.LinkMode == LinkMode.Follow)`. The
   configuration file's content is untrusted, so `${VAR}` references in its `root`, `input` and `output` are
   refused (see *ConfigFile Design*) whenever a file-access mode other than `any` is in effect. `ReadFileAccess`
   returns the follow mode only for no options and for `--file-access any`, and a contained mode for `roots`,
   `no-symlinks`, `roots,no-symlinks` and `--allow-root` (which implies `roots`), so this is the precise test for
   "anything other than `any`", with no second parse of the mode. The paths typed on the command line
   are trusted, and `${VAR}` references in `--config`, `--root`, `--input` and `--output` are expanded in every mode
   (by the `PathResolver` calls above and by the library's job resolution); `--log` and `--results` paths are used
   as typed, without expansion. Only the file's content is checked. The file is checked even when `--root` is given.
   The load also resolves its `root` key as text only.
6. Select the effective root: `--root`, else the configuration file's `RootDirectory`; and its text
   before normalization: `--root`, else the configuration file's `RootText`.
7. Build the jobs (private `BuildJobs`). When the configuration file has tables, `--input` or
   `--output` throws `ArgumentException` naming the file; otherwise the library's
   `TableJob.FromConfigFile(config, commandLine, commandLineRoot)` makes one job per table, with the
   command-line layer as the highest formatting layer and `--root` (when given) replacing the
   configuration file's `root` key and folder as the base directory; the library adds the
   `Config file '{path}': ` prefix to a column-width error. Without tables, when `--input` was given,
   one command-line job
   `TableJob.Create(null, inputs, output, base, layers, baseText, rootFromConfig)`
   is created, where `layers` is `[command line, config defaults]`, `baseText` is the root's text (or the working
   directory), and `rootFromConfig` is `true` when no `--root` was given and the configuration file has a `root` key;
   the job's relative paths are then judged by the file-access scope options (see *TableJob Design*), whereas
   with `--root`, without a `root` key or without a configuration file the job stays trusted.
   The base directory comes from the private `SelectBaseDirectory(root, originDefault)`, which
   returns the root when set and otherwise the working directory.
8. Open the log file if `--log` was supplied. `OpenLogFile` first calls `PathHelpers.CreateParentDirectory`, so a
   log file in a folder that does not exist yet can be written.

- *Parameters*: `string[] args` — command-line arguments to parse.
- *Returns*: `Context` — a fully initialized instance.
- *Preconditions*: None.
- *Postconditions*: Returns a fully initialized `Context`; all parsed properties are set; every
  job has been created and validated; log file is open if `--log` was specified.

The exceptions `Create` throws, and the order in which it checks for them, are described under *Error Handling*
below.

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

**WriteWarning**: Writes `message` (which carries its `Warning:` prefix) to `Console.Error` in yellow (unless `Silent`),
and to `_logWriter` (if open). `_hasErrors` stays reserved for errors (only `WriteError` sets it), because a warning
reports something that worked but deserves attention, such as file access that ran with reduced guarantees.

- *Parameters*: `string message` — warning line to write.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: message written to stderr (unless silent) and log; `ExitCode` continues to reflect errors only.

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
of `FileAccess` (the last occurrence wins); `--allow-root <dir>` → an allowed folder of `FileAccess`
(repeatable); `--accept-reduced-guarantees` → `AcceptReducedGuarantees` of `FileAccess` in a contained mode.

**ReadFileAccess** (internal static, `Context.FileAccess.cs`): builds the `ScopeOptions` of the run from the last
`--file-access` value, the `--allow-root` values, the inputs whose folders join the default roots (the configuration
file), the working directory and whether `--accept-reduced-guarantees` was given, following FileScope's command-line
contract. The base folder is always the full path
of the working directory. `--allow-root` alone implies `roots`; an explicit mode is parsed first
(`ParseFileAccessMode`), so a bad value is reported as such. `--allow-root` with `any` throws `ArgumentException`
naming the conflict and how to fix it (`The options --file-access any and --allow-root cannot be used together.
--allow-root confines references to the folders it names: drop --file-access any, or write --file-access roots.`).
`--accept-reduced-guarantees` without a contained mode throws `ArgumentException` too, because it would relax nothing
(`The option --accept-reduced-guarantees applies only to the contained file-access modes. Name the allowed folders with --allow-root, or choose --file-access roots or no-symlinks, or drop --accept-reduced-guarantees.`).
The modes map as follows:

| `--file-access` | `LinkMode` | Roots |
| :--- | :--- | :--- |
| `any` (default, also without options) | `Follow` | none |
| `roots`, or `--allow-root` alone | `Within` | the `--allow-root` folders, else `DefaultRoots` |
| `no-symlinks` | `Block` | the `--allow-root` folders, else `DefaultRoots` |
| `roots,no-symlinks` | `Block` | the `--allow-root` folders, else `DefaultRoots` |

So `no-symlinks` confines to the allowed folders too, and `--allow-root` with `no-symlinks` is accepted (the same as
`roots,no-symlinks`). Each `--allow-root` value is resolved against the working directory by `ResolveRoot`, which
refuses a network location from its text before anything is looked up
(`The folder '{x}' of --allow-root is a network location, and the contained file-access modes allow only folders on a local file system. Name a local folder, or use --file-access any.`)
and a value that is not an existing folder (`The folder '{x}' of --allow-root does not exist. ...`). For a contained
mode, `CheckScope` then creates a `Scope` from the options once and disposes it, so that every reason the options cannot
be used is a usage `ArgumentException` before any input is opened: a root on a file system not known to be local
(`PathAccessException` with `NetworkRefused`:
`The folder '{x}' {source} is not on a file system known to be local (for example a network share, a container's overlay file system, FAT or exFAT, HFS+, FUSE or a WSL /mnt drive), so --file-access {mode} cannot confine references to it. Place the files on a local folder, a bind-mounted volume or a tmpfs, accept reduced guarantees with --accept-reduced-guarantees, or use --file-access any.`,
where `{source}` is `of --allow-root` or
`(a default allowed folder: the working directory or the configuration file's folder)`), a platform without race-safe
operations (`PathException` with `Unsupported`:
`This platform lacks the race-safe file operations that --file-access {mode} needs. Accept reduced guarantees with --accept-reduced-guarantees, or use --file-access any.`),
and a root that does not exist (`PathException` with `NotFound`). In a contained mode `AcceptReducedGuarantees` is set
from `--accept-reduced-guarantees` before `CheckScope` runs, so with the option the first two cases are accepted and the
jobs report reduced guarantees instead; it relaxes only the judged paths of the table jobs, because command-line paths
go through a trusted scope. A mount crossing stays refused by FileScope even then. `AllowHardLinks` is never set, so the
contained modes refuse hard-linked files.

**ParseFileAccessMode** (internal static): splits on `,`, trims and lower-cases each token; `any`
alone is neither rule; otherwise every token must be `roots` or `no-symlinks`, each at most once,
in either order. Anything else throws `ArgumentException("'{text}' is not a value of
--file-access. Use any (the default), roots, no-symlinks, or roots,no-symlinks.")`.

**DefaultRoots** (internal static): the working directory first, then the folder of each input that
is not the working directory or inside it (FileScope's `FsPath.IsUnder`, a lexical comparison under the platform's
case rule), without duplicates. An input whose path cannot be read is skipped.

#### Error Handling

`Context` has two kinds of errors: construction errors, which `Create` throws before any job runs, and runtime
errors, which the caller reports through `WriteError` after the `Context` exists.

**Construction errors** are thrown by `Create` and are not handled locally; they propagate to `Program.Main`, which
writes them to stderr as `Error: {message}` and returns exit code 1. `Create` detects them in this order, and stops
at the first one:

1. **Argument errors** (`ArgumentException`), found by `ArgumentParser`: an unknown argument; a value option without
   its value; an invalid value (`--format`, `--sort`, `--kind`, `--depth`, `--column-widths`); a repeated `--config`
   or `--root`; or an empty `--root`.
2. **Root and configuration-path errors** (`InvalidOperationException`), found by `PathResolver`: a `--root` folder
   that is malformed or does not exist (`Invalid --root option '...': ...`), or a malformed `--config` path
   (`Invalid config file path '...': ...`).
3. **File-access option errors** (`ArgumentException`), found by `ReadFileAccess`: an unknown `--file-access` mode,
   `--allow-root` combined with `any`, `--accept-reduced-guarantees` without a contained mode, an `--allow-root` folder
   that does not exist or is a network location, and, without `--accept-reduced-guarantees`, an allowed folder that is
   not on a file system known to be local or a contained mode on a platform without race-safe file operations. They are
   found before the configuration file or any input is read.
4. **Configuration-file errors** (`InvalidOperationException`), found by `ConfigFile.Load`: a missing or unreadable
   file, invalid YAML, a wrongly structured file, an unknown, misplaced or invalid key, or a `${VAR}` reference that a
   contained mode refuses. The message names the file and the key, and the table job for a table key (see
   *ConfigFile Design*).
5. **Job errors** (`ArgumentException`), found by `BuildJobs` and `TableJob`: `--input` or `--output` combined with
   configuration tables (the message names the file), or a column-width count that does not match the table.
6. **Log-file errors** (`InvalidOperationException`), found by `OpenLogFile`: a log folder that cannot be created or
   a log file that cannot be opened (`Failed to open log file '{path}': {detail}`).

Argument errors are created without a parameter name, so their messages are exactly the text shown to the user, with
no `(Parameter 'args')` suffix. A value option (for example `--log`, `--output`, or `--section`) never takes one of
the tool's own option names as its value: the private `GetRequiredStringArgument` checks the next token against the
exact list of known options (`KnownOptions`) and reports it as a missing value (`{option} requires {description}`),
so `--log --silent` is an error rather than a log file named `--silent`. Any other value, including one that starts
with `-`, is accepted.

Because every construction error is thrown before `Create` returns, `--silent` and `--log` have not taken effect: a
construction error is always written to stderr, even with `--silent`, and is never written to the `--log` file.

**Runtime errors** are reported after construction. `WriteError` does not throw: it sets `_hasErrors = true`, so that
`ExitCode` returns 1, and writes the message to stderr (unless `Silent`) and to the log file (when one is open).
`WriteLine` and `WriteError` therefore honor `--silent` and `--log` for every error found after construction, such as
a failed job or a results file that cannot be written. No exception is raised at the point of the error.

#### Dependencies

All of the following DictionaryMarkCore members are public API; the tool has no access to the library's internals.

- **OutputFormat**, **SortOrder**, **InputKind** — DictionaryMarkCore Dictionary subsystem enums; types of the parsed
  `--format`, `--sort` and `--kind` flag values.
- **ConfigFile** — DictionaryMarkCore Configuration unit; loads the configuration file given by `--config`.
- **TableJob** and **FormattingSettings** — DictionaryMarkCore Configuration unit and supporting type; the generation
  jobs (`FromConfigFile`, `Create`) and the formatting precedence layers.
- **PathResolver** — DictionaryMarkCore Paths unit; the public `ResolvePath` and `ResolveExistingDirectory` resolve
  `--config` and `--root`.
- **FileScope** — runtime OTS item; `ScopeOptions` and `LinkMode` (the options built from `--file-access` and
  `--allow-root`), `Scope.Create` (their validation), `FsPath.IsUnder` and `FsPath.Classify` (default and network
  roots), and `PathException` and `PathAccessException` (see *FileScope*).
- **PathHelpers** — Utilities unit; `CreateParentDirectory` creates the folder of the log file.

#### Callers

- **Program.Main** — creates `Context` via `Context.Create(args)` once per invocation and passes
  it to `Program.Run`.
- **Program.Run** and **Validation.Run** — receive `Context` as a parameter and call its methods throughout
  execution; `Program` passes `Jobs` and `FileAccess` to the library's `DictionaryGenerator.Generate` and prints the
  result through `WriteLine` and `WriteError`.
- **Validation** — creates additional short-lived `Context` instances (with `--silent`) during
  each self-test.
