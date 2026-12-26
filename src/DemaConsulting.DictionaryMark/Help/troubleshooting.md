---
title: Troubleshooting
summary: Error messages, a silent failure, and fixes for common mistakes.
aliases:
  - errors
  - problems
  - conflicts
tags:
  - troubleshooting
order: 9
see-also:
  - dictionary-files
  - configuration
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
Find the message you see, then apply the fix after it. Each of these errors
exits 1.

- `Conflict: term '...' differs in ...`: The same term has different entries
  in two inputs (example: [[#conflict]]). The message names the fields that
  differ and both files. Make the entries identical, or remove one of them
  (more in [[dictionary-files]]).
- `matched no files` or `was not found`: A pattern matched nothing, or a file
  does not exist. Check the current folder, or the folder of the
  configuration file for its tables. Quote a glob pattern so that the shell
  does not expand it.
- `Invalid YAML in file ...`: A dictionary file is not valid. The message
  names the file and the term, such as a rich entry without a definition
  (example: [[#bad-entry]]), an unknown key, or a wrong value.
- `Config file '...': ...`: The configuration file has a problem, such as an
  unknown key (example: [[#bad-config]]). The message names the file, the
  key, and the table job when the key is in one. Nothing is generated.
- `Unsupported argument 'help'`: `help` is the help command only as the first
  argument (example: [[#help-not-first]]); anywhere else it is an unknown
  argument.
- `Invalid input pattern`: A glob pattern breaks the pattern rules, such as
  `**` inside a name or `..` after a wildcard (more in [[output-formats]]).
- `file-access-denied`: The file-access mode refused an input or output of a
  table, for the reason that follows, such as `it is outside the allowed
  folders` or `it has more than one hard link` (more in [[file-access]]).
- `is not on a file system known to be local`: A contained file-access mode
  cannot confine files on a network share, a container's overlay file system,
  FAT, exFAT, HFS+, FUSE, or a WSL /mnt drive. Move the files to a local disk,
  a bind-mounted volume, or a tmpfs, or use --file-access any for a
  configuration file you trust (more in [[file-access]]).
- `it changed while it was being checked` for an output in WSL: the output is
  in a Windows folder under /mnt, where the atomic write of an output fails
  even when the file was written. Write the output to a Linux folder and copy
  it (more in [[output-formats]]).

## Other symptoms

Nothing is printed, but the exit code is 1: --silent hides the errors found
while generating (example: [[#silent-error]]). Add --log FILE to keep them.

The Markdown starts with the banner: output printed to the console follows the
banner of the tool. Use --output FILE to write only the Markdown.
