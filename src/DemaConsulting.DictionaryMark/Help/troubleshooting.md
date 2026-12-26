---
extends: troubleshooting
summary: Error messages, a silent failure, and fixes for common mistakes.
see-also:
  - command-line
examples:
  - name: conflict
    kind: command
    language: shell
    description: Two files define one term differently. Exits 1.
    content: '{{tool}} --input "conflict-*.yaml"'
    exit: 1
    expect: "Conflict: term 'API' differs in definition"
  - name: no-match
    kind: command
    language: shell
    description: A pattern that matches no file. Exits 1.
    content: '{{tool}} --input "*.yml"'
    exit: 1
    expect: 'matched no files'
  - name: missing
    kind: command
    language: shell
    description: A file name that does not exist. Exits 1.
    content: '{{tool}} --input absent.yaml'
    exit: 1
    expect: 'was not found'
  - name: bad-entry
    kind: command
    language: shell
    description: A rich entry without a definition. Exits 1.
    content: '{{tool}} --input bad-entry.yaml'
    exit: 1
    expect: "'definition' is required"
  - name: bad-config
    kind: command
    language: shell
    description: A configuration file with an unknown key. Exits 1.
    content: '{{tool}} --config bad-config.yaml'
    exit: 1
    expect: "unknown key 'theme'"
  - name: silent-error
    kind: command
    language: shell
    description: With --silent the error is hidden. Still exits 1.
    content: '{{tool}} --silent --input absent.yaml'
    exit: 1
  - name: help-not-first
    kind: command
    language: shell
    description: help after an option is not the help command. Exits 1.
    content: '{{tool}} --silent help'
    exit: 1
    expect: "Unsupported argument 'help'"
---

## Command line

Each of these errors exits 1 (examples: [[#conflict]], [[#bad-entry]], and
[[#bad-config]]). For `matched no files` or `was not found`, also check the
current folder for --input, and quote a glob pattern so that the shell does
not expand it. Choose the any mode with --file-access any. Accept reduced
guarantees with --accept-reduced-guarantees; each table that used them prints
a `Warning: ... file access ran with reduced guarantees` line and still runs.

- `Unsupported argument 'help'`: `help` is the help command only as the first
  argument (example: [[#help-not-first]]); anywhere else it is an unknown
  argument.

## Other symptoms

Nothing is printed, but the exit code is 1: --silent hides the errors found
while generating (example: [[#silent-error]]). Add --log FILE to keep them.

The Markdown starts with the banner: output printed to the console follows the
banner of the tool. Use --output FILE to write only the Markdown.
