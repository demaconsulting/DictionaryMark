# Usage

## Display Version

Display the tool version:

```bash
dictionarymark --version
```

## Display Help

Display usage information:

```bash
dictionarymark --help
```

The usage information ends with a pointer to the built-in help.

## Built-in Help

The `help` command prints help topics that explain each task with worked examples, for people and
for AI agents that have only the installed tool. List the topics, then print one with its examples:

```bash
dictionarymark help
dictionarymark help getting-started
```

Add `--search <words>` to find a topic, `--example <name>` to print one example of a topic, and
`--json` to get any help answer as JSON. `help` is a command, not an option: it must be the first
argument, and `--silent` and `--log` do not apply to it. The `help` command exits with code 0; an
unknown topic or a wrong help argument prints a hint and exits with code 2.

## Generate a Bullet List

Given a YAML file `glossary.yaml`:

```yaml
API: Application Programming Interface
CLI: Command-Line Interface
SDK: Software Development Kit
```

Generate a Markdown bullet list:

```bash
dictionarymark --input glossary.yaml --format bullets --section "Glossary" --depth 1
```

Output:

```markdown
# Glossary

- **API**: Application Programming Interface
- **CLI**: Command-Line Interface
- **SDK**: Software Development Kit
```

## Generate a Table

Generate a Markdown table from the same input, with a level-2 heading:

```bash
dictionarymark --input glossary.yaml --format table --section "Glossary" --depth 2
```

Output:

```markdown
## Glossary

| Term | Definition |
| :--- | :--- |
| API | Application Programming Interface |
| CLI | Command-Line Interface |
| SDK | Software Development Kit |
```

## Rich Entries and a Good Glossary

Every approved term needs a non-empty `definition`, either as a plain string or inside an object
entry. An object entry may also carry `pos` (a part of speech or list of them: `noun`, `verb`,
`adjective`, `adverb`, `proper-noun`; default `noun`), `variants` (a list of alternative spellings)
and `visible` (default `true`). A missing or empty definition, a null value or an unknown key is an
error naming the term and file. Entries with `visible: false` are left out of the output but are
still checked for conflicts. Here is a complete small glossary, `terms.yaml`:

```yaml
Test Mode: A mode in which Product A runs self-checks and does not control the process.
Product A: The main control unit made by Acme.
Zorbix: A sealed connector that joins the bleed valve to the main line.
bleed valve:
  definition: A valve that releases trapped air.
  pos: noun
  variants: [bleed-valve]
  visible: false
```

```bash
dictionarymark --input terms.yaml --format table --section Glossary
```

Output (the hidden `bleed valve` entry is omitted):

```markdown
# Glossary

| Term | Definition |
| :--- | :--- |
| Test Mode | A mode in which Product A runs self-checks and does not control the process. |
| Product A | The main control unit made by Acme. |
| Zorbix | A sealed connector that joins the bleed valve to the main line. |
```

With `--format bullets` the output is:

```markdown
# Glossary

- **Test Mode**: A mode in which Product A runs self-checks and does not control the process.
- **Product A**: The main control unit made by Acme.
- **Zorbix**: A sealed connector that joins the bleed valve to the main line.
```

## Deprecated Terms

Use `--kind deprecated` for a file of terms that must not be used. Each entry needs `use` and may
have `where`; there is no definition. Given `deprecated.yaml`:

```yaml
bench mode: { use: Test Mode, where: Product A }
Zorbix unit: { use: Zorbix }
```

```bash
dictionarymark --input deprecated.yaml --kind deprecated --format table \
  --section "Deprecated Terms" --depth 2
```

Output:

```markdown
## Deprecated Terms

| Not used | Use instead | Where it was used |
| :--- | :--- | :--- |
| bench mode | Test Mode | Product A |
| Zorbix unit | Zorbix |  |
```

The `Where it was used` column appears only when at least one entry has a `where` value. The
headers can be changed with `--term-header`, `--use-header` and `--where-header`. With
`--format bullets` the output is `- **bench mode**: Test Mode (where: Product A)` and
`- **Zorbix unit**: Zorbix`.

