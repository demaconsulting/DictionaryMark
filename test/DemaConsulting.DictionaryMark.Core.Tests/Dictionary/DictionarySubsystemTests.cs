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

using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Files;
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Core.Tests.Dictionary;

/// <summary>
///     Subsystem tests for the Dictionary subsystem of the library: YAML loading, conflict detection, Markdown
///     formatting and generation working together through <see cref="DictionaryGenerator.Generate"/>.
/// </summary>
[Collection("Sequential")]
public class DictionarySubsystemTests
{
    /// <summary>Writes a configuration file under the config folder of the temporary directory and loads it.</summary>
    /// <param name="tmpDir">The temporary directory.</param>
    /// <param name="content">The YAML content.</param>
    /// <returns>The loaded configuration file.</returns>
    private static ConfigFile LoadConfig(TemporaryDirectory tmpDir, string content)
    {
        var path = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(path, content);
        return ConfigFile.Load(path, allowEnvironmentVariables: false);
    }

    /// <summary>
    ///     Test that YAML files are loaded, merged and generated as a bullet list and as a sized table.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_Pipeline_YamlFiles_GeneratesBulletsAndSizedTable()
    {
        // Arrange: two dictionary files, a bullet job and a table job with column widths
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("b.yaml"), "YAML: YAML Ain't Markup Language\n");
        var bullets = TableJob.Create(null, ["*.yaml"], null, tmpDir.DirectoryPath, []);
        var table = TableJob.Create(
            null,
            ["*.yaml"],
            Path.Combine("out", "table.md"),
            tmpDir.DirectoryPath,
            [new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [25, 75] }]);

        // Act: generate both jobs
        var result = DictionaryGenerator.Generate([bullets, table], FileAccessOptions.Any);

        // Assert: the bullets and the sized table hold both entries, and the table was written
        Assert.True(result.Succeeded);
        Assert.Contains("- **API**: Application Programming Interface", result.Jobs[0].Markdown);
        Assert.Contains("- **YAML**: YAML Ain't Markup Language", result.Jobs[0].Markdown);
        var written = File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "table.md"));
        Assert.Contains("| API | Application Programming Interface |", written);
        Assert.Contains($"| :{new string('-', 25)} | :{new string('-', 75)} |", written);
    }

    /// <summary>Test that conflicting definitions across input files fail the job and are reported.</summary>
    [Fact]
    public void DictionarySubsystem_Pipeline_ConflictingFiles_ReportsConflict()
    {
        // Arrange: two files defining the same term differently
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("b.yaml"), "API: Advanced Peripheral Interface\n");
        var job = TableJob.Create(null, ["a.yaml", "b.yaml"], null, tmpDir.DirectoryPath, []);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: no Markdown, and the conflict names the term
        var jobResult = Assert.Single(result.Jobs);
        Assert.Null(jobResult.Markdown);
        Assert.Contains(jobResult.Errors, error => error.Contains("'API'"));
    }

    /// <summary>
    ///     Test that every table job of a configuration file generates its own output against the file's folder, and
    ///     a failing job does not stop the others.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_Pipeline_ConfigJobs_GeneratesEachOutputAndReportsFailures()
    {
        // Arrange: three jobs, the second of which matches nothing
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "c.yaml")), "Gamma: Third\n");
        var config = LoadConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: out/a.md\n  - input: none*.yaml\n    output: out/b.md\n" +
            "  - input: c.yaml\n    output: out/c.md\n    format: table\n");

        // Act: generate the jobs
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), FileAccessOptions.Any, config.FilePath);

        // Assert: the first and third outputs were written; the second job failed with its label
        Assert.Contains("- **Alpha**: First", File.ReadAllText(Path.Combine(config.BaseDirectory, "out", "a.md")));
        Assert.Contains("| Gamma | Third |", File.ReadAllText(Path.Combine(config.BaseDirectory, "out", "c.md")));
        Assert.StartsWith("table job 2 ('out/b.md'): ", Assert.Single(result.Jobs[1].Errors));
        Assert.Equal(["1 of 3 table jobs failed."], result.Errors);
    }

    /// <summary>
    ///     Test that a configuration-file job reading outside the allowed roots is denied with the path as written,
    ///     while the other job runs.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_ConfigJobOutsideRoots_DeniedAsWrittenAndOtherJobsRun()
    {
        // Arrange: the first job reads next to the config folder, which is the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = LoadConfig(tmpDir,
            "tables:\n  - input: ../shared/terms.yaml\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");
        var fileAccess = FileAccessOptions.Roots([config.BaseDirectory]);

        // Act: generate the jobs
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess, config.FilePath);

        // Assert: the first job is denied naming the written path only; the second job wrote its output
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.StartsWith(
            "table job 1 ('a.md'): file-access-denied: The file '../shared/terms.yaml' was denied by the " +
            "file-access policy 'roots'.",
            error);
        Assert.DoesNotContain(tmpDir.DirectoryPath, error);
        Assert.False(File.Exists(Path.Combine(config.BaseDirectory, "a.md")));
        Assert.Contains("- **Beta**: Second", File.ReadAllText(Path.Combine(config.BaseDirectory, "b.md")));
    }

    /// <summary>
    ///     Test that a command-line job relocated by the configuration root key is judged like configuration content,
    ///     naming the path as written.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_ConfigRootRelocatedJob_DeniedOutsideRoots()
    {
        // Arrange: the root key names a folder outside the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "secret.yaml")), "Secret: Hidden\n");
        var config = LoadConfig(tmpDir, "root: ../other\n");
        var job = TableJob.Create(
            null, ["secret.yaml"], "out.md", config.RootDirectory!, [], config.RootText, baseIsConfigRoot: true);
        var fileAccess = FileAccessOptions.Roots([config.BaseDirectory]);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], fileAccess, config.FilePath);

        // Assert: denied, naming no host path, and nothing written
        var error = Assert.Single(Assert.Single(result.Jobs).Errors);
        Assert.StartsWith("file-access-denied:", error);
        Assert.DoesNotContain(tmpDir.DirectoryPath, error);
        Assert.False(File.Exists(tmpDir.GetFilePath(Path.Combine("other", "out.md"))));
    }
}
