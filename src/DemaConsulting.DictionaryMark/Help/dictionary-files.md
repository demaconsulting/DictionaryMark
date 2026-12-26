---
extends: dictionary-files
examples:
  - name: bullets
    kind: command
    language: shell
    description: Print the visible terms as a bullet list.
    content: '{{tool}} --input glossary.yaml'
    expect: '- **API**: Application Programming Interface'
  - name: table
    kind: command
    language: shell
    description: Print the visible terms as a table.
    content: '{{tool}} --input glossary.yaml --format table --section Glossary'
    expect: '| Product A | The main control unit. |'
---

## Command line

Read a dictionary file with --input; repeat --input, or use a glob pattern, to
read several files (more in [[output-formats]]):

```shell
{{tool}} --input glossary.yaml
```
