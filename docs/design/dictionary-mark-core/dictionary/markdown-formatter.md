### MarkdownFormatter

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`MarkdownFormatter.Format` omits entries whose `Visible` is false, deduplicates the rest (first occurrence wins,
case-insensitive term comparison), optionally sorts alphabetically, and renders the entries in the requested format
(bullet list or Markdown table). `pos` and `variants` are never rendered. `MarkdownFormatter.FormatDeprecated` does the
same for deprecated entries: a table with the columns `TermHeader` (the `MarkdownOptions` default is `Term`; `TableJob`
sets it to `Not used` for a deprecated job unless a formatting layer gives a term header), `UseHeader` (default
`Use instead`) and, only when any entry has a non-empty `where`, `WhereHeader` (default `Where it was used`), or bullets
of the form `- **{Term}**: {Use}` followed by `(where: {Where})` when present. Every value (term, definition, use,
where, column header and section heading) is written on one line: each run of white space that contains a line break
is replaced by one space, or removed at the start or end of the value. Pipe characters are escaped in table cells only,
for safe table rendering, with a run of backslashes before a pipe doubled first; bullet text is otherwise written as
is. When column widths are given, the table separator
dash counts are proportional to the widths, and every width must be positive (table output only; bullet output ignores
the widths). `MarkdownFormatter` is a public static class of the library; it is pure and thread-safe.

#### Data Model

N/A - static class with no instance state. Consumes `MarkdownOptions`, a public sealed class of the
library with init-only properties and the defaults listed below (part of the Dictionary subsystem
data model):

**Format**: `OutputFormat` — selects `Bullets` or `Table` rendering.

**SortOrder**: `SortOrder` — selects `FileOrder` or `Alphabetical` sort.

**SectionHeading**: `string?` — optional heading text; emitted before entries when non-empty.

**TermHeader**: `string` — column header for the term column in table format.

**DefinitionHeader**: `string` — column header for the definition column in table format.

**HeadingDepth**: `int` — heading level (1–6) for the section heading; default 1.

**Kind**, **UseHeader**, **WhereHeader**: `InputKind` and `string` values used by
`FormatDeprecated`; `Kind` is informational for the formatter.

**ColumnWidths**: `IReadOnlyList<int>?` — relative column weights, each positive; `null` (default)
keeps the fixed separator. 2 values for terms tables, 3 for deprecated tables; ignored by bullet
output.

Named constants: `TargetDashes = 100` (approximate total dash count, so a weight reads as a
percentage) and `MinimumDashes = 3` (conventional minimum that all renderers recognize).

#### Key Methods

**Format**: Returns the formatted Markdown string.

- *Parameters*: `IReadOnlyList<DictionaryEntry> entries` — raw entries (may contain duplicates);
  `MarkdownOptions options` — format, sorting, heading, and header settings.
- *Returns*: `string` — formatted Markdown (bullet list or table, with optional section heading).
- *Preconditions*: `entries` and `options` are non-null.
- *Postconditions*: Returns valid Markdown with all entries deduplicated. An empty entry list (or
  one whose entries are all invisible) is not an error: table output is the optional heading, the
  header and separator rows and a single `| N/A | N/A |` row, so the table is never empty; bullet
  output has no entry lines, so it is the optional heading alone (the empty string when no heading
  is set). With table output, a width of zero or less throws `ArgumentException`.

Processing: (1) Omit invisible entries, then deduplicate — first occurrence of each term (case-insensitive) wins. (2)
Sort — alphabetical when `options.SortOrder == Alphabetical`; otherwise preserve file order. (3) Emit optional section
heading when `options.SectionHeading` is non-empty; heading level from `options.HeadingDepth` (1–6; values outside range
clamped by `Math.Clamp`). (4) Render as bullet list (`FormatBullets`) or table (`FormatTable`) based on
`options.Format`.

**FormatDeprecated**: Returns the formatted Markdown string for deprecated entries.

- *Parameters*: `IReadOnlyList<DeprecatedEntry> entries`; `MarkdownOptions options`.
- *Returns*: `string` — table or bullets, with optional section heading.
- *Preconditions*: `entries` and `options` are non-null.
- *Postconditions*: Entries deduplicated. An empty list gives, for table output, the header and
  separator rows and a single `| N/A | N/A |` row (no Where column, because no entry has a where
  value), and, for bullet output, the optional heading alone (the empty string without a heading).
  With `ColumnWidths` set (3 values), the separator uses all 3 weights when the Where column is
  shown, and otherwise the first 2 weights (private `DeprecatedColumnWidths`), which `BuildSeparator`
  rescales over their own total. With table output, a count other than 3 or a width of zero or less
  throws `ArgumentException`.

**FormatBullets** *(private)*: Emits one `- **{Term}**: {Definition}` line per entry, with both values passed through
`OneLine`.

- *Parameters*: `StringBuilder sb` — output builder;
  `IEnumerable<DictionaryEntry> entries` — deduplicated and sorted entries.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Bullet list entries appended to `sb`, one line per entry, without escaping; nothing is
  appended for an empty list.

**FormatTable** *(private)*: Emits a Markdown table with a header row, alignment row
(from `BuildSeparator`), and one data row per entry. Writes every header and value through `Cell`. When the entry
list is empty, emits a single `| N/A | N/A |` row.

- *Parameters*: `StringBuilder sb` — output builder;
  `IEnumerable<DictionaryEntry> entries` — deduplicated and sorted entries;
  `MarkdownOptions options` — provides `TermHeader` and `DefinitionHeader`.
- *Returns*: `void`.
- *Preconditions*: None.
- *Postconditions*: Table (including header and alignment rows) appended to `sb`.

