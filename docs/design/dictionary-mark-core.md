# DictionaryMarkCore

![DictionaryMarkCore Structure](DictionaryMarkCoreView.svg)

DictionaryMarkCore is the `DemaConsulting.DictionaryMark.Core` .NET library. It owns all dictionary logic: it loads
and validates YAML dictionary files (approved terms and deprecated terms), detects terms that two files define
differently, formats the entries as Markdown bullet lists or tables, and runs whole generation jobs, optionally from
a YAML configuration file, under a file-access policy that confines what an untrusted configuration may read and
write. It exposes this through a documented public API, returns results and errors as data, and never writes to the
console. The `dictionarymark` tool (the DictionaryMark system) is a thin front end over this API.

## Architecture

DictionaryMarkCore is organized into four subsystems, each in its own namespace under `DemaConsulting.DictionaryMark`
(the root namespace of the assembly, so the moved units kept their namespaces):

**Dictionary Subsystem** (`.Dictionary`) contains `YamlDictionaryLoader`, `ConflictDetector`, `MarkdownFormatter`
and `DictionaryGenerator`, the data types `DictionaryEntry`, `DeprecatedEntry`, `MarkdownOptions`, `OutputFormat`,
`InputKind` and `SortOrder`, the result types `GenerationResult`, `JobResult`, `GenerationError` and
`GenerationErrorKind`, and `DictionaryFormatException`. The data, result and error types are modeled as supporting
data types of the subsystem and described in *Dictionary Design*. `DictionaryGenerator` is the main entry point: it
runs jobs and combines the other three units for each job.

**Configuration Subsystem** (`.Configuration`) contains `ConfigFile`, which loads and validates a YAML configuration
file, and `TableJob`, one resolved generation job with its effective formatting and trust model, with the supporting
records `ConfigTable` and `FormattingSettings`. It describes what to generate.

**Files Subsystem** (`.Files`) contains `FileAccessPolicy`, `FileReferenceResolver` and `RealPath`, adapted from
CanvasNet. It decides which local files the judged paths of a job may read and write, reads the input files it allows
from the handle it judged, and checks every judged output path before anything is written.

**Paths Subsystem** (`.Paths`) contains `PathResolver`, which resolves user-written paths with `${NAME}` expansion,
and `GlobMatcher`, which resolves glob patterns to files.

Collaboration: a caller builds `TableJob` instances (with `TableJob.ForInputs`, or with `ConfigFile.Load` followed by
`TableJob.FromConfigFile`) and chooses a `FileAccessPolicy`; `DictionaryGenerator.Generate` then runs each job,
resolving its patterns through the Paths subsystem, reading its judged files through the Files subsystem, loading,
checking and formatting the entries with the other Dictionary units, and returning a `GenerationResult`.

Dependencies between the subsystems, as recorded unit by unit in the SysML2 model:

- **Dictionary and Configuration use each other, through different units.** In Dictionary, `DictionaryGenerator`
  uses Configuration's `TableJob` (the job it runs). In Configuration, `TableJob` uses Dictionary's `MarkdownOptions`
  (the effective options it builds), and `ConfigFile` and `TableJob` use the Dictionary enums `OutputFormat`,
  `SortOrder` and `InputKind` (the values of the formatting keys; the supporting record `FormattingSettings` holds
  them). No unit-level dependency cycle exists: the Dictionary formatting types use no Configuration unit, and
  `DictionaryGenerator` is used by no Configuration unit. Subsystems are containers without code, so the two-way use is
  a grouping of units, not a cycle.
- **Dictionary uses Files and Paths**: `DictionaryGenerator` uses `FileAccessPolicy` and `FileReferenceResolver`
  (Files) and `PathResolver` and `GlobMatcher` (Paths).
- **Configuration uses Paths**: `ConfigFile` uses `PathResolver`.
- **Files and Paths use no other subsystem.** Paths is used by Configuration and Dictionary, and Files by Dictionary.
  Inside Paths, `GlobMatcher` uses `PathResolver`.

