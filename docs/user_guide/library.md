# Library

The DictionaryMark engine is also the .NET library DemaConsulting.DictionaryMark.Core, which loads YAML dictionary
files, checks them for conflicts, and formats them as Markdown bullet lists or tables from .NET code. The file formats,
the formatting options, and the configuration file are the same as for the tool.

## Installation

The library targets .NET 10 and .NET 11. Add the package to a project:

```bash
dotnet add package DemaConsulting.DictionaryMark.Core
```

The package brings DemaConsulting.FileScope and DemaConsulting.HelpCards with it, because their types appear in the
library API.

## Entry Points

- `TableJob` (namespace `DemaConsulting.DictionaryMark.Configuration`) describes one list or table to generate:
  `TableJob.ForInputs` builds one from paths that your code chose, and `TableJob.FromConfigFile` builds one per table
  of a configuration file loaded with `ConfigFile.Load`.
- `DictionaryGenerator` (namespace `DemaConsulting.DictionaryMark.Dictionary`) runs jobs: `GenerateJob` runs one and
  `Generate` runs a list. Each takes the FileScope `ScopeOptions` that decide which files the jobs may read and write.
- `YamlDictionaryLoader`, `ConflictDetector`, and `MarkdownFormatter` load, check, and format entries for a caller that
  does not need jobs.
- `DictionaryMarkHelp` (namespace `DemaConsulting.DictionaryMark`) holds the help cards of the library.

## Generate a Glossary

This job reads `glossary.yaml` from the current folder and returns its terms as a table under a `Glossary` heading. A
job without an output file writes nothing and returns the Markdown in `JobResult.Markdown`; pass `outputFile` to
`TableJob.ForInputs` to write it to a file instead.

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

## Format Entries Directly

Load the entries yourself, check them for conflicts, and format them:

```csharp
using DemaConsulting.DictionaryMark.Dictionary;

var entries = YamlDictionaryLoader.Load("glossary.yaml").Concat(YamlDictionaryLoader.Load("more.yaml")).ToList();
foreach (var conflict in ConflictDetector.Detect(entries))
{
    Console.Error.WriteLine(conflict);
}

var markdown = MarkdownFormatter.Format(entries, new MarkdownOptions
{
    Format = OutputFormat.Table,
    SortOrder = SortOrder.Alphabetical,
    SectionHeading = "Glossary",
});
```

## Confine a Configuration File

A configuration file may come from someone you do not fully trust, such as the author of a pull request. Its tables
name the files that the jobs read and write, so the `ScopeOptions` you pass to `DictionaryGenerator` decide which of
those files are allowed. FileScope applies them to every input, glob match, and output of the tables:

| `ScopeOptions` | Tool mode | Files the tables may use |
| :--- | :--- | :--- |
| `LinkMode.Follow`, no `Roots` | `any` | Every regular local file; links are followed |
| `LinkMode.Within` with `Roots` | `roots` | Files inside the roots; a link only when it stays inside |
| `LinkMode.Block` with `Roots` | `no-symlinks` | Files inside the roots, none reached through a link |

The *File Access* section of the usage chapter describes the modes, the files that the contained modes refuse, and the
file systems they need. Load an untrusted file with `allowEnvironmentVariables: false`, so that a `${VAR}` reference
in its paths is refused instead of reading the environment. Pass the same `ScopeOptions` to `ConfigFile.Load` when the
location of the file is not fully trusted either, so the file itself must lie inside the roots; a path that the person
running your program typed can use `ConfigFile.Load(path, allowEnvironmentVariables)`, which reads it through a
trusted scope:

```csharp
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.FileScope;

var repo = Environment.CurrentDirectory;
var fileAccess = new ScopeOptions { BaseDirectory = repo, LinkMode = LinkMode.Block, Roots = [repo] };
var config = ConfigFile.Load("dictionarymark.yaml", fileAccess, allowEnvironmentVariables: false);

var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess);
foreach (var error in result.AllErrors)
{
    Console.Error.WriteLine(error);
}
```

A table that names a file outside the roots fails with an error of kind `FileAccessDenied`, and the other tables still
run. A configuration file outside the roots is refused by `ConfigFile.Load` with an `InvalidOperationException` that
names the file.

