# Introduction

This document contains the build notes for DictionaryMark.

## Purpose

This document provides a record of the changes, new features, and bug fixes included
in this release of DictionaryMark. It also records the versions of all tools used in
the build pipeline, providing traceability between the software artifacts and the
environment that produced them.

## Scope

This build notes report covers:

- Version information and commit details for this release
- Changes and new features implemented since the previous version
- Bugs fixed in this release
- Versions of all tools used in the build and compliance pipeline
- The software bills of materials (SBOMs) of the DictionaryMark.Core library and DictionaryMark tool packages, which
  list the components each ships and the build-time tools recorded in it

The two Dependency Report sections list the components shipped in each package and its build-time dependencies; their
embedded CycloneDX and SPDX SBOMs conform to the NTIA 2021 minimum elements, and a release also attaches them as
standalone files.

## Behavior Changes

DictionaryMark reads dictionary files and the configuration file as strict YAML 1.2 with the Core schema, and accepts
no relaxed input. The following input, which was accepted before, is now an error, reported as invalid YAML naming the
file. No real dictionary or configuration file known to DEMA Consulting uses any of it.

- **A second YAML document** (YAML 1.2 section 9.2: a stream may hold several documents, but a dictionary file or a
  configuration file is defined as one). It used to be checked and then ignored. It is refused where it starts, with
  `Expected 'StreamEnd', got 'DocumentStart'`.
- **A tag outside the YAML Core schema** (section 10.3: the Core schema defines only `!!null`, `!!bool`, `!!int`,
  `!!float`, `!!str`, `!!seq`, and `!!map`), such as `!foo` or `!!timestamp`. It used to be accepted and its text
  used. It is refused with `Encountered an unresolved tag`.
- **A Core tag that does not match its value** (section 10.3.2: a tagged scalar must be a value of that tag's type),
  such as `!!int abc` or `!!bool yes`. It used to be accepted and its text used. It is refused with
  `The tag ... does not match the value`.
- **A `visible` value that is not a plain Core boolean** (section 10.3.2: `true`, `True`, `TRUE`, `false`, `False`,
  `FALSE`). It used to be read case-insensitively, trimmed, and quoted, so `tRuE`, `" false"` and `"false"` were
  accepted; they are now an error. A tag does not change this: `!!str false` is text.
- **A `depth` or `column-widths` value that is not a plain decimal integer** (section 10.3.2). It used to be read from
  the text of any scalar, so `"3"` and `'25'` were accepted; they are now an error, as is a value tagged `!!str`.
  `0x3`, `0o3`, `1_0`, `3.0`, and `+3` were already refused.
- **A null spelled `~`, `null`, `Null` or `NULL` as a path** (`root`, `input`, `output`). It used to be taken as the
  text of a path; a plain null of the Core schema (section 10.3.2) is not a string, so it is now refused like an empty
  value.
- **A null spelled `Null` or `NULL`** is a null of the Core schema (section 10.3.2), as `null` and `~` always were. It
  used to be text in a configuration file (`section: Null`), and `nULL` was a null in a dictionary file; now the
  Core spellings are nulls and `nULL` is text.

A key repeated within one mapping was already an error, and a `<<` merge key is not expanded: it is reported as an
unknown key.

### Input Files That Differ Only in Letter Case (#120)

Input files whose names differ only in letter case, such as `Terms.yaml` and `terms.yaml`, were silently reduced to one
on case-sensitive file systems (Linux): the matched files were collected in a set that ignored letter case, so the
terms of the other file disappeared from the output and its conflicts were never reported. They are all read now, and a
term defined differently in two of them is a conflict that names both files.

Where the file system ignores letter case (the default on Windows and macOS), two spellings of one file are still one
input. Whether two names are one file or two is now asked of the file system rather than decided from the name of the
operating system, so it also holds for a case-insensitive Linux mount or a case-sensitive Windows or macOS folder. A
merge is no longer silent: the tool writes `Warning: Input file '...' is the same file as '...'` to standard error, and
the exit code stays 0. The messages of a table job name each of two case-distinct files by its own text. The order of
the input files is unchanged (ordinal, ignoring case), with files that differ only in case in ordinal order.

### Structured Problems for In-Process Hosts (#126)

`JobResult` and `GenerationResult` have a new `Problems` list of `GenerationProblem` records next to the `Errors`
strings, which are unchanged and now derived from the records: a stable `Code` (the documented set in
`GenerationProblemCodes`: `no-input-files`, `input-not-found`, `invalid-input-pattern`, `file-access-denied`,
`read-failed`, `invalid-yaml`, `invalid-content`, `conflict`, `invalid-output-path`, `write-failed`, `table-jobs-failed`
and `duplicate-input`), a `Severity` (`ProblemSeverity`), the `Message`, the `Files` (a conflict lists both files;
`File` is the first), the one-based `Line` and `Column` of a YAML error, and the `Term` of a conflict or of an invalid
entry. The loader's new public `InvalidEntryException` (an `InvalidOperationException`, so existing handlers keep
working) carries that term; code that asserts the exact exception type of an invalid entry must expect it. The messages
the tool prints are unchanged, except for the warning above. `Problems` also holds the warnings found while a job ran,
also those of a job that then failed; `Errors` holds only errors. A path from a configuration file is shown as written
in `Problems`, as it is in the messages.

The tool has a new `Warning:` line, written to standard error without changing the exit code.

## References

- [DictionaryMark releases](https://github.com/demaconsulting/DictionaryMark/releases)
