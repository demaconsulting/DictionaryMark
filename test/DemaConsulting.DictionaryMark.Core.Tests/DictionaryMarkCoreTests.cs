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

using DemaConsulting.DictionaryMark.Core.Tests.Files;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Files;
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Core.Tests;

/// <summary>
///     System tests of the DictionaryMark Core library, driven through its public API only.
/// </summary>
[Collection("Sequential")]
public class DictionaryMarkCoreTests
{
    /// <summary>
    ///     Test that dictionary files loaded and merged through the library format as bullets and as a table.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_LoadAndFormat_DictionaryFiles_ProducesBulletsAndTable()
    {
        // Arrange: two dictionary files
        using var tmpDir = new TemporaryDirectory();
        var first = tmpDir.GetFilePath("a.yaml");
        var second = tmpDir.GetFilePath("b.yaml");
        File.WriteAllText(first, "API: Application Programming Interface\n");
        File.WriteAllText(second, "YAML: YAML Ain't Markup Language\n");

        // Act: load and merge the files, then format them both ways
        var entries = YamlDictionaryLoader.Load(first).Concat(YamlDictionaryLoader.Load(second)).ToList();
        var bullets = MarkdownFormatter.Format(entries, new MarkdownOptions());
        var table = MarkdownFormatter.Format(entries, new MarkdownOptions { Format = OutputFormat.Table });

        // Assert: both terms appear in both outputs
        Assert.Contains("- **API**: Application Programming Interface", bullets);
        Assert.Contains("- **YAML**: YAML Ain't Markup Language", bullets);
        Assert.Contains("| Term | Definition |", table);
        Assert.Contains("| API | Application Programming Interface |", table);
        Assert.Contains("| YAML | YAML Ain't Markup Language |", table);
    }

    /// <summary>
    ///     Test that two dictionary files that define a term differently are reported as a conflict.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_DetectConflicts_ConflictingFiles_ReturnsConflict()
    {
        // Arrange: two files defining the same term differently
        using var tmpDir = new TemporaryDirectory();
        var first = tmpDir.GetFilePath("a.yaml");
        var second = tmpDir.GetFilePath("b.yaml");
        File.WriteAllText(first, "API: Application Programming Interface\n");
        File.WriteAllText(second, "API: Another Definition\n");

        // Act: merge the files and detect conflicts
        var conflicts = ConflictDetector.Detect(YamlDictionaryLoader.Load(first).Concat(YamlDictionaryLoader.Load(second)));

        // Assert: the term is reported once, naming the definition
        var conflict = Assert.Single(conflicts);
        Assert.Contains("'API'", conflict);
        Assert.Contains("definition", conflict);
    }

    /// <summary>
    ///     Test that a deprecated-terms file loaded through the library formats as a deprecated table.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_FormatDeprecated_DeprecatedFile_ProducesTable()
    {
        // Arrange: a deprecated-terms file
        using var tmpDir = new TemporaryDirectory();
        var path = tmpDir.GetFilePath("retired.yaml");
        File.WriteAllText(path, "whitelist:\n  use: allowlist\n");

        // Act: load and format the entries as a deprecated table
        var entries = YamlDictionaryLoader.LoadDeprecated(path);
        var markdown = MarkdownFormatter.FormatDeprecated(
            entries,
            new MarkdownOptions { Format = OutputFormat.Table, Kind = InputKind.Deprecated, TermHeader = "Not used" });

        // Assert: the deprecated table has its headers and the entry
        Assert.Contains("| Not used | Use instead |", markdown);
        Assert.Contains("| whitelist | allowlist |", markdown);
    }

    /// <summary>
    ///     Test that the table jobs of a configuration file run through the library and write each output.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_ConfigFileJobs_WritesEachOutput()
    {
        // Arrange: a configuration file with two table jobs
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("retired.yaml"), "whitelist:\n  use: allowlist\n");
        var configPath = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(configPath,
            "tables:\n" +
            "  - input: terms.yaml\n    output: out/terms.md\n" +
            "  - input: retired.yaml\n    output: out/retired.md\n    kind: deprecated\n    format: table\n");

        // Act: load the configuration, build its jobs and run them
        var config = ConfigFile.Load(configPath);
        var jobs = TableJob.FromConfigFile(config);
        var completed = new List<JobResult>();
        var result = DictionaryGenerator.Generate(jobs, FileAccessOptions.Any, config.FilePath, completed.Add);