Public versus internal: the public surface is the set of types listed under *External Interfaces*. Everything else is
internal: `GlobMatcher`, the internal members `PathResolver.Combine`, `PathResolver.IsInvalidPathException`,
`PathResolver.PathComparer` and `PathResolver.SortPaths`, the test-seam overload
`DictionaryGenerator.GenerateJob(job, fileAccess, hooks)`,
`FileReferenceResolver` with its options, result and exception (`FileReferenceException`,
`FileReferenceFailureKind`), `FileAccessRequest`, `FileAccessDecision`, `RealPath`, `NativeMethods`, `FileOpenHooks`,
and the internal members of `FileAccessPolicy` (including `Check`). The result-type constructors are internal, so only
the library creates results. The library grants `InternalsVisibleTo` only to its own test project
(`DemaConsulting.DictionaryMark.Core.Tests`); the DictionaryMark tool and its tests use the public API alone.

## External Interfaces

DictionaryMarkCore exposes one external interface, its public .NET API, and consumes three kinds of input: the
dictionary files, the configuration file, and the file system and process environment.

**Public .NET API**: The types of the four public namespaces.

- *Type*: In-process .NET public API (assembly `DemaConsulting.DictionaryMark.Core`, targets `net10.0` and
  `net11.0`)
- *Role*: Provider
- *Contract*, by namespace:
  - `DemaConsulting.DictionaryMark.Configuration`: `ConfigFile` (`Load(path, allowEnvironmentVariables = true)`,
    `FilePath`, `BaseDirectory`, `RootDirectory`, `RootText`, `Defaults`, `Tables`); `ConfigTable` (record `Index`,
    `Inputs`, `Output`, `Settings`); `FormattingSettings` (record with ten nullable formatting members, `Empty`,
    `Over`); `TableJob` (`ForInputs`, `FromConfigFile`, `Create` with `baseDirectoryText`, `baseIsConfigRoot` and
    `configDirectory`; `Index`, `InputPatterns`, `OutputFile`, `BaseDirectory`, `ConfigDirectory`, `Label`,
    `Options`; trust-model members `BaseDirectoryText`, `RelativePathsJudged`, `HasJudgedPaths`, `IsJudged`).
  - `DemaConsulting.DictionaryMark.Dictionary`: `DictionaryGenerator` (`Generate(IReadOnlyList<TableJob>,
    FileAccessPolicy)`, `GenerateJob(TableJob, FileAccessPolicy)`); `GenerationResult` (`Jobs`, `Errors`,
    `AllErrors`, `Succeeded`); `JobResult` (`Job`, `Markdown`, `OutputWritten`, `Errors`, `Succeeded`);
    `GenerationError` (`Kind`, `Message`, `JobLabel`, `ToString()`); `GenerationErrorKind`;
    `DictionaryFormatException` (`FilePath`); `YamlDictionaryLoader` (`Load`, `LoadDeprecated`, path and bytes
    overloads); `ConflictDetector` (`Detect`); `MarkdownFormatter` (`Format`, `FormatDeprecated`);
    `DictionaryEntry`, `DeprecatedEntry`, `MarkdownOptions`, `InputKind`, `OutputFormat`, `SortOrder`.
  - `DemaConsulting.DictionaryMark.Files`: `FileAccessPolicy` (`AllowAll`, `NoSymlinks`, `UnderRoots` with
    `params string[]` and `IEnumerable<string>` overloads, `Combine`, `Name`, `ToString()`).
  - `DemaConsulting.DictionaryMark.Paths`: `PathResolver` (`ResolvePath`, `ResolveDirectory`,
    `ResolveExistingDirectory`, `ExpandEnvironmentVariables`, `ContainsEnvironmentReference`).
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
  YamlDotNet or Files exception type crosses the public API.
- Messages are complete English sentences meant for users. A message about a judged path names the path as written,
  never the absolute host path.

**Dictionary files**: YAML files of approved or deprecated terms.

- *Type*: File input (YAML, UTF-8 unless a byte order mark names another encoding)
- *Role*: Consumer
- *Contract*: A mapping of term to a definition string or an object with `definition`, `pos`, `variants` (one string or
  a list of strings) and `visible` (approved terms), or of term to an object with `use` and optional `where` (deprecated
  terms); see *YamlDictionaryLoader Design*.
