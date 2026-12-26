---
extends: output-formats
examples:
  - name: bullets
    kind: command
    language: shell
    description: Print a bullet list, the default format.
    content: '{{tool}} --input terms.yaml'
    expect: '- **API**: Application Programming Interface'
  - name: table
    kind: command
    language: shell
    description: Print a table under a level-2 heading.
    content: '{{tool}} --input terms.yaml --format table --section Glossary --depth 2'
    expect: '## Glossary'
  - name: headers
    kind: command
    language: shell
    description: Print a table with other column headers.
    content: '{{tool}} --input terms.yaml --format table --term-header Abbreviation --def-header Meaning'
    expect: '| Abbreviation | Meaning |'
  - name: merge
    kind: command
    language: shell
    description: Merge every matching file and sort the terms.
    content: '{{tool}} --input "*terms.yaml" --sort alpha'
    expect: '- **CI**: Continuous Integration'
  - name: widths
    kind: command
    language: shell
    description: Give the term column a quarter of the width.
    content: '{{tool}} --input terms.yaml --format table --column-widths 25,75'
    expect: '| Term | Definition |'
  - name: wrong-count
    kind: command
    language: shell
    description: A terms table takes 2 widths, not 3. Exits 1.
    content: '{{tool}} --input terms.yaml --format table --column-widths 20,50,30'
    exit: 1
    expect: 'require exactly 2 values'
  - name: to-file
    kind: command
    language: shell
    description: Write the Markdown to a file in a new folder.
    content: '{{tool}} --input terms.yaml --output docs/glossary.md'
---

## Command line

The tool writes to the console or to a file:

```shell
{{tool}} --input terms.yaml
{{tool}} --input terms.yaml --format table --section Glossary --output glossary.md
```

- --format FORMAT: bullets (example: [[#bullets]]) or table.
- --section TEXT and --depth N: The heading and its level; --depth also sets
  the level of the --validate report.
- --term-header and --def-header: The table headers (example: [[#headers]]).
- --input: Repeat it, or use a glob pattern; quote the pattern so that the
  shell does not expand it.
- --sort file or --sort alpha: The order.
- --column-widths: The widths, such as 25,75.
- --output FILE: Without it, the Markdown is printed after the banner of the
  tool. With it, only the Markdown is written to the file (example:
  [[#to-file]]). A failed write exits 1.

Relative paths are taken from the current folder, or from --root (more in
[[configuration]]).
