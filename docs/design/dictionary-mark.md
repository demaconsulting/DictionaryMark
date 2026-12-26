# DictionaryMark

![System Structure](DictionaryMarkView.svg)

DictionaryMark is a .NET command-line application (the `dictionarymark` .NET tool, package
`DemaConsulting.DictionaryMark`) that reads YAML dictionary files containing term entries (plain
definitions or rich entries) and deprecated-term entries, and produces formatted Markdown output as
bullet lists or tables. It is a thin front end over the public API of the DictionaryMarkCore library,
which owns all dictionary logic: the tool parses the command line, builds the table jobs and the
file-access scope options of a run with that API, and prints the returned results.

## Architecture

DictionaryMark is organized into three subsystems and one top-level Program unit, and depends on the
DictionaryMarkCore dependency system.

**Program** is the entry point and execution orchestrator. It first offers the arguments to
`HelpCommand`, which answers the `help` command. Otherwise it creates a `Context` from the
command-line arguments, dispatches to version display, help display, self-validation, or
Dictionary generation based on the parsed flags, and returns the exit code. For generation it calls
the library's `DictionaryGenerator.Generate(context.Jobs, context.FileAccess)` and prints the returned
`GenerationResult` through `Context`.

**Cli Subsystem** contains `Context`, which handles all command-line argument parsing, builds the
file-access scope options (DemaConsulting.FileScope `ScopeOptions`) and the generation jobs of a run with the
public DictionaryMarkCore API (`ConfigFile`, `TableJob` and `PathResolver`), owns the console and log output
channels (`WriteLine` and `WriteError`), and carries the path of the results file (`ResultsFile`);
and `HelpCommand`, which answers the built-in `help` command from embedded help cards: the tool's own topics and
overlays, which import the library help cards of DictionaryMarkCore's `DictionaryMarkHelp`.

**SelfTest Subsystem** contains `Validation`, which runs in-process self-tests when the user
invokes the tool with `--validate` and serializes the results file named by `--results` (TRX or
JUnit XML).

**Utilities Subsystem** contains `PathHelpers` and `TemporaryDirectory`, providing the tool's
path-safety, output-folder and temporary-folder services consumed by the Cli and SelfTest subsystems.

**DictionaryMarkCore** (the `DemaConsulting.DictionaryMark.Core` library) is a *dependency system*: a
separate software system in this repository that the tool references by project and ships inside the tool
package, but does not contain. It is not a subsystem of DictionaryMark. It has its own Dictionary,
Configuration and Paths subsystems, its own requirements, design, verification and review sets (see
*DictionaryMarkCore Design*). The tool uses only its public API; the library grants no access to its
internals to the tool.

## External Interfaces

DictionaryMark exposes three external interfaces: its command-line argument list, the built-in
`help` command, and the optional YAML configuration file named by `--config`.

**Command-Line Interface**: The tool is invoked from a terminal with flags that control input
selection, output formatting, and operational mode.

- *Type*: Command-line interface
- *Role*: Provider
- *Contract*: Accepts the following flags: `-v`/`--version` (version query), `-?`/`-h`/`--help`
  (help display), `--silent` (suppress output), `--validate` (self-validation), `--log <file>`
  (write log), `-i`/`--input <pattern>` (input file pattern, repeatable), `-o`/`--output <file>`
  (output file), `-f`/`--format <bullets|table>` (output format), `-s`/`--section <text>`
  (section heading), `--term-header <text>` (term column header),
  `--def-header`/`--definition-header <text>` (definition column header),
  `--sort <file|alpha>` (sort order), `--depth <n>` (heading depth),
  `--kind <terms|deprecated>` (input kind), `--use-header <text>` (deprecated-table "use instead"
  column header), `--where-header <text>` (deprecated-table "where used" column header),
  `--column-widths <w1,w2[,w3]>` (relative table column widths), `--config <file>` (configuration
  file), `--root <dir>` (base directory for relative input and output paths),
  `--file-access <any|roots|no-symlinks|roots,no-symlinks>` (which files configuration tables, and relative
  `--input`/`--output` paths a configuration `root` key moves, may read and write;
  the last occurrence wins), `--allow-root <dir>` (an allowed folder, repeatable; alone it implies `roots`, and it
  may be combined with `roots`, `no-symlinks` or `roots,no-symlinks`), `--accept-reduced-guarantees` (lets a
  contained mode use file systems not known to be local, with a warning per affected table job),
  and `--results`/`--result <file>` (results file). Returns exit code 0 on
  success, 1 on error.