## Multiple Input Files

Merge entries from multiple YAML files:

```bash
dictionarymark --input terms/*.yaml --input extra/more-terms.yaml --output docs/glossary.md
```

Input patterns may use `..` segments before the first wildcard (for example `../shared/*.yaml`), and
may contain `${VAR}` environment variables (in a configuration file only when no restrictive file-access
mode is in effect; see *File Access*). A pattern that matches no file, a
literal file that does not exist and an undefined variable are all errors. For the tables of a
configuration file, a literal input (one without wildcards) is not looked up in advance: it is read
through the file-access checks (see *File Access*), which report a file that does not exist as
`Input file '...' was not found.` once the file-access mode allows its path.

The same term in several files is fine when the entries are identical. Entries that differ in
`definition`, `pos`, `variants` or `visible` conflict. DictionaryMark does not check approved terms
against deprecated terms; Ste100Mark enforces approved-versus-deprecated conflicts.

### Files That Differ Only in Letter Case

Every file that a pattern matches is read, including files whose names differ only in letter case. On a case-sensitive
file system (Linux, and any case-sensitive folder or volume) `Terms.yaml` and `terms.yaml` are two files, so
`--input "terms/*.yaml"` reads both, lists the terms of both, and reports a conflict, naming both files, for a term that
they define differently. Whether two names are one file or two is asked of the file system, not decided from the name of
the operating system, so it also holds for a case-insensitive folder on Linux or a case-sensitive one on Windows or
macOS.

On a case-insensitive file system (the default on Windows and macOS) two spellings of one file, such as `--input
Terms.yaml --input TERMS.YAML`, are one file: it is read once, and the tool says so with a warning on standard error
that does not change the exit code:

```text
Warning: Input file 'C:\a\TERMS.YAML' is the same file as 'C:\a\Terms.yaml' on this case-insensitive file system; it is read once.
```

The same file named twice by the same spelling, or reached by two overlapping patterns, is read once without a warning.

## Sorted Output

Sort entries alphabetically:

```bash
dictionarymark --input glossary.yaml --sort alpha --output docs/glossary.md
```

## Custom Column Headers

Override the default column headers for table output:

```bash
dictionarymark --input glossary.yaml --format table \
  --term-header "Abbreviation" --def-header "Meaning"
```

## Column Widths

When a table is converted to HTML or PDF (for example with Pandoc), the relative column widths follow
the number of dashes in the separator line under the header row. By default every column gets the
same short separator, so the term column takes as much room as the definitions. Use
`--column-widths` to give each column a relative weight:

```bash
dictionarymark --input glossary.yaml --format table --column-widths 25,75
```

```markdown
| Term | Definition |
| :------------------------- | :--------------------------------------------------------------------------- |
| API | Application Programming Interface |
```

Rules:

- The weights are positive integers. Zero, negative, fractional and empty values are errors.
- The dash counts are proportional to the weights, scaled to about 100 in total, with at least 3 dashes
  per column. The `:` left-alignment marker is kept, so the output is always a valid pipe table.
- A terms table takes exactly 2 weights; a deprecated table (`--kind deprecated`) takes exactly 3.
  When no deprecated entry has a `where` value, the Where column is omitted, so the third weight is
  dropped and the first two are rescaled (for example `20,50,30` gives 29 and 71 dashes).
- Bullet output ignores `--column-widths`.
- Without the option, the output is exactly as before.

## Configuration File

A configuration file keeps the formatting options, and optionally several table jobs, in a YAML file
that can be versioned beside the dictionaries. Pass it with `--config <file.yaml>`:

```yaml
# docs/glossary/dictionarymark.yaml
format: table
depth: 2
sort: alpha
column-widths: [25, 75]
tables:
  - input: "*glossary.yaml"
    output: ../generated/glossary/terms.md
    section: Terms
  - input:
      - deprecated.yaml
      - ../../shared/deprecated.yaml
    output: ../generated/glossary/deprecated.md
    section: Deprecated Terms
    kind: deprecated
    column-widths: [20, 50, 30]
```

