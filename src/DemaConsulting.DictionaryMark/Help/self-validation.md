---
title: Self-validation
summary: Prove that the installed tool works, and save the evidence as test results.
aliases:
  - validate
  - validation
  - qualification
tags:
  - reference
order: 8
see-also:
  - command-line
  - file-access
examples:
  - name: run
    kind: command
    language: shell
    description: Run the self-tests. Exits 0 when all pass.
    content: '{{tool}} --validate'
    expect: 'Failed: 0'
  - name: trx
    kind: command
    language: shell
    description: Also write the results as a TRX file.
    content: '{{tool}} --validate --results validation.trx'
    expect: 'Results written to validation.trx'
  - name: junit
    kind: command
    language: shell
    description: Write the results as JUnit XML instead.
    content: '{{tool}} --validate --results validation.xml'
  - name: depth
    kind: command
    language: shell
    description: Start the self-test report at heading level 2.
    content: '{{tool}} --validate --depth 2'
    expect: '## DEMA Consulting DictionaryMark'
  - name: bad-extension
    kind: command
    language: shell
    description: Any other extension is an error. Exits 1.
    content: '{{tool}} --validate --results validation.txt'
    exit: 1
    expect: 'Unsupported results file format'
---
--validate runs 16 short tests of the tool itself, with dictionary and
configuration files that it writes to temporary folders, so a regulated
project can show that the installed version works on its build machine. The
exit code is 0 only when every test passes:

```shell
{{tool}} --validate --results validation.trx
```

## Report

The output is Markdown. It starts with a heading and a table of the tool
version, machine name, operating system, .NET runtime, and time stamp. Each
test prints one line, `✓ TEST - Passed` or `✗ TEST - Failed: REASON`, and the
report ends with Total Tests, Passed, and Failed lines. --depth sets the level
of the heading (example: [[#depth]]).

## Temporary folder

The tests work in the system temporary folder, and several of them confine
their files with --allow-root there, which needs a local file system (see
[[file-access]]). Where the temporary folder is not on one, such as `/tmp`
on the overlay file system of most containers, those tests fail and say so:
point TMPDIR (TEMP on Windows) at a bind-mounted volume or a tmpfs before
running the tests. The link tests create junctions on Windows and symbolic
links elsewhere, and hard links, none of which needs administrator rights.

## Results files

--results FILE also writes the outcome, and the extension chooses the format:

- .trx: A Visual Studio TRX file.
- .xml: JUnit XML.

Both are readable by CI test-report tasks. A missing folder of the file is
created. Any other extension, or a file that cannot be written, is an error
after the tests ran (example: [[#bad-extension]]).

## Evidence

The tests have stable names, such as `DictionaryMark_VersionDisplay`,
`DictionaryMark_TableGeneration`, and `DictionaryMark_ConfigTables`, so a
requirements file can list them as the tests that prove the tool works in its
environment. The `DictionaryMark_FileAccess` tests and
`DictionaryMark_AtomicOutput` run real table jobs through the file-access
checks (globs, refusals, folder links, hard links, and atomic outputs).
`DictionaryMark_YamlParsing` checks how dictionary and configuration files are
read, and `DictionaryMark_ResultsFormats` checks the two results formats. The
user guide lists every test.