- *Constraints*: Relative input patterns and output paths are resolved against the root
  directory when one is given, and otherwise against the working directory at invocation time.
  `..` segments are supported before the first wildcard. The wildcards are `*`, `**`, `?` and `[...]`, matched
  ignoring letter case. Missing output directories are created, and Markdown outputs are written atomically.
  Dictionary and configuration files are read as UTF-8 unless a byte order mark names another
  encoding; Markdown output, log and results files are written as UTF-8 without a byte order mark.
  `${VAR}` references are expanded in the `--config`, `--root`, `--input` and `--output` values;
  `--log` and `--results` paths are used as typed. Input errors are strict: a missing file, an empty
  glob match, an undefined `${VAR}` reference, an entry without a definition, or an invalid
  `--kind` value is reported as an error and produces no output. The missing folder of an output, `--log`, or
  `--results` file is created before the file is written. The `help` command is accepted as the first argument (see
  *Help Command*).
- *Error reporting and `--silent`/`--log`*: argument and configuration errors, and a log file
  that cannot be opened, are found while the `Context` is being created, before `--silent` and
  `--log` take effect, so they are always printed to stderr and never logged. Every error found
  after that (a job that fails, a results file that cannot be written) is reported through
  `Context.WriteError`: `--silent` hides it from the console, `--log` records it, and the exit
  code is 1 either way. An expected failure that escapes to `Program.Main` is printed to stderr
  as `Error: {message}` like an argument error. A value option never takes another option of the
  tool as its value, so `--log --silent` is a missing-value error.

**Help Command**: Built-in help, answered from the help cards embedded in the tool assembly and the library help
cards they import from DictionaryMarkCore.

- *Type*: CLI
- *Role*: Provider (the tool answers the `help` command from the shell)
- *Contract*: `dictionarymark help` prints the topic index and `dictionarymark help <topic>` prints
  a topic card with its examples; HelpCards adds `--example`, `--search`, and `--json`. Returns exit
  code 0 for success, 2 for a wrong help argument or an unknown topic, and 70 for a defective card
  catalog.
- *Constraints*: `help` must be the first argument. It is answered before the options are parsed,
  so `--silent` and `--log` do not apply and no banner is printed.

**Configuration File**: A YAML file that supplies formatting defaults, an optional root
directory, and optional table jobs.

- *Type*: File input (YAML, UTF-8 unless a byte order mark names another encoding)
- *Role*: Consumer
- *Contract*: A mapping with optional top-level formatting keys (`format`, `section`, `depth`,
  `sort`, `term-header`, `def-header`/`definition-header`, `kind`, `use-header`, `where-header`,
  `column-widths`), an optional `root` key, and an optional `tables` sequence of jobs, each with a
  required `input` (string or sequence), a required `output`, and optional formatting keys. See
  *ConfigFile Design* for the full schema.
- *Constraints*: Unknown or misplaced keys are errors. Relative paths in the file resolve against
  the root directory when one is given, and otherwise against the file's directory. When the file
  defines tables, `--input` and `--output` are rejected. The table inputs (every glob match) and outputs are judged
  by the file-access scope options of the run; the `root` key never widens the allowed folders.

## Dependencies

- **DictionaryMarkCore**: the `DemaConsulting.DictionaryMark.Core` library, a dependency system in
  this repository (project reference, shipped in the tool package); `Program` runs the jobs with
  `DictionaryGenerator`, and `Context` builds them with `ConfigFile`, `TableJob`, `FormattingSettings` and
  `PathResolver` — see *DictionaryMarkCore Design*
- **DemaConsulting.FileScope**: received transitively through DictionaryMarkCore, whose public API takes its
  `ScopeOptions`; `Context` builds the run's `ScopeOptions` from `--file-access`, `--allow-root` and
  `--accept-reduced-guarantees` and validates them with `Scope.Create` — see *FileScope*
- **DemaConsulting.TestResults**: used for structured test-result reporting in `Validation` —
  see *DemaConsulting.TestResults*
- **DemaConsulting.HelpCards**: used for loading, validating, and serving the built-in help cards
  in `HelpCommand`, which imports the library cards of `DictionaryMarkHelp` and extends them with overlays — see
  *DemaConsulting.HelpCards*

YamlDotNet is used only inside DictionaryMarkCore. The tool has no direct package reference to
YamlDotNet or FileScope and receives both transitively through the library; both ship in the tool
package, which keeps their SBOM license conclusions (MIT).

The tool needs no external services: no network service, database or other running process.

**Requirements that cross the system boundary.** By user decision, a DictionaryMark system requirement
may list the `DictionaryMarkCore-System-*` requirements of the capability it reuses as children. These
links record traceable reuse of library capability; they do not make DictionaryMarkCore part of the tool.
The two systems keep separate responsibilities:

