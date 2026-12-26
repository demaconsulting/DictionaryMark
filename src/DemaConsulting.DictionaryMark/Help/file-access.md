---
extends: file-access
examples:
  - name: confined
    kind: source
    language: yaml
    save-as: dictionarymark.yaml
    description: A configuration whose table stays in its folder.
    content: |
      tables:
        - input: terms.yaml
          output: out/terms.md
  - name: untrusted
    kind: source
    language: yaml
    save-as: untrusted.yaml
    description: A configuration that reads a file outside its folder.
    content: |
      tables:
        - input: ../outside.yaml
          output: out.md
  - name: allowed
    kind: command
    language: shell
    description: Allow only the current folder. The table is written.
    content: '{{tool}} --config dictionarymark.yaml --allow-root .'
  - name: denied
    kind: command
    language: shell
    description: The input outside the folder is refused. Exits 1.
    content: '{{tool}} --config untrusted.yaml --allow-root .'
    exit: 1
    expect: 'file-access-denied'
  - name: bad-mode
    kind: command
    language: shell
    description: An unknown mode is an error. Exits 1.
    content: '{{tool}} --config dictionarymark.yaml --file-access root'
    exit: 1
    expect: 'is not a value of --file-access'
  - name: any-with-root
    kind: command
    language: shell
    description: The any mode does not take --allow-root. Exits 1.
    content: '{{tool}} --config dictionarymark.yaml --allow-root . --file-access any'
    exit: 1
    expect: 'cannot be used together'
---

## Command line

The command line is trusted. To keep the tables inside the current folder:

```shell
{{tool}} --config dictionarymark.yaml --allow-root .
```

Choose the mode with --file-access MODE, in any letter case; when it is
repeated, the last value wins. roots,no-symlinks is the same as no-symlinks,
in either order. Name an allowed folder with --allow-root DIR, which may be
repeated and must exist; a relative folder is taken from the current folder.
--allow-root alone implies roots, and with no-symlinks it names the folders of
that mode. Without --allow-root, the current folder and the folder of the
configuration file are allowed.

--allow-root with any is an error (example: [[#any-with-root]]), and so is a
network folder. These mistakes are reported before any input is read and are
always printed.

--accept-reduced-guarantees lets a contained mode use a container's overlay or
inputs on a WSL /mnt drive, and prints a `Warning:` line for each table that
used one; without a contained mode it is an error.

A relative --input or --output that the root key moves, when no --root is
given, is judged. --config, --log, --results, absolute command-line paths,
and any command-line path when --root is given are not.

A denied file exits 1 (example: [[#denied]]). The tool refuses `${VAR}` in
every mode except any.
