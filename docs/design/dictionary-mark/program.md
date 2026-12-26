## Program

![System Structure](DictionaryMarkView.svg)

### Purpose

`Program` provides the application entry point (`Main`) and the internal execution entry point
(`Run`). `Main` first offers the arguments to `HelpCommand`, which answers the `help` command;
otherwise it creates a `Context` from the CLI arguments, calls `Run`, and returns
`context.ExitCode`. Expected failures (see `IsExpectedError`) are caught in `Main` and mapped to
exit code 1 without a stack trace. `Program.Version` reads the
assembly informational version attribute, falling back to `AssemblyVersion` then `"0.0.0"`.

### Data Model

**Version**: `string` — Assembly informational version string; read from the
`AssemblyInformationalVersionAttribute`, falling back to `AssemblyVersionAttribute` then
`"0.0.0"`. Not cached; the assembly attributes are re-read on every access. Callers that need
the value more than once should store the result locally.

### Key Methods

**Main**: Application entry point. First calls `HelpCommand.Default.TryRun(args, out exitCode)`.
The `help` command is not an option, so `Context.Create` would reject it; when the help command
answers, `Main` returns its exit code (see *Help Command* in the system design). Otherwise `Main`
creates a `Context` from `args`, calls `Run(context)`, and returns `context.ExitCode`. Catches
any exception for which `IsExpectedError` returns true, writes `"Error: {message}"` to stderr,
and returns 1. Writes any other exception to stderr as `"Unexpected error: {message}"` and
re-throws it.

- *Parameters*: `string[] args` — command-line arguments passed by the .NET runtime.
- *Returns*: `int` — exit code (0 = success, 1 = error, or the exit code of the help command).
- *Preconditions*: None.
- *Postconditions*: Returns 0 when no errors were recorded; returns 1 when any error was recorded
  or an expected exception was caught.

**IsExpectedError**: Classifies an exception that reached `Main`.

- *Parameters*: `Exception ex` — the exception; not null.
- *Returns*: `bool` — true for `ArgumentException`, `InvalidOperationException`, `IOException`
  (and its subclasses, such as `FileNotFoundException`), `UnauthorizedAccessException`,
  `FormatException` and `InvalidDataException`; false otherwise.
- *Preconditions*: None.
- *Postconditions*: None; the method has no side effects.

The listed failures are caused by what the user supplied (arguments, files, or YAML data), so
they are reported as a plain error rather than as a defect. No YAML parser exception reaches the
tool: the tool does not use YamlDotNet at all, and the DictionaryMarkCore library reports a
malformed configuration file as an `InvalidOperationException` and a malformed dictionary file as a
generation error (`InvalidDictionary`) of its job. The tool has no network code, so no HTTP
exception applies.

**Run**: Internal execution entry point. Performs priority-ordered dispatch based on context flags.

- *Parameters*: `Context context` — fully initialized context providing parsed flags and output
  channels.
- *Returns*: `void`.
- *Preconditions*: `context` is non-null and fully initialized.
- *Postconditions*: Appropriate subsystem has been invoked; any errors are recorded in `context`.

Processing steps: (1) If `context.Version` → print version string only and return. (2) Print
banner (tool name + copyright). (3) If `context.Help` → print usage information and return.
(4) If `context.Validate` → call `Validation.Run(context)` and return. (5) Default → call
`RunToolLogic(context)`.

**PrintBanner** *(private)*: Writes the `DictionaryMark version {Version}` banner and copyright
notice to `context`.

- *Parameters*: `Context context` — output channel.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Banner written to context output.

**PrintHelp** *(private)*: Writes the short usage and options text to `context`, including the
usage line `dictionarymark help [topic]` and the dictionary generation options
`--column-widths LIST`, `--config FILE`, `--root DIR`, `--file-access MODE` and
`--allow-root DIR` and `--accept-reduced-guarantees`, and ends with `HelpCommand.Default.Footer`, the pointer to the
help command.
Each option has one line of 80 columns or less, with placeholders that match the help cards;
the detail (for example the file-access modes) is in the help topics.