```bash
dictionarymark --config docs/glossary/dictionarymark.yaml
```

### Keys

| Key | Where | Value |
| :--- | :--- | :--- |
| `format` | top level or job | `bullets` or `table` |
| `section` | top level or job | Section heading text |
| `depth` | top level or job | Heading depth, 1 to 6 |
| `sort` | top level or job | `file` or `alpha` |
| `term-header` | top level or job | Term column header |
| `def-header` (or `definition-header`) | top level or job | Definition column header |
| `kind` | top level or job | `terms` or `deprecated` |
| `use-header` | top level or job | Deprecated "use" column header |
| `where-header` | top level or job | Deprecated "where" column header |
| `column-widths` | top level or job | YAML sequence of 2 or 3 positive integers, for example `[25, 75]` |
| `root` | top level only | Base directory for relative paths, relative to the file; never checked on disk |
| `tables` | top level only | Non-empty list of table jobs |
| `input` | job only, required | A pattern, or a list of patterns |
| `output` | job only, required | Output Markdown file |

The values follow the same rules as the matching command-line options. `def-header` and
`definition-header` may not both appear in one mapping. The keys `input`, `output`, `log`, `results`,
`validate`, `silent`, `version` and `help` are not allowed at the top level, `root` is not allowed in
a job, and any unknown key is an error.

### Precedence

Each formatting setting is taken from, in order:

1. The command-line option, which applies to every job.
2. The job's key.
3. The file's top-level key.
4. The built-in default.

For example, `dictionarymark --config dictionarymark.yaml --format bullets` writes every table job as
a bullet list.

### Without and With Tables

- **Without `tables`**, the file only supplies formatting defaults (and optionally `root`). The inputs
  and output come from `--input` and `--output` on the command line.
- **With `tables`**, the file decides the inputs and outputs. `--input` and `--output` on the command
  line are errors. `--silent` and `--log` are allowed. `--config` may be given only once.

### Paths

- Relative `input` patterns and `output` paths in the file are resolved against the configuration
  file's directory, so the file works from any working directory. A root directory changes this; see
  *Root Directory*.
- `..` segments are allowed anywhere before the first wildcard, for example `../shared/*.yaml` or
  `sub/../../shared/*.yaml`.
- `${VAR}` environment variables are expanded in the `--config` path and in every command-line input,
  output, root, log and results path, in every file-access mode. In the configuration file's own `root`, `input` and
  `output` they are expanded only in the default and `any` modes; any other mode refuses them (see *File Access*).
  An undefined variable is an error.
- A pattern that matches no file is an error for that job, and so is a literal input that does not
  exist (reported by the file-access checks; see *File Access*).
- Missing parent directories of every output file are created (also for `--output` on the command
  line).

### Job Failures

Every job runs, even after an earlier job fails. Each failure is reported with the job's 1-based
index and output, followed by a summary, and the exit code is non-zero:

```text
Error: table job 2 ('deprecated.md'): Input pattern 'missing/*.yaml' matched no files.
Error: 1 of 2 table jobs failed.
```

Problems with the file itself (missing file, invalid YAML, unknown or misplaced keys, invalid values)
stop the run before any job, with an error naming the file, the job and the key:

```text
Error: Config file 'C:\repo\docs\glossary\dictionarymark.yaml': table job 1: unknown key 'theme'
```

## Root Directory

A root directory is the base for every relative input pattern and output path, so the tool can run from
any working directory while the paths stay relative to, for example, the repository root. Set it with
`--root <dir>` on the command line or with the top-level `root` key in the configuration file:

```yaml
# tools/dictionarymark/dictionarymark.yaml
root: ../..
tables:
  - input: docs/glossary/*.yaml
    output: docs/generated/glossary.md
```

The base directory for a relative path is chosen as follows:

| Path from | 1st | 2nd | Otherwise |
| :--- | :--- | :--- | :--- |
| Configuration table job (`input`, `output`) | `--root` | `root` key | Configuration file directory |
| Command line (`--input`, `--output`) | `--root` | `root` key | Working directory |
| `--config`, `--log`, `--results` | Not affected | Not affected | Working directory |

