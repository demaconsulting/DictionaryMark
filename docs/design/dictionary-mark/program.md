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
  `FormatException`, `InvalidDataException`, and SharpYaml's `YamlException`; false otherwise.
- *Preconditions*: None.
- *Postconditions*: None; the method has no side effects.

The listed failures are caused by what the user supplied (arguments, files, or YAML data), so
they are reported as a plain error rather than as a defect. DictionaryMark parses YAML with
SharpYaml and has no network code, so `YamlException` is its only parser exception and no
HTTP exception applies.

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
`--allow-root DIR`, and ends with `HelpCommand.Default.Footer`, the pointer to the help command.
Each option has one line of 80 columns or less, with placeholders that match the help cards;
the detail (for example the file-access modes) is in the help topics.

- *Parameters*: `Context context` — output channel.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Usage text written to context output.

**RunToolLogic** *(private)*: If `context.Jobs` is non-empty (from `--input` patterns or
configuration-file tables), calls `Generate(context)`. Otherwise writes a hint directing the user to `--input` and
`--help`.

- *Parameters*: `Context context` — provides the jobs and output channels.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Dictionary generation attempted or hint written to output.

**Generate** *(internal)*: Runs the jobs with the library's
`DictionaryGenerator.Generate(context.Jobs, context.FileAccess, context.ConfigFilePath, callback)`. As each job
finishes, the callback writes each of its problems in the order they were found: an error as
`context.WriteError("Error: {message}")` (setting exit code 1), a warning as
`context.WriteWarning("Warning: {message}")` (which leaves the exit code alone); then, when the job succeeded and has no
output file, its Markdown with `context.WriteLine`. Then each problem of the run is written the same way. The generator
returns these results and writes nothing itself; `Program.Generate` is the only writer, so the output text, its order
and the exit code are unchanged for the tool's users, who see a `Warning:` line only when two spellings of one input
file were merged.

- *Parameters*: `Context context` — provides the jobs, the file access and the output channels.
- *Returns*: `void`.
- *Preconditions*: `context` is non-null.
- *Postconditions*: Every job has run and its outcome has been written.

### Error Handling

Two layers:

1. Expected errors — exceptions for which `IsExpectedError` returns true (argument, operation,
   file-system, bad-data, and YAML parser exceptions), caught in `Main`, written to stderr as
   `"Error: {message}"`, mapped to exit code 1 (no stack trace).
2. Unexpected errors — Any other exception written to stderr then re-thrown so the .NET runtime
   can record it.

When the first argument is `help`, `HelpCommand` answers and its exit code is returned without
creating a `Context`.

`Run` itself does not throw; subsystem errors (`Validation`, and the job and run errors that `Generate` receives from
`DictionaryGenerator`) are written via `context.WriteError`.

### Dependencies

- **HelpCommand** — CLI subsystem; answers the `help` command before the options are parsed, and
  supplies the footer that ends the usage text.
- **Context** — CLI subsystem; provides parsed flags, output channels, and exit code state.
- **Validation** — SelfTest subsystem; invoked when `--validate` is specified.
- **DictionaryGenerator** — Dictionary subsystem of the DictionaryMark Core library; invoked by `Generate` when
  `--input` patterns or configuration-file tables are specified.
- **SharpYaml** — runtime OTS; `YamlException` is classed as an expected error.

### Callers

`Program.Main` is called by the .NET runtime. `Program.Run` is also called by `Validation` during
each self-test to exercise the full tool execution path with a crafted argument array.
