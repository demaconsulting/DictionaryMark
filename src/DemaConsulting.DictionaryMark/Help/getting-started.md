---
title: Getting started
summary: Install the tool and turn a YAML dictionary file into a Markdown glossary.
aliases:
  - start
  - quickstart
  - examples
  - install
tags:
  - tutorial
order: 1
see-also:
  - dictionary-files
  - output-formats
  - configuration
examples:
  - name: install-local
    kind: snippet
    language: shell
    save-as: install-local.sh
    description: Add the tool to the tool manifest of a repository.
    content: |
      dotnet new tool-manifest
      dotnet tool install --local DemaConsulting.DictionaryMark
  - name: ci-steps
    kind: snippet
    language: yaml
    save-as: ci-steps.yaml
    description: GitHub Actions steps that regenerate the tables and fail when they are stale.
    content: |
      - name: Check out the repository
        uses: actions/checkout@v4
      - name: Set up .NET 10
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.x
      - name: Restore the local .NET tools
        run: dotnet tool restore
      - name: Generate the tables
        run: dotnet {{tool}} --config dictionarymark.yaml --file-access roots,no-symlinks
      - name: Check that the committed tables are current
        shell: bash
        run: git diff --exit-code -- generated
  - name: version
    kind: command
    language: shell
    description: Print the version and exit.
    content: '{{tool}} --version'
  - name: first
    kind: source
    language: yaml
    save-as: glossary.yaml
    description: A dictionary file with three terms.
    content: |
      API: Application Programming Interface
      CLI: Command-Line Interface
      SDK: Software Development Kit
  - name: print
    kind: command
    language: shell
    description: Print the terms as a Markdown bullet list.
    content: '{{tool}} --input glossary.yaml'
    expect: '- **API**: Application Programming Interface'
  - name: write
    kind: command
    language: shell
    description: Write the terms as a table to a Markdown file.
    content: '{{tool}} --input glossary.yaml --format table --section Glossary --output glossary.md'
  - name: topic
    kind: command
    language: shell
    description: Print a help topic, here the dictionary files.
    content: '{{tool}} help dictionary-files'
    expect: 'A dictionary file holds approved terms'
---
{{tool}} reads YAML dictionary files of terms and writes them as a Markdown
bullet list or table, ready to include in a document.

1. Install it in your repository as a local tool (needs the .NET 10 SDK or
   later). A local tool runs as `dotnet {{tool}}`, as in every command below:

   ```shell
   dotnet new tool-manifest
   dotnet tool install --local DemaConsulting.DictionaryMark
   ```

2. Check it. This prints the version; `dotnet {{tool}} --validate` runs the
   built-in self-tests (more in [[self-validation]]):

   ```shell
   dotnet {{tool}} --version
   ```

3. Write a dictionary named glossary.yaml. Each line is a term and its
   definition (full file: [[#first]]; more in [[dictionary-files]]):

   ```yaml
   API: Application Programming Interface
   CLI: Command-Line Interface
   ```

4. Print it. This writes the terms as a bullet list to the console, after the
   banner of the tool:

   ```shell
   dotnet {{tool}} --input glossary.yaml
   ```

5. Write it. This writes the terms as a table to glossary.md. The file holds
   only the Markdown, without the banner; --section TEXT adds a heading (more
   in [[output-formats]]):

   ```shell
   dotnet {{tool}} --input glossary.yaml --format table --output glossary.md
   ```

To generate several tables in one run, keep the options and the table jobs in a
configuration file (more in [[configuration]]).

The other topics write commands as `{{tool}} ...`, the global form; with a
local tool, start them with `dotnet {{tool}}`.

## Install details

Skip `dotnet new tool-manifest` when .config/dotnet-tools.json already exists,
and commit that file. In GitHub Actions, set up .NET 10 with
actions/setup-dotnet, run `dotnet tool restore`, write the tables of
dictionarymark.yaml with `dotnet {{tool}}`, and fail when they differ from the
files committed in the generated folder (steps: [[#ci-steps]]; more in
[[configuration]] and [[file-access]]).

For one machine, install it globally and run it as {{tool}}, without the
`dotnet` prefix:

```shell
dotnet tool install -g DemaConsulting.DictionaryMark
```

## What it touches

The tool reads only the files that the options or the configuration file name,
and writes only the outputs, the --log file, and the --results file;
--validate also uses a temporary folder. Without any option it prints the
banner and a hint to use --input, and exits 0.

## More help

Print any help topic with `{{tool}} help TOPIC` (example: [[#topic]]). Run
`{{tool}} help --search WORDS` to find a topic, and add --json to get any help
answer as JSON. This help describes {{tool}} {{version}}.
