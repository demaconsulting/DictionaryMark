---
title: Deprecated terms
summary: The YAML format of deprecated terms and the table that lists them.
aliases:
  - deprecated
  - retired
  - kind
tags:
  - reference
order: 4
see-also:
  - dictionary-files
  - output-formats
examples:
  - name: sample
    kind: source
    language: yaml
    save-as: deprecated.yaml
    description: A file of two deprecated terms.
    content: |
      bench mode:
        use: Test Mode
        where: Product A
      setup screen:
        use: Settings page
---
A deprecated-terms file lists terms that must not be used, each with the term
to use instead (full file: [[#sample]]). Read it with the deprecated kind (the
kind key, `InputKind.Deprecated`), which applies to every input of a table
job.

## Entries

The root is a YAML mapping of terms to objects. Each object has these keys and
no definition:

- use: Required, the term to use instead; not empty.
- where: Optional, where the term was used.

Any other key is an error that names the term and the file.

## Table

The default headers are Not used, Use instead, and Where it was used. Change
them with the term-header, use-header, and where-header keys; def-header does
not apply. The where column is printed only when at least one entry has where.

## Bullets

Each term prints as `- **term**: use`, followed by `(where: ...)` when the
entry has where.

## Column widths

The column-widths key takes exactly 3 values for a deprecated table. When the
where column is left out, the third value is dropped and the other two are
scaled to the full width.

## Several files

The same deprecated term may appear in several files when use and where are
the same; otherwise it is a conflict, which is an error.