- A relative `--root` is resolved against the working directory; a relative `root` key is resolved
  against the configuration file's directory. Both support `..`. The `--root` path supports `${VAR}` in every
  mode; the `root` key supports it only in the default and `any` file-access modes (see *File Access*).
- Absolute input and output paths ignore the root.
- Neither root may contain wildcards. `--root` must be an existing directory, may be given only once
  and must not be empty. The `root` key is configuration content, so it is only the base that relative
  job paths are combined with: it is resolved as text and never checked on disk, and it never grants
  access to anything. A `root` key that does not exist, or that names a network share, makes each table
  that uses it fail through the file-access checks (its inputs are not found or are refused). The
  `root` key is checked for wildcards and undefined variables even when `--root` overrides it.
- The `root` key is untrusted content. When it, and not `--root`, moves a relative `--input` pattern or `--output`
  path from the command line, those relative paths are judged by the file-access mode like the paths of a table (see
  *File Access*). Use an absolute path, or `--root`, to keep a command-line path outside that check.

## File Access

The trust boundary is the command line. Everything you type there is trusted, including `--file-access`,
`--allow-root`, `--root` and the `--config` path itself, and reading the configuration file is never judged. The
content of the configuration file is not trusted, because it may come from a source you do not fully trust, for example
a pull request or a shared repository. Everything that content names, or moves, reaches the disk only through the
file-access checks: DictionaryMark judges every input and output its tables name by a file-access mode, and its `root:`
key only moves where relative paths point (it never grants access, and the allowed folders never come from it). The one
accepted exception is listing the folders of a wildcard pattern, which happens only after the pattern has passed the
rules that refuse network paths. The paths you name on the command line yourself (`--config`, `--input`, `--output`,
`--log` and `--results`) are trusted and not judged, with one exception: when you give no `--root` and the
configuration file has a `root:` key (and no `tables`), a relative `--input` pattern or `--output` path is moved by that
untrusted key, so it is judged exactly like a table input or output. Absolute `--input` and `--output` paths, every
path when `--root` is given, every path when the configuration file has no `root:` key, and `--config`, `--log` and
`--results` stay trusted.

| Mode | What configuration tables, and the relative command-line paths a `root:` key moves, may read and write |
| :--- | :--- |
| `any` (default) | Every regular local file, as Pandoc does |
| `roots` | Only files inside the allowed folders |
| `no-symlinks` | Only files not reached through a symbolic link or junction |
| `roots,no-symlinks` | Both rules |

Choose the mode with `--file-access <mode>` (case-insensitive; the two rules may be given in either order; if the
option is repeated, the last value wins). Name the allowed folders with `--allow-root <dir>` (repeatable; a relative
folder is taken from the working directory). `--allow-root` alone implies `roots`. With `roots` and no `--allow-root`,
the allowed folders are the working directory and the configuration file's folder.

```bash
# Confine the tables of a configuration file to the repository folder
dictionarymark --config docs/glossary/dictionarymark.yaml --allow-root .

# The same, and refuse every symbolic link or junction
dictionarymark --config docs/glossary/dictionarymark.yaml --allow-root . --file-access roots,no-symlinks

# A config file with only a root: key (no tables) moves a relative --input/--output, so they are judged as well;
# this is denied when the root: key points outside the --allow-root folder
dictionarymark --config tools/dictionarymark.yaml --allow-root . --input "terms.yaml" --output out.md

# --root (or an absolute path) keeps the command-line path trusted and not judged
dictionarymark --config tools/dictionarymark.yaml --allow-root . --root ../other --input "terms.yaml"
```

How the files are judged:

- Every input is judged, including every match of a glob pattern. A match outside the allowed folders fails the
  table; it is never skipped. A literal input (one without wildcards) is judged before it is looked up, so a file
  outside the allowed folders is refused whether or not it exists.
