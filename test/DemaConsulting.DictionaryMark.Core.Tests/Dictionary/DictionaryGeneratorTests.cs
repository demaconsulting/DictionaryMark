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

    /// <summary>
    ///     Asserts that a problem is the only error of a failed job and that the job's error strings are derived from
    ///     its problems.
    /// </summary>
    /// <param name="job">The failed job.</param>
    /// <returns>The problem.</returns>
    private static GenerationProblem OnlyProblemOf(JobResult job)
    {
        var problem = Assert.Single(job.Problems);
        Assert.Equal(ProblemSeverity.Error, problem.Severity);
        Assert.Equal([problem.Message], job.Errors);
        Assert.Null(job.Markdown);
        return problem;
    }

    /// <summary>
    ///     Test that the run reports no input files as a structured problem with the code <c>no-input-files</c>, and
    ///     that its error string is the problem's message.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_NoJobs_ReportsNoInputFilesProblem()
    {
        // Act: generate nothing
        var result = DictionaryGenerator.Generate([], FileAccessOptions.Any);

        // Assert: one run-level error problem without a file, line or term, whose message is the error string
        var problem = Assert.Single(result.Problems);
        Assert.Equal(GenerationProblemCodes.NoInputFiles, problem.Code);
        Assert.Equal(ProblemSeverity.Error, problem.Severity);
        Assert.Equal([problem.Message], result.Errors);
        Assert.Empty(problem.Files);
        Assert.Null(problem.File);
        Assert.Null(problem.Line);
        Assert.Null(problem.Column);
        Assert.Null(problem.Term);
    }

    /// <summary>
    ///     Test that a missing literal file is <c>input-not-found</c> and names the file, and that a glob that matches
    ///     nothing is <c>input-not-found</c> without a file.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_MissingInput_ReportsInputNotFoundProblem()
    {
        // Arrange: a literal file that does not exist, and a glob that matches nothing
        using var tmpDir = new TemporaryDirectory();
        var literal = CommandLineJob(["missing.yaml"], null, tmpDir.DirectoryPath);
        var glob = CommandLineJob(["none*.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate both jobs
        var result = DictionaryGenerator.Generate([literal, glob], FileAccessOptions.Any);

        // Assert: both are input-not-found; only the literal names its file
        var literalProblem = OnlyProblemOf(result.Jobs[0]);
        Assert.Equal(GenerationProblemCodes.InputNotFound, literalProblem.Code);
        Assert.Equal(tmpDir.GetFilePath("missing.yaml"), literalProblem.File);
        var globProblem = OnlyProblemOf(result.Jobs[1]);
        Assert.Equal(GenerationProblemCodes.InputNotFound, globProblem.Code);
        Assert.Null(globProblem.File);
    }

    /// <summary>
    ///     Test that a configuration-file literal input that the resolver does not find is <c>input-not-found</c>, naming
    ///     the file as written.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigLiteralMissing_ReportsInputNotFoundNamingWrittenPath()
    {
        // Arrange: a configuration-file job whose literal input does not exist
        using var tmpDir = new TemporaryDirectory();
        var config = LoadConfig(tmpDir, "tables:\n  - input: missing.yaml\n    output: out.md\n");

        // Act: generate the job
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), FileAccessOptions.Any, config.FilePath);

        // Assert: the problem names the input as written, never its full path
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.InputNotFound, problem.Code);
        Assert.Equal("missing.yaml", problem.File);
        Assert.DoesNotContain(tmpDir.DirectoryPath, problem.Message);
    }

    /// <summary>Test that an input pattern naming an undefined variable is <c>invalid-input-pattern</c>.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_UndefinedVariableInInput_ReportsInvalidInputPatternProblem()
    {
        // Arrange: an input pattern that names an environment variable that is not defined
        using var tmpDir = new TemporaryDirectory();
        var job = CommandLineJob(["${DICTIONARYMARK_TEST_UNDEFINED_VARIABLE}/a.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the pattern is invalid and no file is named
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.InvalidInputPattern, problem.Code);
        Assert.Contains("DICTIONARYMARK_TEST_UNDEFINED_VARIABLE", problem.Message);
        Assert.Null(problem.File);
    }

    /// <summary>Test that a refused network pattern is <c>invalid-input-pattern</c>, naming the pattern as written.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkPattern_ReportsInvalidInputPatternProblem()
    {
        // Arrange: a configuration-file pattern that names a network share
        using var tmpDir = new TemporaryDirectory();
        var config = LoadConfig(tmpDir,
            "tables:\n  - input: \"//dictionarymark-test.invalid/share/*.yaml\"\n    output: a.md\n");

        // Act: generate the job
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), FileAccessOptions.Any, config.FilePath);

        // Assert: refused as an invalid pattern, which is shown as written
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.InvalidInputPattern, problem.Code);
        Assert.Equal("//dictionarymark-test.invalid/share/*.yaml", problem.File);
    }

    /// <summary>
    ///     Test that a policy denial is <c>file-access-denied</c> and names the file as written, and that the problem of
    ///     a table job has the job label in its message.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigInputOutsideRoots_ReportsFileAccessDeniedProblem()
    {
        // Arrange: the input lies next to the config folder, which is the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "Alpha: First\n");
        var config = LoadConfig(tmpDir, "tables:\n  - input: ../shared/terms.yaml\n    output: out.md\n");
        var fileAccess = FileAccessOptions.Roots([config.BaseDirectory]);

        // Act: generate the job
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess, config.FilePath);

        // Assert: denied, naming the file as written
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.FileAccessDenied, problem.Code);
        Assert.Equal("../shared/terms.yaml", problem.File);
        Assert.StartsWith("table job 1 ('out.md'): file-access-denied:", problem.Message);
    }

    /// <summary>Test that a denied output is <c>file-access-denied</c>, naming the output as written.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigOutputOutsideRoots_ReportsFileAccessDeniedProblem()
    {
        // Arrange: the output lies outside the config folder, which is the only allowed root
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        var config = LoadConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: ../out/table.md\n");
        var fileAccess = FileAccessOptions.Roots([config.BaseDirectory]);

        // Act: generate the job
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess, config.FilePath);

        // Assert: denied, naming the output as written
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.FileAccessDenied, problem.Code);
        Assert.Equal("../out/table.md", problem.File);
    }

    /// <summary>Test that an input the resolver cannot read as a regular file is <c>read-failed</c>.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigInputIsDirectory_ReportsReadFailedProblem()
    {
        // Arrange: a configuration-file input that names a folder
        using var tmpDir = new TemporaryDirectory();
        Directory.CreateDirectory(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")));
        var config = LoadConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: out.md\n");

        // Act: generate the job
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), FileAccessOptions.Any, config.FilePath);

        // Assert: a read failure that names the file as written
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.ReadFailed, problem.Code);
        Assert.Equal("terms.yaml", problem.File);
    }

    /// <summary>
    ///     Test that malformed YAML is <c>invalid-yaml</c> with the one-based line and column of the parser's error.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_MalformedYaml_ReportsInvalidYamlProblemWithLocation()
    {
        // Arrange: a mapping value that is not allowed here, on the second line at the fourth column
        using var tmpDir = new TemporaryDirectory();
        var file = tmpDir.GetFilePath("a.yaml");
        File.WriteAllText(file, "a: b\n  c: d\n");
        var job = CommandLineJob(["a.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the problem names the file and the position
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.InvalidYaml, problem.Code);
        Assert.Equal(file, problem.File);
        Assert.Equal(2, problem.Line);
        Assert.Equal(4, problem.Column);
        Assert.Null(problem.Term);
        Assert.StartsWith($"Invalid YAML in file '{file}': ", problem.Message);
    }

    /// <summary>
    ///     Test that valid YAML that is not a valid dictionary is <c>invalid-content</c>, naming the file but giving no
    ///     position.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_InvalidEntry_ReportsInvalidContentProblem()
    {
        // Arrange: an entry with an unknown key, and a file whose root is a list
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("entry.yaml"), "API:\n  definition: Application\n  bogus: 1\n");
        File.WriteAllText(tmpDir.GetFilePath("list.yaml"), "- API\n");
        var entry = CommandLineJob(["entry.yaml"], null, tmpDir.DirectoryPath);
        var list = CommandLineJob(["list.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate both jobs
        var result = DictionaryGenerator.Generate([entry, list], FileAccessOptions.Any);

        // Assert: both are invalid content and name their file, without a position; only the entry names its term
        var entryProblem = OnlyProblemOf(result.Jobs[0]);
        Assert.Equal(GenerationProblemCodes.InvalidContent, entryProblem.Code);
        Assert.Equal(tmpDir.GetFilePath("entry.yaml"), entryProblem.File);
        Assert.Equal("API", entryProblem.Term);
        Assert.Contains("'API'", entryProblem.Message);
        Assert.Null(entryProblem.Line);
        var listProblem = OnlyProblemOf(result.Jobs[1]);
        Assert.Equal(GenerationProblemCodes.InvalidContent, listProblem.Code);
        Assert.Equal(tmpDir.GetFilePath("list.yaml"), listProblem.File);
        Assert.Null(listProblem.Term);
    }

    /// <summary>
    ///     Test that a deprecated entry that is not valid, and a repeated term, carry their term in the problem.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_InvalidDeprecatedEntryAndRepeatedTerm_ReportsTermOfProblem()
    {
        // Arrange: a deprecated entry without 'use', and an approved file that repeats a term
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("old.yaml"), "whitelist: { where: Product A }\n");
        File.WriteAllText(tmpDir.GetFilePath("dup.yaml"), "API: One\napi: Two\n");
        var deprecated = TableJob.Create(
            null, ["old.yaml"], null, tmpDir.DirectoryPath, [new FormattingSettings { Kind = InputKind.Deprecated }]);
        var repeated = CommandLineJob(["dup.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate both jobs
        var result = DictionaryGenerator.Generate([deprecated, repeated], FileAccessOptions.Any);

        // Assert: each problem is invalid content that names its term
        var oldProblem = OnlyProblemOf(result.Jobs[0]);
        Assert.Equal(GenerationProblemCodes.InvalidContent, oldProblem.Code);
        Assert.Equal("whitelist", oldProblem.Term);
        var dupProblem = OnlyProblemOf(result.Jobs[1]);
        Assert.Equal(GenerationProblemCodes.InvalidContent, dupProblem.Code);
        Assert.Equal("api", dupProblem.Term);
    }

    /// <summary>
    ///     Test that a warning about two spellings of one input is kept, next to the error, when a later pattern of the
    ///     job fails, for each kind of failure of resolution, for a trusted job and for a configuration-table job.
    /// </summary>
    [Theory]
    [InlineData("missing.yaml", GenerationProblemCodes.InputNotFound)]
    [InlineData("none*.yaml", GenerationProblemCodes.InputNotFound)]
    [InlineData("${DICTIONARYMARK_TEST_UNDEFINED_VARIABLE}/a.yaml", GenerationProblemCodes.InvalidInputPattern)]
    public void DictionaryGenerator_Generate_SpellingsOfOneInputThenFailingPattern_CaseInsensitiveFileSystem_KeepsWarning(
        string failing, string code)
    {
        // Arrange: one file named by two spellings, then a pattern that fails; as a trusted job and as a table job
        using var tmpDir = new TemporaryDirectory();
        FileTestSupport.SkipUnlessCaseInsensitive(tmpDir.DirectoryPath);
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "Terms.yaml")), "API: Application Programming Interface\n");
        var configPath = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(
            configPath, $"tables:\n  - input: [Terms.yaml, TERMS.YAML, \"{failing}\"]\n    output: out.md\n");
        var config = ConfigFile.Load(configPath, allowEnvironmentVariables: true);
        var commandLine = CommandLineJob(["Terms.yaml", "TERMS.YAML", failing], null, config.BaseDirectory);
        TableJob[] jobs = [commandLine, .. TableJob.FromConfigFile(config)];

        // Act: generate the jobs
        var result = DictionaryGenerator.Generate(jobs, FileAccessOptions.Any, config.FilePath);

        // Assert: each job has the warning before the error, and only the error is in Errors; a trusted job whose
        // pattern names an undefined variable fails while the patterns are classified, before any file is resolved, so
        // it has found no merge yet
        var variable = failing.StartsWith("${", StringComparison.Ordinal);
        foreach (var job in result.Jobs)
        {
            Assert.Null(job.Markdown);
            var warns = !(variable && job == result.Jobs[0]);
            Assert.Equal(
                warns ? [GenerationProblemCodes.DuplicateInput, code] : [code],
                job.Problems.Select(problem => problem.Code));
            Assert.Equal([job.Problems[^1].Message], job.Errors);
        }

        if (!variable)
        {
            Assert.Equal(
                [Path.Combine(config.BaseDirectory, "Terms.yaml"), Path.Combine(config.BaseDirectory, "TERMS.YAML")],
                result.Jobs[0].Problems[0].Files);
        }

        Assert.Equal(ProblemSeverity.Warning, result.Jobs[1].Problems[0].Severity);
        Assert.Equal(["Terms.yaml", "TERMS.YAML"], result.Jobs[1].Problems[0].Files);
    }

    /// <summary>
    ///     Test that a conflict between two files is <c>conflict</c>, lists both files and names the term, and that the
    ///     files of a configuration-file job are shown as written.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConflictingInputs_ReportsConflictProblemListingBothFiles()
    {
        // Arrange: a command-line job and a configuration-file job over two files that define a term differently
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "API: Advanced Peripheral Interface\n");
        var config = LoadConfig(tmpDir, "tables:\n  - input: [a.yaml, b.yaml]\n    output: out.md\n");
        var commandLine = CommandLineJob(["a.yaml", "b.yaml"], null, config.BaseDirectory);
        TableJob[] jobs = [commandLine, .. TableJob.FromConfigFile(config)];

        // Act: generate the jobs
        var result = DictionaryGenerator.Generate(jobs, FileAccessOptions.Any, config.FilePath);

        // Assert: the command-line job lists full paths, the table job lists the paths as written
        var trusted = OnlyProblemOf(result.Jobs[0]);
        Assert.Equal(GenerationProblemCodes.Conflict, trusted.Code);
        Assert.Equal("API", trusted.Term);
        Assert.Equal(
            [Path.Combine(config.BaseDirectory, "a.yaml"), Path.Combine(config.BaseDirectory, "b.yaml")], trusted.Files);
        var judged = OnlyProblemOf(result.Jobs[1]);
        Assert.Equal(GenerationProblemCodes.Conflict, judged.Code);
        Assert.Equal(["a.yaml", "b.yaml"], judged.Files);
        Assert.Equal("a.yaml", judged.File);
        Assert.DoesNotContain(tmpDir.DirectoryPath, judged.Message);
    }

    /// <summary>Test that an output path naming an undefined variable is <c>invalid-output-path</c>.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_UndefinedVariableInOutput_ReportsInvalidOutputPathProblem()
    {
        // Arrange: a valid input and an output path that names an environment variable that is not defined
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "Alpha: First\n");
        var job = CommandLineJob(["a.yaml"], "${DICTIONARYMARK_TEST_UNDEFINED_VARIABLE}/out.md", tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the output path is invalid
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.InvalidOutputPath, problem.Code);
        Assert.Contains("DICTIONARYMARK_TEST_UNDEFINED_VARIABLE", problem.Message);
    }

    /// <summary>Test that an output file that cannot be written is <c>write-failed</c>, naming the output.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_OutputParentIsFile_ReportsWriteFailedProblem()
    {
        // Arrange: a valid input and an output whose parent folder is a file
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("a.yaml"), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath("blocker"), "not a folder");
        var job = CommandLineJob(["a.yaml"], Path.Combine("blocker", "out.md"), tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the write failed and the output is named as written
        var problem = OnlyProblemOf(Assert.Single(result.Jobs));
        Assert.Equal(GenerationProblemCodes.WriteFailed, problem.Code);
        Assert.Equal(Path.Combine("blocker", "out.md"), problem.File);
    }

    /// <summary>
    ///     Test that the failure summary of table jobs is a problem of the run, <c>table-jobs-failed</c>, that the
    ///     problems of the failed job are not repeated in it, and that the strings are derived from the problems.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_TableJobFails_ReportsTableJobsFailedProblemOfTheRun()
    {
        // Arrange: the first of two table jobs matches nothing
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = LoadConfig(tmpDir,
            "tables:\n  - input: none*.yaml\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");

        // Act: generate the jobs
        var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), FileAccessOptions.Any, config.FilePath);

        // Assert: the run has the summary alone; the job has its own problem; the second job has none
        var summary = Assert.Single(result.Problems);
        Assert.Equal(GenerationProblemCodes.TableJobsFailed, summary.Code);
        Assert.Equal(ProblemSeverity.Error, summary.Severity);
        Assert.Equal(["1 of 2 table jobs failed."], result.Errors);
        Assert.Equal(GenerationProblemCodes.InputNotFound, OnlyProblemOf(result.Jobs[0]).Code);
        Assert.Empty(result.Jobs[1].Problems);
    }

    /// <summary>
    ///     Test that two input files that differ only in letter case are both read on a file system that keeps letter
    ///     case, and that a term they define differently is a conflict that lists both files.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_CaseDistinctInputs_CaseSensitiveFileSystem_ReadsBothFiles()
    {
        // Arrange: Terms.yaml and terms.yaml define different terms, and an input glob matches both
        using var tmpDir = new TemporaryDirectory();
        FileTestSupport.SkipUnlessCaseSensitive(tmpDir.DirectoryPath);
        File.WriteAllText(tmpDir.GetFilePath("Terms.yaml"), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "CLI: Command-Line Interface\n");
        var job = CommandLineJob(["*.yaml"], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the terms of both files are in the Markdown and nothing was dropped
        Assert.True(result.Succeeded);
        var jobResult = Assert.Single(result.Jobs);
        Assert.Contains("- **API**: Application Programming Interface", jobResult.Markdown);
        Assert.Contains("- **CLI**: Command-Line Interface", jobResult.Markdown);
        Assert.Empty(jobResult.Problems);
    }

    /// <summary>
    ///     Test that a term defined differently in two files that differ only in letter case is a conflict that names
    ///     each file as written, for a trusted job and for a configuration-file job, on a file system that keeps letter
    ///     case.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_CaseDistinctInputsConflict_CaseSensitiveFileSystem_NamesBothFiles()
    {
        // Arrange: the two files define the same term differently; one job is trusted and one is a table job
        using var tmpDir = new TemporaryDirectory();
        FileTestSupport.SkipUnlessCaseSensitive(tmpDir.DirectoryPath);
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "Terms.yaml")), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Advanced Peripheral Interface\n");
        var config = LoadConfig(tmpDir, "tables:\n  - input: \"*s.yaml\"\n    output: out.md\n");
        var commandLine = CommandLineJob(["*s.yaml"], null, config.BaseDirectory);
        TableJob[] jobs = [commandLine, .. TableJob.FromConfigFile(config)];

        // Act: generate the jobs
        var result = DictionaryGenerator.Generate(jobs, FileAccessOptions.Any, config.FilePath);

        // Assert: each conflict lists both files, with the text of its own file in the message
        var trusted = OnlyProblemOf(result.Jobs[0]);
        Assert.Equal(GenerationProblemCodes.Conflict, trusted.Code);
        Assert.Equal(
            [Path.Combine(config.BaseDirectory, "Terms.yaml"), Path.Combine(config.BaseDirectory, "terms.yaml")], trusted.Files);
        var judged = OnlyProblemOf(result.Jobs[1]);
        Assert.Equal(["Terms.yaml", "terms.yaml"], judged.Files);
        Assert.EndsWith("between Terms.yaml and terms.yaml.", judged.Message);
    }

    /// <summary>
    ///     Test that two spellings of one input file are read once on a file system that ignores letter case, and that
    ///     the merge is a warning that does not fail the job.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_SpellingsOfOneInput_CaseInsensitiveFileSystem_ReadsOnceAndWarns()
    {
        // Arrange: one file named by two spellings
        using var tmpDir = new TemporaryDirectory();
        FileTestSupport.SkipUnlessCaseInsensitive(tmpDir.DirectoryPath);
        var file = tmpDir.GetFilePath("Terms.yaml");
        File.WriteAllText(file, "API: Application Programming Interface\n");
        var job = CommandLineJob(["Terms.yaml", "TERMS.YAML"], null, tmpDir.DirectoryPath);

        // Act: generate the job
        var result = DictionaryGenerator.Generate([job], FileAccessOptions.Any);

        // Assert: the job succeeded and read the file once, and the merge is reported as a warning, not an error
        Assert.True(result.Succeeded);
        var jobResult = Assert.Single(result.Jobs);
        Assert.Equal(1, jobResult.Markdown!.Split("- **API**").Length - 1);
        Assert.Empty(jobResult.Errors);
        var warning = Assert.Single(jobResult.Problems);
        Assert.Equal(GenerationProblemCodes.DuplicateInput, warning.Code);
        Assert.Equal(ProblemSeverity.Warning, warning.Severity);
        Assert.Equal([file, tmpDir.GetFilePath("TERMS.YAML")], warning.Files);
    }
}
