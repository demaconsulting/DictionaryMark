DictionaryMark Core turns YAML glossary files into Markdown dictionaries (bullet lists or tables). It is the library
behind the `dictionarymark` command-line tool: load and validate glossary files, detect terms that two files define
differently, format the entries, and run whole generation jobs from a configuration file, with a file-access policy
that confines what an untrusted configuration may read and write. It targets .NET 10 and .NET 11.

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

Run jobs, with errors returned as data (`Configuration`, `Files`):

```csharp
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Files;

// A trusted job from your own paths: a glob relative to a base folder, Markdown returned (no file written)
var job = TableJob.ForInputs(["glossary/*.yaml"], "/repo", new FormattingSettings { Format = OutputFormat.Table });
var markdown = DictionaryGenerator.GenerateJob(job, FileAccessPolicy.AllowAll).Markdown;

// Jobs from a configuration file that may be untrusted: refuse ${VAR} references and confine the files it names
var config = ConfigFile.Load("/repo/dictionarymark.yaml", allowEnvironmentVariables: false);
var policy = FileAccessPolicy.Combine(FileAccessPolicy.UnderRoots("/repo"), FileAccessPolicy.NoSymlinks);
var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), policy);
foreach (var error in result.AllErrors)
{
    Console.Error.WriteLine(error); // for example "Error: table job 2 ('docs/b.md'): file-access-denied: ..."
}
```

Error model: a call that cannot start throws (`ArgumentException` for invalid arguments or settings,
`InvalidOperationException` from `ConfigFile.Load` and `PathResolver`, `DictionaryFormatException` from
`YamlDictionaryLoader`, `IOException` when a file the caller names cannot be read). `DictionaryGenerator` never throws
for a problem with a job's files: every failure is a `GenerationError` with a `GenerationErrorKind`, one failing job
never stops the others, and a failed job writes no output file. Messages are complete sentences meant for users; a
message about a path from a configuration file names the path as written, never the absolute host path.

Side effects and thread safety: the library never writes to the console and never changes the current directory or
the environment. `DictionaryGenerator` reads the input files, lists glob folders, creates output folders and writes
output files; `ConfigFile.Load` and the loaders only read. All entry points are static and stateless, and every
returned object (configurations, jobs, settings, policies, results) is immutable, so everything may be used from
several threads; only concurrent jobs that write the same output file conflict.

Paths (`DemaConsulting.DictionaryMark.Paths`): `PathResolver` resolves a path a user wrote against a base folder exactly
as the jobs do, expanding `${NAME}` environment variables (not `%NAME%`); `..` is allowed, so it is not a traversal
guard. Use `ResolveExistingDirectory` for a trusted root folder, `ResolveDirectory` for one taken from untrusted text,
and `ContainsEnvironmentReference` to refuse `${NAME}` in untrusted text without reading the environment.

Where to start: `DictionaryGenerator` and `TableJob` to run jobs, `ConfigFile` for the configuration file format,
`FileAccessPolicy` for the trust model, and `YamlDictionaryLoader` for the glossary file format.
