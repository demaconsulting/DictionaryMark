# DictionaryMark Core

DictionaryMark Core is the .NET library `DemaConsulting.DictionaryMark.Core`. It holds the dictionary generation of
DictionaryMark so that a .NET program can do in-process what the `dictionarymark` tool does: load YAML dictionary and
deprecated-terms files, merge them and detect conflicts, format Markdown bullet lists and tables, and run the table
jobs of a configuration file. The tool is built on its public API.

## Architecture

DictionaryMark Core is organized into three subsystems and three top-level units.

![DictionaryMark Core Structure](DictionaryMarkCoreView.svg)

**ConfigFile** loads and validates a YAML configuration file: formatting defaults, the optional `root` key, and the
optional table jobs.

**TableJob** is one resolved generation job (inputs, output, base directory and effective Markdown options);
`TableJob.FromConfigFile` makes one job per table of a configuration file.

**FormattingSettings** is one precedence layer of formatting settings (command line, configuration table or
configuration defaults) that `TableJob` merges; it is described with *TableJob* because it has no behavior of its own
beyond the merge.

**Dictionary Subsystem** contains `YamlDictionaryLoader`, `ConflictDetector`, `MarkdownFormatter`,
`DictionaryGenerator`, and supporting data-model types. It reads YAML files, detects term conflicts, renders Markdown
output, and runs table jobs, returning their results.

**Files Subsystem** contains `FileReferenceResolver`, `FileAccessPolicy` (with the public `FileAccessOptions`), and
`RealPath`, adapted from CanvasNet. It decides which local files the tables of a configuration file may read and
write, reads the input files it allows from the handle it judged, and checks every output path before anything is
written.

**Utilities Subsystem** contains `GlobMatcher` and `PathResolver`, providing glob file matching and path resolution.

## External Interfaces

**Public API**: the types a calling program uses.

- *Type*: In-process .NET public API (NuGet package `DemaConsulting.DictionaryMark.Core`)
- *Role*: Provider
- *Contract*:
  - `YamlDictionaryLoader.Load(path)` and `LoadDeprecated(path)` load a dictionary or deprecated-terms file.
  - `ConflictDetector.Detect(entries, deprecated)` returns the conflicts of merged entries.
  - `MarkdownFormatter.Format(entries, options)` and `FormatDeprecated(entries, options)` format them with
    `MarkdownOptions` (`OutputFormat`, `SortOrder`, `InputKind`, headers, heading depth, column widths).
  - `ConfigFile.Load(path, allowEnvironmentVariables)` loads a configuration file.
  - `TableJob.Create(...)` and `TableJob.FromConfigFile(config, overrides, rootDirectory)` build jobs with
    `FormattingSettings` layers.
  - `DictionaryGenerator.Generate(jobs, fileAccess, configFilePath, jobCompleted)` runs the jobs and returns a
    `GenerationResult` of `JobResult` values.
  - `FileAccessOptions.Any`, `NoSymlinks` and `Roots(allowedRoots, noSymlinks)` choose the file access.
  - `PathResolver.ResolvePath` and `ResolveExistingDirectory` resolve paths in the configuration-file syntax.
- *Constraints*: The library writes nothing to the console. The errors of generation jobs are returned in the results,
  with the text the tool prints after `Error: `, and as structured `GenerationProblem` records next to them
  (`JobResult.Problems`, `GenerationResult.Problems`): a stable code from `GenerationProblemCodes`, a severity, the
  message, the files (both files of a conflict), and where it applies the line, the column and the term. Invalid
  arguments, configuration files and dictionary files passed to the other members are reported with the exceptions
  documented on each member (`ArgumentException`, `InvalidOperationException`, `IOException`,
  `UnauthorizedAccessException`, `YamlException`). Messages name the tool's command-line options where they apply.
  Everything else (the file-access policy and resolver, real-path handling, glob matching) is internal.

## Dependencies

- **SharpYaml**: used for YAML parsing in `YamlDictionaryLoader` and `ConfigFile`; `DictionaryGenerator` reports its
  `YamlException` as a job error — see *SharpYaml*
- **Microsoft.Extensions.FileSystemGlobbing**: used for glob-pattern file matching in `GlobMatcher` — see
  *FileSystemGlobbing*

## Risk Control Measures

N/A — DictionaryMark Core is a development library with no patient-safety or safety-critical risk classification.

The security boundary of the library is the file-access confinement of configuration files, described in the
*DictionaryMark* system design: the content of a configuration file is untrusted, and everything its tables name
reaches the disk only through the Files subsystem, judged by the `FileAccessOptions` the caller chooses. The caller
takes the place of the tool's command line: the `FileAccessOptions`, the `rootDirectory` and `overrides` of
`FromConfigFile`, the `configFilePath`, and the `allowEnvironmentVariables` flag of `ConfigFile.Load` are trusted.

## Data Flow

1. The caller loads a configuration file with `ConfigFile.Load`, or builds jobs with `TableJob.Create`.
2. `TableJob.FromConfigFile` turns each table into a `TableJob` with its effective formatting and base directory.
3. `DictionaryGenerator.Generate` runs every job in turn, continuing after a failed job; for each job it resolves the
   inputs, loads them (judged files through the Files subsystem), detects conflicts, formats the Markdown, and writes
   the output file. Each `JobResult` is passed to the caller's callback as the job finishes.
4. The caller reads the `GenerationResult`: the Markdown or the problems of each job (`Errors` as text, `Problems` as
   records, with the warnings found while a job ran, also those of a job that then failed), and the problems of the run.

Programs that only format glossaries call `YamlDictionaryLoader`, `ConflictDetector` and `MarkdownFormatter`
directly.

## Design Constraints

- **Platform**: runs on any OS supported by the .NET SDK (Windows, Linux, macOS).
- **Target frameworks**: net10.0, net11.0; distributed as a NuGet library package, and bundled in the tool package.
- **Encoding**: all file I/O uses UTF-8 without BOM.
- **Thread safety**: the public types are immutable or stateless; one `FileAccessOptions` instance may be shared by
  every job of a run.
