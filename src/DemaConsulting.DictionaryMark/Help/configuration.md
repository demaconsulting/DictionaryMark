---
extends: configuration
examples:
  - name: run
    kind: command
    language: shell
    description: Write every table of the configuration file.
    content: '{{tool}} --config dictionarymark.yaml'
  - name: override
    kind: command
    language: shell
    description: Write every table as a bullet list instead.
    content: '{{tool}} --config dictionarymark.yaml --format bullets'
  - name: with-input
    kind: command
    language: shell
    description: A file with tables does not take --input. Exits 1.
    content: '{{tool}} --config dictionarymark.yaml --input terms.yaml'
    exit: 1
    expect: 'because it defines table jobs'
---

## Command line

Pass the file with --config FILE:

```shell
{{tool}} --config dictionarymark.yaml
```

log, results, validate, silent, version, and help are command-line options
only. The command-line options are the settings of the caller, so
--format bullets writes every table as a bullet list (example:
[[#override]]).

Without tables, the inputs and output come from --input and --output. With
tables, --input and --output are errors (example: [[#with-input]]); --silent
and --log are allowed.

--root DIR is the root folder of the caller and wins over the root key.
Neither moves --config, --log, or --results, which are taken from the current
folder.

A failed job makes the run exit 1. A problem in the file is always printed,
even with --silent. The tool expands `${VAR}` only in the default file-access
mode, any; every other mode refuses it.
