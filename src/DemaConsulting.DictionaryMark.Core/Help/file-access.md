---
title: File access
summary: Confine the files that a configuration file may read and write.
aliases:
  - security
  - allow-root
  - roots
  - no-symlinks
  - trust
tags:
  - reference
order: 7
see-also:
  - configuration
  - troubleshooting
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
The file-access mode limits the files that a configuration file can make the
tool read and write. The command line is trusted, and the content of a
configuration file is not, because it may come from a pull request or a shared
repository. To keep the tables inside the current folder:

```shell
{{tool}} --config dictionarymark.yaml --allow-root .
```

## Modes

Each mode says which files the tables may read and write:

- any: The default. Every regular local file; links are followed.
- roots: Only files inside the allowed folders. A link is followed only when
  it stays inside them.
- no-symlinks: Only files inside the allowed folders, and none reached through
  a symbolic link or junction.
- roots,no-symlinks: The same as no-symlinks, in either order.

Every mode but any is a contained mode.

## Options

Choose the mode with --file-access MODE, in any letter case; when it is
repeated, the last value wins. Name an allowed folder with --allow-root DIR,
which may be repeated and must exist; a relative folder is taken from the
current folder. --allow-root alone implies roots, and with no-symlinks it
names the folders of that mode. Without --allow-root, the current folder and
the folder of the configuration file are allowed.

--allow-root with any is an error (example: [[#any-with-root]]), and so is a
network folder. These mistakes are reported before any input is read and are
always printed.

## What is judged

The mode judges every input, including every match of a glob pattern, and
every output of the tables of a configuration file. It also judges a relative
--input or --output that the root key of the file moves, when no --root is
given.

It does not judge --config, --log, --results, absolute command-line paths, or
any command-line path when --root is given.

## Denied files

A denied input or output fails its table with `file-access-denied` and a
reason, such as `it is outside the allowed folders`, and writes nothing; the
other tables still run, and the exit code is 1. A file without a wildcard is
judged before it is looked up, so it is refused whether or not it exists
(example: [[#denied]]). A glob pattern that starts outside the allowed folders
is refused before anything outside is listed.

## Contained modes

The contained modes also refuse a file with more than one hard link, a file on
another mounted file system inside an allowed folder, and on Windows a short
(8.3) name such as TERMS~1. They need a file system known to be local: NTFS
or ReFS on Windows, APFS on macOS, and ext4, XFS, Btrfs, F2FS, ZFS, or tmpfs
on Linux. A network share, the overlay file system of most containers, FAT,
exFAT, HFS+, FUSE, and the WSL /mnt drives are refused, and an allowed folder
on one is an error before any input is read. Place the files on a local disk,
a bind-mounted volume, or a tmpfs, or use --file-access any for a file you
trust.

They also need Windows, or Linux or macOS on x64 or Arm64.

## Always refused

In every mode, including any, the tables may not use network paths, device
paths, alternate data streams, control characters, or anything but a regular
file, and an input may not be larger than 16 MiB. Everywhere, also on the
command line, a drive-relative path such as `C:docs` and a root-relative path
such as `\docs` are refused.

## Links and environment variables

no-symlinks trusts the allowed folders and the folders above them, and refuses
a link below them. A link to a folder met by `**` is entered in any, in roots
only when it stays inside, and refused in no-symlinks. Each folder is visited
once, so a link loop does not repeat.

Every mode except any refuses `${VAR}` in the root, input, and output of the
file, so that the file cannot read the environment of the process.

## Outputs

Every output is written to a temporary file and renamed over the old one, so a
reader never sees a partial file. A link at the output path is replaced, never
written through. On Linux and macOS the new file keeps the permissions of the
old one.