- Every DictionaryMark requirement is verified by tool-level tests of its own (`DictionaryMark_*`
  integration tests, or `CliSubsystem_*`, `Context_*`, `Program_*` and the other tool tests at the lower
  levels). No tool requirement relies only on DictionaryMarkCore tests.
- The `DictionaryMarkCore-System-*` children are designed, verified and reviewed in the DictionaryMarkCore
  sets (see *DictionaryMarkCore Design* and *DictionaryMarkCore Verification Design*). A reviewer of a
  DictionaryMark set checks that the tool requirement is met by the tool's own tests; the Core children are
  satisfied by the Core tests and judged in the Core sets.

## Risk Control Measures

N/A — DictionaryMark is a development tool with no patient-safety or safety-critical risk
classification. No software-item segregation is required by the applicable risk framework.

The system has two security boundaries:

- **Path-traversal prevention for the tool's own files**: caller-supplied file paths are validated by
  `PathHelpers.SafePathCombine` before any file-system operation combines a base directory with an untrusted
  relative path (Utilities subsystem).
- **File-access confinement for configuration files**: the trust boundary is the command line. Every command-line
  option (including `--file-access`, `--allow-root`, `--root` and the `--config` path) is trusted, and reading the
  configuration file is never judged; the content of the configuration file may come from an untrusted source. The
  tool makes the two decisions that the DictionaryMarkCore library leaves to its caller, and the library enforces
  them (see *DictionaryMarkCore Design*, Risk Control Measures):
  - **The scope options**: `Context` builds one `ScopeOptions` per run from `--file-access` and `--allow-root` before
    any input is read (`any`, the default, is `LinkMode.Follow` without roots; `roots`, and `--allow-root` alone, is
    `LinkMode.Within`; `no-symlinks` and `roots,no-symlinks` are `LinkMode.Block`), with the `--allow-root` folders or
    the default roots (the working directory, and the configuration file's folder when it is outside it) as roots, and
    passes it to `DictionaryGenerator.Generate`. A contained scope is created once from the options and released, so a
    missing, network or non-local allowed folder and a platform without race-safe support are usage errors before any
    input is read. The library judges every path of a configuration-table job, and every relative `--input` pattern or
    `--output` path that the configuration file's `root` key moves (no `--root` given, the file has a `root` key and no
    tables), with those options. The contained modes also refuse hard-linked files and files on a file system not known
    to be local. Absolute command-line paths, every command-line `--input` and `--output` path when `--root` is given or
    when the file has no `root` key, and `--config`, `--log` and `--results` stay trusted; the paths of configuration
    tables are judged in every case, also when `--root` supplies their base directory. The `root:` key is resolved as
    text only and never widens the allowed folders. Network, device and alternate-data-stream paths, control characters
    and non-regular files are refused under every mode, including the default `any`. The trusted paths go through
    FileScope's trusted scope, which makes no locality checks, so they work on a container's overlay file system and a
    WSL `/mnt` drive under every mode. `--accept-reduced-guarantees` sets `AcceptReducedGuarantees` on the contained
    scope options, so the judged paths may use file systems not known to be local; `Program` then writes a `Warning:`
    line to the error output for each table job that reports `JobResult.ReducedGuarantees`, and the exit code reflects
    errors only. Another mounted file system inside an allowed folder stays refused; its mounted folder must be allowed
    itself.
  - **Whether `${VAR}` is allowed in the configuration file**: `Context` loads the file with
    `ConfigFile.Load(path, allowEnvironmentVariables: fileAccess.LinkMode == LinkMode.Follow)`, so under every mode
    except `any` (`roots`, `no-symlinks`, `roots,no-symlinks`, and `--allow-root`, which implies `roots`) a
    `${VAR}` reference in the file's `root`, table `input` or table `output` is refused before anything is expanded,
    read or created, with an error that names the file and the key (and the table job for a table key) and that
    reveals neither the name nor the
    value of the variable nor whether it is defined. The `--config`, `--root`, `--input` and `--output` values typed
    on the command line keep expanding `${VAR}` in every mode, and the default and `any` modes are unchanged.

  A message about a judged path shows the path as written, never the absolute host path. A denial by the file-access
  mode fails only its table job with `file-access-denied`; any other refusal (a never-list path, a non-regular file,
  an input over 16 MiB) fails only its table job with the ordinary read or write error. Outputs are written atomically,
  so a link or hard link at an output path is replaced and never written through. The known limits are those of the
  library: a judged wildcard pattern lists folder and file names under the allowed folders before each match is
  opened; in the default `any` mode links and hard links are followed; and a judged input is limited to 16 MiB.

## Data Flow

