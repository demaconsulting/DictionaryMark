// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Core.Tests.TestSupport;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Paths;
using DemaConsulting.FileScope;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Loading;

namespace DemaConsulting.DictionaryMark.Core.Tests;

/// <summary>
///     System tests of the DictionaryMark Core library, written as a library consumer would: they use the public API
///     and observe returned values, thrown exceptions and the files written. The one exception is the judged-bytes
///     scenario, which uses the generator's internal open hooks to change a file between its open and its read, a
///     moment no public caller can reach deterministically.
/// </summary>
[Collection("Sequential")]
public class DictionaryMarkCoreTests
{
    /// <summary>
    ///     Test that two glossary files are loaded, merged, checked for conflicts and formatted as a sorted table under a
    ///     section heading.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_LoadAndFormat_TwoGlossaries_SortedTableWithHeading()
    {
        // Arrange: a simple glossary and a rich one (part of speech, variants, a hidden term)
        using var tmpDir = new TestDirectory();
        var simple = tmpDir.GetFilePath("simple.yaml");
        var rich = tmpDir.GetFilePath("rich.yaml");
        File.WriteAllText(simple, "SBOM: Software bill of materials\nAPI: Application programming interface\n");
        File.WriteAllText(rich, "prime:\n  definition: To fill a pump\n  pos: verb\n  variants: [priming]\nsecret:\n  definition: Hidden\n  visible: false\n");

        // Act
        var entries = YamlDictionaryLoader.Load(simple).Concat(YamlDictionaryLoader.Load(rich)).ToList();
        var conflicts = ConflictDetector.Detect(entries);
        var markdown = MarkdownFormatter.Format(entries, new MarkdownOptions
        {
            Format = OutputFormat.Table,
            SortOrder = SortOrder.Alphabetical,
            SectionHeading = "Glossary",
            HeadingDepth = 2
        });

        // Assert: no conflicts; the visible terms in alphabetical order under the heading
        Assert.Empty(conflicts);
        var nl = Environment.NewLine;
        Assert.Equal(
            $"## Glossary{nl}{nl}| Term | Definition |{nl}| :--- | :--- |{nl}" +
            $"| API | Application programming interface |{nl}| prime | To fill a pump |{nl}| SBOM | Software bill of materials |{nl}",
            markdown);
    }

    /// <summary>
    ///     Test that a job with a glob pattern relative to a base folder returns its Markdown without writing a file.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_GlobJobWithoutOutput_ReturnsMarkdown()
    {
        // Arrange: two glossaries matched by one relative pattern
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("glossary", "a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("glossary", "b.yaml")), "Beta: Second\n");
        var job = TableJob.ForInputs(["glossary/*.yaml"], tmpDir.DirectoryPath);

        // Act
        var result = DictionaryGenerator.Generate([job], TestScopes.Any);

        // Assert: the Markdown is returned, nothing is written
        Assert.True(result.Succeeded);
        var jobResult = Assert.Single(result.Jobs);
        Assert.False(jobResult.OutputWritten);
        Assert.Contains("- **Alpha**: First", jobResult.Markdown);
        Assert.Contains("- **Beta**: Second", jobResult.Markdown);
        Assert.Equal(2, Directory.GetFiles(tmpDir.DirectoryPath, "*", SearchOption.AllDirectories).Length);
    }

    /// <summary>
    ///     Test that a deprecated-terms file is generated as a table with custom headers and column widths, written to a
    ///     file in a folder that did not exist.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_DeprecatedTable_CustomHeadersAndWidths()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath("retired.yaml");
        File.WriteAllText(input, "bench mode: { use: Test Mode, where: Product A }\n");
        var output = Path.Combine(tmpDir.DirectoryPath, "out", "retired.md");
        var settings = new FormattingSettings
        {
            Kind = InputKind.Deprecated,
            Format = OutputFormat.Table,
            TermHeader = "Avoid",
            UseHeader = "Prefer",
            WhereHeader = "Seen in",
            ColumnWidths = [20, 50, 30]
        };

        // Act
        var result = DictionaryGenerator.Generate([TableJob.ForInputs([input], tmpDir.DirectoryPath, settings, output)], TestScopes.Any);

        // Assert
        Assert.True(result.Succeeded);
        Assert.True(result.Jobs[0].OutputWritten);
        var text = File.ReadAllText(output);
        Assert.Contains("| Avoid | Prefer | Seen in |", text);
        Assert.Contains($"| :{new string('-', 20)} | :{new string('-', 50)} | :{new string('-', 30)} |", text);
        Assert.Contains("| bench mode | Test Mode | Product A |", text);
    }