- *Constraints*: A judged input file is accepted up to 16 MiB; at most one byte more is read to prove that a longer
  file is too large.

**Configuration file**: A YAML file of formatting defaults, an optional `root` key and optional table jobs.

- *Type*: File input (YAML, UTF-8)
- *Role*: Consumer
- *Contract*: see *ConfigFile Design* for the full schema. A key whose value is text (`root`, `input`, `output`,
  `section` and the header keys) accepts any YAML scalar and reads it as its text exactly as written, so `2024` and
  `true` are the texts `2024` and `true`.
- *Constraints*: Unknown or misplaced keys are errors. Its content is treated as untrusted.

**File system and environment**: The library reads input files, lists glob folders, creates output folders and
writes output files, and reads environment variables referenced by `${NAME}`. It never changes the current directory
or the environment.

## Dependencies

- **YamlDotNet**: used for YAML parsing in `YamlDictionaryLoader` and `ConfigFile`; its `YamlException` is wrapped
  (in `DictionaryFormatException` for dictionary files and in `InvalidOperationException` for configuration files)
  and never escapes the library — see *YamlDotNet*
- **Microsoft.Extensions.FileSystemGlobbing**: used for glob-pattern file matching in `GlobMatcher` — see
  *FileSystemGlobbing*

Both are runtime OTS items that ship with the library. The SysML2 model records the DictionaryMark system as the only
user of the DictionaryMarkCore system (a dependency from `DictionaryMarkSystem`); the library itself depends on no
other local system.

## Risk Control Measures

N/A — DictionaryMarkCore is a development library with no patient-safety or safety-critical risk classification. No
software-item segregation is required by the applicable risk framework.

The library has these security measures, which a caller relies on when it runs configuration files from an untrusted
source:

- **Judged paths go through the policy**: every path of a configuration-table job, and every relative path that a
  configuration `root` key moves, is judged by the `FileAccessPolicy` the caller passes to `DictionaryGenerator`. An
  input is judged after the file was opened and before any byte is read, on the real path of the open handle, and the
  loader parses exactly the bytes that were approved; an output is judged before any folder or file is created. A
  judged literal input is handed to the policy without being looked up first. The trusted origin of the checks is the
  configuration file's folder (`TableJob.ConfigDirectory`), never the `root` key. Network, device and
  alternate-data-stream paths, control characters and non-regular files are refused under every policy, including
  `AllowAll`, and each judged pattern is checked against this never list before any folder is listed (Files
  subsystem).
- **Closed policy**: `FileAccessPolicy` has a `private protected` constructor and an internal `Check`, so a caller can
  only use and combine the reviewed built-in policies; it cannot inject a policy that weakens the never list or the
  fail-closed handling.
- **`${VAR}` refusal decided by the caller**: `ConfigFile.Load(path, allowEnvironmentVariables: false)` refuses a
  `${VAR}` reference in the file's `root`, table `input` or table `output` before anything is expanded, read or created,
  with a message that names the file and the key `root` for the top-level root (which belongs to no table), or the file,
  the table and the key for a table `input` or `output`, but neither the name nor the value of the variable nor whether
  it is defined. The library cannot know how far the caller trusts the file, so the caller decides (the DictionaryMark
  tool refuses whenever its policy is not `AllowAll`); the message names no option of any caller.
  `PathResolver.ContainsEnvironmentReference` lets a caller apply the same rule to its own untrusted text.
