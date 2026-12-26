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
using DemaConsulting.DictionaryMark.Files;
using DemaConsulting.DictionaryMark.Paths;

namespace DemaConsulting.DictionaryMark.Core.Tests;

/// <summary>
///     System tests of the DictionaryMark Core library, written as a library consumer would: they use only the public
///     API (no internal member) and observe returned values, thrown exceptions and the files written.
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
        var result = DictionaryGenerator.Generate([job], FileAccessPolicy.AllowAll);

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
        var result = DictionaryGenerator.Generate([TableJob.ForInputs([input], tmpDir.DirectoryPath, settings, output)], FileAccessPolicy.AllowAll);

        // Assert
        Assert.True(result.Succeeded);
        Assert.True(result.Jobs[0].OutputWritten);
        var text = File.ReadAllText(output);
        Assert.Contains("| Avoid | Prefer | Seen in |", text);
        Assert.Contains($"| :{new string('-', 20)} | :{new string('-', 50)} | :{new string('-', 30)} |", text);
        Assert.Contains("| bench mode | Test Mode | Product A |", text);
    }

    /// <summary>
    ///     Test that a configuration file with two tables runs under a combined policy with environment variables refused:
    ///     the table inside the allowed folder is written, the one reaching outside is denied, and every job runs.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_ConfigTablesUnderPolicy_ReportsEachJob()
    {
        // Arrange: a repository folder with a configuration file; one table reads a file outside the repository
        using var tmpDir = new TestDirectory();
        var repo = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "repo");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("repo", "terms.yaml")), "API: Application programming interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("outside", "secret.yaml")), "Secret: Hidden\n");
        var path = tmpDir.GetFilePath(Path.Combine("repo", "dictionarymark.yaml"));
        File.WriteAllText(path, "tables:\n  - input: terms.yaml\n    output: docs/terms.md\n  - input: ../outside/secret.yaml\n    output: docs/secret.md\n");
        var policy = FileAccessPolicy.Combine(FileAccessPolicy.UnderRoots(repo), FileAccessPolicy.NoSymlinks);

        // Act
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(path, allowEnvironmentVariables: false));
        var result = DictionaryGenerator.Generate(jobs, policy);

        // Assert: one success, one denial naming the path as written, and the run-level summary
        Assert.Equal("roots+no-symlinks", policy.Name);
        Assert.False(result.Succeeded);
        Assert.True(result.Jobs[0].Succeeded);
        Assert.True(File.Exists(Path.Combine(repo, "docs", "terms.md")));
        var denial = Assert.Single(result.Jobs[1].Errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, denial.Kind);
        Assert.Equal("table job 2 ('docs/secret.md')", denial.JobLabel);
        Assert.Contains("'../outside/secret.yaml'", denial.Message);
        Assert.DoesNotContain(repo, denial.Message);
        Assert.False(File.Exists(Path.Combine(repo, "docs", "secret.md")));
        var summary = Assert.Single(result.Errors);
        Assert.Equal(GenerationErrorKind.JobsFailed, summary.Kind);
        Assert.Equal("Error: 1 of 2 table jobs failed.", summary.ToString());
        Assert.Equal(2, result.AllErrors.Count);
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
        var result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.AllowAll);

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
                TableJob.FromConfigFile(ConfigFile.Load(path, allowEnvironmentVariables: true)), FileAccessPolicy.AllowAll);
            var written = Path.Combine(tmpDir.DirectoryPath, "secret-folder", "terms.md");
            var expandedWritten = File.Exists(written);
            Directory.Delete(Path.Combine(tmpDir.DirectoryPath, "secret-folder"), recursive: true);
            var refused = Assert.Throws<InvalidOperationException>(
                () => ConfigFile.Load(path, allowEnvironmentVariables: false));

            // Assert: expanded when allowed; refused with a message that reveals nothing about the variable
            Assert.True(allowed.Succeeded);
            Assert.True(expandedWritten);
            Assert.Contains("key 'output'", refused.Message);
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
        var result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.UnderRoots(repo));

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
        var invalid = DictionaryGenerator.GenerateJob(TableJob.ForInputs([malformed], tmpDir.DirectoryPath), FileAccessPolicy.AllowAll);
        var conflict = DictionaryGenerator.GenerateJob(TableJob.ForInputs([a, b], tmpDir.DirectoryPath), FileAccessPolicy.AllowAll);
        var configError = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(config));
        var widthError = Assert.Throws<ArgumentException>(
            () => TableJob.ForInputs([a], tmpDir.DirectoryPath, new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [1, 2, 3] }));

        // Assert
        Assert.Equal(Path.GetFullPath(malformed), loadError.FilePath);
        Assert.NotNull(loadError.InnerException);
        Assert.Equal(GenerationErrorKind.InvalidDictionary, Assert.Single(invalid.Errors).Kind);
        Assert.Null(invalid.Markdown);
        Assert.Equal(GenerationErrorKind.Conflict, Assert.Single(conflict.Errors).Kind);
        Assert.StartsWith($"Config file '{Path.GetFullPath(config)}': unknown key 'unknown'", configError.Message);
        Assert.Contains("require exactly 2 values", widthError.Message);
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
            result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.AllowAll);
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }

        // Assert: the outcome is data only
        Assert.True(result.Jobs[0].Succeeded);
        Assert.Equal(GenerationErrorKind.InputNotFound, Assert.Single(result.Jobs[1].Errors).Kind);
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
        try
        {
            // Act
            var file = PathResolver.ResolvePath("repo/../${DICTIONARYMARK_CORE_SYSTEM_TEST}/terms.md", baseDirectory, "output path");
            var root = PathResolver.ResolveExistingDirectory("repo", baseDirectory, "root folder");
            var refused = PathResolver.ContainsEnvironmentReference("${DICTIONARYMARK_CORE_SYSTEM_TEST}/x.md");

            // Assert
            Assert.Equal(Path.Combine(baseDirectory, "docs", "terms.md"), file);
            Assert.Equal(Path.Combine(baseDirectory, "repo"), root);
            Assert.True(refused);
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
}
