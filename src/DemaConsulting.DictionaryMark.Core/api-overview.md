DictionaryMark Core turns YAML glossary files into Markdown dictionaries (bullet lists or tables). It is the library
behind the `dictionarymark` command-line tool: load and validate glossary files, detect terms that two files define
differently, format the entries, and run whole generation jobs from a configuration file, with every file access
decided by [DemaConsulting.FileScope](https://www.nuget.org/packages/DemaConsulting.FileScope), which confines what an
untrusted configuration may read and write. It targets .NET 10 and .NET 11.

FileScope is a public dependency: `DictionaryGenerator` takes FileScope's `ScopeOptions` (namespace
`DemaConsulting.FileScope`), and the package comes with this one. DictionaryMark Core publishes no file-confinement API
of its own.

Format entries you load yourself (`DemaConsulting.DictionaryMark.Dictionary`):

```csharp
using DemaConsulting.DictionaryMark.Dictionary;

var entries = YamlDictionaryLoader.Load("terms.yaml").Concat(YamlDictionaryLoader.Load("more.yaml")).ToList();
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

Run jobs, with errors returned as data (`Configuration`, with FileScope's `ScopeOptions`):

```csharp
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.FileScope;

// A trusted job from your own paths: a glob relative to a base folder, Markdown returned (no file written)
var job = TableJob.ForInputs(["glossary/*.yaml"], "/repo", new FormattingSettings { Format = OutputFormat.Table });
var markdown = DictionaryGenerator.GenerateJob(job, new ScopeOptions { BaseDirectory = "/repo" }).Markdown;

// Jobs from a configuration file that may be untrusted: confine the file itself and the files it names to /repo,
// following no link (LinkMode.Within would follow a link that stays under a root), and refuse ${VAR} references
var fileAccess = new ScopeOptions { BaseDirectory = "/repo", LinkMode = LinkMode.Block, Roots = ["/repo"] };
var config = ConfigFile.Load("dictionarymark.yaml", fileAccess, allowEnvironmentVariables: false);
var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess);
foreach (var error in result.AllErrors)
{
    Console.Error.WriteLine(error); // for example "Error: table job 2 ('docs/b.md'): file-access-denied: ..."
}
```

`DictionaryGenerator` shows a complete program that loads a configuration file and runs its jobs under confinement.
`ConfigFile.Load(path, allowEnvironmentVariables)` reads the file through a trusted scope, for a path that the person
running the program typed.

Error model: a call that cannot start throws (`ArgumentException` for invalid arguments or settings,
`InvalidOperationException` from `ConfigFile.Load` and `PathResolver`, `DictionaryFormatException` from
`YamlDictionaryLoader`, `IOException` or `UnauthorizedAccessException` when a file the caller names cannot be read).
`DictionaryGenerator` never throws for a problem with a job's files: every failure is a `GenerationError` with a
`GenerationErrorKind`, one failing job never stops the others, and a failed job writes no output file. Messages are
complete sentences meant for users; a message about a path from a configuration file names the path as written, never
the absolute host path. A caller that sets `ScopeOptions.AcceptReducedGuarantees` lets a contained mode run on a file
system that is not known to be local (a container's overlay, a WSL `/mnt` drive); each job that did so reports
`JobResult.ReducedGuarantees` (and the run `GenerationResult.ReducedGuarantees`), so the caller can warn its users.

Side effects and thread safety: every file access goes through DemaConsulting.FileScope. `DictionaryGenerator` reads
the input files, lists glob folders, creates output folders and writes output files atomically (a link at the output
path is replaced, never written through), through a scope built from the caller's `ScopeOptions` for the paths it
judges and a trusted scope for the others; `ConfigFile.Load` reads the configuration file (through a trusted scope, or
through the caller's `ScopeOptions`), and the loaders read the file they are given or parse the given bytes. Job paths
and, when allowed, configuration paths read the environment variables that their `${NAME}` references name. Every
outcome is reported through the documented results (`GenerationResult`, `JobResult`, the returned entries and
configurations) or the documented exceptions. All entry points are static and stateless, and every returned object
(configurations, jobs, settings, results) is immutable, so everything may be used from several threads; only concurrent
jobs that write the same output file conflict.

Paths (`DemaConsulting.DictionaryMark.Paths`): `PathResolver` resolves a path a user wrote against a base folder exactly
as the jobs do, expanding `${NAME}` environment variables (not `%NAME%`), which FileScope does not do; `..` is allowed,
so it is not a traversal guard. Use `ResolveExistingDirectory` for a trusted root folder, `ResolveDirectory` for one
taken from untrusted text, and `ContainsEnvironmentReference` to refuse `${NAME}` in untrusted text without reading the
environment.

Help cards (`DemaConsulting.DictionaryMark`): `DictionaryMarkHelp` holds the help topics of the file formats, the
output, the configuration file, and file access, as a DemaConsulting.HelpCards source and catalog with no command-line
text. A host imports the source into its own, so its cards can link to the library topics and its overlays (`extends:`)
can add to them:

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

Where to start: `DictionaryGenerator` and `TableJob` to run jobs (with FileScope's `ScopeOptions` and `LinkMode` for the
trust model), `ConfigFile` for the configuration file format, `YamlDictionaryLoader` for the glossary file format, and
`DictionaryMarkHelp` for the help topics.
