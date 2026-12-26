---
extends: deprecated-terms
examples:
  - name: table
    kind: command
    language: shell
    description: Print the deprecated terms as a table.
    content: '{{tool}} --input deprecated.yaml --kind deprecated --format table'
    expect: '| Not used | Use instead | Where it was used |'
  - name: bullets
    kind: command
    language: shell
    description: Print the deprecated terms as a bullet list.
    content: '{{tool}} --input deprecated.yaml --kind deprecated'
    expect: '- **bench mode**: Test Mode (where: Product A)'
  - name: headers
    kind: command
    language: shell
    description: Print the table with other column headers.
    content: '{{tool}} --input deprecated.yaml --kind deprecated --format table --term-header Avoid --use-header Prefer'
    expect: '| Avoid | Prefer |'
---

## Command line

Read deprecated terms with --kind deprecated, which applies to every input of
the run or of the table job:

```shell
{{tool}} --input deprecated.yaml --kind deprecated --format table
```

Change the headers with --term-header, --use-header, and --where-header;
--def-header does not apply. --column-widths takes exactly 3 values for a
deprecated table.
