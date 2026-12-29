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
tables, ready to drop into documents and documentation pipelines.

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
- 🖥️ **Multi-Platform**: Runs on Windows, Linux, and macOS
- 🛡️ **Continuous Compliance**: CI generates evidence using [Continuous Compliance][link-continuous-compliance]

## Installation

Requires the .NET 10 SDK or later. Install the tool globally using the .NET CLI:

```bash
dotnet tool install -g DemaConsulting.DictionaryMark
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

To generate glossaries from your own .NET program instead of running the tool, add the
[DemaConsulting.DictionaryMark.Core][link-nuget-core] package:

```bash
dotnet add package DemaConsulting.DictionaryMark.Core
```

```csharp
using DemaConsulting.DictionaryMark;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Files;

// Load and merge dictionary files, check them for conflicts, and format a table
var entries = YamlDictionaryLoader.Load("a.yaml").Concat(YamlDictionaryLoader.Load("b.yaml")).ToList();
var conflicts = ConflictDetector.Detect(entries);
if (conflicts.Count > 0)
{
    // Report every conflict and stop: a glossary with conflicting definitions is not generated
    foreach (var conflict in conflicts)
    {
        Console.Error.WriteLine(conflict);
    }

    return 1;
}

var table = MarkdownFormatter.Format(entries, new MarkdownOptions { Format = OutputFormat.Table });

// Run the table jobs of a configuration file, confined to the repository folder
var config = ConfigFile.Load("docs/dictionarymark.yaml", allowEnvironmentVariables: false);
var result = DictionaryGenerator.Generate(
    TableJob.FromConfigFile(config), FileAccessOptions.Roots(["."]), config.FilePath);
```

Errors of the table jobs are returned in `result` instead of being printed. Each failure is also a structured
`GenerationProblem` next to the strings (`result.Problems`, `result.Jobs[i].Problems`), so a host does not have to
parse text: a stable `Code` (`conflict`, `input-not-found`, `invalid-yaml`, `file-access-denied`, and the others of
`GenerationProblemCodes`), a `Severity`, the `Message`, the `Files` (a conflict lists both), and where it applies the
`Line`, `Column` and `Term`. `result.Succeeded`, `result.Jobs[i].Errors` and `result.Errors` keep the strings the tool
prints, derived from the same records:

```csharp
foreach (var problem in result.Jobs.SelectMany(job => job.Problems))
{
    Console.Error.WriteLine($"{problem.Code} ({problem.Severity}): {problem.File}:{problem.Line} {problem.Message}");
}
```

Files that differ only in letter case, such as `Terms.yaml` and `terms.yaml`, are all read on a case-sensitive file
system; two spellings of one file on a case-insensitive one are read once and reported as a `duplicate-input` warning.
The package includes its API reference in its `api` folder.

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
[link-nuget-core]: https://www.nuget.org/packages/DemaConsulting.DictionaryMark.Core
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