        // Assert: both jobs succeeded, each was reported once in order, and both files were written
        Assert.True(result.Succeeded);
        Assert.Empty(result.Errors);
        Assert.Equal(result.Jobs, completed);
        Assert.Equal(2, completed.Count);
        Assert.Contains("- **API**: Application Programming Interface",
            File.ReadAllText(tmpDir.GetFilePath(Path.Combine("out", "terms.md"))));
        Assert.Contains("| whitelist | allowlist |",
            File.ReadAllText(tmpDir.GetFilePath(Path.Combine("out", "retired.md"))));
    }

    /// <summary>
    ///     Test that a table job reading a file outside the allowed folders fails with its error in the result.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_RootsDenyOutside_ReportsErrorsInResult()
    {
        // Arrange: a configuration file whose job reads a file outside its folder, which is the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("outside", "terms.yaml")), "API: Application Programming Interface\n");
        var configPath = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(configPath, "tables:\n  - input: ../outside/terms.yaml\n    output: out.md\n");
        var fileAccess = FileAccessOptions.Roots([Path.GetDirectoryName(configPath)!]);

        // Act: run the jobs of the configuration file
        var config = ConfigFile.Load(configPath, allowEnvironmentVariables: false);
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess, config.FilePath);

        // Assert: the job reports the denial, the run reports the failed job, and no output was written
        Assert.False(result.Succeeded);
        var job = Assert.Single(result.Jobs);
        Assert.False(job.Succeeded);
        Assert.Null(job.Markdown);
        Assert.StartsWith("table job 1 ('out.md'): file-access-denied: ", Assert.Single(job.Errors));
        Assert.Equal(["1 of 1 table jobs failed."], result.Errors);
        Assert.False(File.Exists(tmpDir.GetFilePath(Path.Combine("config", "out.md"))));
    }

    /// <summary>
    ///     Test that a host that runs jobs in-process learns the kind, files and term of a failure, and the position of
    ///     a YAML error, from the structured problems, without parsing text.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_FailingJobs_ReturnsStructuredProblems()
    {
        // Arrange: a job over two files that conflict, a job over a malformed file, and a job over a missing file
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("b.yaml"), "API: Advanced Peripheral Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("bad.yaml"), "a: b\n  c: d\n");
        TableJob[] jobs =
        [
            TableJob.Create(null, ["a.yaml", "b.yaml"], null, tmpDir.DirectoryPath, []),
            TableJob.Create(null, ["bad.yaml"], null, tmpDir.DirectoryPath, []),
            TableJob.Create(null, ["missing.yaml"], null, tmpDir.DirectoryPath, []),
        ];

        // Act: run the jobs
        var result = DictionaryGenerator.Generate(jobs, FileAccessOptions.Any);

        // Assert: each job has one problem whose code, files and position say what failed, and Errors is derived from them
        var conflict = Assert.Single(result.Jobs[0].Problems);
        Assert.Equal(GenerationProblemCodes.Conflict, conflict.Code);
        Assert.Equal("API", conflict.Term);
        Assert.Equal([tmpDir.GetFilePath("a.yaml"), tmpDir.GetFilePath("b.yaml")], conflict.Files);
        var yaml = Assert.Single(result.Jobs[1].Problems);
        Assert.Equal(GenerationProblemCodes.InvalidYaml, yaml.Code);
        Assert.Equal(tmpDir.GetFilePath("bad.yaml"), yaml.File);
        Assert.Equal((2, 4), (yaml.Line, yaml.Column));
        var missing = Assert.Single(result.Jobs[2].Problems);
        Assert.Equal(GenerationProblemCodes.InputNotFound, missing.Code);
        Assert.Equal(tmpDir.GetFilePath("missing.yaml"), missing.File);
        Assert.All(result.Jobs, job =>
        {
            Assert.Equal(ProblemSeverity.Error, Assert.Single(job.Problems).Severity);
            Assert.Equal(job.Problems.Select(problem => problem.Message), job.Errors);
        });
    }

    /// <summary>
    ///     Test that files that differ only in letter case are both read through the library on a file system that keeps
    ///     letter case.
    /// </summary>
    [Fact]
    public void DictionaryMarkCore_Generate_CaseDistinctFiles_CaseSensitiveFileSystem_ReadsBothFiles()
    {
        // Arrange: Terms.yaml and terms.yaml define different terms
        using var tmpDir = new TemporaryDirectory();
        FileTestSupport.SkipUnlessCaseSensitive(tmpDir.DirectoryPath);
        File.WriteAllText(tmpDir.GetFilePath("Terms.yaml"), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "CLI: Command-Line Interface\n");
        var job = TableJob.Create(null, ["*.yaml"], null, tmpDir.DirectoryPath, []);

        // Act: run the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the terms of both files are in the Markdown
        Assert.True(result.Succeeded);
        var markdown = Assert.Single(result.Jobs).Markdown;
        Assert.Contains("- **API**: Application Programming Interface", markdown);
        Assert.Contains("- **CLI**: Command-Line Interface", markdown);
    }
}