- The decision is about the file that was actually opened (its real path), and the bytes that were judged are the
  bytes that are parsed, so a link swapped in by another process cannot slip past the check.
- Every output is judged before anything is written, so a refused output creates neither the file nor any folder.
  An output that does not exist yet is judged by the real location of its deepest existing folder. An existing entry
  at the output path that cannot be opened (for example a dangling link) is refused, and so is an output below a
  dangling folder link.
- The `no-symlinks` rule trusts the configuration file's folder and the folders above it; a link below it is refused.
- `--root` and the configuration `root:` key move the base of relative paths, but never widen the allowed folders. The
  allowed folders are the same for a table and for a relative command-line path that a `root:` key moves.
- A denial of a relative command-line path that a `root:` key moves is reported as `Error: file-access-denied: ...`
  (without a table job label), the run writes nothing and the exit code is non-zero.

Under every mode, including the default `any`, these are refused for configuration tables: network paths
(`\\server\share` and `//host`), device paths (and on Windows reserved names such as `NUL`, `CON` or `COM1` in any part
of the path), a colon anywhere except in a Windows drive (an alternate data stream; on Linux and macOS a folder name
with `:` too), control characters, anything that is not a regular file (a folder, a device, a named pipe), and on
Windows a local path that leads to a network share through a link. Each input is read up to 16 MiB; a larger file is an
error.

A table whose input or output the file-access mode denies fails with `file-access-denied`:

```text
Error: table job 2 ('../out/table.md'): file-access-denied: The file '../out/table.md' was denied by the
file-access policy 'roots'. Allow the file in the file-access policy, or reference a file it allows.
```

A table that breaks one of the rules above, or names an input larger than 16 MiB, fails with the ordinary
`Failed to read file` or `Failed to write output file` error, which names the rule:

```text
Error: table job 3 ('//host/share/t.md'): Failed to write output file '//host/share/t.md': The path
'\\host\share\t.md' is not allowed: network paths are not permitted.
```

Either way the table writes nothing, the other tables still run, and the exit code is non-zero.

A mistake in the options (an unknown mode, `--allow-root` with `any` or `no-symlinks`, or an `--allow-root` folder
that does not exist) is reported before any input is read.

### Environment Variables in the Configuration File

Because the content of the configuration file is untrusted, a `${VAR}` environment-variable reference in its `root`
key, in a table `input` or in a table `output` would let it read the environment of the process (for example a secret
that CI keeps in a variable) and leak it through the name of a file it creates or through an error message. So under
every mode except `any` - that is `roots`, `no-symlinks`, `roots,no-symlinks`, and `--allow-root`, which implies
`roots` - such a reference is refused when the file is loaded, before any input is read and before anything is
created. The run stops with exit code 1 and an error that names the file, the job and the key:

```text
Error: Config file 'C:\repo\docs\glossary\dictionarymark.yaml': table job 1: key 'output' must not contain environment
variable references such as '${NAME}' while a restrictive file-access mode is in effect (--file-access roots or
no-symlinks, or --allow-root); write the path literally or run with --file-access any
```

The error never shows the name or the value of the variable, nor whether it is defined, so it cannot be used to probe
the environment. To fix it, write the path literally, or, if you trust the file, run with `--file-access any` (or
without a file-access option), where `${VAR}` is expanded as before. The refusal applies even when `--root` is given,
because the configuration file is loaded and checked regardless. Paths you type on the command line (`--config`,
`--root`, `--input`, `--output`, `--log` and `--results`) are trusted and keep expanding `${VAR}` in every mode.

### Paths in Messages

A message about a path that the configuration file names, or that its `root:` key moves, shows the path as it was
written, never the absolute path on the machine, so a message that is shown to the author of the file does not reveal
where the checkout, the working directory or the temporary folders are. This covers the `file-access-denied` and the
read and write errors, `Input file '...' was not found.`, invalid YAML, conflicts between inputs, and failures writing
an output. A literal input is shown as written (`../other/terms.yaml`); a glob match is shown relative to the table's
base directory with `/` separators (`../other/terms-b.yaml`), or in full when the pattern itself is an absolute path;
an output is shown as written. A path that you type on the command line is shown in full, as before. The error text of
the operating system is not rewritten where it names other folders, for example a missing parent folder of an output.

