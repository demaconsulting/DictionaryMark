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
///     Unit tests for the DictionaryGenerator class, calling <see cref="DictionaryGenerator.Generate"/> directly.
/// </summary>
[Collection("Sequential")]
public class DictionaryGeneratorTests
{
    /// <summary>The hint the generator adds to every file-access-denied error.</summary>
    private const string DeniedHint = "Allow the file in the file-access policy, or reference a file it allows.";

    /// <summary>Creates a command-line job (no index, no label) with the given layer.</summary>
    /// <param name="inputs">The input patterns.</param>
    /// <param name="output">The output path, or null.</param>
    /// <param name="baseDirectory">The base directory.</param>
    /// <param name="layer">The formatting layer, or null.</param>
    /// <returns>The job.</returns>
    private static TableJob CommandLineJob(
        string[] inputs,
        string? output,
        string baseDirectory,
        FormattingSettings? layer = null) =>
        TableJob.Create(null, inputs, output, baseDirectory, [layer]);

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

    /// <summary>Test that generating no jobs reports an error and no job results.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_NoJobs_ReportsError()
    {
        // Act: generate nothing
        var result = DictionaryGenerator.Generate([], FileAccessOptions.Any);

        // Assert: the run failed with the no-inputs error
        Assert.False(result.Succeeded);
        Assert.Empty(result.Jobs);
        Assert.Equal(["No input files found matching the specified patterns."], result.Errors);
    }

    /// <summary>
    ///     Test that jobs with judged paths are rejected when no configuration file path gives them a trusted base
    ///     directory.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_JudgedJobsWithoutConfigPath_ThrowsArgumentException()
    {
        // Arrange: configuration-file table jobs, which have judged paths
        using var tmpDir = new TemporaryDirectory();
        var config = LoadConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n");
        var jobs = TableJob.FromConfigFile(config);

        // Act: generate the jobs without the configuration file path
        var ex = Assert.Throws<ArgumentException>(() => DictionaryGenerator.Generate(jobs, FileAccessOptions.Any));

        // Assert: the missing path is named and nothing was written
        Assert.Equal("configFilePath", ex.ParamName);
        Assert.False(File.Exists(tmpDir.GetFilePath(Path.Combine("config", "a.md"))));
    }

    /// <summary>
    ///     Test that a job without an output file loads every file its patterns match and returns the Markdown without
    ///     writing a file.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_NoOutputFile_ReturnsMarkdownOfMatchedFiles()
    {
        // Arrange: two files matched by one glob
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath("b.yaml"), "Beta: Second\n");
        var job = CommandLineJob([Path.Combine(tmpDir.DirectoryPath, "*.yaml")], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: both files' entries are in the Markdown, and nothing but the inputs is on disk
        Assert.True(result.Succeeded);
        var markdown = Assert.Single(result.Jobs).Markdown;
        Assert.Contains("- **Alpha**: First", markdown);
        Assert.Contains("- **Beta**: Second", markdown);
        Assert.Equal(2, Directory.GetFiles(tmpDir.DirectoryPath).Length);
    }

