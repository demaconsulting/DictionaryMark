## DictionaryMarkHelp

![DictionaryMarkCore Structure](DictionaryMarkCoreView.svg)

### Purpose

`DictionaryMarkHelp` provides the help cards of the library as a DemaConsulting.HelpCards source and catalog, so a host
application can show the library's guidance on the dictionary file formats, the output formats, the configuration file,
file access, and troubleshooting, or import it into its own help and add its own text. The cards describe the library in
library terms (configuration keys and API types) and carry no command-line text, because the library serves hosts that
have no command line. It is a public static class in the root namespace `DemaConsulting.DictionaryMark`.

### Data Model

**SourceName**: `string` constant — `dictionarymark-core`, the `name` of the `_source.md` of the cards, which every
library card carries as its source.

**RootIds**: `IReadOnlyList<string>` (static, read-only) — `dictionary-files`, `deprecated-terms`, `output-formats`,
`configuration`, `file-access`, and `troubleshooting`, in the order they are listed. The library catalog expects exactly
these roots, so a root card cannot be added or removed without this list being updated.

**PurposeTags**: `IReadOnlyList<string>` (static, read-only) — `tutorial`, `reference`, and `troubleshooting`; the
closed tag vocabulary. Every card, including a host card in the same catalog, carries one of these tags and no other
tag.

**Source**: `HelpSource` (static) — the cards embedded in the library assembly. Creating the source reads nothing; the
cards are read when a catalog is created from it.

**LibraryCatalog**: `Lazy<HelpCatalog>` (private, static) — the catalog of the library cards alone, built on first use
with `LazyThreadSafetyMode.ExecutionAndPublication` from `Configure` and the expected roots `RootIds`. It is declared
after the members it reads, so they are initialized first.

**Catalog**: `HelpCatalog` (static) — the value of `LibraryCatalog`.

**Help cards**: the Markdown files under `src/DemaConsulting.DictionaryMark.Core/Help/`, embedded by the HelpCards build
targets as the resources `DemaConsulting.DictionaryMark.Core.Help/<path>`: `_source.md` and one card per root. A card
has no command-line text: it names no tool command or option and has no command example. A host adds that text with an
overlay (`extends:`). The rules for writing the cards are in the *Help Cards* section of `CONTRIBUTING.md`.

Invariants: every member is immutable; the catalog is built at most once.

### Key Methods

**Configure**: Adds the library cards to a catalog builder.

- *Parameters*: `HelpCatalogBuilder builder` — the builder to configure; not null.
- *Returns*: `HelpCatalogBuilder` — the same builder, for chaining.
- *Preconditions*: None. Performs no I/O.
- *Postconditions*: The builder has `Source` added and the closed tag vocabulary `PurposeTags` as both the allowed and
  the required tags. No expected roots are set, so a host can expect `RootIds` followed by its own roots.

It is the one place that says how the library cards are composed, so the library catalog, a host's combined catalog,
and the validation tests compose them the same way. A host calls it before adding its own source that imports
`Source`, because HelpCards requires an imported source to be added first; the library roots are then listed before
the host roots.

**Catalog** (getter): Returns the catalog of the library cards, building it on first use.

- *Returns*: `HelpCatalog` — immutable and safe to share between threads.
- *Postconditions*: Later calls return the same instance.

### Error Handling

`Configure` throws `ArgumentNullException` for a null builder. `Catalog` throws `HelpCatalogException` when an embedded
card is defective; the unit tests build and validate the catalog, so a defect fails the build rather than a host. A host
card that breaks the tag vocabulary fails the host's catalog with the HelpCards rule `tag-unknown` or `tag-required`.
Nothing is handled locally.

### Dependencies

- **DemaConsulting.HelpCards** (OTS) — `HelpSource`, `HelpCatalog`, `HelpCatalogBuilder`, and the build targets that
  embed the cards; see *DemaConsulting.HelpCards*.

### Callers

- **HelpCommand** (DictionaryMark system) — imports `Source` into the tool's help source, composes the catalog with
  `Configure`, and lists `RootIds` first in its root cards.