- *Parameters*: `Context context` — output channel.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Usage text written to context output.

**RunToolLogic** *(private)*: If `context.Jobs` is non-empty (from `--input` patterns or
configuration-file tables), calls the library's `DictionaryGenerator.Generate(context.Jobs,
context.FileAccess)` (static method; no instance is created) and passes the returned
`GenerationResult` to `ReportGeneration`. Otherwise writes the two-line usage hint
`No input files specified. Use --input (-i) to specify input YAML files.` and
`Run with --help for usage information.` with `context.WriteLine`; the hint is not an error, so the exit code stays 0.

- *Parameters*: `Context context` — provides the jobs, the file-access scope options and the output channels.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Dictionary generation ran and its result was reported, or the hint was written to output.

**ReportGeneration** *(private)*: Writes the outcome of a generation run. The library returns the outcome of every job
as data, so the tool decides how a run is shown.

- *Parameters*: `Context context` — output channels; `GenerationResult result` — the outcome.
- *Returns*: `void`.
- *Preconditions*: Arguments are non-null.
- *Postconditions*: For each job in `result.Jobs`, in job order, when `job.ReducedGuarantees` is true the warning
  `ReducedGuaranteesWarning(job.Job.Label)` was written with `context.WriteWarning` (the exit code reflects errors
  only); then every error was written with `context.WriteError(error.ToString())` (`Error: {message}`, or
  `Error: {label}: {message}` for a configuration job), and, for a successful job without an output file, its Markdown
  was written with `context.WriteLine`; then every run-level error in `result.Errors` (no jobs, or the
  `{failed} of {total} table jobs failed.` summary) was written with `context.WriteError`. Any error sets the exit code
  to 1. Without reduced guarantees the order and text are byte-identical to the output of the tool before the dictionary
  logic moved into the library.

**ReducedGuaranteesWarning** *(internal static, pure)*: Builds the warning line for a job whose file access ran with
reduced guarantees: `Warning: {label}: file access ran with reduced guarantees (--accept-reduced-guarantees): a file or
folder it used is not on a file system known to be local, so a link or hard link changed there by another computer or
program may go unnoticed.`, without the `{label}: ` part for a job without a label. The `Warning:` prefix follows the
warning form of FileScope's command-line contract.

- *Parameters*: `string? label` — the job's `TableJob.Label`, or null.
- *Returns*: `string` — the warning line.
- *Preconditions*: None.
- *Postconditions*: None (pure).

### Error Handling

Two layers:

1. Expected errors — exceptions for which `IsExpectedError` returns true (argument, operation,
   file-system and bad-data exceptions), caught in `Main`, written to stderr as
   `"Error: {message}"`, mapped to exit code 1 (no stack trace).
2. Unexpected errors — Any other exception written to stderr then re-thrown so the .NET runtime
   can record it.

When the first argument is `help`, `HelpCommand` answers and its exit code is returned without
creating a `Context`.

`Run` itself does not throw for expected failures; self-validation errors are reported by
`Validation` via `context.WriteError`, and generation errors come back from the library as data in the
`GenerationResult`, which `ReportGeneration` writes via `context.WriteError`.

### Dependencies

- **HelpCommand** — CLI subsystem; answers the `help` command before the options are parsed, and
  supplies the footer that ends the usage text.
- **Context** — CLI subsystem; provides parsed flags, output channels, and exit code state.
- **Validation** — SelfTest subsystem; invoked when `--validate` is specified.
- **DictionaryGenerator**, **GenerationResult**, **JobResult** and **GenerationError** —
  DictionaryMarkCore Dictionary subsystem (public API); `Generate` runs the jobs when `--input`
  patterns or configuration-file tables are specified, and the result types are reported.

### Callers

`Program.Main` is called by the .NET runtime. `Program.Run` is also called by `Validation` during
each self-test to exercise the full tool execution path with a crafted argument array.