## Trusted and Confined Paths

A job from `TableJob.ForInputs`, built from paths that your code chose, reads and writes through a trusted FileScope
scope, the one `Scope.Trusted` creates: it makes no locality, race-safety, or root checks, so it works on any file
system, including the overlay file system of a container and the Windows drives that WSL shows under `/mnt`. FileScope
recommends this for paths given on a command line. The tables of a configuration file are judged by the `ScopeOptions`
you pass, because their paths come from the file's content.

A contained mode (`LinkMode.Within` or `LinkMode.Block`) refuses a file system that is not known to be local, because
it cannot detect there every change that another computer or program makes. To run there anyway, set
`AcceptReducedGuarantees = true`; each job that used such a file system then reports `JobResult.ReducedGuarantees`, and
`GenerationResult.ReducedGuarantees` tells whether any job did, so you can warn your users:

```csharp
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.FileScope;

var repo = Environment.CurrentDirectory;
var config = ConfigFile.Load(Path.Combine(repo, "dictionarymark.yaml"), allowEnvironmentVariables: false);
var fileAccess = new ScopeOptions
{
    BaseDirectory = repo,
    LinkMode = LinkMode.Block,
    Roots = [repo],
    AcceptReducedGuarantees = true,
};

var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess);
foreach (var job in result.Jobs.Where(job => job.ReducedGuarantees))
{
    Console.Error.WriteLine($"Warning: {job.Job.Label}: file access ran with reduced guarantees.");
}
```

Another file system mounted inside a root is refused even with `AcceptReducedGuarantees`; add the mounted folder itself
to `Roots`. An output under a WSL `/mnt` drive fails in every mode (see *Known limit in WSL* in the usage chapter).

## Errors and Results

A call that cannot start throws:

- `ArgumentException` (or `ArgumentNullException`) for an invalid argument or setting, such as a wrong number of
  column widths.
- `InvalidOperationException` from `ConfigFile.Load` for any problem of the configuration file; the message names the
  file and the key.
- `DictionaryFormatException` from `YamlDictionaryLoader` for an invalid dictionary file; the message names the file.
- `IOException` or `UnauthorizedAccessException` when a file that you pass to a loader cannot be read.

`DictionaryGenerator` returns the problems of a job's files as data. `GenerationResult.Jobs` holds one `JobResult` per
job, with its `Markdown`, whether its output was written (`OutputWritten`), and its `Errors`; `AllErrors` lists every
error, including the run-level summary `1 of 2 table jobs failed.` Each `GenerationError` has a `Kind`
(`GenerationErrorKind`, such as `InputNotFound`, `Conflict`, or `FileAccessDenied`), a `Message` to show to a user, and
the `JobLabel` of its job; `ToString()` gives the one-line form `Error: table job 2 ('out.md'): ...`. Branch on `Kind`,
not on the message text. A failed job writes no output file, and every job runs even after another fails.

## Help Cards

`DictionaryMarkHelp` holds the help topics on dictionary files, deprecated terms, output formats, the configuration
file, file access, and troubleshooting, written in library terms. `DictionaryMarkHelp.Catalog` is a
DemaConsulting.HelpCards catalog of them; `Find` and `Render` print a topic. An application with its own help imports
the library cards into its own source, so its cards can link to the library topics and its overlays (`extends:`) can add
its own text to them:

```csharp
using DemaConsulting.DictionaryMark;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Loading;

var host = HelpSource.FromFiles(new Dictionary<string, string>
{
    ["configuration.md"] = "---\nextends: configuration\n---\n\n## In My App\n\nPick the file in Settings.",
}, name: "my-app").Imports(DictionaryMarkHelp.Source);

var catalog = HelpCatalog.Create(b => DictionaryMarkHelp.Configure(b).AddSource(host));
Console.WriteLine(catalog.Render(catalog.Find("configuration")!));
```

`Configure` adds the library cards first, as HelpCards requires for an imported source, and requires every card of the
catalog, including the application's, to carry one of the purpose tags `tutorial`, `reference`, or `troubleshooting`.

## API Reference

The package contains the full API reference as Markdown, starting at `api/api.md`, with one page per namespace, type,
and member, generated from the XML documentation that the package also ships for each target framework.
