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

Each entry stays on one bullet line or one table row. A line break in a term, definition, `use` or `where` value (for
example from a YAML block scalar such as `definition: |`), together with the white space around it, becomes one space,
and a line break at the start or end of the value is dropped. In a table, each `|` in a cell is escaped as `\|`; a run
of backslashes written right before a `|` is doubled first, so the pipe stays escaped (`a\|b` is written `a\\\|b`).
Other backslashes are written as they are.

## Rich Entries and a Good Glossary

Every approved term needs a non-empty `definition`, either as a plain string or inside an object
entry. An object entry may also carry `pos` (a part of speech or list of them: `noun`, `verb`,
`adjective`, `adverb`, `proper-noun`; default `noun`), `variants` (one alternative spelling as a string, or a
list of them) and `visible` (default `true`). A missing or empty definition, a null value or an unknown key is an
error naming the term and file. Entries with `visible: false` are left out of the output but are
still checked for conflicts. An unquoted number or boolean, such as `Answer: 42` or `variants: [3.14, false]`, is
accepted and read as its text exactly as written (`42`, `3.14`, `false`), in a definition, a variant and a
deprecated entry's `use` and `where`; only `visible` is read as a boolean. This keeps existing glossaries working,
so quote a value only where YAML syntax requires it. Here is a complete small glossary, `terms.yaml`:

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

An input pattern may use these wildcards:

| Wildcard | Matches |
| :--- | :--- |
| `*` | Any run of characters, including none, inside one file or folder name |
| `**` | Any number of folders, including none; it must be a whole segment, as in `docs/**/*.yaml` |
| `?` | Exactly one character |
| `[abc]`, `[a-z]` | One character of the set or the range |
| `[!a]` | One character that is not in the set or the range |

Matching ignores letter case. Braces (`{a,b}`) have no special meaning and match themselves, and so does a
leading `!` (it never excludes files). A `..` segment may appear before the first wildcard (for example
`../shared/*.yaml`), but not after it. A pattern that breaks these rules, such as `a**b.yaml` or
`*/../terms.yaml`, is reported as `Invalid input pattern: ...` with the reason. A pattern without any
wildcard names one file.

Patterns may contain `${VAR}` environment variables (in a configuration file only when no restrictive
file-access mode is in effect; see *File Access*). A pattern that matches no file
(`Input pattern '...' matched no files.`), a literal file that does not exist
(`Input file '...' was not found.`, also when its folder is missing) and an undefined variable are all
errors. A literal input is not looked up in advance: it is opened when it is read, and for the tables of a
configuration file it is first judged by the file-access mode (see *File Access*), which reports a file that
does not exist only once the mode allows its path.

The same term in several files is fine when the entries are identical. Entries that differ in
`definition`, `pos`, `variants` or `visible` conflict. DictionaryMark does not check approved terms
against deprecated terms; Ste100Mark enforces approved-versus-deprecated conflicts. The conflict messages are the same
whatever the order of the inputs.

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
  `sub/../../shared/*.yaml`; a `..` after a wildcard is an error. The wildcards are described in
  *Multiple Input Files*.
- `${VAR}` environment variables are expanded in the `--config`, `--root`, `--input` and `--output` values on the
  command line, in every file-access mode. The `--log` and `--results` paths are used as typed, without expansion. In
  the configuration file's own `root`, `input` and `output` they are expanded only in the default and `any` modes; any
  other mode refuses them (see *File Access*). An undefined variable is an error.
- A pattern that matches no file is an error for that job, and so is a literal input that does not
  exist (reported by the file-access checks; see *File Access*).
- Missing parent directories of every output file are created (also for `--output` on the command
  line), and every output is written atomically (see *Output Files* under *File Access*).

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
key only moves where relative paths point (it never grants access, and the allowed folders never come from it). Under
`any`, the folders of a wildcard pattern are listed once the pattern has passed the rules that refuse network paths;
under the other modes, listing starts only inside the allowed folders. The paths you name on the command line yourself
(`--config`, `--input`, `--output`, `--log` and `--results`) are trusted and not judged, with one exception: when you
give no `--root` and the configuration file has a `root:` key (and no `tables`), a relative `--input` pattern or
`--output` path is moved by that untrusted key, so it is judged exactly like a table input or output. Absolute
`--input` and `--output` paths, relative `--input` and `--output` paths when `--root` is given or when the
configuration file has no `root:` key, and `--config`, `--log` and `--results` stay trusted. Giving `--root` never
makes the configuration file's own paths trusted: the inputs and outputs of its tables are judged by the file-access
mode in every case, also when `--root` supplies their base directory. The trusted paths are read and written through
FileScope's trusted scope, which makes no locality checks, so they work under every mode on any file system, including
the overlay file system of a container and the Windows drives that WSL shows under `/mnt` (an output under `/mnt` keeps
the known limit described in *Output Files*).

