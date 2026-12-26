# DictionaryMarkCore

![DictionaryMarkCore Structure](DictionaryMarkCoreView.svg)

DictionaryMarkCore is the `DemaConsulting.DictionaryMark.Core` .NET library. It owns all dictionary logic: it loads and
validates YAML dictionary files (approved terms and deprecated terms), detects terms that two files define differently,
formats the entries as Markdown bullet lists or tables, and runs whole generation jobs, optionally from a YAML
configuration file, with every file access decided through DemaConsulting.FileScope scope options that confine what an
untrusted configuration may read and write. It exposes this through a documented public API, returns results and errors
as data, and never writes to the console. It also carries help cards that describe these formats and behaviors for a
host application to show. The `dictionarymark` tool (the DictionaryMark system) is a thin front end over this API.

## Architecture

DictionaryMarkCore is organized into three subsystems, each in its own namespace under `DemaConsulting.DictionaryMark`
(the root namespace of the assembly, so the moved units kept their namespaces), and one unit directly under the system:

**Dictionary Subsystem** (`.Dictionary`) contains `YamlDictionaryLoader`, `ConflictDetector`, `MarkdownFormatter`,
`DictionaryGenerator` and the internal `JobFileAccess`, the data types `DictionaryEntry`, `DeprecatedEntry`,
`MarkdownOptions`, `OutputFormat`, `InputKind` and `SortOrder`, the result types `GenerationResult`, `JobResult`,
`GenerationError` and `GenerationErrorKind`, and `DictionaryFormatException`. The data, result and error types are
modeled as supporting data types of the subsystem and described in *Dictionary Design*. `DictionaryGenerator` is the
main entry point: it runs jobs and combines the other units for each job; `JobFileAccess` lists, reads and writes the
files of one job through FileScope scopes.

**Configuration Subsystem** (`.Configuration`) contains `ConfigFile`, which loads and validates a YAML configuration
file, and `TableJob`, one resolved generation job with its effective formatting and trust model, with the supporting
records `ConfigTable` and `FormattingSettings`. It describes what to generate.

**Paths Subsystem** (`.Paths`) contains `PathResolver`, which expands `${NAME}` references in user-written paths and
resolves them against a base directory, validating them with FileScope's `FsPath.Resolve`.

**DictionaryMarkHelp Unit** (namespace `DemaConsulting.DictionaryMark`, the root namespace) provides the help cards of
the library, embedded in the assembly from `src/DemaConsulting.DictionaryMark.Core/Help/`, as a DemaConsulting.HelpCards
source and catalog. The cards describe the formats and behaviors in library terms and carry no command-line text; a host
imports the source and adds its own text with overlays. It uses no other unit of the library.

The decision which local files a job may read and write is made by the runtime OTS item DemaConsulting.FileScope (see
*FileScope*): the caller passes `ScopeOptions` (link mode and roots), and `JobFileAccess` creates the scopes of each
job from them.

Collaboration: a caller builds `TableJob` instances (with `TableJob.ForInputs`, or with `ConfigFile.Load` followed by
`TableJob.FromConfigFile`) and chooses its `ScopeOptions`; `DictionaryGenerator.Generate` then runs each job,
resolving, reading and writing its files through `JobFileAccess` (which expands the paths with the Paths subsystem
and decides them through FileScope), loading, checking and formatting the entries with the other Dictionary units, and
returning a `GenerationResult`.

Dependencies between the subsystems, as recorded unit by unit in the SysML2 model:

- **Dictionary and Configuration use each other, through different units.** In Dictionary, `DictionaryGenerator`
  uses Configuration's `TableJob` (the job it runs). In Configuration, `TableJob` uses Dictionary's `MarkdownOptions`
  (the effective options it builds), and `ConfigFile` and `TableJob` use the Dictionary enums `OutputFormat`,
  `SortOrder` and `InputKind` (the values of the formatting keys; the supporting record `FormattingSettings` holds
  them). No unit-level dependency cycle exists: the Dictionary formatting types use no Configuration unit, and
  `DictionaryGenerator` is used by no Configuration unit. Subsystems are containers without code, so the two-way use is
  a grouping of units, not a cycle.