Known limits:

- A hard link cannot be told apart from the file it links to, so `no-symlinks` does not refuse it.
- The output check is not race-proof: the write that follows goes by name, so a link swapped in between the check and
  the write is not caught.
- A configuration input pattern is checked against the rules that apply under every mode before anything is listed,
  so a network or URL-like pattern (such as `//host/share/*.yaml`) is refused without contacting the host. Under local
  folders, glob matching lists the folders of a wildcard pattern before each match is judged, so file names outside the
  allowed folders can still be learned; no content of such a file is read. Literal inputs are not listed or looked up
  in advance.
- The real location of each allowed folder is captured when the run starts; a folder that does not exist then allows
  nothing, even if a table creates it.
- An existing output that cannot be opened for reading (for example a write-only file) is refused, and an output that
  does not exist yet, written with short (8.3) names, is refused under `no-symlinks`.

Letter case: whether a file is inside an allowed folder is decided by the letter case stored on disk. An
`--allow-root` folder (or a path in the configuration file) written in another letter case works where the file system
ignores case, as it does by default on Windows and macOS; on a case-sensitive folder, a folder whose name differs from
an allowed folder only in letter case is a different folder and stays outside.

## Silent Mode

Suppress console output:

```bash
dictionarymark --silent --input glossary.yaml --output docs/glossary.md
```

## Logging

Write output to a log file:

```bash
dictionarymark --input glossary.yaml --log dictionarymark.log
```

## Error Handling

Unrecognized arguments cause the tool to print an error message to standard error and exit with a
non-zero exit code. For example:

```text
Error: Unsupported argument '--unknown'
```

Argument errors, such as an unknown option or an option without its value, and problems in the
configuration file are found before `--silent` and `--log` take effect, so they are always printed
and never logged. Another option of the tool given where a value belongs (for example
`--log --silent`) counts as a missing value. Errors found later, such as a failed write or a results
file that cannot be written, follow `--silent` and `--log`, and also exit 1. The missing folder of an
output, `--log`, or `--results` file is created before the file is written.

Conflicting entries for the same term across input files also produce a clear error naming the
differing fields and both files:

```text
Error: Conflict: term 'API' differs in definition between C:\a\one.yaml and C:\a\two.yaml.
```

A problem that does not stop the run is a warning, written to standard error as `Warning: {message}`. A warning leaves
the exit code at 0, is hidden by `--silent` like an error, and is written to the log file. The only warning is the
merge of two spellings of one input file, described under *Files That Differ Only in Letter Case*.

A program that runs the jobs in-process with the DictionaryMark Core library gets the same errors and warnings as
structured records, so it does not have to parse these messages. Each `GenerationProblem` in `JobResult.Problems` (the
problems of one job) and in `GenerationResult.Problems` (the problems of the run as a whole) has a `Code`, a `Severity`
(`Error` or `Warning`), the `Message` that the tool prints after `Error: ` or `Warning: `, the `Files` it concerns
(`File` is the first; a conflict lists both files), and, where it applies, the one-based `Line` and `Column` and the
`Term`. `JobResult.Errors` and `GenerationResult.Errors` keep the messages as strings, derived from the same records. A
path that a configuration file supplies is shown as it was written, as in the tool's messages. The codes are a
documented, stable set (`GenerationProblemCodes`); the wording of a message is not:

