---
title: Troubleshooting
summary: Error messages and fixes for common mistakes.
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
---
Find the message you see, then apply the fix after it.

- `Conflict: term '...' differs in ...`: The same term has different entries
  in two inputs. The message names the fields that differ and both files.
  Make the entries identical, or remove one of them (more in
  [[dictionary-files]]).
- `matched no files` or `was not found`: A pattern matched nothing, or a file
  does not exist. Check the base folder of the job: the folder of the
  configuration file, or its root, for its tables.
- `Invalid YAML in file ...`: A dictionary file is not valid. The message
  names the file and the term, such as a rich entry without a definition, an
  unknown key, or a wrong value.
- `Config file '...': ...`: The configuration file has a problem, such as an
  unknown key. The message names the file, the key, and the table job when the
  key is in one. Nothing is generated.
- `Invalid input pattern`: A glob pattern breaks the pattern rules, such as
  `**` inside a name or `..` after a wildcard (more in [[output-formats]]).
- `file-access-denied`: The file-access mode refused an input or output of a
  table, for the reason that follows, such as `it is outside the allowed
  folders` or `it has more than one hard link` (more in [[file-access]]).
- `is not on a file system known to be local`: A contained file-access mode
  cannot confine files on a network share, a container's overlay file system,
  FAT, exFAT, HFS+, FUSE, or a WSL /mnt drive. Move the files to a local disk,
  a bind-mounted volume, or a tmpfs, accept reduced guarantees, or use the any
  mode for a configuration file you trust (more in [[file-access]]).
- `it is on another mounted file system`: A file lies on a file system that is
  mounted inside an allowed folder. Allow the mounted folder itself; accepting
  reduced guarantees does not change this.
- `it changed while it was being checked` for an output in WSL: the output is
  in a Windows folder under /mnt, where the atomic write of an output fails
  even when the file was written. Write the output to a Linux folder and copy
  it (more in [[output-formats]]).
