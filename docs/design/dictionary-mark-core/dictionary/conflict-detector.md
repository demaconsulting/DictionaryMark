### ConflictDetector

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`ConflictDetector.Detect` groups approved entries by a normalized term key and puts each group in a total order, so the
result does not depend on input order even when several entries share a source path or have none. The key is the term
with leading and trailing whitespace trimmed and every run of internal whitespace collapsed to one space, compared
case-insensitively (`StringComparer.OrdinalIgnoreCase`), so `API  Key`, ` api key` and `API Key` are one term. This is
the normalization `YamlDictionaryLoader` applies to the terms it loads, so entries that a library caller builds directly
are compared exactly like loaded ones. It compares the first entry of each group with the others: any difference in
`definition` (ordinal), `pos` (set), `variants` (case-insensitive set) or `visible` is a conflict. Identical duplicates
collapse. A message names the term as written in the first entry of its group (after the total ordering). Deprecated
entries are grouped by the same normalized key, separately from the approved entries, and compared on `use` and `where`.
Approved-versus-deprecated conflicts are not checked here (Ste100Mark enforces them). There is no override precedence.
`ConflictDetector` is a public static class of the library; it is pure and thread-safe.

#### Data Model

N/A - static class with no instance state. The private `NormalizeTerm` (trim, then collapse each
whitespace run to one space with a source-generated regular expression) produces the grouping key.

#### Key Methods

**Detect**: Applies the shared conflict rule.

- *Parameters*: `IEnumerable<DictionaryEntry> entries` — approved entries from all loaded files;
  `IEnumerable<DeprecatedEntry>? deprecated` — optional deprecated entries.
- *Returns*: `IReadOnlyList<string>` — sorted (ordinal) conflict messages; empty when none.
- *Preconditions*: `entries` is non-null.
- *Postconditions*: Messages have these shapes (sources are full resolved paths):
  `Conflict: term '{T}' differs in {fields} between {A} and {B}.` (fields in the order definition,
  pos, variants, visible), `Conflict: deprecated term '{T}' differs in use, where between {A} and
  {B}.` An entry without a source is shown as `<unknown>`.

Thread-safe — all state is method-local.

**OrderApproved** *(private)*: Puts the approved entries of one same-term group in a total order.

- *Parameters*: `IEnumerable<DictionaryEntry> group` — the entries of one normalized term.
- *Returns*: `List<DictionaryEntry>` — the entries in their total order.
- *Preconditions*: None.
- *Postconditions*: The order depends only on the field values, never on the input order.

Algorithm: order by `Source`, then `Term`, `Definition`, `Pos` (its values joined with a line feed in the order
given), `Variants` (joined the same way), all by ordinal comparison, and finally `Visible` (`false` before
`true`); a missing source sorts first. Ordering by source alone would leave entries with the same source, or none, in
input order, so the entry compared against and the term named in the message would depend on the caller's order.

**OrderDeprecated** *(private)*: Puts the deprecated entries of one same-term group in a total order.

- *Parameters*: `IEnumerable<DeprecatedEntry> group` — the entries of one normalized term.
- *Returns*: `List<DeprecatedEntry>` — the entries in their total order.
- *Preconditions*: None.
- *Postconditions*: The order depends only on the field values, never on the input order.

Algorithm: order by `Source`, then `Term`, `Use` and `Where` (a missing where as the empty string), all by
ordinal comparison.

#### Error Handling

- `ArgumentNullException` — thrown when `entries` is null; the caller must supply a non-null
  enumerable.
- Conflicts are not thrown as exceptions; they are returned as strings in the result list. The
  caller (`DictionaryGenerator`) turns each message into a `GenerationError` of kind `Conflict`
  (with the full path of a judged file replaced by the path as written) and returns early without
  generating output.

#### Dependencies

- **DictionaryEntry**, **DeprecatedEntry** — Dictionary subsystem data models; carry the fields
  compared for conflicts and the source path named in messages.

#### Callers

- **DictionaryGenerator.GenerateJob** — calls `ConflictDetector.Detect(approved, deprecated)` after all
  YAML files of the job have been loaded; reports every returned message as a `Conflict` error of the
  job, then returns early without generating output.
- **Library callers** — any caller of the public API may check entries it loaded itself.