| Code | Severity | Meaning |
| --- | --- | --- |
| `no-input-files` | Error | There are no jobs, or a job's patterns resolved to no file. |
| `input-not-found` | Error | A pattern matched no file, or a literal file or its folder is missing. |
| `invalid-input-pattern` | Error | An input pattern is malformed, names an undefined variable, or breaks a path rule. |
| `file-access-denied` | Error | The file-access policy refused an input or the output. |
| `read-failed` | Error | An input exists but could not be read (an I/O error, not a regular file, over 16 MiB). |
| `invalid-yaml` | Error | The file is not valid strict YAML 1.2; `Line` and `Column` locate the parser's error. |
| `invalid-content` | Error | The file is valid YAML but not a valid dictionary; `Term` names the entry, if any. |
| `conflict` | Error | Two files define a term differently; `Files` lists both and `Term` names it. |
| `invalid-output-path` | Error | The output path is malformed or names an undefined variable. |
| `write-failed` | Error | The output file could not be written. |
| `table-jobs-failed` | Error | Table jobs failed (a problem of the run, after those of the jobs). |
| `duplicate-input` | Warning | Two spellings of one input file were read once. |

This behavior enables automated scripts and CI/CD pipelines to detect and surface misconfiguration
failures automatically.

### YAML Rules and Limits

Dictionary files and the configuration file are read as strict YAML 1.2 with the Core schema, within fixed limits, and
no relaxed input is accepted. A file that breaks one of these rules is reported as invalid YAML, naming the file, and
fails the job (or, for the configuration file, the run):

- A key given twice in one mapping is an error, however it is spelled (`a` and `'a'` are the same key) and
  at any depth.
- An alias (`*name`) must name an anchor (`&name`) that its document defined earlier.
- A file is exactly one document. A second document (after `---` or `...`) is an error where it starts, and a
  single `---` at the top and a closing `...` are fine.
- A tag must be one of the Core schema (`!!null`, `!!bool`, `!!int`, `!!float`, `!!str`, `!!seq`, `!!map`). Any other
  tag (`!foo`, `!!timestamp`, `!!binary`) is an error. A tag must also match its value (`!!int abc`, `!!bool yes`,
  `!!int 1_000`, `!!null x`, and `!!seq` on a mapping are errors), and never converts a value: `!!str 123` and
  `!!int 123` are fine, and keep the text as written.
- A document nested more than 64 levels deep, aliases that expand to more than 100,000 nodes, and a
  collection that contains itself through an alias are errors rather than a crash.
- A control character outside the YAML character set (for example U+0001 or U+007F) is an error, and a
  file that is not valid YAML is reported with the reason that the parser gives (its wording can differ
  from earlier versions).
- Values are used as written: `yes` and `0x1F` are text, and the `<<` merge key is an ordinary key, not a
  merge, so it is reported as an unknown key.
- A typed value is read only as the Core schema writes it, plain (not quoted): `visible` is one of `true`, `True`,
  `TRUE`, `false`, `False` or `FALSE`, and `depth` and each of `column-widths` are decimal digits. `"false"`, `tRuE`,
  `yes`, `"3"`, `0x3`, `1_0` and `!!str 3` are errors. `Null` and `NULL`, like `null` and `~`, are nulls.

## Self-Validation

DictionaryMark includes a built-in self-validation mode for use in regulated environments where tool
qualification evidence is required.

### Running Validation

To perform self-validation:

```bash
dictionarymark --validate
```

To save validation results to a file:

```bash
dictionarymark --validate --results results.trx
```

The results file format is determined by the file extension: `.trx` for TRX (MSTest) format, or `.xml`
for JUnit XML format.

### Validation Tests

The self-validation suite runs the following tests:

| Test | What is verified |
| :--------------------------------- | :---------------------------------------------------------------- |
| `DictionaryMark_VersionDisplay` | `--version` flag outputs a valid version string |
| `DictionaryMark_HelpDisplay` | `--help` flag outputs usage and options text |
| `DictionaryMark_BulletGeneration` | Bullet list is generated correctly from a YAML input file |
| `DictionaryMark_TableGeneration` | Markdown table is generated correctly from a YAML input file |
| `DictionaryMark_CustomHeaders` | `--term-header` and `--def-header` override the table column text |
| `DictionaryMark_ConflictDetection` | Conflicting definitions across files are detected and reported |
| `DictionaryMark_HiddenEntry` | Entries with `visible: false` are omitted from the output |
| `DictionaryMark_DeprecatedTable` | A deprecated-terms table is generated with `--kind deprecated` |
| `DictionaryMark_ColumnWidths` | `--column-widths` sizes the table separator in proportion to the weights |
| `DictionaryMark_ConfigTables` | A `--config` file generates every table job, with config-relative `..` paths |
| `DictionaryMark_FileAccessRoots` | With `--allow-root`, an output outside the folder is denied, nothing written |