- **Written-path messages**: a message about a judged path shows the path as written (a glob match relative to the
  job's base directory), never the absolute host path, so a message shown to the author of the file does not reveal
  the layout of the machine. Messages about trusted paths keep their full paths.
- **No console output**: the library never writes to the console, so a host decides what is shown to whom; results
  and errors are returned as data (`GenerationResult`).

Known limits: the write that follows the output check goes by name, so it is not free of races; glob matching of a
judged wildcard pattern under local folders enumerates folder and file names before each match is judged (the one
accepted access outside the resolver), so names outside the allowed folders can be learned, although no content is
read; a hard link cannot be told apart from its file; a judged input is limited to 16 MiB; and a root that does not
exist when the policy is created allows nothing.

## Data Flow

1. The caller loads an optional configuration file with `ConfigFile.Load`, choosing whether `${VAR}` references in its
   paths may be expanded; the file's `root` key is resolved as text only.
2. The caller builds the jobs: `TableJob.FromConfigFile(config, overrides, rootDirectory)` for the tables of the file,
   or `TableJob.ForInputs` / `TableJob.Create` for its own paths. Each job carries its effective formatting (caller
   overrides, then table keys, then configuration defaults, then built-in defaults), its base directory and its trust
   model.
3. The caller chooses a `FileAccessPolicy` and calls `DictionaryGenerator.Generate(jobs, policy)`.
4. For each job, in order, the generator checks the judged patterns against the never list, resolves the input
   patterns against the base directory (`PathResolver`, `GlobMatcher`), and reads each file: a judged file through a
   `FileReferenceResolver` that asks the policy, a trusted file by name.
5. `YamlDictionaryLoader` parses each file into entries; `ConflictDetector` checks the job's entries; any problem stops
   the job and is recorded as a `GenerationError`.
6. `MarkdownFormatter` renders the entries with the job's options. The Markdown is returned in the `JobResult`; when
   the job has an output file, a judged output is checked first, missing folders are created and the file is written.
7. After the last job, a run-level `JobsFailed` summary is added when any configuration-table job failed; it counts
   configuration-table jobs only (`{failed table jobs} of {table jobs} table jobs failed.`), never a caller-built job.
   The caller receives the `GenerationResult` and decides how to show it.

Base directory for relative input patterns and output paths of a job built by `FromConfigFile`: the `rootDirectory`
argument, else the configuration `root` key, else the configuration file's folder. For a job built by `ForInputs` or
`Create`: the base directory the caller gives.

## Design Constraints

- **Target frameworks**: `net10.0` and `net11.0`; the public surface is identical on both. The library is
  package-ready (`DemaConsulting.DictionaryMark.Core`) and is currently shipped inside the DictionaryMark tool package
  only.
- **Platform**: runs on Windows, Linux and macOS, each a platform requirement of the library
  (`DictionaryMarkCore-Platform-Windows`, `-Ubuntu` and `-MacOS`) verified by the test results of the CI build on that
  operating system, on .NET 10 and .NET 11 (`-DotNet10`, `-DotNet11`); the operating-system calls are isolated in the
  `RealPath` unit. Paths are compared by the host rule: ignoring letter case on Windows and macOS and exactly elsewhere,
  so two input files that differ only in letter case are both read on Linux.
- **Thread safety**: all entry points are static and stateless; `ConfigFile`, `ConfigTable`, `FormattingSettings`,
  `TableJob`, `MarkdownOptions`, `FileAccessPolicy`, the entry types and the result types are immutable, so
  everything may be used from several threads. Concurrent jobs that write the same output file conflict; avoiding that
  is the caller's responsibility.
- **No console**: the library never writes to `Console.Out` or `Console.Error`.
- **Current directory and environment**: the library never changes the current directory or the environment. It
  uses the current directory only where the documentation says so: a relative path given to `ConfigFile.Load`, to
  the loader or to `PathResolver` as a base directory, and a relative base directory of a job. It reads environment
  variables only to expand `${NAME}` references.
- **PathResolver exceptions**: every problem with a path a user wrote is one exception type,
  `InvalidOperationException`, with stable message formats, so a caller handles all of them the same way.
- **Input size**: no enforced limit on the number of files or entries; a judged input file is accepted up to 16 MiB
  (at most one extra byte is read to detect a longer file).
- **Output**: formatted Markdown is buffered in memory and written with `File.WriteAllText` (UTF-8 without byte order
  mark); missing parent folders of an output file are created by the generator.
- **API documentation**: every public member must be documented (CS1591 is an error under `GenerateDocumentationFile`
  and `TreatWarningsAsErrors`; ApiMark `EnforceDocs=Public` with error severity is configured as well), and the
  snippets in `api-overview.md` must keep compiling when the API changes.
