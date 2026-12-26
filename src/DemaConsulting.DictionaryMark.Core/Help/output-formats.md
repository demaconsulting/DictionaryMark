---
title: Output formats
summary: Lists and tables, headings, headers, sorting, column widths, and output files.
aliases:
  - output
  - format
  - markdown
  - table
  - bullets
  - headers
  - sort
  - column-widths
tags:
  - reference
order: 5
see-also:
  - dictionary-files
  - deprecated-terms
  - configuration
---
DictionaryMark writes the terms as a Markdown bullet list, the default, or as
a table (the format key, `OutputFormat`).

## Bullets

Each term prints as `- **term**: definition`.

A line break in a term or a definition, with the white space around it,
becomes one space, so each term stays one line; a line break at the start or
end is dropped. The same holds in tables and for deprecated terms.

## Tables

A table has a Term and a Definition column, left-aligned. A `|` in a cell is
escaped as `\|`, and backslashes right before a `|` are doubled first, so
`a\|b` prints as `a\\\|b` and the cell stays whole. A table without terms gets
one N/A row. Change the headers with the term-header and def-header keys.

## Heading

A heading is printed only when a section is set (the section key,
`MarkdownOptions.SectionHeading`). The depth sets its level, 1 to 6.

## Inputs

A job may name several inputs or glob patterns, to merge several files into
one list or table. A pattern that matches no file, a missing file, and an
undefined `${VAR}` in a path are errors.

In a pattern, `*` matches any characters in one name, `**` (a whole segment)
any number of folders, `?` one character, and `[abc]`, `[a-z]`, or `[!a]` one
character of a set. Braces and a leading `!` have no special meaning, and
letter case is ignored. `..` is allowed before the first wildcard, but not
after it.

## Order

- file (`SortOrder.FileOrder`): The default. Keeps the order of the files and
  of the terms in them.
- alpha (`SortOrder.Alphabetical`): Sorts the terms, ignoring letter case.

A term that appears in several inputs is printed once, as it appears first.

## Column widths

When a table is converted to HTML or PDF, the width of each column follows the
number of dashes under its header. The column widths take positive whole
numbers: exactly 2 for a terms table and 3 for a deprecated table. The dashes
are scaled to about 100 in total, with at least 3 per column, so 25,75 gives
25 and 75 dashes. A bullet list ignores the widths.

## Output file

A job with an output file writes only the Markdown to the file, replacing it,
and creates missing folders; without one, the Markdown is returned
(`JobResult.Markdown`). The file is written to a temporary file and renamed
over the old one, so a reader never sees a partial file, and a link at the
output path is replaced, never written through. On Linux and macOS the new
file keeps the permissions of the old one.

In WSL, an output in a Windows folder under /mnt (the DrvFs file system)
fails with `it changed while it was being checked`, although the file may
already hold the new Markdown. Do not rely on that file: write the output to a
Linux folder, such as one below your home folder, and copy it to /mnt
afterwards.

Relative paths are taken from the base folder of the job (more in
[[configuration]]).