    /// <summary>
    ///     Test that a job's relative input and output resolve against its base directory, and the missing folder of
    ///     the output is created when the file is written.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_RelativePaths_ResolvedAgainstBaseAndFolderCreated()
    {
        // Arrange: a relative input and an output in a folder that does not exist yet
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var job = CommandLineJob(["terms.yaml"], Path.Combine("out", "terms.md"), tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the output was written under the base directory and its Markdown returned too
        Assert.True(result.Succeeded);
        var written = File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "terms.md"));
        Assert.Contains("- **Alpha**: First", written);
        Assert.Equal(written, Assert.Single(result.Jobs).Markdown);
    }

    /// <summary>Test that conflicting definitions fail the job with an error and no Markdown.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConflictingInputs_ReportsErrorWithoutMarkdown()
    {
        // Arrange: two files defining the same term differently
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("b.yaml"), "API: Advanced Peripheral Interface\n");
        var job = CommandLineJob(["a.yaml", "b.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the job failed with a conflict naming the term
        Assert.False(result.Succeeded);
        var jobResult = Assert.Single(result.Jobs);
        Assert.Null(jobResult.Markdown);
        Assert.Contains(jobResult.Errors, error => error.Contains("'API'"));
    }

    /// <summary>Test that a pattern matching no file fails the job, naming the pattern, even when another matches.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_OneMissingPattern_ReportsErrorNamingPattern()
    {
        // Arrange: one input exists and one glob matches nothing
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "Alpha: First\n");
        var job = CommandLineJob(["a.yaml", "none*.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the job failed and generated nothing
        var jobResult = Assert.Single(result.Jobs);
        Assert.Null(jobResult.Markdown);
        Assert.Contains(jobResult.Errors, error => error.Contains("Input pattern 'none*.yaml' matched no files"));
    }

    /// <summary>Test that an invisible entry is omitted from the generated Markdown.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_HiddenEntry_OmittedFromMarkdown()
    {
        // Arrange: a visible entry and an invisible one
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"),
            "Alpha: First\nprime:\n  definition: Hidden\n  pos: verb\n  visible: false\n");
        var job = CommandLineJob(["terms.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: only the visible entry appears
        var markdown = Assert.Single(result.Jobs).Markdown;
        Assert.Contains("Alpha", markdown);
        Assert.DoesNotContain("prime", markdown);
    }

    /// <summary>Test that a deprecated-kind table job generates a deprecated-terms table.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_DeprecatedKind_ReturnsDeprecatedTable()
    {
        // Arrange: a deprecated-terms file and a deprecated table layer
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("retired.yaml"), "whitelist:\n  use: allowlist\n");
        var layer = new FormattingSettings { Format = OutputFormat.Table, Kind = InputKind.Deprecated };
        var job = CommandLineJob(["retired.yaml"], null, tmpDir.DirectoryPath, layer);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the deprecated table has its default headers and the entry
        var markdown = Assert.Single(result.Jobs).Markdown;
        Assert.Contains("| Not used | Use instead |", markdown);
        Assert.Contains("| whitelist | allowlist |", markdown);
    }

    /// <summary>Test that a table job's column widths size its separator row.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ColumnWidths_AppliedToMarkdown()
    {
        // Arrange: a terms table with 25/75 column widths
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var layer = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [25, 75] };
        var job = CommandLineJob(["terms.yaml"], null, tmpDir.DirectoryPath, layer);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the separator row is proportional to the widths
        Assert.Contains($"| :{new string('-', 25)} | :{new string('-', 75)} |", Assert.Single(result.Jobs).Markdown);
    }

    /// <summary>
    ///     Test that each job generates from its own inputs, so a term defined differently in two jobs is no conflict.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_MultipleJobs_EachFromOwnInputs()
    {
        // Arrange: two jobs whose inputs define the same term differently
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "API: First meaning\n");
        File.WriteAllText(tmpDir.GetFilePath("b.yaml"), "API: Second meaning\n");
        var first = CommandLineJob(["a.yaml"], "a.md", tmpDir.DirectoryPath);
        var second = CommandLineJob(["b.yaml"], "b.md", tmpDir.DirectoryPath);

        // Act: generate both jobs
        var result = DictionaryGenerator.Generate([first, second], FileAccessOptions.Any);

        // Assert: both succeeded, each with its own definition
        Assert.True(result.Succeeded);
        Assert.Contains("First meaning", File.ReadAllText(tmpDir.GetFilePath("a.md")));
        Assert.Contains("Second meaning", File.ReadAllText(tmpDir.GetFilePath("b.md")));
    }

    /// <summary>
    ///     Test that a failing configuration-file job does not stop the next one, its errors carry its label without an
    ///     Error: prefix, the run reports how many jobs failed, and each result is passed to the callback in job order.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_OneJobFails_OtherJobsRunAndResultsReported()
    {
        // Arrange: the first job matches nothing; the second is valid
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = LoadConfig(tmpDir,
            "tables:\n  - input: none*.yaml\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");
        var completed = new List<JobResult>();

        // Act: generate the jobs
        var result = DictionaryGenerator.Generate(
            TableJob.FromConfigFile(config), FileAccessOptions.Any, config.FilePath, completed.Add);

        // Assert: the first job failed with its label, the second ran, and the run summarizes the failure
        Assert.Equal(result.Jobs, completed);
        Assert.Equal(["table job 1 ('a.md'): Input pattern 'none*.yaml' matched no files."], completed[0].Errors);
        Assert.True(completed[1].Succeeded);
        Assert.Equal(["1 of 2 table jobs failed."], result.Errors);
        Assert.True(File.Exists(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>
    ///     Test that when configuration-file jobs and a command-line job run together, the failure summary counts only
    ///     the configuration-file jobs, both in the failed count and in the total.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_MixedJobKinds_SummaryCountsOnlyTableJobs()
    {
        // Arrange: two configuration-file jobs (the first fails) and a failing command-line job
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = LoadConfig(tmpDir,
            "tables:\n  - input: none*.yaml\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");
        var commandLine = CommandLineJob(["missing*.yaml"], null, tmpDir.DirectoryPath);
        TableJob[] jobs = [.. TableJob.FromConfigFile(config), commandLine];

        // Act: generate the mixed jobs
        var result = DictionaryGenerator.Generate(jobs, FileAccessOptions.Any, config.FilePath);

        // Assert: the command-line job failed too, but the summary counts one of the two configuration-file jobs
        Assert.False(result.Jobs[2].Succeeded);
        Assert.Equal(["1 of 2 table jobs failed."], result.Errors);
    }

    /// <summary>
    ///     Test that a configuration-file input outside the allowed roots is denied by the policy, with a message that
    ///     names the path as written and the hint, and no host path.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigInputOutsideRoots_DeniedNamingWrittenPath()
    {
        // Arrange: the input lies next to the config folder, which is the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "Alpha: First\n");
        var config = LoadConfig(tmpDir, "tables:\n  - input: ../shared/terms.yaml\n    output: out.md\n");
        var fileAccess = FileAccessOptions.Roots([config.BaseDirectory]);

        // Act: generate the job
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess, config.FilePath);

        // Assert: denied as written, with the hint, and nothing written
        var error = Assert.Single(Assert.Single(result.Jobs).Errors);
        Assert.StartsWith(
            "table job 1 ('out.md'): file-access-denied: The file '../shared/terms.yaml' was denied by the " +
            "file-access policy 'roots'.",
            error);
        Assert.Contains(DeniedHint, error);
        Assert.DoesNotContain(tmpDir.DirectoryPath, error);
        Assert.False(File.Exists(Path.Combine(config.BaseDirectory, "out.md")));
    }

    /// <summary>Test that a configuration-file output outside the allowed roots is denied before any folder is created.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigOutputOutsideRoots_DeniedBeforeFolderCreated()
    {
        // Arrange: the output folder lies outside the config folder, which is the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        var config = LoadConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: ../out/table.md\n");
        var fileAccess = FileAccessOptions.Roots([config.BaseDirectory]);

        // Act: generate the job
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess, config.FilePath);

        // Assert: denied, and not even the output folder was created
        Assert.StartsWith("table job 1 ('../out/table.md'): file-access-denied:", Assert.Single(Assert.Single(result.Jobs).Errors));
        Assert.False(Directory.Exists(Path.Combine(tmpDir.DirectoryPath, "out")));
    }

    /// <summary>
    ///     Test that a configuration-file pattern naming a network share is refused before any folder is listed, while
    ///     the other job still runs.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkPattern_RefusedBeforeListing()
    {
        // Arrange: on every platform a leading "//" is a network path to the resolver's text rules
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = LoadConfig(tmpDir,
            "tables:\n  - input: \"//dictionarymark-test.invalid/share/*.yaml\"\n    output: a.md\n" +
            "  - input: b.yaml\n    output: b.md\n");

        // Act: generate the jobs under the default policy
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), FileAccessOptions.Any, config.FilePath);

        // Assert: refused by the never list (not "matched no files"); the other job ran
        Assert.Equal(
            ["table job 1 ('a.md'): Failed to resolve input pattern '//dictionarymark-test.invalid/share/*.yaml': " +
             "The path '//dictionarymark-test.invalid/share/*.yaml' is not allowed: network paths are not permitted."],
            result.Jobs[0].Errors);
        Assert.True(result.Jobs[1].Succeeded);
    }

    /// <summary>
    ///     Test that a relative command-line input that the configuration root key moves outside the allowed roots is
    ///     denied, while the same job under the tool's own base directory is never judged.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedInputOutsideRoots_Denied()
    {
        // Arrange: a config whose root key names a folder outside the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "secret.yaml")), "Secret: Hidden\n");
        var config = LoadConfig(tmpDir, "root: ../other\n");
        var fileAccess = FileAccessOptions.Roots([config.BaseDirectory]);
        var relocated = TableJob.Create(
            null, ["secret.yaml"], null, config.RootDirectory!, [], config.RootText, baseIsConfigRoot: true);
        var trusted = TableJob.Create(null, ["secret.yaml"], null, config.RootDirectory!, []);

        // Act: generate each job
        var relocatedResult = DictionaryGenerator.Generate([relocated], fileAccess, config.FilePath);
        var trustedResult = DictionaryGenerator.Generate([trusted], fileAccess, config.FilePath);

        // Assert: the relocated path is denied and not read; the trusted one is read
        var error = Assert.Single(Assert.Single(relocatedResult.Jobs).Errors);
        Assert.StartsWith("file-access-denied:", error);
        Assert.DoesNotContain("Hidden", error);
        Assert.Contains("- **Secret**: Hidden", Assert.Single(trustedResult.Jobs).Markdown);
    }
}