### Heading Depth

Use `--depth <n>` to control the heading level of the output (default: `1`). This is useful when
embedding the output into a larger Markdown document:

```bash
# Embed output at heading level 2
dictionarymark --validate --depth 2
```

### Validation Report

The validation report contains the tool version, machine name, operating system version, .NET runtime
version, timestamp, and test results. On validation failure the tool exits with a non-zero exit code.

# Command-Line Options

The following command-line options are supported:

| Option | Description |
| :--- | :--- |
| `-v`, `--version` | Display version information |
| `-?`, `-h`, `--help` | Display help message |
| `--silent` | Suppress console output |
| `--validate` | Run self-validation |
| `--results <file>`, `--result <file>` | Write validation results to file (TRX or JUnit format) |
| `--depth <n>` | Set heading depth for Markdown output (default: 1, range: 1–6) |
| `--log <file>` | Write output to log file |
| `-i`, `--input <pattern>` | Input YAML file or glob pattern (repeatable) |
| `-o`, `--output <file>` | Output Markdown file (default: stdout) |
| `-f`, `--format <format>` | Output format: `bullets` (default) or `table` |
| `-s`, `--section <heading>` | Section heading text |
| `--term-header <header>` | Term column header for table format (default: `Term`) |
| `--def-header <header>`, `--definition-header <header>` | Table definition column header (default: `Definition`) |
| `--sort <order>` | Sort order: `file` (default) or `alpha` |
| `--kind <kind>` | Input kind: `terms` (default) or `deprecated` |
| `--use-header <header>` | Deprecated "use" column header (default: `Use instead`) |
| `--where-header <header>` | Deprecated "where" column header (default: `Where it was used`) |
| `--column-widths <w1,w2[,w3]>` | Relative table column widths, for example `25,75` |
| `--config <file>` | Read formatting defaults and table jobs from a YAML file (once only) |
| `--root <dir>` | Base directory for relative input and output paths (once only) |
| `--file-access <mode>` | File-access mode for tables and `root:`-moved paths (default `any`; see File Access) |
| `--allow-root <dir>` | A folder those files may be in (repeatable; implies `roots`) |

# Examples

## Example 1: Single File, Table Output

```bash
dictionarymark --input glossary.yaml --format table --section "Glossary" --output docs/glossary.md
```

## Example 2: Multiple Files, Alphabetically Sorted

```bash
dictionarymark --input "docs/**/*.yaml" --sort alpha --output docs/full-glossary.md
```

## Example 3: Self-Validation with Results

```bash
dictionarymark --validate --results validation-results.trx
```

## Example 4: Silent Mode with Logging

```bash
dictionarymark --silent --input glossary.yaml --output docs/glossary.md --log tool-output.log
```

## Example 5: Generate Several Tables from One Configuration File

```bash
dictionarymark --silent --config docs/glossary/dictionarymark.yaml --log glossary.log
```

## Example 6: Run from Anywhere with `--root`

```bash
dictionarymark --root /path/to/repo --input "docs/glossary/*.yaml" --format table \
  --column-widths 25,75 --output docs/generated/glossary.md
```

# Continuous Compliance

DictionaryMark follows the
[Continuous Compliance](https://github.com/demaconsulting/ContinuousCompliance) methodology, which
ensures compliance evidence is generated automatically on every CI run.

## Key Practices

- **Requirements Traceability**: Every requirement is linked to passing tests, and a trace matrix is
  auto-generated on each release
- **Linting Enforcement**: LintMark, TextLint, and YamlLint are enforced before any build proceeds
- **Automated Audit Documentation**: Each release ships with generated requirements, justifications,
  trace matrix, and quality reports
- **CodeQL and SonarCloud**: Security and quality analysis runs on every build
