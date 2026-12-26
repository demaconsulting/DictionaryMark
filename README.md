# ![DictionaryMark: Markdown glossaries from YAML dictionary files][hero]

<!-- IMPORTANT: All links in this file must be absolute URLs.
     This file is distributed in packages and relative links will not resolve. -->

[![GitHub forks](https://img.shields.io/github/forks/demaconsulting/DictionaryMark?style=plastic)](https://github.com/demaconsulting/DictionaryMark/network/members)
[![GitHub stars](https://img.shields.io/github/stars/demaconsulting/DictionaryMark?style=plastic)](https://github.com/demaconsulting/DictionaryMark/stargazers)
[![GitHub contributors](https://img.shields.io/github/contributors/demaconsulting/DictionaryMark?style=plastic)](https://github.com/demaconsulting/DictionaryMark/graphs/contributors)
[![License](https://img.shields.io/github/license/demaconsulting/DictionaryMark?style=plastic)](https://github.com/demaconsulting/DictionaryMark/blob/main/LICENSE)
[![Build](https://img.shields.io/github/actions/workflow/status/demaconsulting/DictionaryMark/build_on_push.yaml)](https://github.com/demaconsulting/DictionaryMark/actions/workflows/build_on_push.yaml)
[![Quality Gate](https://sonarcloud.io/api/project_badges/measure?project=demaconsulting_DictionaryMark&metric=alert_status)](https://sonarcloud.io/dashboard?id=demaconsulting_DictionaryMark)
[![Security](https://sonarcloud.io/api/project_badges/measure?project=demaconsulting_DictionaryMark&metric=security_rating)](https://sonarcloud.io/dashboard?id=demaconsulting_DictionaryMark)
[![NuGet](https://img.shields.io/nuget/v/DemaConsulting.DictionaryMark?style=plastic)](https://www.nuget.org/packages/DemaConsulting.DictionaryMark)

DictionaryMark is a .NET command-line tool that reads YAML dictionary files and writes them as Markdown bullet lists or
tables, ready to drop into documents and documentation pipelines. The same engine is available to .NET applications as
the library [DemaConsulting.DictionaryMark.Core][link-nuget-core].

The diagram below shows the workflow: author YAML dictionary files, run `dictionarymark` from a shell or CI pipeline
with `--input` and `--format` options or a `--config` file of table jobs, and use the generated Markdown bullet lists or
tables in your documents.

![DictionaryMark workflow: author YAML dictionary files with simple or rich entries or deprecated terms, run
dictionarymark with --input and --format options or a --config file of table jobs, get one or more Markdown
bullet lists or tables, then embed them in documents, a docs pipeline or a CI gate][workflow]

## Features

DictionaryMark provides:

- 📄 **YAML Dictionaries**: Reads simple `term: definition` entries or rich entries with `pos` and `variants`
- 📝 **Bullets or Tables**: Writes Markdown bullet lists or pipe tables to a file or standard output
- 🚫 **Deprecated Terms**: Generates a "Not used / Use instead" table from deprecated-term files
- 🔍 **Glob Patterns**: Merges several input files and wildcard patterns into one glossary
- ⚔️ **Conflict Detection**: Reports a term defined differently in two files, naming both files
- 🙈 **Hidden Entries**: Checks `visible: false` entries for conflicts but leaves them out of the output
- 🎯 **Custom Output**: Sets the section heading, heading depth, column headers, and sort order
- 📏 **Column Widths**: Sizes table columns by relative weights, such as `25,75`, for Pandoc output
- ⚙️ **Configuration File**: Keeps formatting defaults and several table jobs in one YAML file
- 📂 **Root Directory**: Resolves relative paths against a chosen base, so it runs from any folder
- 🔒 **File Access**: Confines configuration-file tables to chosen folders and can refuse links
- ✅ **Self-Validation**: Built-in validation tests with TRX and JUnit output
- 💡 **Built-in Help**: `dictionarymark help` serves help topics with runnable examples and JSON output
- 📚 **.NET Library**: DemaConsulting.DictionaryMark.Core generates the same lists and tables from .NET code, with file
  access confined through DemaConsulting.FileScope
- 🖥️ **Multi-Platform**: Runs on Windows, Linux, and macOS
- 🛡️ **Continuous Compliance**: CI generates evidence using [Continuous Compliance][link-continuous-compliance]

## Installation

Requires the .NET 10 SDK or later. Install the tool globally using the .NET CLI:

```bash
dotnet tool install -g DemaConsulting.DictionaryMark
```

To use the library from a .NET 10 or later project instead, add the package:

```bash
dotnet add package DemaConsulting.DictionaryMark.Core
```

## Getting Started

Given a dictionary file `glossary.yaml`:

```yaml
API: Application Programming Interface
CLI: Command-Line Interface
```

```bash
# List the built-in help topics, then read one
dictionarymark help
dictionarymark help getting-started

# Write a glossary table from one dictionary file
dictionarymark --input glossary.yaml --format table --section "Glossary" --output docs/glossary.md

# Merge every dictionary in a folder into one sorted bullet list
dictionarymark --input "terms/*.yaml" --sort alpha --output docs/terms.md

# Generate every table job of a configuration file, confined to the repository folder
dictionarymark --config docs/glossary/dictionarymark.yaml --allow-root .
```

The table command writes `docs/glossary.md`:

```markdown
# Glossary

| Term | Definition |
| :--- | :--- |
| API | Application Programming Interface |
| CLI | Command-Line Interface |
```

The exit code is non-zero when an input is missing, entries conflict, or a table job fails, so the tool works as a CI
step.

## Library

Add the [DemaConsulting.DictionaryMark.Core][link-nuget-core] package to a .NET 10 or later project:

```bash
dotnet add package DemaConsulting.DictionaryMark.Core
```

Generate the same glossary table from code. Problems with the files of a job, such as a missing input or a conflict,
are returned as errors rather than thrown:

```csharp
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.FileScope;

var folder = Environment.CurrentDirectory;
var job = TableJob.ForInputs(
    ["glossary.yaml"],
    folder,
    new FormattingSettings { Format = OutputFormat.Table, SectionHeading = "Glossary" });

var result = DictionaryGenerator.GenerateJob(job, new ScopeOptions { BaseDirectory = folder });
if (result.Succeeded)
{
    Console.Write(result.Markdown);
}
else
{
    foreach (var error in result.Errors)
    {
        Console.Error.WriteLine(error);
    }
}
```

The package contains its API reference as Markdown (`api/api.md`), and the [Library chapter][link-guide-library] of
the User Guide covers configuration files, file-access confinement, the error model, and the help cards.

## Learn More

Run `dictionarymark help <topic>` for the built-in help: `getting-started`, `dictionary-files`, `output-formats`,
`deprecated-terms`, `configuration`, `file-access`, `command-line`, `self-validation`, and `troubleshooting`.

The [User Guide][link-guide] (also published as a document on the [releases page][link-releases]) covers everything
else:

- [Command-line options][link-guide-options] and [examples][link-guide-examples]
- [Rich entries and a good glossary][link-guide-rich] and [deprecated terms][link-guide-deprecated]
- [Column widths][link-guide-widths]
- [Configuration file][link-guide-config] and [root directory][link-guide-root]
- [File access][link-guide-file-access] for configuration files you do not fully trust
- [Error handling and conflicts][link-guide-errors]
- [Self-validation][link-guide-validation]
- [Using the library][link-guide-library] from .NET code

## Self-Validation

Run the built-in validation tests, and optionally save the results as TRX (`.trx`) or JUnit (`.xml`). The tests
generate bullet lists, tables, deprecated-term tables, and configuration-file tables, and check conflict detection and
file access, so a passing run is evidence that the installed tool works:

```bash
dictionarymark --validate
dictionarymark --validate --results results.trx
```

## Documentation

Generated documentation includes:

- **Build Notes**: Release information and changes
- **User Guide**: Comprehensive usage documentation
- **Code Quality Report**: CodeQL and SonarCloud analysis results
- **Requirements**: Functional and non-functional requirements
- **Trace Matrix**: Requirements to test traceability

## Contributing

See [CONTRIBUTING.md][link-contributing] for guidelines on reporting bugs, suggesting features, and submitting pull
requests, and the [Security Policy][link-security-policy] for reporting vulnerabilities. Use
[GitHub Issues][link-issues] for bug reports and feature requests, and [GitHub Discussions][link-discussions] for
questions.

## License

Copyright (c) DEMA Consulting. Licensed under the MIT License. See [LICENSE][link-license] for details.

By contributing to this project, you agree that your contributions will be licensed under the MIT License.

<!-- Image References -->
[hero]: https://raw.githubusercontent.com/demaconsulting/DictionaryMark/main/docs/images/hero.png
[workflow]: https://raw.githubusercontent.com/demaconsulting/DictionaryMark/main/docs/images/workflow.png

<!-- Link References -->
[link-license]: https://github.com/demaconsulting/DictionaryMark/blob/main/LICENSE
[link-contributing]: https://github.com/demaconsulting/DictionaryMark/blob/main/CONTRIBUTING.md
[link-security-policy]: https://github.com/demaconsulting/DictionaryMark/blob/main/SECURITY.md
[link-issues]: https://github.com/demaconsulting/DictionaryMark/issues
[link-discussions]: https://github.com/demaconsulting/DictionaryMark/discussions
[link-releases]: https://github.com/demaconsulting/DictionaryMark/releases
[link-continuous-compliance]: https://github.com/demaconsulting/ContinuousCompliance
[link-guide]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/introduction.md
[link-guide-options]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#command-line-options
[link-guide-examples]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#examples
[link-guide-rich]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#rich-entries-and-a-good-glossary
[link-guide-deprecated]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#deprecated-terms
[link-guide-widths]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#column-widths
[link-guide-config]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#configuration-file
[link-guide-root]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#root-directory
[link-guide-file-access]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#file-access
[link-guide-errors]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#error-handling
[link-guide-validation]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/usage.md#self-validation
[link-guide-library]: https://github.com/demaconsulting/DictionaryMark/blob/main/docs/user_guide/library.md
[link-nuget-core]: https://www.nuget.org/packages/DemaConsulting.DictionaryMark.Core