1. The user invokes the tool; `Program.Main` first offers the arguments to `HelpCommand.TryRun`.
   When the first argument is `help`, it builds the card catalog, writes the topic index or the
   topic card to the console, and the tool exits with its exit code. Otherwise it returns at once
   without building the catalog, and the following steps apply.
2. `Program.Main` creates a `Context` from the command-line arguments. `Context` resolves `--root`
   and `--config` with the library's `PathResolver`, builds the file-access scope options from `--file-access`
   and `--allow-root`, loads the `--config` file (if any) with `ConfigFile.Load`, and builds the
   generation jobs: one per configuration table with `TableJob.FromConfigFile`, or one command-line
   job for `--input` with `TableJob.Create`. Each job carries its effective formatting (command line,
   then job, then configuration defaults, then built-in defaults) and its base directory (see the
   precedence below). When no `--root` is given and the configuration file has a `root` key, the
   command-line job is created with its relative paths judged by the scope options. Any validation failure stops the
   run here with exit code 1. An expected failure that escapes to `Program.Main` (an argument,
   operation, file-system or bad-data exception) is written to stderr as `Error: {message}` and causes
   exit code 1; any other exception is written as `Unexpected error: {message}` and re-thrown.
3. If `--validate` is present, `Validation.Run` executes in-process self-tests and the tool exits.
   `context.HeadingDepth` controls the Markdown heading level of the validation report header.
4. Otherwise, when there are jobs, `Program` calls `DictionaryGenerator.Generate(context.Jobs, context.FileAccess)`. The
   library runs every job in turn, continuing after a failed job: it resolves the input patterns, reads each file
   through a FileScope scope (a judged file through the scope of the run's options), loads the YAML entries, checks the
   job's entries for conflicts, formats the Markdown with the job's options, and, for a job with an output file, checks
   a judged output path against the never list and writes the file atomically, creating missing parent folders (see
   *DictionaryMarkCore Design*). It returns a `GenerationResult` and writes nothing to the console.
5. `Program` reports the result in job order: for each job it writes every error with
   `context.WriteError(error.ToString())` (`Error: {message}`, or `Error: table job {n} ('{output}'): {message}`
   for a configuration job), and, for a successful job without an output file, its Markdown with
   `context.WriteLine`. The run-level errors follow (no jobs, or `{failed} of {total} table jobs failed.`
   when any configuration job failed). The output is byte-identical to the output of the tool before the
   library existed.
6. Without jobs, `Program` writes the usage hint `No input files specified. Use --input (-i) to specify input YAML
   files.` and `Run with --help for usage information.`, and exits with code 0.

Base directory for relative input patterns and output paths:

| Path origin | 1st | 2nd | 3rd (default) |
| :--- | :--- | :--- | :--- |
| Configuration table job `input` / `output` | `--root` | config `root` | configuration file directory |
| Command-line `--input` / `--output` | `--root` | config `root` | working directory |
| `--config`, `--log`, `--results` | not rooted | not rooted | working directory |

## Design Constraints

- **Platform**: runs on any OS supported by the .NET SDK (Windows, Linux, macOS); the
  operating-system calls of the file-access checks are FileScope's. The contained file-access modes need
  FileScope's race-safe platform support (Windows, and Linux and macOS on x64 and Arm64); elsewhere they are a usage
  error and `--file-access any` still works.
- **Target frameworks**: net10.0, net11.0 (`RollForward=LatestMajor`); distributed as a .NET global
  tool (`PackAsTool`) that bundles the DictionaryMarkCore library.
- **Library boundary**: the tool uses only the public API of DictionaryMarkCore; all dictionary logic
  lives in the library, and the library writes nothing to the console, so every line the tool prints
  is written by `Context`.
- **Input size**: no enforced limit on the number of YAML files or entries; a judged input file is
  read up to 16 MiB.
- **Output size**: no enforced limit; formatted output is buffered in memory before writing.
- **Encoding**: dictionary and configuration files are read as UTF-8 unless a byte order mark names
  another encoding (the library reads the bytes through FileScope and decodes them as `File.ReadAllText` does);
  Markdown output files (FileScope's atomic `TryWriteAllText`), the log file (`Context`'s `StreamWriter`)
  and the results file (`Validation`'s `File.WriteAllText`) are written as UTF-8 without a byte order mark.
- **Output folders**: a missing folder of a Markdown output file is created by the library (through FileScope's
  atomic write); the log file and the results file are passed to
  `PathHelpers.CreateParentDirectory` before they are written. A folder that cannot be created is
  reported as an error with exit code 1 in every case.
- **Exit-code contract**: exit code 0 means no errors recorded; exit code 1 means at least one
  error was written via `context.WriteError`. The `help` command has its own exit codes; see
  *Help Command*.
