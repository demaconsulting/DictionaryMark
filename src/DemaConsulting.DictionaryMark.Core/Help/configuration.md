---
title: Configuration file
summary: 'The configuration file: formatting defaults, table jobs, root, and precedence.'
aliases:
  - config
  - config-file
  - tables
  - jobs
  - root
  - precedence
tags:
  - reference
order: 6
see-also:
  - output-formats
  - file-access
  - troubleshooting
examples:
  - name: sample
    kind: source
    language: yaml
    save-as: dictionarymark.yaml
    description: Defaults and two table jobs, one of deprecated terms.
    content: |
      format: table
      depth: 2
      sort: alpha
      column-widths: [25, 75]
      tables:
        - input: "*terms.yaml"
          output: generated/glossary.md
          section: Glossary
        - input: retired.yaml
          output: generated/retired.md
          section: Retired Terms
          kind: deprecated
          column-widths: [20, 50, 30]
---
A configuration file keeps the formatting options, and optionally the table
jobs, in a YAML file beside the dictionaries (full file: [[#sample]]).
`ConfigFile.Load` reads it, and `TableJob.FromConfigFile` makes its jobs.

## Keys

- Formatting keys: format, section, depth, sort, kind, term-header,
  def-header (or definition-header, not both), use-header, where-header, and
  column-widths as a YAML list. They may be given at the top level, as
  defaults, or in a job, and their values follow the rules in
  [[output-formats]] and [[deprecated-terms]].
- root: The base folder of relative paths. Top level only.
- tables: A non-empty list of jobs. Top level only. Each job needs input, a
  pattern or a list of patterns, and output.

Any other key is an error, and so are input and output at the top level.

## Precedence

Settings that the caller passes (the overrides of `TableJob.FromConfigFile`)
apply to every job and win over the key of the job, which wins over the
top-level key, which wins over the default.

## With or without tables

Without tables, the file supplies only defaults and root, for jobs that the
caller builds (`TableJob.Create`). With tables, the file decides the inputs
and outputs.

## Paths

Relative paths in the file are taken from the folder of the file, or from root
when it is set; a relative root is taken from the folder of the file. A root
folder that the caller passes (`rootDirectory`) wins over the root key. An
output file replaces an existing one, and missing folders are created.

## Jobs and errors

Every job runs, even after another fails, and a job writes its output only when
it succeeds.
A failure names the job, as in `table job 2 ('generated/retired.md')`, and the
result ends with `Error: 1 of 2 table jobs failed.`

A problem in the file itself, such as an unknown key or a wrong value, fails
`ConfigFile.Load` (`InvalidOperationException`) before any job runs. The
message names the file, the key, and the job when the key is in one.

## Environment variables

`${VAR}` in the root, input, and output of the file is expanded only when the
caller allows it (`allowEnvironmentVariables` of `ConfigFile.Load`); otherwise
it is an error (more in [[file-access]]).