- **Dictionary uses Paths**: `JobFileAccess` uses `PathResolver` (expansion, resolution and sort order).
- **Configuration uses Paths**: `ConfigFile` uses `PathResolver`.
- **Paths uses no other subsystem.** It is used by Configuration and Dictionary.
- **Every subsystem uses FileScope**: `DictionaryGenerator` and `JobFileAccess` (Dictionary) for the scopes of each job,
  `YamlDictionaryLoader` and `ConfigFile` for reading a file the caller names through a trusted scope, and
  `PathResolver` for `FsPath.Resolve`.

Public versus internal: the public surface is the set of types listed under *External Interfaces*. Everything else is
internal: `JobFileAccess`, the internal members `PathResolver.Combine`, `PathResolver.IsInvalidPathException` and
`PathResolver.SortPaths`, and the `DictionaryGenerator.Redact` helpers. The result-type constructors are internal, so
only the library creates results. The library grants `InternalsVisibleTo` only to its own test project
(`DemaConsulting.DictionaryMark.Core.Tests`); the DictionaryMark tool and its tests use the public API alone.

## External Interfaces

DictionaryMarkCore exposes one external interface, its public .NET API, and consumes three kinds of input: the
dictionary files, the configuration file, and the file system and process environment.

**Public .NET API**: The types of the four public namespaces, which use FileScope's `ScopeOptions` as a parameter
type and HelpCards' `HelpSource`, `HelpCatalog` and `HelpCatalogBuilder` in the help-card members.

- *Type*: In-process .NET public API (assembly `DemaConsulting.DictionaryMark.Core`, targets `net10.0` and
  `net11.0`)
- *Role*: Provider
- *Contract*, by namespace:
  - `DemaConsulting.DictionaryMark`: `DictionaryMarkHelp` (`SourceName`, `RootIds`, `PurposeTags`, `Source`,
    `Catalog`, `Configure`), the embedded help cards of the library.
  - `DemaConsulting.DictionaryMark.Configuration`: `ConfigFile` (`Load(path, allowEnvironmentVariables = true)`,
    `FilePath`, `BaseDirectory`, `RootDirectory`, `RootText`, `Defaults`, `Tables`); `ConfigTable` (record `Index`,
    `Inputs`, `Output`, `Settings`); `FormattingSettings` (record with ten nullable formatting members, `Empty`,
    `Over`); `TableJob` (`ForInputs`, `FromConfigFile`, `Create` with `baseDirectoryText` and `baseIsConfigRoot`;
    `Index`, `InputPatterns`, `OutputFile`, `BaseDirectory`, `Label`, `Options`; trust-model members
    `BaseDirectoryText`, `RelativePathsJudged`, `HasJudgedPaths`, `IsJudged`).
  - `DemaConsulting.DictionaryMark.Dictionary`: `DictionaryGenerator` (`Generate(IReadOnlyList<TableJob>,
    ScopeOptions)`, `GenerateJob(TableJob, ScopeOptions)`); `GenerationResult` (`Jobs`, `Errors`,
    `AllErrors`, `Succeeded`, `ReducedGuarantees`); `JobResult` (`Job`, `Markdown`, `OutputWritten`, `Errors`,
    `Succeeded`, `ReducedGuarantees`);
    `GenerationError` (`Kind`, `Message`, `JobLabel`, `ToString()`); `GenerationErrorKind`;
    `DictionaryFormatException` (`FilePath`); `YamlDictionaryLoader` (`Load`, `LoadDeprecated`, path and bytes
    overloads); `ConflictDetector` (`Detect`); `MarkdownFormatter` (`Format`, `FormatDeprecated`);
    `DictionaryEntry`, `DeprecatedEntry`, `MarkdownOptions`, `InputKind`, `OutputFormat`, `SortOrder`.
  - `DemaConsulting.DictionaryMark.Paths`: `PathResolver` (`ResolvePath`, `ResolveDirectory`,
    `ResolveExistingDirectory`, `ExpandEnvironmentVariables`, `ContainsEnvironmentReference`).
  - From the public dependency `DemaConsulting.FileScope`: `ScopeOptions` (with `BaseDirectory`, `LinkMode`, `Roots`,
    `AllowHardLinks`, `AcceptReducedGuarantees`, `ReadOnly`, `Durability`) and `LinkMode` (`Follow`, `Within`,
    `Block`), the input that decides every judged path of a job.
