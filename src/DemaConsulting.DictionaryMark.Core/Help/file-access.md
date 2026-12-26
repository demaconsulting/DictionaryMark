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
---
The file-access mode limits the files that the tables of a configuration file
can read and write. The caller is trusted, and the content of a configuration
file is not, because it may come from a pull request or a shared repository.
The mode is the FileScope `ScopeOptions` (`LinkMode` and `Roots`) that the
caller passes to `DictionaryGenerator`.

## Modes

Each mode says which files the tables may read and write:

- any (`LinkMode.Follow`, no roots): The default. Every regular local file;
  links are followed.
- roots (`LinkMode.Within` with `Roots`): Only files inside the allowed
  folders. A link is followed only when it stays inside them.
- no-symlinks (`LinkMode.Block` with `Roots`): Only files inside the allowed
  folders, and none reached through a symbolic link or junction.

Every mode but any is a contained mode.

## What is judged

The mode judges every input, including every match of a glob pattern, and
every output of the tables of a configuration file (`TableJob.IsJudged`). It
also judges a relative path of a job that the caller builds when the root key
of the file is its base. A path that the caller names goes through a trusted
scope, which works on any file system.

## Denied files

A denied input or output fails its table with `file-access-denied` and a
reason, such as `it is outside the allowed folders`, and writes nothing; the
other tables still run. A file without a wildcard is judged before it is
looked up, so it is refused whether or not it exists. A glob pattern that
starts outside the allowed folders is refused before anything outside is
listed.

## Contained modes

The contained modes also refuse a file with more than one hard link, a file on
another mounted file system inside an allowed folder (allow the mounted folder
itself), and on Windows a short (8.3) name such as TERMS~1. They need a file
system known to be local: NTFS or ReFS on Windows, APFS on macOS, and ext4,
XFS, Btrfs, F2FS, ZFS, or tmpfs on Linux. A network share, the overlay file
system of most containers, FAT, exFAT, HFS+, FUSE, and the WSL /mnt drives
are refused, and an allowed folder on one is an error before any input is
read. Place the files on a local disk, a bind-mounted volume, or a tmpfs, or
use the any mode for a file you trust. A caller that accepts reduced
guarantees (`ScopeOptions.AcceptReducedGuarantees`) may use those file
systems; each job then reports `JobResult.ReducedGuarantees`, because a link
changed there by another computer may go unnoticed.

They also need Windows, or Linux or macOS on x64 or Arm64.

## Always refused

In every mode, including any, the tables may not use network paths, device
paths, alternate data streams, control characters, or anything but a regular
file, and an input may not be larger than 16 MiB. Everywhere, also in paths
that the caller names, a drive-relative path such as `C:docs` and a
root-relative path such as `\docs` are refused.

## Links and environment variables

no-symlinks trusts the allowed folders and the folders above them, and refuses
a link below them. A link to a folder met by `**` is entered in any, in roots
only when it stays inside, and refused in no-symlinks. Each folder is visited
once, so a link loop does not repeat.

A caller that does not trust the file refuses `${VAR}` in its root, input, and
output (`allowEnvironmentVariables: false`), so that the file cannot read the
environment of the process.

## Outputs

Every output is written to a temporary file and renamed over the old one, so a
reader never sees a partial file. A link at the output path is replaced, never
written through. On Linux and macOS the new file keeps the permissions of the
old one.
