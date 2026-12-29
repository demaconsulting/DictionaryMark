### ConflictDetector

![Dictionary Subsystem Structure](DictionaryView.svg)

#### Purpose

`ConflictDetector.Detect` groups approved entries by term (case-insensitive, after whitespace
normalization) and orders each group by source path (ordinal) so the result does not depend on input
order. It compares the first entry of each group with the others: any difference in `definition`
(ordinal), `pos` (set), `variants` (case-insensitive set) or `visible` is a conflict. Identical
duplicates collapse. Deprecated entries are grouped the same way and compared on `use` and `where`.
Approved-versus-deprecated conflicts are not checked here (Ste100Mark enforces them). There is no
override precedence. `ConflictDetector` is a static class.

#### Data Model

N/A - static class with no instance state.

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

**FindConflicts** *(internal)*: The one place that finds conflicts; `Detect` returns its messages.

- *Parameters*: as `Detect`.
- *Returns*: `IReadOnlyList<ConflictDetector.Conflict>` — one internal `Conflict(Message, Term, Sources)` per conflict,
  sorted by ordinal comparison of the message (a `SortedDictionary` keyed by the message, so the same conflict is
  reported once): the same message as `Detect`, the term of the first entry, and the first and the other source (a
  source that is empty is left out). The generator turns each one into a `conflict` problem; the detector creates no
  problem itself, so it does not depend on the generator's types.
- *Preconditions*: `entries` is non-null.

#### Error Handling

- `ArgumentNullException` — thrown when `entries` is null; the caller must supply a non-null
  enumerable.
- Conflicts are not thrown as exceptions; they are returned as strings (`Detect`) or conflicts (`FindConflicts`) in the
  result list. The
  caller (`DictionaryGenerator`) adds a problem for each conflict to the problems of the job's `JobResult` and returns
  that result without generating output.

#### Dependencies

- **DictionaryEntry**, **DeprecatedEntry** — Dictionary subsystem data models; carry the fields
  compared for conflicts and the source path named in messages.

#### Callers

- **DictionaryGenerator.Generate** — calls `ConflictDetector.FindConflicts(approved, deprecated)` after all
  YAML files have been loaded; adds a `conflict` problem for each returned conflict to the problems of the job's
  `JobResult`, then
  returns that result without generating output.