    /// <summary>
    ///     Test that a configuration file with two tables runs in a contained scope (the block link mode) with
    ///     environment variables refused: the table inside the allowed folder is written, the one reaching outside is
    ///     denied, and every job runs.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_ConfigTablesInContainedScope_ReportsEachJob()
    {
        // Arrange: a repository folder with a configuration file; one table reads a file outside the repository
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "terms.yaml")), "API: Application programming interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("outside", "secret.yaml")), "Secret: Hidden\n");
        var path = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(path, "tables:\n  - input: terms.yaml\n    output: docs/terms.md\n  - input: ../outside/secret.yaml\n    output: docs/secret.md\n");
        var fileAccess = TestScopes.Block(repo);

        // Act
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(path, allowEnvironmentVariables: false));
        var result = DictionaryGenerator.Generate(jobs, fileAccess);

        // Assert: one success, one denial naming the path as written, and the run-level summary
        Assert.False(result.Succeeded);
        Assert.True(result.Jobs[0].Succeeded);
        Assert.True(File.Exists(Path.Combine(repo, "docs", "terms.md")));
        var denial = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, denial.Kind);
        Assert.Equal("table job 2 ('docs/secret.md')", denial.JobLabel);
        Assert.StartsWith("file-access-denied: ", denial.Message);
        Assert.Contains("'../outside/secret.yaml'", denial.Message);
        Assert.DoesNotContain(repo, denial.Message);
        Assert.False(File.Exists(Path.Combine(repo, "docs", "secret.md")));
        var summary = Assert.Single(result.Errors);
        Assert.Equal(GenerationErrorKind.JobsFailed, summary.Kind);
        Assert.Equal("Error: 1 of 2 table jobs failed.", summary.ToString());
        Assert.Equal(2, result.AllErrors.Count);
    }

    /// <summary>
    ///     Test that the confined configuration example of <see cref="DictionaryGenerator"/> works as documented: the
    ///     configuration file is loaded through the same block-mode scope options as its jobs, the approved and
    ///     deprecated tables inside the repository are written, the table reaching outside is denied, the run reports
    ///     one failed table job, and nothing ran with reduced guarantees.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_ConfinedConfigExample_LoadsAndGeneratesUnderConfinement()
    {
        // Arrange: the repository of the example, with the configuration file in its tools folder and a file outside
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "glossary", "a.yaml")), "API: Application programming interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "retired.yaml")), "whitelist:\n  use: allowlist\n");
        File.WriteAllText(tmpDir.GetFilePath("outside.yaml"), "Secret: Hidden\n");
        File.WriteAllText(
            tmpDir.GetFilePath(Path.Combine("repo", "tools", "dictionarymark.yaml")),
            "format: table\nsort: alpha\nroot: ..\ntables:\n"
            + "  - input: glossary/*.yaml\n    output: docs/glossary.md\n    section: Glossary\n"
            + "  - input: retired.yaml\n    output: docs/retired.md\n    kind: deprecated\n"
            + "  - input: ../outside.yaml\n    output: docs/outside.md\n");
        var fileAccess = new ScopeOptions { BaseDirectory = repo, LinkMode = LinkMode.Block, Roots = [repo] };

        // Act
        var config = ConfigFile.Load("tools/dictionarymark.yaml", fileAccess, allowEnvironmentVariables: false);
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess);

        // Assert: two tables written, the third denied, one run-level summary, full guarantees throughout
        Assert.True(result.Jobs[0].OutputWritten);
        Assert.Contains("| API |", File.ReadAllText(Path.Combine(repo, "docs", "glossary.md")));
        Assert.True(result.Jobs[1].OutputWritten);
        Assert.Contains("| Not used |", File.ReadAllText(Path.Combine(repo, "docs", "retired.md")));
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(result.Jobs[2].Errors).Kind);
        Assert.False(File.Exists(Path.Combine(repo, "docs", "outside.md")));
        var summary = Assert.Single(result.Errors);
        Assert.Equal(GenerationErrorKind.JobsFailed, summary.Kind);
        Assert.Equal("1 of 3 table jobs failed.", summary.Message);
        Assert.False(config.ReducedGuarantees);
        Assert.False(result.ReducedGuarantees);
    }

    /// <summary>
    ///     Test that a caller accepting reduced guarantees runs a configuration table on a file system that is not known
    ///     to be local (Linux's <c>/proc</c>) and learns which job ran with reduced guarantees: the judged table job
    ///     reports them, the caller's own trusted job does not, the run reports them, and every job succeeds. Linux only.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_RootNotLocalWithAcceptReducedGuarantees_RunsAndReportsEachJob()
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self"))
        {
            Assert.Skip("This scenario needs Linux and its /proc file system.");
        }

        // Arrange: a configuration table reads /proc/meminfo; the caller's own job reads a local dictionary
        using var tmpDir = new TestDirectory();
        var repo = Path.GetFullPath(tmpDir.DirectoryPath);
        var terms = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(terms, "API: Application programming interface\n");
        var path = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(path, "tables:\n  - input: /proc/meminfo\n    output: memory.md\n");
        var fileAccess = TestScopes.Within("/proc", repo) with { AcceptReducedGuarantees = true };

        // Act
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(path, allowEnvironmentVariables: false))
            .Append(TableJob.ForInputs([terms], repo))
            .ToList();
        var result = DictionaryGenerator.Generate(jobs, fileAccess);

        // Assert: both jobs succeeded; only the judged table job reports reduced guarantees, and so does the run
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.AllErrors));
        Assert.Contains("MemTotal", File.ReadAllText(Path.Combine(repo, "memory.md")));
        Assert.Contains("API", result.Jobs[1].Markdown);
        Assert.True(result.Jobs[0].ReducedGuarantees);
        Assert.False(result.Jobs[1].ReducedGuarantees);
        Assert.True(result.ReducedGuarantees);
    }

    /// <summary>
    ///     Test that the formatting settings of a configuration-file job come from the caller's overrides first, then the
    ///     table, then the file's defaults, and finally the built-in defaults.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_FromConfigFile_CallerOverrides_TakePrecedence()
    {
        // Arrange: defaults and a table that both set the section and the format; the caller overrides the format
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Beta: Second\nAlpha: First\n");
        var path = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(path,
            "format: bullets\nsection: Defaults\nsort: alpha\n" +
            "tables:\n  - input: terms.yaml\n    output: terms.md\n    section: Glossary\n    format: bullets\n");
        var overrides = new FormattingSettings { Format = OutputFormat.Table };

        // Act
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(path), overrides);
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert: table (caller), "Glossary" (table), alphabetical (defaults), "Term"/"Definition" (built-in)
        Assert.True(result.Succeeded);
        var nl = Environment.NewLine;
        Assert.Equal(
            $"# Glossary{nl}{nl}| Term | Definition |{nl}| :--- | :--- |{nl}| Alpha | First |{nl}| Beta | Second |{nl}",
            File.ReadAllText(tmpDir.GetFilePath("terms.md")));
    }

    /// <summary>
    ///     Test that environment-variable references in a configuration file's paths are expanded when the caller allows
    ///     it, and are refused before anything is read or written, without naming the variable, when the caller does not.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_ConfigFile_EnvironmentReferences_ExpandedOrRefusedWithoutLeak()
    {
        // Arrange: a table whose output folder is named through a variable
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var path = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(path, "tables:\n  - input: terms.yaml\n    output: ${DICTIONARYMARK_CORE_SYSTEM_OUT}/terms.md\n");
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_OUT", "secret-folder");
        try
        {
            // Act
            var allowed = DictionaryGenerator.Generate(
                TableJob.FromConfigFile(ConfigFile.Load(path, allowEnvironmentVariables: true)), TestScopes.Any);
            var written = Path.Combine(tmpDir.DirectoryPath, "secret-folder", "terms.md");
            var expandedWritten = File.Exists(written);
            Directory.Delete(Path.Combine(tmpDir.DirectoryPath, "secret-folder"), recursive: true);
            var refused = Assert.Throws<InvalidOperationException>(
                () => ConfigFile.Load(path, allowEnvironmentVariables: false));

            // Assert: expanded when allowed; refused naming the file, the table and the key, revealing nothing about
            // the variable
            Assert.True(allowed.Succeeded);
            Assert.True(expandedWritten);
            Assert.StartsWith($"Config file '{Path.GetFullPath(path)}': table job 1: key 'output'", refused.Message);
            Assert.DoesNotContain("DICTIONARYMARK_CORE_SYSTEM_OUT", refused.Message);
            Assert.DoesNotContain("secret-folder", refused.Message);
            Assert.False(Directory.Exists(Path.Combine(tmpDir.DirectoryPath, "secret-folder")));
        }
        finally
        {
            Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_OUT", null);
        }
    }

    /// <summary>
    ///     Test that a configuration table naming a network location is refused under every policy before anything is
    ///     listed, and that an output outside the allowed folder is denied before any file or folder is created.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_NeverListAndDeniedOutput_RefusedBeforeAnythingIsCreated()
    {
        // Arrange: a repository folder; one table reads a share, one writes outside the repository, one is fine
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "terms.yaml")), "API: Application programming interface\n");
        var path = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(path,
            "tables:\n  - input: \"//dictionarymark-test.invalid/share/*.yaml\"\n    output: share.md\n" +
            "  - input: terms.yaml\n    output: ../outside/out/terms.md\n" +
            "  - input: terms.yaml\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(path, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(repo));

        // Assert: the share is refused, the outside output is denied and nothing is created for it, the last job runs
        Assert.False(result.Succeeded);
        Assert.Equal(GenerationErrorKind.InvalidPattern, Assert.Single(result.Jobs[0].Errors).Kind);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(result.Jobs[1].Errors).Kind);
        Assert.False(Directory.Exists(tmpDir.GetFilePath("outside")));
        Assert.False(File.Exists(Path.Combine(repo, "share.md")));
        Assert.True(result.Jobs[2].Succeeded);
        Assert.True(File.Exists(Path.Combine(repo, "terms.md")));
    }

    /// <summary>
    ///     Test that a problem with an input the caller loads directly is thrown, while the same problem inside generation
    ///     is returned as data with a kind.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Errors_ThrownByLoadersReturnedByGenerator()
    {
        // Arrange: a malformed glossary, two conflicting glossaries, an invalid configuration file
        using var tmpDir = new TestDirectory();
        var malformed = tmpDir.GetFilePath("malformed.yaml");
        File.WriteAllText(malformed, "Alpha: [unclosed\n");
        var a = tmpDir.GetFilePath("a.yaml");
        var b = tmpDir.GetFilePath("b.yaml");
        File.WriteAllText(a, "API: One\n");
        File.WriteAllText(b, "API: Two\n");
        var config = tmpDir.GetFilePath("bad.yaml");
        File.WriteAllText(config, "unknown: 1\n");

        // Act
        var loadError = Assert.Throws<DictionaryFormatException>(() => YamlDictionaryLoader.Load(malformed));
        var invalid = DictionaryGenerator.GenerateJob(TableJob.ForInputs([malformed], tmpDir.DirectoryPath), TestScopes.Any);
        var conflict = DictionaryGenerator.GenerateJob(TableJob.ForInputs([a, b], tmpDir.DirectoryPath), TestScopes.Any);
        var detected = ConflictDetector.Detect(YamlDictionaryLoader.Load(a).Concat(YamlDictionaryLoader.Load(b)).ToList());
        var configError = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(config));
        var widthError = Assert.Throws<ArgumentException>(
            () => TableJob.ForInputs([a], tmpDir.DirectoryPath, new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [1, 2, 3] }));
        var zeroWidthError = Assert.Throws<ArgumentException>(
            () => TableJob.ForInputs([a], tmpDir.DirectoryPath, new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [0, 100] }));

        // Assert
        Assert.Equal(Path.GetFullPath(malformed), loadError.FilePath);
        Assert.Contains(Path.GetFullPath(malformed), loadError.Message);
        Assert.NotNull(loadError.InnerException);
        Assert.Equal(GenerationErrorKind.InvalidDictionary, Assert.Single(invalid.Errors).Kind);
        Assert.Null(invalid.Markdown);
        Assert.Equal(GenerationErrorKind.Conflict, Assert.Single(conflict.Errors).Kind);
        Assert.Null(conflict.Markdown);
        Assert.Contains("'API'", Assert.Single(detected));
        Assert.StartsWith($"Config file '{Path.GetFullPath(config)}': unknown key 'unknown'", configError.Message);
        Assert.Contains("require exactly 2 values", widthError.Message);
        Assert.Contains("Column widths must be positive integers, but 0 was given.", zeroWidthError.Message);
    }

    /// <summary>
    ///     Test that generation writes nothing to the console: results are returned, and output goes only to files.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_FailuresAndSuccesses_WriteNothingToConsole()
    {
        // Arrange: one job that succeeds and one that fails, with the console captured
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(input, "Alpha: First\n");
        var jobs = new[]
        {
            TableJob.ForInputs([input], tmpDir.DirectoryPath),
            TableJob.ForInputs([tmpDir.GetFilePath("missing.yaml")], tmpDir.DirectoryPath)
        };
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var outWriter = new StringWriter();
        using var errWriter = new StringWriter();
        Console.SetOut(outWriter);
        Console.SetError(errWriter);
        GenerationResult result;
        try
        {
            // Act
            result = DictionaryGenerator.Generate(jobs, TestScopes.Any);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        // Assert: the outcome is data only, and the trusted path is named in full
        Assert.True(result.Jobs[0].Succeeded);
        var missing = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.InputNotFound, missing.Kind);
        Assert.Contains($"'{Path.GetFullPath(tmpDir.GetFilePath("missing.yaml"))}'", missing.Message);
        Assert.Equal(string.Empty, outWriter.ToString());
        Assert.Equal(string.Empty, errWriter.ToString());
    }

    /// <summary>
    ///     Test that the public path resolver resolves a path with an environment-variable reference and '..' segments
    ///     against a base folder, and an existing directory, without needing the file to exist.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_PathResolver_ResolvesAgainstBaseDirectory()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var baseDirectory = Path.GetFullPath(tmpDir.DirectoryPath);
        Directory.CreateDirectory(Path.Combine(baseDirectory, "repo"));
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_TEST", "docs");
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_UNSET", null);
        try
        {
            // Act
            var file = PathResolver.ResolvePath("repo/../${DICTIONARYMARK_CORE_SYSTEM_TEST}/terms.md", baseDirectory, "output path");
            var root = PathResolver.ResolveExistingDirectory("repo", baseDirectory, "root folder");
            var refused = PathResolver.ContainsEnvironmentReference("${DICTIONARYMARK_CORE_SYSTEM_TEST}/x.md");
            var refusedUnset = PathResolver.ContainsEnvironmentReference("${DICTIONARYMARK_CORE_SYSTEM_UNSET}/x.md");

            // Assert: a reference is detected whether or not its variable is defined
            Assert.Equal(Path.Combine(baseDirectory, "docs", "terms.md"), file);
            Assert.Equal(Path.Combine(baseDirectory, "repo"), root);
            Assert.True(refused);
            Assert.True(refusedUnset);
        }
        finally
        {
            Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_TEST", null);
        }
    }

    /// <summary>
    ///     Test that the public path resolver reports an undefined environment variable as an invalid operation whose
    ///     message names the variable, the description and the path as written.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_PathResolver_UndefinedVariable_Throws()
    {
        // Arrange: a variable that is not defined
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_UNDEFINED", null);

        // Act
        var ex = Assert.Throws<InvalidOperationException>(
            () => PathResolver.ResolvePath("${DICTIONARYMARK_CORE_UNDEFINED}/a.md", Path.GetTempPath(), "output path"));

        // Assert
        Assert.Equal(
            "Environment variable 'DICTIONARYMARK_CORE_UNDEFINED' referenced by output path '${DICTIONARYMARK_CORE_UNDEFINED}/a.md' is not defined.",
            ex.Message);
    }

    /// <summary>
    ///     Test that glossaries loaded from bytes the caller already holds give the same approved and deprecated entries
    ///     as the same files loaded from their paths.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_LoadDictionaries_FromBytes_SameEntriesAsFromPath()
    {
        // Arrange: an approved glossary with rich entries and a deprecated-terms file
        using var tmpDir = new TestDirectory();
        var approvedPath = tmpDir.GetFilePath("terms.yaml");
        var deprecatedPath = tmpDir.GetFilePath("retired.yaml");
        File.WriteAllText(approvedPath, "API: Application programming interface\nprime:\n  definition: To fill a pump\n  pos: verb\n  variants: [priming]\n  visible: false\n");
        File.WriteAllText(deprecatedPath, "bench mode: { use: Test Mode, where: Product A }\nold term: { use: New Term }\n");

        // Act
        var approvedFromPath = YamlDictionaryLoader.Load(approvedPath);
        var approvedFromBytes = YamlDictionaryLoader.Load(approvedPath, File.ReadAllBytes(approvedPath));
        var deprecatedFromPath = YamlDictionaryLoader.LoadDeprecated(deprecatedPath);
        var deprecatedFromBytes = YamlDictionaryLoader.LoadDeprecated(deprecatedPath, File.ReadAllBytes(deprecatedPath));

        // Assert: field by field the same entries, in the same order
        Assert.Equal(2, approvedFromBytes.Count);
        Assert.Equal(approvedFromPath.Select(Describe), approvedFromBytes.Select(Describe));
        Assert.Equal(2, deprecatedFromBytes.Count);
        Assert.Equal(deprecatedFromPath.Select(Describe), deprecatedFromBytes.Select(Describe));
    }

    /// <summary>
    ///     Test that an invalid configuration file is refused when it is loaded, with a message that names the file and
    ///     the offending key, or the table job and the key when the problem is inside a table.
    /// </summary>
    /// <param name="content">The configuration file content.</param>
    /// <param name="expected">The message after the file prefix.</param>
    [Theory]
    [InlineData("tables: [unclosed\n", "invalid YAML: ")]
    [InlineData("palette: red\n", "unknown key 'palette'")]
    [InlineData("tables:\n  - input: terms.yaml\n", "table job 1: missing required key 'output'")]
    [InlineData("tables:\n  - input: terms.yaml\n    output: terms.md\n    root: ../shared\n", "table job 1: key 'root' is only allowed at the top level")]
    public void DictionaryMarkCore_ConfigFile_InvalidFiles_ThrowNamingFileAndKeyOrTable(string content, string expected)
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var path = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(path, content);

        // Act
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));

        // Assert: the file, then the job and key
        Assert.StartsWith($"Config file '{Path.GetFullPath(path)}': {expected}", ex.Message);
    }

    /// <summary>
    ///     Test that environment-variable references in the root key and in a table input are refused when the file is
    ///     loaded with expansion disallowed, before any job runs: nothing is written, and the message reveals neither the
    ///     variable name nor its value.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_ConfigFile_RootAndInputEnvironmentReferences_RefusedBeforeAnyAccess()
    {
        // Arrange: a root and an input that each name a folder through a defined variable
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("secret-folder", "terms.yaml")), "Alpha: First\n");
        var rootConfig = tmpDir.GetFilePath("root.yaml");
        var inputConfig = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(rootConfig, "root: ${DICTIONARYMARK_CORE_SYSTEM_SECRET}\ntables:\n  - input: terms.yaml\n    output: out/root.md\n");
        File.WriteAllText(inputConfig, "tables:\n  - input: ${DICTIONARYMARK_CORE_SYSTEM_SECRET}/terms.yaml\n    output: out/input.md\n");
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_SECRET", "secret-folder");
        try
        {
            // Act
            var root = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(rootConfig, allowEnvironmentVariables: false));
            var input = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(inputConfig, allowEnvironmentVariables: false));

            // Assert: refused at load naming the file and the key (and the table for the input), nothing written,
            // nothing revealed
            Assert.StartsWith($"Config file '{Path.GetFullPath(rootConfig)}': key 'root' must not contain environment variable references", root.Message);
            Assert.StartsWith($"Config file '{Path.GetFullPath(inputConfig)}': table job 1: key 'input' must not contain environment variable references", input.Message);
            foreach (var message in new[] { root.Message, input.Message })
            {
                Assert.DoesNotContain("DICTIONARYMARK_CORE_SYSTEM_SECRET", message);
                Assert.DoesNotContain("secret-folder", message);
            }

            Assert.False(Directory.Exists(Path.Combine(tmpDir.DirectoryPath, "out")));
            Assert.False(Directory.Exists(Path.Combine(tmpDir.DirectoryPath, "secret-folder", "out")));
        }
        finally
        {
            Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_SECRET", null);
        }
    }

    /// <summary>
    ///     Test that a configuration glob whose walk meets a folder link leading out of the allowed folder is denied by
    ///     where the link leads, although its path as written lies inside, and that the denial names the link as
    ///     written and no name found outside.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_GlobMatchThroughLinkLeavingRoots_DeniedByRealPath()
    {
        // Arrange: repo/linked is a folder link to a folder outside the repository
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("outside", "secret.yaml")), "Secret: Hidden\n");
        var config = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(config, "tables:\n  - input: linked/*.yaml\n    output: terms.md\n");
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(repo, "linked"), Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "outside"));
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(repo));

        // Assert: denied, named as written, and nothing written
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, error.Kind);
        Assert.Contains("'linked'", error.Message);
        Assert.DoesNotContain("secret.yaml", error.Message);
        Assert.DoesNotContain(tmpDir.DirectoryPath, error.Message);
        Assert.False(File.Exists(Path.Combine(repo, "terms.md")));
    }

    /// <summary>
    ///     Test that a literal configuration input outside the allowed folder is denied before it is looked up, with the
    ///     same message whether or not the file exists, so a denial reveals nothing about what exists outside.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_LiteralInputOutsideRoots_DeniedWhetherOrNotItExists()
    {
        // Arrange: one table names an existing file outside the repository, the other a missing one
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("outside", "a.yaml")), "Secret: Hidden\n");
        var config = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "tables:\n  - input: ../outside/a.yaml\n    output: a.md\n  - input: ../outside/b.yaml\n    output: b.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(repo));

        // Assert: both denied, and the messages differ only in the file name
        var existing = Assert.Single(result.Jobs[0].Errors);
        var missing = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, existing.Kind);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, missing.Kind);
        Assert.Equal(existing.Message.Replace("a.yaml", "b.yaml", StringComparison.Ordinal), missing.Message);
    }

    /// <summary>
    ///     Test that in the block link mode a configuration input reached through a link is denied, whether it is named
    ///     literally or matched by a glob, although both the link and its target lie inside the allowed folder.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_BlockMode_LiteralAndGlobLinksDenied()
    {
        // Arrange: repo/alias is a folder link to repo/real, which holds the glossary
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "real", "terms.yaml")), "Alpha: First\n");
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(repo, "alias"), Path.Combine(repo, "real"));
        var config = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "tables:\n  - input: alias/terms.yaml\n    output: literal.md\n" +
            "  - input: alias/*.yaml\n    output: glob.md\n" +
            "  - input: real/terms.yaml\n    output: real.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Block(repo));

        // Assert: both link reads are denied as links, nothing is written for them, and the direct read succeeds
        var literal = Assert.Single(result.Jobs[0].Errors);
        var glob = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, literal.Kind);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, glob.Kind);
        Assert.Contains("symbolic link or junction", literal.Message);
        Assert.Contains("symbolic link or junction", glob.Message);
        Assert.False(File.Exists(Path.Combine(repo, "literal.md")));
        Assert.False(File.Exists(Path.Combine(repo, "glob.md")));
        Assert.True(result.Jobs[2].Succeeded);
    }

    /// <summary>
    ///     Test that in the within link mode a literal configuration input reached through a link is read when the link
    ///     leads to a folder inside the allowed folder, and denied when it leads out of it.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_WithinMode_LinkInsideFollowedLinkLeavingDenied()
    {
        // Arrange: repo/inside links to repo/real; repo/leaving links to a folder outside the repository
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "real", "terms.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("outside", "terms.yaml")), "Secret: Hidden\n");
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(repo, "inside"), Path.Combine(repo, "real"));
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(repo, "leaving"), Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "outside"));
        var config = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "tables:\n  - input: inside/terms.yaml\n    output: inside.md\n" +
            "  - input: leaving/terms.yaml\n    output: leaving.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(repo));

        // Assert: the link inside is followed; the link leaving is denied, named as written, and nothing is written
        Assert.True(result.Jobs[0].Succeeded);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(Path.Combine(repo, "inside.md")));
        var denial = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, denial.Kind);
        Assert.Contains("'leaving/terms.yaml'", denial.Message);
        Assert.DoesNotContain(tmpDir.DirectoryPath, denial.Message);
        Assert.False(File.Exists(Path.Combine(repo, "leaving.md")));
    }

    /// <summary>
    ///     Test that in a contained link mode a configuration input with a second hard link is denied, while the same
    ///     file is read in the follow mode, so a hard link cannot give a second name to a file outside the allowed
    ///     folder.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_ContainedMode_HardLinkedInputDenied()
    {
        // Arrange: terms.yaml has a second hard link, alias.yaml, in the same folder
        using var scratch = ScratchDirectory.Create("dictionarymark-");
        scratch.WriteText("terms.yaml", "Alpha: First\n");
        if (!scratch.TryCreateLink(LinkKind.HardLink, "alias.yaml", "terms.yaml", out _, out var reason))
        {
            Assert.Skip("Hard links cannot be created in this environment: " + reason);
        }

        var config = scratch.WriteText("dictionarymark.yaml", "tables:\n  - input: terms.yaml\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var contained = DictionaryGenerator.Generate(jobs, TestScopes.Within(scratch.Path));
        var trusted = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert: denied as a hard link in the contained mode, read in the follow mode
        var denial = Assert.Single(contained.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, denial.Kind);
        Assert.Contains("more than one hard link", denial.Message);
        Assert.True(trusted.Succeeded);
    }

    /// <summary>
    ///     Test that <c>${NAME}</c> references in a trusted configuration file's root key and table input are expanded
    ///     from the environment when the jobs run.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_EnvironmentReferencesInRootAndInput_Expanded()
    {
        // Arrange: the root key names the repository through one variable and the input file through another
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "glossary", "terms.yaml")), "Alpha: First\n");
        var config = tmpDir.GetFilePath(Path.Combine("tools", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "root: ${DICTIONARYMARK_CORE_SYSTEM_REPO}\ntables:\n  - input: glossary/${DICTIONARYMARK_CORE_SYSTEM_FILE}\n    output: terms.md\n");
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_REPO", repo);
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_FILE", "terms.yaml");
        try
        {
            // Act
            var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));
            var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

            // Assert: the expanded input was read and the output written below the expanded root
            Assert.True(result.Succeeded);
            Assert.Contains("- **Alpha**: First", File.ReadAllText(Path.Combine(repo, "terms.md")));
        }
        finally
        {
            Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_REPO", null);
            Environment.SetEnvironmentVariable("DICTIONARYMARK_CORE_SYSTEM_FILE", null);
        }
    }
    /// <summary>
    ///     Test that a configuration table's output is written atomically: an output path that is a second hard link of
    ///     another file is replaced by a new file, so the other file keeps its content, in the follow mode and in a
    ///     contained mode.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_OutputHardLink_ReplacedNotWrittenThrough()
    {
        // Arrange: out.md and keep.md are two names of one file
        using var scratch = ScratchDirectory.Create("dictionarymark-");
        scratch.WriteText("terms.yaml", "Alpha: First\n");
        scratch.WriteText("keep.md", "kept\n");
        if (!scratch.TryCreateLink(LinkKind.HardLink, "out.md", "keep.md", out var output, out var reason))
        {
            Assert.Skip("Hard links cannot be created in this environment: " + reason);
        }

        var config = scratch.WriteText("dictionarymark.yaml", "tables:\n  - input: terms.yaml\n    output: out.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(scratch.Path));

        // Assert: the output holds the Markdown; the other name keeps its text
        Assert.True(result.Succeeded);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(output));
        Assert.Equal("kept\n", File.ReadAllText(scratch.PathOf("keep.md")));
    }
    /// <summary>
    ///     Test that a judged input one byte longer than the 16 MiB limit fails its job with a read error naming the
    ///     input as written, while a later job still runs.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_JudgedInputOverSizeLimit_FailsJobWithReadError()
    {
        // Arrange: a YAML comment of 16 MiB + 1 bytes, and a normal glossary
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        var bytes = new byte[(16 * 1024 * 1024) + 1];
        Array.Fill(bytes, (byte)' ');
        bytes[0] = (byte)'#';
        File.WriteAllBytes(tmpDir.GetFilePath(Path.Combine("repo", "big.yaml")), bytes);
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "terms.yaml")), "Alpha: First\n");
        var config = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(config, "tables:\n  - input: big.yaml\n    output: big.md\n  - input: terms.yaml\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(repo));

        // Assert
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.ReadFailed, error.Kind);
        Assert.Equal("Failed to read file 'big.yaml': The file 'big.yaml' is larger than the allowed size.", error.Message);
        Assert.False(File.Exists(Path.Combine(repo, "big.md")));
        Assert.True(result.Jobs[1].Succeeded);
    }

    /// <summary>
    ///     Test that a configuration input naming a device (<c>NUL</c> on Windows, <c>/dev/null</c> elsewhere) is never
    ///     read, even under the default policy.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_DeviceInput_Refused()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var device = OperatingSystem.IsWindows() ? "NUL" : "/dev/null";
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config, $"tables:\n  - input: {device}\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert: refused by its name on Windows before anything is listed, and by its file type elsewhere
        var error = Assert.Single(result.Jobs[0].Errors);
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(GenerationErrorKind.InvalidPattern, error.Kind);
            Assert.StartsWith("Failed to resolve input pattern 'NUL': ", error.Message);
        }
        else
        {
            Assert.Equal(GenerationErrorKind.ReadFailed, error.Kind);
            Assert.Equal("Failed to read file '/dev/null': The file '/dev/null' is not a regular file.", error.Message);
        }

        Assert.False(File.Exists(tmpDir.GetFilePath("terms.md")));
    }

    /// <summary>
    ///     Test that a configuration input naming an alternate data stream of an existing file is refused before
    ///     anything is read, so the stream's hidden content never reaches the output.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_AlternateDataStreamInput_Refused()
    {
        // Alternate data streams exist only on Windows (NTFS)
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip(FileTestSupport.WindowsOnly);
        }

        // Arrange: a glossary with a hidden stream holding another term
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(input, "Alpha: First\n");
        File.WriteAllText(input + ":hidden", "Hidden: Stream content\n");
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config, "tables:\n  - input: \"terms.yaml:hidden\"\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.InvalidPattern, error.Kind);
        Assert.StartsWith("Failed to resolve input pattern 'terms.yaml:hidden': ", error.Message);
        Assert.False(File.Exists(tmpDir.GetFilePath("terms.md")));
    }

    /// <summary>
    ///     Test that a configuration input containing a control character is refused before anything is listed or read.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_ControlCharacterInput_Refused()
    {
        // Arrange: an input name with a BEL character (written as a YAML escape)
        using var tmpDir = new TestDirectory();
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config, "tables:\n  - input: \"terms\\x07.yaml\"\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert: refused, with the control character shown as '?'
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.InvalidPattern, error.Kind);
        Assert.StartsWith("Failed to resolve input pattern 'terms?.yaml': ", error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("\a", error.Message, StringComparison.Ordinal);
        Assert.False(File.Exists(tmpDir.GetFilePath("terms.md")));
    }

    /// <summary>
    ///     Test that a configuration input naming a folder rather than a regular file is refused, even under the default
    ///     policy.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_NonRegularInput_Refused()
    {
        // Arrange: the input names a folder holding a glossary
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("glossary", "terms.yaml")), "Alpha: First\n");
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config, "tables:\n  - input: glossary\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.ReadFailed, error.Kind);
        Assert.Equal("Failed to read file 'glossary': The file 'glossary' is not a regular file.", error.Message);
        Assert.False(File.Exists(tmpDir.GetFilePath("terms.md")));
    }

    /// <summary>
    ///     Test that input patterns whose text breaks a never-list rule (a colon outside a drive prefix, a device-namespace
    ///     path) are refused before any folder is listed, even where the named folders exist, and the other tables run.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_InvalidPatternText_RefusedBeforeListing()
    {
        // Arrange: a folder whose name the colon pattern would otherwise reach, and one valid table
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config,
            "tables:\n  - input: \"glossary/a:b/*.yaml\"\n    output: colon.md\n" +
            "  - input: \"//./pipe/*.yaml\"\n    output: device.md\n" +
            "  - input: terms.yaml\n    output: terms.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert: both refused as invalid patterns naming the pattern as written; the valid table ran
        var colon = Assert.Single(result.Jobs[0].Errors);
        var device = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.InvalidPattern, colon.Kind);
        Assert.StartsWith("Failed to resolve input pattern 'glossary/a:b/*.yaml': ", colon.Message);
        Assert.Equal(GenerationErrorKind.InvalidPattern, device.Kind);
        Assert.StartsWith("Failed to resolve input pattern '//./pipe/*.yaml': ", device.Message);
        Assert.True(result.Jobs[2].Succeeded);
        Assert.False(File.Exists(tmpDir.GetFilePath("colon.md")));
        Assert.False(File.Exists(tmpDir.GetFilePath("device.md")));
    }

    /// <summary>
    ///     Test that a configuration file's root key relocates the relative paths of its tables: their inputs are read
    ///     and their outputs written below the root, not below the configuration file's folder.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_ConfigFile_RootKey_RelativeTablePathsResolveAgainstRoot()
    {
        // Arrange: the configuration file in a tools folder names the repository as its root
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "terms.yaml")), "Alpha: First\n");
        var config = tmpDir.GetFilePath(Path.Combine("tools", "dictionarymark.yaml"));
        File.WriteAllText(config, "root: ../repo\ntables:\n  - input: terms.yaml\n    output: docs/terms.md\n");

        // Act
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert: read and written below the root; nothing written below the configuration file's folder
        Assert.True(result.Succeeded);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(Path.Combine(repo, "docs", "terms.md")));
        Assert.False(Directory.Exists(tmpDir.GetFilePath(Path.Combine("tools", "docs"))));
    }

    /// <summary>
    ///     Test that a caller's job whose base directory is a configuration file's root key has its relative paths
    ///     judged by the policy, while its absolute paths stay trusted.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_RootRelocatedCallerJob_RelativePathsJudgedAbsolutePathsTrusted()
    {
        // Arrange: a configuration file without tables whose root key leads out of the allowed repository folder
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "Shared: Relocated\n");
        var outside = tmpDir.GetFilePath(Path.Combine("outside", "chosen.yaml"));
        File.WriteAllText(outside, "Chosen: Trusted\n");
        var path = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(path, "root: ../shared\n");
        var config = ConfigFile.Load(path, allowEnvironmentVariables: false);
        TableJob Relocated(string input) => TableJob.Create(
            null, [input], null, config.RootDirectory!, [config.Defaults], config.RootText, true);

        // Act
        var relative = DictionaryGenerator.GenerateJob(Relocated("terms.yaml"), TestScopes.Within(repo));
        var absolute = DictionaryGenerator.GenerateJob(Relocated(Path.GetFullPath(outside)), TestScopes.Within(repo));

        // Assert: the relocated relative input is denied; the absolute input the caller chose is read
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(relative.Errors).Kind);
        Assert.True(absolute.Succeeded);
        Assert.Contains("- **Chosen**: Trusted", absolute.Markdown);
    }

    /// <summary>
    ///     Test that the paths of a caller's own job, which no configuration file names or relocates, are not judged:
    ///     the job reads an input and writes an output outside the policy's folders.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_CallerJobOutsideRoots_IsNotJudged()
    {
        // Arrange: a policy confined to an empty folder, and a caller's job entirely outside it
        using var tmpDir = new TestDirectory();
        var allowed = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "allowed");
        Directory.CreateDirectory(allowed);
        var input = tmpDir.GetFilePath(Path.Combine("caller", "terms.yaml"));
        File.WriteAllText(input, "Alpha: First\n");
        var output = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "caller", "out", "terms.md");
        var job = TableJob.ForInputs(["terms.yaml"], Path.GetDirectoryName(Path.GetFullPath(input))!, null, output);

        // Act
        var result = DictionaryGenerator.Generate([job], TestScopes.Within(allowed));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(output));
    }

    /// <summary>
    ///     Test that configuration outputs that break a never-list rule (a network location, a colon outside a drive)
    ///     are refused even under the policy that allows every local file, before anything is created.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_NeverListOutput_RefusedUnderAllowAll()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config,
            "tables:\n  - input: terms.yaml\n    output: \"//dictionarymark-test.invalid/share/terms.md\"\n" +
            "  - input: terms.yaml\n    output: \"terms.md:stream\"\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

        // Assert: both refused as output failures naming the path as written; nothing created
        var network = Assert.Single(result.Jobs[0].Errors);
        var colon = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.OutputFailed, network.Kind);
        Assert.StartsWith("Failed to write output file '//dictionarymark-test.invalid/share/terms.md': ", network.Message);
        Assert.Equal(GenerationErrorKind.OutputFailed, colon.Kind);
        Assert.StartsWith("Failed to write output file 'terms.md:stream': ", colon.Message);
        Assert.False(File.Exists(tmpDir.GetFilePath("terms.md")));
    }

    /// <summary>
    ///     Test that a host imports the library help cards into its own source: its overlay extends a library card,
    ///     its card links to a library card, and the combined catalog lists the library topics before the host topic.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_HelpCards_HostImportsAndExtendsLibraryCards()
    {
        // Arrange: a host source with an overlay of the configuration card and a card that links to file-access
        var host = HelpSource.FromFiles(
            new Dictionary<string, string>
            {
                ["configuration.md"] = "---\nextends: configuration\n---\n\n## Host\n\nThe host picks the file.\n",
                ["host-topic.md"] =
                    "---\ntitle: Host topic\nsummary: A host topic.\ntags:\n  - reference\n---\nSee [[file-access]].\n"
            },
            name: "host").Imports(DictionaryMarkHelp.Source);

        // Act: compose one catalog of the library and the host cards
        var catalog = HelpCatalog.Create(builder => DictionaryMarkHelp.Configure(builder).AddSource(host));

        // Assert: the configuration card holds the library text and the host text
        var configuration = catalog.Find("configuration");
        Assert.NotNull(configuration);
        Assert.Contains("A configuration file keeps the formatting options", configuration.Body);
        Assert.Contains("The host picks the file.", configuration.Body);

        // Assert: the library roots come first, followed by the host card
        Assert.Equal([.. DictionaryMarkHelp.RootIds, "host-topic"], catalog.Roots.Select(card => card.Id));
    }

    /// <summary>
    ///     Describes an approved entry by every field a consumer can read.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The description.</returns>
    private static string Describe(DictionaryEntry entry) =>
        $"{entry.Term}|{entry.Definition}|{string.Join(',', entry.Pos)}|{string.Join(',', entry.Variants)}|{entry.Visible}|{entry.Source}";

    /// <summary>
    ///     Describes a deprecated entry by every field a consumer can read.
    /// </summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The description.</returns>
    private static string Describe(DeprecatedEntry entry) =>
        $"{entry.Term}|{entry.Use}|{entry.Where}|{entry.Source}";
}