- *Constraints*: Every public member carries XML documentation (summary, remarks, parameters, return value,
  exceptions, thread safety and side effects); the build fails when a public member lacks it, because the project sets
  `GenerateDocumentationFile` and `TreatWarningsAsErrors`, so the missing-documentation warning CS1591 is an error
  (ApiMark's `ApiMarkEnforceDocs` is configured as well). See the *Error model* below for what throws and what is
  returned.

**API reference**: The generated, gradually disclosed Markdown reference of the public API.

- *Type*: Markdown files (build output)
- *Role*: Provider
- *Contract*: ApiMark generates `api.md` (index), one page per namespace and one page per type and member from the
  XML documentation into `src/DemaConsulting.DictionaryMark.Core/generated/api/` after each build. The landing text of
  `api.md` is `src/DemaConsulting.DictionaryMark.Core/api-overview.md` (purpose, the main scenarios as compiling
  snippets, the error model, side effects and thread safety); the namespace descriptions come from
  `src/DemaConsulting.DictionaryMark.Core/api-namespaces/*.md`. No internal type appears in it.
- *Constraints*: The output folder is git-ignored and regenerated on every build; packing ships it in the `api/`
  folder of the library's NuGet package. See *ApiMark* for the integration.

**Error model** (part of the public API contract):

- *Throws* (a call that cannot start, or a problem the caller must fix before any job runs): `ArgumentNullException` and
  `ArgumentException` for invalid arguments or settings (for example a column-width count that does not match the table
  shape, a column width of zero or less, a null job, or a `ConfigTable` built with an index below 1, no inputs, a blank
  input or output, or no settings); `InvalidOperationException` from `ConfigFile.Load` (every problem of the
  configuration file, including YAML syntax errors, with a message that starts with `Config file '{path}': `) and from
  `PathResolver` (every problem of a path the user wrote); `DictionaryFormatException` (a `FormatException`) from
  `YamlDictionaryLoader` for any content problem of a dictionary file, with the parser's exception as the inner
  exception for a YAML syntax error; and `IOException` or `UnauthorizedAccessException` when a file that the caller
  names directly cannot be read by the loader.
- *Returned as data* (a problem of a job's files): `DictionaryGenerator` never throws for a missing, unreadable,
  invalid or denied input, a conflict, or an output that cannot be written. Each is a `GenerationError` with a
  `GenerationErrorKind`; one failing job never stops the others, and a failed job writes no output file. No
  YamlDotNet exception and no FileScope message or exception crosses the result API.
- Messages are complete English sentences meant for users. A message about a judged path names the path as written,
  never the absolute host path.

**Dictionary files**: YAML files of approved or deprecated terms.

- *Type*: File input (YAML, UTF-8 unless a byte order mark names another encoding)
- *Role*: Consumer
- *Contract*: A mapping of term to a definition string or an object with `definition`, `pos`, `variants` (one string or
  a list of strings) and `visible` (approved terms), or of term to an object with `use` and optional `where` (deprecated
  terms); see *YamlDictionaryLoader Design*.
- *Constraints*: A judged input file is accepted up to 16 MiB; at most one byte more is read to prove that a longer
  file is too large. A trusted input file is read whole.

**Configuration file**: A YAML file of formatting defaults, an optional `root` key and optional table jobs.

- *Type*: File input (YAML, UTF-8)
- *Role*: Consumer
- *Contract*: see *ConfigFile Design* for the full schema. A key whose value is text (`root`, `input`, `output`,
  `section` and the header keys) accepts any YAML scalar and reads it as its text exactly as written, so `2024` and
  `true` are the texts `2024` and `true`.
- *Constraints*: Unknown or misplaced keys are errors. Its content is treated as untrusted.

**File system and environment**: The library reads input files, lists glob folders, creates output folders and
writes output files atomically, all through FileScope scopes, and reads environment variables referenced by
`${NAME}`. It never changes the current directory or the environment.

## Dependencies

- **YamlDotNet**: used for YAML parsing in `YamlDictionaryLoader` and `ConfigFile`; its `YamlException` is wrapped
  (in `DictionaryFormatException` for dictionary files and in `InvalidOperationException` for configuration files)
  and never escapes the library — see *YamlDotNet*
- **DemaConsulting.FileScope**: a **public** dependency, because `DictionaryGenerator` takes its `ScopeOptions`; used
  for every file access of the table jobs in `JobFileAccess` (scopes, glob listing, reads and atomic writes), for
  reading a named file in `YamlDictionaryLoader` and `ConfigFile` (`Scope.Trusted`), for path validation in
  `PathResolver` (`FsPath.Resolve`) and for the host letter-case rule (`PathIdentity`) — see *FileScope*
- **DemaConsulting.HelpCards**: a **public** dependency, because `DictionaryMarkHelp` exposes its `HelpSource`,
  `HelpCatalog` and `HelpCatalogBuilder`; its build targets embed the help cards in the assembly, and
  `DictionaryMarkHelp` reads, validates and composes them through it — see *DemaConsulting.HelpCards*

All three are runtime OTS items that ship with the library; a consumer of the library receives them transitively and
references FileScope and HelpCards types directly. The SysML2 model records the DictionaryMark system as the only
user of the DictionaryMarkCore system (a dependency from `DictionaryMarkSystem`); the library itself depends on no
other local system.

## Risk Control Measures

N/A — DictionaryMarkCore is a development library with no patient-safety or safety-critical risk classification. No
software-item segregation is required by the applicable risk framework.

The library has these security measures, which a caller relies on when it runs configuration files from an untrusted
source:

- **Judged paths go through the caller's scope options**: every path of a configuration-table job, and every relative
  path that a configuration `root` key moves, is decided by a FileScope scope built from the `ScopeOptions` the caller
  passes to `DictionaryGenerator`. In the contained link modes (`LinkMode.Within` and `LinkMode.Block`) an input must
  lie under a root, a link may only lead to a root (`Within`) or is never followed below a root (`Block`), and a file
  with more than one hard link, a file or root on a file system not known to be local, another mounted file system
  inside a root and a Windows 8.3 short name in the written path are refused. The decision is made on the opened
  handle, and the loader parses exactly the bytes of the file that was approved; a judged literal input is opened
  through the scope without being looked up first, so a denied file's existence is not revealed. The roots are the
  caller's (relative roots are taken from the caller's base folder), never the configuration `root` key, so a
  configuration file cannot move its own allowed folders.
- **Never list in every mode**: empty paths, control characters, device paths, network paths (UNC and `//host`), a
  colon other than a Windows drive (alternate data streams, drive-relative and URL-like paths) and reserved Windows
  device names are refused for every judged pattern and output in every link mode, including the follow mode, before
  any folder is listed or anything is created, so no host or device is contacted. In the follow mode a judged input
  opened on a network share, or a judged output whose existing folder is on one, is refused too (`JobFileAccess`).
- **Bounded and atomic file access**: a judged input above 16 MiB is refused; outputs are written atomically (a
  temporary file renamed over the output), so a link or hard link at the output path is replaced and never written
  through, and a reader never sees a partial file.
- **Fail-closed options**: the library never enables `AllowHardLinks` or `AcceptReducedGuarantees` itself, and options
  that cannot be applied (a missing or non-local root, a platform without race-safe operations) fail the job with a
  `FileAccessDenied` error that names no folder. When the caller accepts reduced guarantees, each job that ran with
  them reports it (`JobResult.ReducedGuarantees`, `GenerationResult.ReducedGuarantees`), so the caller can warn.
- **`${VAR}` refusal decided by the caller**: `ConfigFile.Load(path, allowEnvironmentVariables: false)` refuses a
  `${VAR}` reference in the file's `root`, table `input` or table `output` before anything is expanded, read or created,
  with a message that names the file and the key `root` for the top-level root (which belongs to no table), or the file,
  the table and the key for a table `input` or `output`, but neither the name nor the value of the variable nor whether
  it is defined. The library cannot know how far the caller trusts the file, so the caller decides (the DictionaryMark
  tool refuses whenever its link mode is not `LinkMode.Follow`); the message names no option of any caller.
  `PathResolver.ContainsEnvironmentReference` lets a caller apply the same rule to its own untrusted text.
- **Written-path messages**: a message about a judged path shows the path as written (a glob match relative to the
  job's base directory), never the absolute host path, so a message shown to the author of the file does not reveal
  the layout of the machine. Messages about trusted paths keep their full paths.
- **No console output**: the library never writes to the console, so a host decides what is shown to whom; results
  and errors are returned as data (`GenerationResult`).

Known limits: a judged wildcard pattern lists folder and file names under the folders the scope allows before each
match is opened, and a refused entry is named relative to the job's base folder; in the follow mode only the never
list and the network rule apply, so links and hard links are followed; and a judged input is limited to 16 MiB.

## Data Flow

1. The caller loads an optional configuration file with `ConfigFile.Load`, choosing whether `${VAR}` references in its
   paths may be expanded; the file's `root` key is resolved as text only.
2. The caller builds the jobs: `TableJob.FromConfigFile(config, overrides, rootDirectory)` for the tables of the file,
   or `TableJob.ForInputs` / `TableJob.Create` for its own paths. Each job carries its effective formatting (caller
   overrides, then table keys, then configuration defaults, then built-in defaults), its base directory and its trust
   model.
3. The caller chooses its `ScopeOptions` (link mode and roots) and calls `DictionaryGenerator.Generate(jobs, options)`.
4. For each job, in order, the generator checks the judged patterns against the never list, opens the job's scopes
   (`JobFileAccess`: a trusted scope and, for a job with judged paths, a scope from the caller's options with the job's
   base folder), resolves the input patterns (literal paths as text, wildcard patterns listed through the scope), and
   reads each file through the scope that serves it.
5. `YamlDictionaryLoader` parses each file into entries; `ConflictDetector` checks the job's entries; any problem stops
   the job and is recorded as a `GenerationError`.
6. `MarkdownFormatter` renders the entries with the job's options. The Markdown is returned in the `JobResult`; when
   the job has an output file, a judged output is checked against the never list first, and the file is written
   atomically through the scope, with missing folders created.
7. After the last job, a run-level `JobsFailed` summary is added when any configuration-table job failed; it counts
   configuration-table jobs only (`{failed table jobs} of {table jobs} table jobs failed.`), never a caller-built job.
   The caller receives the `GenerationResult` and decides how to show it.

Base directory for relative input patterns and output paths of a job built by `FromConfigFile`: the `rootDirectory`
argument, else the configuration `root` key, else the configuration file's folder. For a job built by `ForInputs` or
`Create`: the base directory the caller gives.

## Design Constraints

- **Target frameworks**: `net10.0` and `net11.0`; the public surface is identical on both. The library is published as
  its own NuGet package (`DemaConsulting.DictionaryMark.Core`), which CI packs before the tool package, and is also
  shipped inside the DictionaryMark tool package, because a dotnet tool package carries every assembly it runs.
- **Platform**: runs on Windows, Linux and macOS, each a platform requirement of the library
  (`DictionaryMarkCore-Platform-Windows`, `-Ubuntu` and `-MacOS`) verified by the test results of the CI build on that
  operating system, on .NET 10 and .NET 11 (`-DotNet10`, `-DotNet11`); the operating-system calls are FileScope's, so
  the library has no native code of its own. The contained link modes need FileScope's race-safe platform support
  (Windows, and Linux and macOS on x64 and Arm64). Paths are compared by the host rule (`PathIdentity`): ignoring
  letter case on Windows and macOS and exactly elsewhere, so two input files that differ only in letter case are both
  read on Linux.
- **Thread safety**: all entry points are static and stateless; `ConfigFile`, `ConfigTable`, `FormattingSettings`,
  `TableJob`, `MarkdownOptions`, the entry types and the result types are immutable, and so is FileScope's
  `ScopeOptions`, so everything may be used from several threads. Concurrent jobs that write the same output file
  race (the last rename wins); avoiding that is the caller's responsibility.
- **No console**: the library never writes to `Console.Out` or `Console.Error`.
- **Current directory and environment**: the library never changes the current directory or the environment. It
  uses the current directory only where the documentation says so: a relative path given to `ConfigFile.Load`, to
  the loader or to `PathResolver` as a base directory, and a relative base directory of a job. It reads environment
  variables only to expand `${NAME}` references.
- **PathResolver exceptions**: every problem with a path a user wrote is one exception type,
  `InvalidOperationException`, with stable message formats, so a caller handles all of them the same way.
- **Input size**: no enforced limit on the number of files or entries; a judged input file is accepted up to 16 MiB
  (at most one extra byte is read to detect a longer file).
- **Output**: formatted Markdown is buffered in memory and written atomically with FileScope's `TryWriteAllText` (UTF-8
  without byte order mark; a temporary file next to the output is renamed over it); missing parent folders of an
  output file are created.
- **API documentation**: every public member must be documented (CS1591 is an error under `GenerateDocumentationFile`
  and `TreatWarningsAsErrors`; ApiMark `EnforceDocs=Public` with error severity is configured as well), and the
  snippets in `api-overview.md` must keep compiling when the API changes.