**BuildSeparator** *(private)*: Builds the table alignment row.

- *Parameters*: `IReadOnlyList<int>? widths` — column weights or `null`; `int columns` — number of
  table columns.
- *Returns*: `string` — the separator row.
- *Preconditions*: When `widths` is non-null, its count equals `columns` (otherwise
  `ArgumentException`); every weight is positive, which the private `ValidatePositiveWidths` has
  already checked in `Format` and `FormatDeprecated` (and `TableJob.Create` checks for every job),
  so the total is never zero.
- *Postconditions*: Without widths, returns the fixed `| :--- | :--- |` (or three-column) row, so
  default output is byte-for-byte unchanged. With widths, returns `|` followed by ` :{dashes} |`
  per column, which is always a valid pipe-table separator with the left-alignment `:` kept.

Algorithm: `total = Σ weights` (as `long`); for each weight,
`dashes = max(MinimumDashes, (weight * 2 * TargetDashes + total) / (2 * total))`, which is
`weight * 100 / total` rounded half up using only 64-bit integer arithmetic, so it is
deterministic and cannot overflow for any `int` weights. Worked examples:

| Weights | Dash counts | Note |
| :--- | :--- | :--- |
| `25,75` | 25, 75 | exact |
| `1,2` | 33, 67 | rounded |
| `1,1,1` | 33, 33, 33 | total 99 |
| `1,1000` | 3, 100 | minimum wins; total 103 |
| `20,50,30` without Where | 29, 71 | first 2 rescaled |

**ValidatePositiveWidths** *(private)*: For table output only, throws
`ArgumentException("Column widths must be positive integers, but {w} was given.", "options")` for
the first width of zero or less, before any separator is built. Bullet output never calls it.

**Cell** *(private)*: Prepares a header or value for a Markdown table cell.

- *Parameters*: `string value` — the header or value.
- *Returns*: `string` — the cell text.
- *Preconditions*: None.
- *Postconditions*: The text is on one line (`OneLine` is applied first) and every pipe is escaped.

Algorithm: after `OneLine`, `EscapePipes` replaces each pipe and the run of n backslashes right before it (n ≥ 0) by
2n backslashes followed by `\|`. Markdown reads `\\` as one literal backslash, so the pipe stays
escaped whatever precedes it: `a|b` becomes `a\|b`, `a\|b` becomes `a\\\|b` and `a\\|b` becomes `a\\\\\|b`.
Backslashes that are not directly before a pipe are kept as written, so output without such a pipe does not change.

**EscapePipes** *(private)*: Escapes the pipes of one line of text in a single left-to-right pass.

- *Parameters*: `string text` — the text, already on one line.
- *Returns*: `string` — the escaped text; the text itself when it holds no pipe.
- *Preconditions*: None.
- *Postconditions*: Every pipe is preceded by an odd number of backslashes.

Algorithm: the scan counts a run of backslashes (possibly empty); when a pipe follows, it writes the run doubled and
then `\|`, otherwise it writes the run unchanged and copies the next character. Each character is visited once, so the
work is linear in the length of the text. A regular expression such as `(\\*)\|` is not used because it backtracks
over a long run of backslashes that no pipe follows, which takes quadratic time and would let a crafted dictionary
within the input size limit run for hours.

**OneLine** *(private)*: Keeps a value on one line.

- *Parameters*: `string value` — a term, definition, use, where, header or section heading.
- *Returns*: `string` — the value on one line; the value itself when it holds no line break.
- *Preconditions*: None.
- *Postconditions*: The result contains no `\r`, `\n`, U+0085, U+2028 or U+2029.

Algorithm: each match of `\s*[\r\n\u0085\u2028\u2029]\s*` (a run of white space that contains at least one line
break, so `\r\n` and the indentation after a break are part of the run) is replaced by one space, except a run at the
very start or end of the value, which is removed. A YAML literal block such as `Application\nProgramming\n`
is therefore written `Application Programming`. `FormatBullets`, `FormatTable` (through `Cell`),
`FormatDeprecated` and `AppendHeading` apply it to every value they write.

#### Error Handling

- `ArgumentNullException` — thrown when `entries` or `options` is null; these are programming
  errors.
- Heading depth values outside 1–6 are silently clamped by `Math.Clamp`.
- Pipe characters in table cells are silently escaped by `Cell`; bullet text is not escaped.
- Line breaks in any value are silently replaced by `OneLine`; they are not an error.
- An empty entry list is not an error: table output gets a single `N/A` row, bullet output has no
  entry lines.
- `ArgumentException` — thrown when table format is used with a column-width count that does not
  match the table (2 for terms, 3 for deprecated), or with a width of zero or less (which would
  otherwise give a meaningless share or divide by zero). `TableJob.Create` validates both first for
  every job, so for the generator this is a defensive contract check; a direct caller of the
  formatter receives it as an argument error. Bullet output ignores the widths and never throws for
  them.

#### Dependencies

- **DictionaryEntry** — Dictionary subsystem data model; input type carrying term and definition
  strings.
- **MarkdownOptions** — Dictionary subsystem data model; options bag controlling format, sort, and
  heading.
- **OutputFormat** — Dictionary subsystem enum; selects bullet-list vs. table rendering.
- **SortOrder** — Dictionary subsystem enum; selects file-order vs. alphabetical sort.

#### Callers

- **DictionaryGenerator.GenerateJob** — calls `MarkdownFormatter.Format(entries, job.Options)` or
  `FormatDeprecated` as the fourth step of each job's pipeline, after conflict detection confirms
  no conflicts. The options were built by `TableJob`.
- **Library callers** — any caller of the public API may format entries it loaded itself with its
  own `MarkdownOptions`.