| Mode | What configuration tables, and the relative command-line paths a `root:` key moves, may read and write |
| :--- | :--- |
| `any` (default) | Every regular local file, as Pandoc does; links are followed wherever they lead |
| `roots` | Only files inside the allowed folders; a link is followed only when it stays inside them |
| `no-symlinks` | Only files inside the allowed folders, and none reached through a symbolic link or junction |
| `roots,no-symlinks` | The same as `no-symlinks` |

Every mode except `any` is a *contained mode*: it confines the tables to the allowed folders. Choose the mode with
`--file-access <mode>` (case-insensitive; the two rules may be given in either order; if the option is repeated, the
last value wins). Name the allowed folders with `--allow-root <dir>` (repeatable; a relative folder is taken from the
working directory). `--allow-root` alone implies `roots`, and together with `no-symlinks` it names the folders that
mode allows (the same as `roots,no-symlinks`). Without `--allow-root`, the allowed folders of a contained mode are the
working directory and, when it is outside the working directory, the configuration file's folder.

```bash
# Confine the tables of a configuration file to the repository folder
dictionarymark --config docs/glossary/dictionarymark.yaml --allow-root .

# The same, and refuse every symbolic link or junction below that folder (--file-access roots,no-symlinks is the same)
dictionarymark --config docs/glossary/dictionarymark.yaml --allow-root . --file-access no-symlinks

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
- A glob pattern that starts outside the allowed folders (for example `../other/*.yaml`) is refused before anything
  outside is listed, so no file name outside the allowed folders is revealed. A folder link met while matching `**` is
  entered under `any`, entered under `roots` only when its target is inside the allowed folders, and refused under
  `no-symlinks`; a refused link fails the table. Each folder is visited once, so a link loop does not repeat and a link
  and its target give one match.
- The decision is about the file that was actually opened, and the bytes that were judged are the bytes that are
  parsed. In the contained modes, every folder on the way to an input, a listed folder or an output is opened from an
  allowed folder and held open, so a link swapped in by another process cannot slip past the check.
- Every output is judged before anything is written, so a refused output creates neither the file nor any folder.
- The `no-symlinks` rule trusts the allowed folders themselves and the folders above them; a link below an allowed
  folder is refused.
- `--root` and the configuration `root:` key move the base of relative paths, but never widen the allowed folders. The
  allowed folders are the same for a table and for a relative command-line path that a `root:` key moves.
- A denial of a relative command-line path that a `root:` key moves is reported as `Error: file-access-denied: ...`
  (without a table job label), the run writes nothing and the exit code is non-zero.

Under every mode, including the default `any`, these are refused for configuration tables: network paths
(`\\server\share` and `//host`), device paths (and on Windows reserved names such as `NUL`, `CON`, `COM0` to `COM9` or
`LPT0` to `LPT9` in any part of the path), a colon anywhere except in a Windows drive (an alternate data stream; on
Linux and macOS a folder name with `:` too), control characters, anything that is not a regular file (a folder, a
device, a named pipe), and under `any` a local path that leads to a network share through a link. Each judged input is
read up to 16 MiB; a larger file is an error.

Everywhere, also for the `--input`, `--output`, `--config` and `--root` values on the command line, a device path and,
on Windows, a drive-relative path (`C:docs`) or a root-relative path (`\docs`) are refused, because their meaning
depends on the current folder of each drive: write `C:\docs` or a relative path instead. A named pipe or a device given
as `--input` is refused as not a regular file instead of being read.

A table whose input or output the file-access mode denies fails with `file-access-denied`, followed by the reason:

```text
Error: table job 2 ('../out/table.md'): file-access-denied: The file '../out/table.md' was denied by the file-access
settings: it is outside the allowed folders. Allow the file in the file-access settings, or reference a file they allow.
```

The reason is one of:

- `it is outside the allowed folders`
- `it is reached through a symbolic link or junction`
- `it has more than one hard link`
- `it is not on a file system known to be local`
- `it is on another mounted file system`
- `the path uses a short (8.3) name`
- `it changed while it was being checked`
- `the access is not allowed`

A glob pattern that starts outside the allowed folders, or a folder link that the mode refuses while matching `**`,
names the folder relative to the table's base directory, as in `The path '../other' was denied by the file-access
settings: it is outside the allowed folders.` or `The path 'linked' was denied ...`.

A table that breaks one of the rules that apply under every mode, or names an input larger than 16 MiB, fails with the
ordinary `Failed to resolve input pattern`, `Failed to read file` or `Failed to write output file` error, which names
the rule:

```text
Error: table job 3 ('//host/share/t.md'): Failed to write output file '//host/share/t.md': The path
'//host/share/t.md' is not allowed: network paths are not permitted.
```

The other reasons are `the path is empty`, `the path contains a control character`, `device paths are not permitted`,
`the path contains a colon` and `the path names a device`; a file that is not a regular file or is too large gives
`The file '...' is not a regular file.` or `The file '...' is larger than the allowed size.`

Either way the table writes nothing, the other tables still run, and the exit code is non-zero.

A mistake in the options is reported before any input is read, always printed, and exits 1:

- An unknown mode: `'root' is not a value of --file-access. Use any (the default), roots, no-symlinks, or
  roots,no-symlinks.`
- `--allow-root` with `--file-access any`: `The options --file-access any and --allow-root cannot be used together.`
- An `--allow-root` folder that does not exist: `The folder 'docs' of --allow-root does not exist.`
- An `--allow-root` folder that is a network location (`\\server\share` or `//host/share`): `The folder '...' of
  --allow-root is a network location, and the contained file-access modes allow only folders on a local file system.`
- An allowed folder, named or default, that is not on a file system known to be local: `The folder '...' of
  --allow-root is not on a file system known to be local ...` (for a default folder the message says `(a default
  allowed folder: the working directory or the configuration file's folder)` instead of `of --allow-root`).
- A contained mode on a platform without race-safe file operations: `This platform lacks the race-safe file operations
  that --file-access roots needs. Accept reduced guarantees with --accept-reduced-guarantees, or use --file-access
  any.`
- `--accept-reduced-guarantees` without a contained mode: `The option --accept-reduced-guarantees applies only to the
  contained file-access modes.`

The message for a folder that is not on a file system known to be local, and the message for a platform without
race-safe file operations, name `--accept-reduced-guarantees` as one of the ways out (see *Reduced Guarantees*).

If an allowed folder disappears or changes after the run starts, each table that needs it fails with
`file-access-denied: The file-access settings cannot be applied: <reason>.`, for example `an allowed folder does not
exist or is not a folder`.

### Contained Modes and File Systems

The contained modes (`roots`, `no-symlinks`, `roots,no-symlinks`, and `--allow-root`) can keep their promise only where
the operating system reports links, hard links and changes reliably, so they also refuse:

- **Hard links.** A file with more than one hard link could be a second name of a file outside the allowed folders, so
  it is denied (`it has more than one hard link`). Under `any`, hard links are read as before.
- **File systems that are not known to be local.** The local file systems are NTFS and ReFS on a local disk on
  Windows; APFS on macOS; and ext2, ext3, ext4, XFS, Btrfs, F2FS, ZFS, tmpfs and ramfs on Linux. Everything else is
  refused, for example a network share (SMB, NFS, CIFS), the overlay file system that is the root file system of most
  containers, FAT and exFAT (most USB sticks and SD cards), HFS+, a FUSE or macFUSE file system, and the Windows drives
  that WSL shows under `/mnt`. An allowed folder on such a file system is an option error before any input is read; a
  file reached on one is denied (`it is not on a file system known to be local`).
- **Other mounted file systems inside an allowed folder.** A file on a different volume mounted below an allowed folder
  is denied (`it is on another mounted file system`), also with `--accept-reduced-guarantees`. Name the mounted folder
  itself with its own `--allow-root`.
- **Short (8.3) names on Windows.** A judged path written with a short name segment such as `TERMS~1` is denied
  (`the path uses a short (8.3) name`), because it can name a folder other than the one it appears to name. Write the
  long name.
- **Platforms without race-safe file operations.** The contained modes need Windows, or Linux or macOS on x64 or Arm64
  (on Linux with `/proc` mounted). Elsewhere they are an option error.

If a contained mode refuses the folders you work in, place the files on a local file system: in a container, make the
allowed folder a bind-mounted volume or a tmpfs (for example `docker run -v "$PWD:/work" -w /work ...`, then
`--allow-root /work`) with no other mount inside it. A bind mount is local only when the host folder is on a local
Linux file system; Docker Desktop on Windows and macOS shares host folders through its virtual machine, so use a named
volume or a tmpfs there. In WSL, work below your Linux home folder instead of `/mnt/c`, and copy the files from a FAT,
exFAT or HFS+ drive to a local disk. If you accept weaker protection there, add `--accept-reduced-guarantees` (see
*Reduced Guarantees*). For a mounted folder inside an allowed folder, name the mounted folder with its own
`--allow-root`. If you trust the configuration file, run with `--file-access any` (or without a file-access option).

### Reduced Guarantees

`--accept-reduced-guarantees` lets a contained mode use allowed folders and files on file systems that are not known to
be local, such as the overlay file system of a container or a WSL `/mnt` drive, and run on a platform without race-safe
file operations. There the operating system cannot report every change reliably, so a link or hard link changed by
another computer or program while the run reads or writes may go unnoticed. Use it when you accept that risk for the
folders you allow; the rules that apply under every mode, the allowed folders and the link mode still apply.

Each table whose file access ran with reduced guarantees prints a warning on the error output before its errors, and
still runs:

```text
Warning: table job 1 ('out.md'): file access ran with reduced guarantees (--accept-reduced-guarantees): a file or
folder it used is not on a file system known to be local, so a link or hard link changed there by another computer or
program may go unnoticed.
```

The exit code reflects errors only. `--silent` hides the warning on the console, and `--log` still records it. A table
that uses only local file systems prints no warning, even with the option.

The option does not relax everything:

- Another mounted file system inside an allowed folder is still denied (`it is on another mounted file system`); name
  the mounted folder with its own `--allow-root`.
- An output under a WSL `/mnt` drive still fails (see *Known limit in WSL* under *Output Files*).
- Without a contained mode (no `--allow-root` and no `--file-access roots` or `no-symlinks`) the option is an error,
  because the default `any` mode has nothing to relax. Command-line paths never need it: they are trusted.

```bash
# In a container whose working folder is on the overlay file system, confine the tables to that folder and accept
# the weaker protection there
dictionarymark --config dictionarymark.yaml --allow-root . --accept-reduced-guarantees
```

### Output Files

Every output, of a table or of `--output`, is written atomically in every mode: the Markdown is written to a temporary
file next to the output, flushed to storage and renamed over the output in one step, so a reader never sees a partial
file and an interrupted run leaves the old file in place.

- An output is never written through a link. A symbolic link, junction or hard link at the output path is replaced by
  a regular file, and the file it pointed to keeps its content. A dangling link at the output path is replaced too.
- On Linux and macOS the new file keeps the permissions of the file it replaces, except the setuid, setgid and sticky
  bits, which are cleared; on Windows it gets the access rules it inherits from its folder. In every case it is a new
  file: it belongs to the user who ran the tool, and other hard links to the old file keep the old content.
- Missing folders of an output are created. In the contained modes the folders are created from an allowed folder with
  held handles, so a link swapped in before the write is caught.

**Known limit in WSL.** An output in a Windows folder that WSL shows under `/mnt` (the DrvFs file system) cannot be
written atomically there. In the default `any` mode the write fails with the reason `it changed while it was being
checked`, and the exit code is 1, although the output file may already hold the new Markdown: a `--output` file gives
`Failed to write output file '...': The file '...' cannot be used: it changed while it was being checked.`, and a table
of a configuration file gives `file-access-denied: ... it changed while it was being checked.` The contained modes
refuse `/mnt` folders before writing (see *Contained Modes and File Systems*), and with `--accept-reduced-guarantees`
they fail the write the same way. Do not rely on such a file: write the
outputs to a Linux folder, such as one below your home folder, and copy them to `/mnt` afterwards. Inputs under `/mnt`
are read normally in the `any` mode, and `--log` and `--results` files, which are not written atomically, are not
affected.

### Environment Variables in the Configuration File

Because the content of the configuration file is untrusted, a `${VAR}` environment-variable reference in its `root`
key, in a table `input` or in a table `output` would let it read the environment of the process (for example a secret
that CI keeps in a variable) and leak it through the name of a file it creates or through an error message. So under
every mode except `any` - that is `roots`, `no-symlinks`, `roots,no-symlinks`, and `--allow-root`, which implies
`roots` - such a reference is refused when the file is loaded, before any input is read and before anything is
created. The run stops with exit code 1 and an error that names the file, the job and the key:

```text
Error: Config file 'C:\repo\docs\glossary\dictionarymark.yaml': table job 1: key 'output' must not contain environment
variable references such as '${NAME}' while environment-variable expansion is disabled for this configuration file;
write the path literally
```

The error never shows the name or the value of the variable, nor whether it is defined, so it cannot be used to probe
the environment. To fix it, write the path literally, or, if you trust the file, run with `--file-access any` (or
without a file-access option), where `${VAR}` is expanded as before. The refusal applies even when `--root` is given,
because the configuration file is loaded and checked regardless. Paths you type on the command line (`--config`,
`--root`, `--input`, `--output`, `--log` and `--results`) are trusted; `--config`, `--root`, `--input` and `--output`
keep expanding `${VAR}` in every mode, while `--log` and `--results` are used as typed.

### Paths in Messages

A message about a path that the configuration file names, or that its `root:` key moves, shows the path as it was
written, never the absolute path on the machine, so a message that is shown to the author of the file does not reveal
where the checkout, the working directory or the temporary folders are. This covers the `file-access-denied` and the
read and write errors, `Input file '...' was not found.`, invalid YAML, conflicts between inputs, and failures writing
an output. A literal input is shown as written (`../other/terms.yaml`); a glob match, and a folder that a glob refuses,
is shown relative to the table's base directory with `/` separators (`../other/terms-b.yaml`), or in full when the
pattern itself is an absolute path; an output is shown as written. A path that you type on the command line is shown in
full, as before. The error text of the operating system is not rewritten where it names other folders, for example a
missing parent folder of an output.

Known limits:

- The allowed folders must exist when the run starts; a table cannot create an allowed folder for a later table.
- The contained modes work only on local file systems and on platforms with race-safe file operations (see
  *Contained Modes and File Systems*); elsewhere, accept reduced guarantees with `--accept-reduced-guarantees`, or use
  `--file-access any` for configuration files you trust.
- Under `any`, links are followed wherever they lead and the folders of a wildcard pattern are listed wherever the
  pattern reaches; only the rules that apply under every mode protect it. Use a contained mode for a configuration file
  you do not fully trust.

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

This behavior enables automated scripts and CI/CD pipelines to detect and surface misconfiguration
failures automatically.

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

### Temporary Folder

The self-tests write their dictionaries, configuration files and outputs below the system temporary folder, and the
file-access self-tests confine them with `--allow-root` there. The contained modes accept only folders on a file system
known to be local (see *Contained Modes and File Systems*), so self-validation needs a temporary folder on a local file
system. Where it is not, for example `/tmp` on the overlay file system that is the root file system of most containers,
those self-tests fail with a message that says the temporary folder is not on a local file system. Point the temporary
folder at a local folder before running the self-tests: in a container, set `TMPDIR` (`TEMP` on Windows) to a
bind-mounted volume or a tmpfs:

```bash
docker run --tmpfs /scratch -e TMPDIR=/scratch ... dictionarymark --validate
```

The link self-test creates folder links as junctions on Windows and symbolic links elsewhere, and the hard-link
self-test creates hard links; none of them needs administrator rights or Developer Mode.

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
| `DictionaryMark_FileAccessGlob` | Wildcards select files ignoring case; empty, invalid or outside patterns fail |
| `DictionaryMark_FileAccessRefusals` | Outside files denied; folders, missing files and network paths refused |
| `DictionaryMark_FileAccessLinks` | Folder links are followed or denied as each file-access mode requires |
| `DictionaryMark_FileAccessHardLinks` | Hard-linked inputs are denied under `roots`; a hard-linked output is replaced |
| `DictionaryMark_AtomicOutput` | Outputs are written into missing folders and replaced atomically |
| `DictionaryMark_YamlParsing` | YAML forms are read as written; bad YAML and repeated keys are errors |
| `DictionaryMark_ResultsFormats` | TRX and JUnit results hold names, outcomes and failure messages |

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
| `--allow-root <dir>` | A folder those files may be in (repeatable; implies `roots` unless `no-symlinks` is given) |
| `--accept-reduced-guarantees` | Let a contained mode use file systems not known to be local, with a warning |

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
