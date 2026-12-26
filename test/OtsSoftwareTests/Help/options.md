---
title: Options
summary: Every option of the stand-in tool, with the glossary search words.
tags:
  - reference
order: 2
examples:
  - name: unknown-option
    kind: command
    language: shell
    description: Give an option that does not exist. Exits 1.
    content: '{{tool}} --bogus'
    exit: 1
    expect: "Unknown option '--bogus'"
  - name: extra-argument
    kind: command
    language: shell
    description: Give an argument after the version option. Exits 1.
    content: '{{tool}} --version extra'
    exit: 1
    expect: "Unexpected argument 'extra'"
---
The stand-in tool has one option, --version, which prints the version. Any other option, and any argument after
--version, is an error. The word glossary appears only in this card, so a search for it finds this card.
