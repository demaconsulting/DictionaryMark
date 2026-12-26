---
title: Command-line options
summary: Every option of the tool, the order of a run, errors, and exit codes.
aliases:
  - options
  - flags
  - usage
  - exit-codes
tags:
  - reference
order: 2
see-also:
  - output-formats
  - configuration
  - troubleshooting
examples:
  - name: usage
    kind: command
    language: shell
    description: Print the short usage text. It ends with a pointer to this help.
    content: '{{tool}} --help'
    expect: "Run '{{tool}} help' for topics and examples."
  - name: no-input
    kind: command
    language: shell
    description: Without options the tool prints a hint and exits 0.
    content: '{{tool}}'
    expect: 'No input files specified.'
  - name: silent-log
    kind: command
    language: shell
    description: Hide the console output and keep it in a log file.
    content: '{{tool}} --silent --log output.log --input terms.yaml'
  - name: unknown-option
    kind: command
    language: shell
    description: An unknown option is printed even with --silent. Exits 1.
    content: '{{tool}} --silent --unknown'
    exit: 1
    expect: "Error: Unsupported argument '--unknown'"
  - name: missing-value
    kind: command
    language: shell
    description: An option without its value is an error. Exits 1.
    content: '{{tool}} --input'
    exit: 1
    expect: '--input requires an input file pattern'
---
Every operation is an option, and options may be given in any order. The only
command is `{{tool}} help`. Common runs:

```shell
{{tool}} --input terms.yaml --format table --output glossary.md
{{tool}} --config dictionarymark.yaml
{{tool}} --validate --results validation.trx
```

## General options

- -v, --version: Print only the version.
- -?, -h, --help: Print the short usage text.
- --silent: Hide console output. Errors still set exit code 1.
- --log FILE: Also write the output to a file, replacing it. A missing folder is created.
- --validate: Run the self-tests (more in [[self-validation]]).
- --results FILE: Write the self-test results as .trx or .xml. --result is another name for it.
- --depth N: Heading level, 1 to 6, of the output; default 1.

## Options that generate Markdown

- -i, --input PATTERN: A dictionary file or glob pattern. Repeatable.
- -o, --output FILE: The Markdown file; default the console.
- -f, --format FORMAT: bullets (default) or table.
- -s, --section TEXT: The text of a heading above the output.
- --sort ORDER: file (default) or alpha.
- --kind KIND: terms (default) or deprecated.
- --term-header TEXT: The header of the term column.
- --def-header TEXT: The header of the definition column. --definition-header is another name for it.
- --use-header TEXT: The header of the use column.
- --where-header TEXT: The header of the where column.
- --column-widths LIST: Relative column widths, such as 25,75.
- --config FILE: A configuration file of defaults and tables.
- --root DIR: The base folder of relative paths.
- --file-access MODE: The files that a configuration may use.
- --allow-root DIR: A folder those files may be in. Repeatable.
- --accept-reduced-guarantees: Let a contained mode use file systems not known to be local, with a warning.

The formats and headers are in [[output-formats]], deprecated terms in
[[deprecated-terms]], --config and --root in [[configuration]], and the last
three options in [[file-access]].

## Names and values

Option names are exact. The values of --format, --sort, --kind, and
--file-access ignore letter case. --input and --allow-root may be repeated,
--config and --root may be given only once, and for any other option the last
value wins.

## Order of a run

--version, when all arguments are valid, prints only the version and skips
everything else. It still needs the --config file, the --root and
--allow-root folders, and the --log file to be usable, because the tool checks
them before the run starts.

Otherwise the tool prints a banner, then handles the first of --help,
--validate, and the generation of Markdown. Without an input or a
configuration with tables, it prints a hint and exits 0 (example:
[[#no-input]]).

## Errors that are always printed

These stop the run before --silent and --log take effect. They print
`Error: ...`, are never logged, and exit 1 (example: [[#unknown-option]]):

- An unknown argument.
- An option without its value, or with a wrong value. Another option of the
  tool in place of the value counts as missing.
- A repeated --config or --root, or a wrong number of column widths.
- A mistake in the file-access options, or a missing --root folder.
- Any problem in the configuration file.
- A log file that cannot be opened.

## Errors that --silent hides

A missing input, a conflict, invalid YAML in a dictionary, a failed write, and
a failed self-test are found during the run. --silent hides them on the
console, the --log file still gets them, and the exit code is still 1.
--silent also hides Markdown written to the console, so with --log the
Markdown goes to the log file only (example: [[#silent-log]]).

## Exit codes and help

0 means success, and 1 means any error. The help command exits 0, or 2 for an
unknown topic or a wrong help argument. `help` is a command, not an option,
and must be the first argument; --silent and --log do not apply to it.
