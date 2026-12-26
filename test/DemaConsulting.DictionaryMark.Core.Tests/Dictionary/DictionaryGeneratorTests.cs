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

using System.Text;
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Core.Tests.TestSupport;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Core.Tests.Dictionary;

/// <summary>
///     Unit tests for the DictionaryGenerator class.
/// </summary>
/// <remarks>
///     The tests drive the generator through the library's own job types (<see cref="TableJob"/>,
///     <see cref="ConfigFile"/>) and observe the <see cref="GenerationResult"/>, the files written, and the error text
///     of <see cref="GenerationError.ToString"/>.
/// </remarks>
[Collection("Sequential")]
public class DictionaryGeneratorTests
{
    /// <summary>
    ///     Test that generating with no jobs reports an error.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_NoInputPatterns_ReportsError()
    {
        // Act: run an empty job list
        var (_, err, exitCode) = Capture(DictionaryGenerator.Generate([], TestScopes.Any));

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("No input files found", err);
    }

    /// <summary>
    ///     Test that a job without an output file returns its Markdown to the caller.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_SingleYamlFile_ReturnsMarkdown()
    {
        // Arrange: create a temporary YAML file with one entry
        using var tmpDir = new TestDirectory();
        var tmpFile = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(tmpFile, "API: Application Programming Interface\n");

        // Act
        var result = DictionaryGenerator.Generate([TableJob.ForInputs([tmpFile], tmpDir.DirectoryPath)], TestScopes.Any);

        // Assert: the Markdown is returned and no file is written
        Assert.True(result.Succeeded);
        Assert.Contains("API", result.Jobs[0].Markdown);
        Assert.False(result.Jobs[0].OutputWritten);
    }

    /// <summary>
    ///     Test that conflicting entries reports an error.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConflictingEntries_ReportsError()
    {
        // Arrange: two YAML files defining the same term with different definitions
        using var tmpDir = new TestDirectory();
        var tmpFile1 = tmpDir.GetFilePath("first.yaml");
        var tmpFile2 = tmpDir.GetFilePath("second.yaml");
        File.WriteAllText(tmpFile1, "API: Application Programming Interface\n");
        File.WriteAllText(tmpFile2, "API: Advanced Peripheral Interface\n");

        // Act
        var result = DictionaryGenerator.Generate([TableJob.ForInputs([tmpFile1, tmpFile2], tmpDir.DirectoryPath)], TestScopes.Any);
        var (_, err, exitCode) = Capture(result);

        // Assert: the conflict is reported as data, naming both files
        Assert.Equal(1, exitCode);
        Assert.Equal(GenerationErrorKind.Conflict, Assert.Single(result.AllErrors).Kind);
        Assert.Contains("Conflict: term 'API' differs in definition between", err);
        Assert.Contains(tmpFile1, err);
        Assert.Contains(tmpFile2, err);
    }

    /// <summary>
    ///     Test that generating with an output file writes the formatted output to that file.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_OutputFile_WritesToFile()
    {
        // Arrange: create a temporary YAML file and specify a temporary output file path
        using var tmpDir = new TestDirectory();
        var tmpInputFile = tmpDir.GetFilePath("input.yaml");
        var tmpOutputFile = tmpDir.GetFilePath("output.md");
        File.WriteAllText(tmpInputFile, "API: Application Programming Interface\n");

        // Act: generate with an output file configured
        var result = DictionaryGenerator.Generate(
            [TableJob.ForInputs([tmpInputFile], tmpDir.DirectoryPath, outputFile: tmpOutputFile)],
            TestScopes.Any);

        // Assert: output file exists and contains the expected content; the result reports the write
        Assert.True(File.Exists(tmpOutputFile), "Output file should be created by Generate");
        var fileContent = File.ReadAllText(tmpOutputFile);
        Assert.Contains("API", fileContent);
        Assert.True(result.Succeeded);
        Assert.True(result.Jobs[0].OutputWritten);
        Assert.Equal(fileContent, result.Jobs[0].Markdown);
    }

    /// <summary>Test that Generate rejects null arguments and a null job.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_InvalidArguments_Throw()
    {
        // Arrange
        var job = TableJob.ForInputs(["a.yaml"], Path.GetTempPath());

        // Act / Assert
        Assert.Throws<ArgumentNullException>(() => DictionaryGenerator.Generate(null!, TestScopes.Any));
        Assert.Throws<ArgumentNullException>(() => DictionaryGenerator.Generate([job], null!));
        Assert.Throws<ArgumentException>(() => DictionaryGenerator.Generate([job, null!], TestScopes.Any));
        Assert.Throws<ArgumentNullException>(() => DictionaryGenerator.GenerateJob(null!, TestScopes.Any));
        Assert.Throws<ArgumentNullException>(() => DictionaryGenerator.GenerateJob(job, null!));
    }

    /// <summary>Test that each kind of job failure is reported with its error kind.</summary>
    [Fact]
    public void DictionaryGenerator_GenerateJob_Failures_ReportErrorKinds()
    {
        // Arrange: a valid dictionary, a missing file, an undefined variable, and an output below a file
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(input, "Alpha: First\n");
        var blocker = tmpDir.GetFilePath("blocker");
        File.WriteAllText(blocker, "x");
        Environment.SetEnvironmentVariable("DICTIONARYMARK_GENERATOR_UNDEFINED", null);

        // Act
        var missing = DictionaryGenerator.GenerateJob(
            TableJob.ForInputs([tmpDir.GetFilePath("missing.yaml")], tmpDir.DirectoryPath), TestScopes.Any);
        var undefined = DictionaryGenerator.GenerateJob(
            TableJob.ForInputs(["${DICTIONARYMARK_GENERATOR_UNDEFINED}/a.yaml"], tmpDir.DirectoryPath), TestScopes.Any);
        var unwritable = DictionaryGenerator.GenerateJob(
            TableJob.ForInputs([input], tmpDir.DirectoryPath, outputFile: Path.Combine(blocker, "out.md")), TestScopes.Any);

        // Assert: one error each, with its kind; no Markdown for a failed job
        Assert.Equal(GenerationErrorKind.InputNotFound, Assert.Single(missing.Errors).Kind);
        Assert.Equal(GenerationErrorKind.InvalidPattern, Assert.Single(undefined.Errors).Kind);
        Assert.StartsWith("Environment variable 'DICTIONARYMARK_GENERATOR_UNDEFINED'", undefined.Errors[0].Message);
        Assert.Equal(GenerationErrorKind.OutputFailed, Assert.Single(unwritable.Errors).Kind);
        Assert.Null(unwritable.Markdown);
        Assert.False(unwritable.OutputWritten);
        Assert.All([missing, undefined, unwritable], result => Assert.False(result.Succeeded));
    }

    /// <summary>Test that a run of trusted jobs has no run-level summary when one of them fails.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_TrustedJobFails_NoSummary()
    {
        // Arrange: a job without an index that fails
        using var tmpDir = new TestDirectory();
        var job = TableJob.ForInputs([tmpDir.GetFilePath("missing.yaml")], tmpDir.DirectoryPath);

        // Act
        var result = DictionaryGenerator.Generate([job], TestScopes.Any);

        // Assert: the job error only, without a label
        Assert.Empty(result.Errors);
        var error = Assert.Single(result.AllErrors);
        Assert.Null(error.JobLabel);
        Assert.StartsWith("Error: Input file '", error.ToString());
    }

    /// <summary>Test that an error of a labeled job is written with its label, and the message has no prefix.</summary>
    [Fact]
    public void GenerationError_ToString_LabeledJob_PrefixesErrorAndLabel()
    {
        // Arrange: a configuration-table job that fails
        using var tmpDir = new TestDirectory();
        var job = TableJob.Create(3, ["none*.yaml"], "out.md", tmpDir.DirectoryPath, []);

        // Act
        var error = Assert.Single(DictionaryGenerator.GenerateJob(job, TestScopes.Any).Errors);

        // Assert
        Assert.Equal("table job 3 ('out.md')", error.JobLabel);
        Assert.Equal("Input pattern 'none*.yaml' matched no files.", error.Message);
        Assert.Equal("Error: table job 3 ('out.md'): Input pattern 'none*.yaml' matched no files.", error.ToString());
    }

    /// <summary>
    ///     Test that a judged job in a contained scope over a local folder reports no reduced guarantees, on the job and
    ///     on the run.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_GenerateJob_ContainedScopeOnLocalFolder_ReportsNoReducedGuarantees()
    {
        // Arrange: a configuration-table job whose input lies under the only allowed (local) folder
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var root = Path.GetFullPath(tmpDir.DirectoryPath);
        var job = TableJob.Create(1, ["terms.yaml"], null, root, []);
        var fileAccess = TestScopes.Block(root) with { AcceptReducedGuarantees = true };

        // Act
        var single = DictionaryGenerator.GenerateJob(job, fileAccess);
        var run = DictionaryGenerator.Generate([job], fileAccess);

        // Assert: the job ran with full guarantees even though the caller accepted reduced ones
        Assert.True(single.Succeeded);
        Assert.False(single.ReducedGuarantees);
        Assert.True(run.Succeeded);
        Assert.False(run.ReducedGuarantees);
    }

    /// <summary>
    ///     Test that a judged job whose allowed folder is on a file system that is not known to be local (Linux's
    ///     <c>/proc</c>) runs when the caller accepts reduced guarantees, and reports them on the job and on the run.
    ///     Linux only.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_GenerateJob_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees()
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self"))
        {
            Assert.Skip("This scenario needs Linux and its /proc file system.");
        }

        // Arrange: a configuration-table job reading /proc/meminfo (a "Key: value" mapping) under the root /proc
        using var tmpDir = new TestDirectory();
        var job = TableJob.Create(1, ["/proc/meminfo"], null, tmpDir.DirectoryPath, []);
        var fileAccess = TestScopes.Within("/proc") with { AcceptReducedGuarantees = true };

        // Act
        var single = DictionaryGenerator.GenerateJob(job, fileAccess);
        var run = DictionaryGenerator.Generate([job], fileAccess);

        // Assert: the file was read (not denied) and the reduced guarantees are reported
        Assert.True(single.Succeeded, string.Join(Environment.NewLine, single.Errors));
        Assert.Contains("MemTotal", single.Markdown);
        Assert.True(single.ReducedGuarantees);
        Assert.True(run.Succeeded);
        Assert.True(run.ReducedGuarantees);
    }

    /// <summary>
    ///     Renders a generation result the way a command-line front end shows it: the Markdown of every successful job
    ///     without an output file, every error line (<see cref="GenerationError.ToString"/>) in job order followed by the
    ///     run-level errors, and an exit code of 1 when anything failed.
    /// </summary>
    /// <param name="result">The generation result.</param>
    /// <returns>The Markdown text, the error text and the exit code.</returns>
    private static (string Out, string Err, int ExitCode) Capture(GenerationResult result)
    {
        var output = new StringBuilder();
        var errors = new StringBuilder();
        foreach (var job in result.Jobs)
        {
            foreach (var error in job.Errors)
            {
                errors.AppendLine(error.ToString());
            }

            if (job.Succeeded && job.Job.OutputFile == null)
            {
                output.AppendLine(job.Markdown);
            }
        }

        foreach (var error in result.Errors)
        {
            errors.AppendLine(error.ToString());
        }

        return (output.ToString(), errors.ToString(), result.Succeeded ? 0 : 1);
    }

    /// <summary>
    ///     Runs one trusted job (no index, never judged) whose relative paths are taken from the current directory.
    /// </summary>
    /// <param name="inputs">The input patterns.</param>
    /// <param name="output">The output file, or null to only return the Markdown.</param>
    /// <param name="settings">The formatting settings, or null for the defaults.</param>
    /// <param name="policy">The file-access scope options, or null for <see cref="TestScopes.Any"/>.</param>
    /// <returns>The Markdown text, the error text and the exit code.</returns>
    private static (string Out, string Err, int ExitCode) RunInputs(
        IReadOnlyList<string> inputs,
        string? output = null,
        FormattingSettings? settings = null,
        ScopeOptions? policy = null) =>
        Capture(DictionaryGenerator.Generate(
            [TableJob.ForInputs(inputs, Environment.CurrentDirectory, settings, output)],
            policy ?? TestScopes.Any));

    /// <summary>
    ///     Loads a configuration file and runs one judged job per table. Environment-variable references in the file are
    ///     allowed only under <see cref="TestScopes.Any"/>, as a careful host does.
    /// </summary>
    /// <param name="config">The configuration file.</param>
    /// <param name="policy">The file-access scope options, or null for <see cref="TestScopes.Any"/>.</param>
    /// <returns>The Markdown text, the error text and the exit code.</returns>
    private static (string Out, string Err, int ExitCode) RunConfig(string config, ScopeOptions? policy = null)
    {
        var fileAccess = policy ?? TestScopes.Any;
        var file = ConfigFile.Load(config, allowEnvironmentVariables: fileAccess.LinkMode == LinkMode.Follow);
        return Capture(DictionaryGenerator.Generate(TableJob.FromConfigFile(file), fileAccess));
    }

    /// <summary>
    ///     Loads a configuration file that has a <c>root</c> key and runs one job without an index whose base directory is
    ///     that key, so its relative paths are judged by the scope options and its absolute paths stay trusted.
    /// </summary>
    /// <param name="config">The configuration file.</param>
    /// <param name="inputs">The input patterns.</param>
    /// <param name="output">The output file, or null to only return the Markdown.</param>
    /// <param name="policy">The file-access scope options, or null for <see cref="TestScopes.Any"/>.</param>
    /// <returns>The Markdown text, the error text and the exit code.</returns>
    private static (string Out, string Err, int ExitCode) RunRelocated(
        string config,
        IReadOnlyList<string> inputs,
        string? output = null,
        ScopeOptions? policy = null)
    {
        var fileAccess = policy ?? TestScopes.Any;
        var file = ConfigFile.Load(config, allowEnvironmentVariables: fileAccess.LinkMode == LinkMode.Follow);
        var job = TableJob.Create(
            null, inputs, output, file.RootDirectory!, [file.Defaults], file.RootText, baseIsConfigRoot: true);
        return Capture(DictionaryGenerator.Generate([job], fileAccess));
    }

    /// <summary>
    ///     Loads a configuration file and runs one job without an index whose base directory is a trusted folder that
    ///     overrides the file's <c>root</c> key, so none of its paths is judged.
    /// </summary>
    /// <param name="config">The configuration file.</param>
    /// <param name="root">The trusted base folder.</param>
    /// <param name="inputs">The input patterns.</param>
    /// <param name="output">The output file, or null to only return the Markdown.</param>
    /// <param name="policy">The file-access scope options.</param>
    /// <returns>The Markdown text, the error text and the exit code.</returns>
    private static (string Out, string Err, int ExitCode) RunWithTrustedRoot(
        string config,
        string root,
        IReadOnlyList<string> inputs,
        string? output,
        ScopeOptions policy)
    {
        var file = ConfigFile.Load(config, allowEnvironmentVariables: policy.LinkMode == LinkMode.Follow);
        var job = TableJob.Create(null, inputs, output, root, [file.Defaults]);
        return Capture(DictionaryGenerator.Generate([job], policy));
    }

    /// <summary>
    ///     Gets the options a careful host uses when no folder is named: the current directory and the configuration
    ///     file's folder.
    /// </summary>
    /// <param name="config">The configuration file.</param>
    /// <returns>The options.</returns>
    private static ScopeOptions DefaultRoots(string config) =>
        TestScopes.Within(Environment.CurrentDirectory, Path.GetDirectoryName(Path.GetFullPath(config))!);

    /// <summary>Test that hidden entries are omitted from the output but still conflict.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_HiddenEntry_OmittedFromOutput()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var file = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(file, "Alpha: First\nprime:\n  definition: Hidden\n  pos: verb\n  visible: false\n");

        // Act
        var (output, _, exitCode) = RunInputs([file]);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Contains("Alpha", output);
        Assert.DoesNotContain("prime", output);
    }

    /// <summary>Test that a hidden entry without a definition is an error.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_HiddenEntryWithoutDefinition_ReportsError()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var file = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(file, "prime:\n  pos: verb\n  visible: false\n");

        // Act
        var (_, err, exitCode) = RunInputs([file]);

        // Assert: the error names the term and the file
        Assert.Equal(1, exitCode);
        Assert.Contains("Term 'prime'", err);
        Assert.Contains(file, err);
    }

    /// <summary>Test the deprecated table output.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_DeprecatedKind_WritesTable()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var file = tmpDir.GetFilePath("deprecated.yaml");
        File.WriteAllText(file, "bench mode: { use: Test Mode, where: Product A }\nE-stop: { use: emergency stop }\n");

        // Act
        var (output, _, exitCode) = RunInputs([file], settings: new FormattingSettings { Kind = InputKind.Deprecated, Format = OutputFormat.Table });

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Contains("| Not used | Use instead | Where it was used |", output);
        Assert.Contains("| bench mode | Test Mode | Product A |", output);
    }

    /// <summary>Test that an explicit term header applies to the deprecated kind.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_DeprecatedKindCustomHeaders_AreUsed()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var file = tmpDir.GetFilePath("deprecated.yaml");
        File.WriteAllText(file, "bench mode: { use: Test Mode, where: Product A }\n");

        // Act
        var (output, _, _) = RunInputs([file], settings: new FormattingSettings
        {
            Kind = InputKind.Deprecated,
            Format = OutputFormat.Table,
            TermHeader = "Avoid",
            UseHeader = "Prefer",
            WhereHeader = "Seen in"
        });

        // Assert
        Assert.Contains("| Avoid | Prefer | Seen in |", output);
    }

    /// <summary>Test that a missing file and an unmatched glob are errors naming the pattern.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_MissingInputs_ReportErrors()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var missing = tmpDir.GetFilePath("missing.yaml");
        var glob = Path.Combine(tmpDir.DirectoryPath, "*.yaml");

        // Act
        var (_, fileErr, fileExit) = RunInputs([missing]);
        var (_, globErr, globExit) = RunInputs([glob]);

        // Assert
        Assert.Equal(1, fileExit);
        Assert.Contains(missing, fileErr);
        Assert.Equal(1, globExit);
        Assert.Contains($"Input pattern '{glob}' matched no files", globErr);
    }

    /// <summary>Test that one missing pattern fails even when another matches.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_OneMissingPattern_Fails()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var good = tmpDir.GetFilePath("good.yaml");
        File.WriteAllText(good, "Alpha: First\n");

        // Act
        var (output, _, exitCode) = RunInputs([good, tmpDir.GetFilePath("none*.yaml")]);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Equal(string.Empty, output);
    }

    /// <summary>Writes a config file into a "config" sub-directory and returns its path.</summary>
    /// <param name="tmpDir">The temporary directory.</param>
    /// <param name="content">The YAML content.</param>
    /// <returns>The full path of the config file.</returns>
    private static string WriteConfig(TestDirectory tmpDir, string content)
    {
        var path = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Test that every config job writes its own output.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_MultipleJobs_WritesEachOutput()
    {
        // Arrange: two dictionaries and two jobs with different formats
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: a.md\n    format: table\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, _, exitCode) = RunConfig(config);

        // Assert: both outputs exist with their own content and format
        Assert.Equal(0, exitCode);
        Assert.Contains("| Alpha | First |", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "a.md"))));
        Assert.Contains("- **Beta**: Second", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>Test that a failing job does not stop later jobs and is reported with its label.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_OneJobFails_ContinuesAndReportsJobLabel()
    {
        // Arrange: the first job matches nothing; the second is valid
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: none*.yaml\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, err, _) = RunConfig(config);

        // Assert: the first job's error names its index and output; the second job still ran
        Assert.Contains("Error: table job 1 ('a.md'): Input pattern 'none*.yaml' matched no files.", err);
        Assert.True(File.Exists(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
        Assert.False(File.Exists(Path.Combine(tmpDir.DirectoryPath, "config", "a.md")));
    }

    /// <summary>
    ///     Test that an output path with an invalid character fails only its own job.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_InvalidOutputPathCharacter_ContinuesWithLaterJob()
    {
        // Arrange: the first job's output contains a null character (invalid on every platform); the second is valid
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: \"bad\\0name.md\"\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the first job is reported as an invalid output path; the second job still wrote its output
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('bad\0name.md'): Invalid output path 'bad\0name.md':", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.Contains("- **Beta**: Second", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>
    ///     Test that an input pattern with an invalid character fails only its own job.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_InvalidInputPathCharacter_ContinuesWithLaterJob()
    {
        // Arrange: the first job's input contains a null character (invalid on every platform); the second is valid
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: \"bad\\0name.yaml\"\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the never list refuses the control character before anything is listed; the second job still ran
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('a.md'): Failed to resolve input pattern 'bad?name.yaml': The path '", err);
        Assert.Contains("is not allowed: the path contains a control character.", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.Contains("- **Beta**: Second", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>
    ///     Test that an output whose parent is an existing file fails only its own job.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_OutputParentIsFile_ContinuesWithLaterJob()
    {
        // Arrange: the first job writes beneath a file, which cannot become a directory; the second is valid
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "blocker")), "x");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: blocker/a.md\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the write failure is reported against the first job; the second job still wrote its output
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('blocker/a.md'): Failed to write output file 'blocker/a.md':", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.Contains("- **Beta**: Second", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>
    ///     Test that an output file name the platform rejects on write (a wildcard on Windows) fails only its own job.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_WildcardOutputFileNameOnWindows_ContinuesWithLaterJob()
    {
        // A wildcard is a valid file-name character on Linux and macOS, so only Windows rejects it on write
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip(FileTestSupport.WindowsOnly);
        }

        // Arrange: the first job's output name contains a wildcard; the second is valid
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: \"out/*.md\"\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the write failure is reported against the first job; the second job still wrote its output
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('out/*.md'): Failed to write output file 'out/*.md':", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.Contains("- **Beta**: Second", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>
    ///     Test that a syntactically malformed YAML input fails only its own job.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_MalformedYaml_ContinuesWithLaterJob()
    {
        // Arrange: the first job reads a file with an unclosed flow sequence; the second is valid
        using var tmpDir = new TestDirectory();
        var malformed = tmpDir.GetFilePath(Path.Combine("config", "a.yaml"));
        File.WriteAllText(malformed, "Alpha: [unclosed\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the malformed file is reported against the first job, which wrote nothing; the second job still ran
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('a.md'): Invalid YAML in file 'a.yaml':", err);
        Assert.DoesNotContain(malformed, err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.False(File.Exists(tmpDir.GetFilePath(Path.Combine("config", "a.md"))));
        Assert.Contains("- **Beta**: Second", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>
    ///     Test that a malformed deprecated-terms YAML input fails only its own job.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_MalformedDeprecatedYaml_ContinuesWithLaterJob()
    {
        // Arrange: the first job reads a malformed deprecated-terms file; the second is valid
        using var tmpDir = new TestDirectory();
        var malformed = tmpDir.GetFilePath(Path.Combine("config", "old.yaml"));
        File.WriteAllText(malformed, "bench mode: { use: Test Mode\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: old.yaml\n    output: old.md\n    kind: deprecated\n  - input: b.yaml\n    output: b.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the malformed file is reported against the first job; the second job still wrote its output
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('old.md'): Invalid YAML in file 'old.yaml':", err);
        Assert.DoesNotContain(malformed, err);
        Assert.Contains("- **Beta**: Second", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>Test that failed jobs produce a summary and exit code 1.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_JobsFailed_WritesSummaryAndExitCodeOne()
    {
        // Arrange: two jobs that both fail
        using var tmpDir = new TestDirectory();
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: none1.yaml\n    output: a.md\n  - input: none2.yaml\n    output: b.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: both failures are reported, followed by the summary
        Assert.Equal(1, exitCode);
        Assert.Contains("table job 1 ('a.md')", err);
        Assert.Contains("table job 2 ('b.md')", err);
        Assert.Contains("Error: 2 of 2 table jobs failed.", err);
    }

    /// <summary>Test that missing parent directories of the output file are created.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_OutputInMissingDirectory_CreatesDirectory()
    {
        // Arrange: an output path inside directories that do not exist
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(input, "Alpha: First\n");
        var output = Path.Combine(tmpDir.DirectoryPath, "new", "nested", "out.md");

        // Act
        var (_, _, exitCode) = RunInputs([input], output);

        // Assert: the directories and the file were created
        Assert.Equal(0, exitCode);
        Assert.Contains("Alpha", File.ReadAllText(output));
    }

    /// <summary>Test that relative inputs and output resolve against the job's base directory.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_JobBaseDirectory_ResolvesRelativeInputsAndOutput()
    {
        // Arrange: a shared dictionary beside the config directory, referenced through '..'
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: sub/../../shared/*.yaml\n    output: ../out/terms.md\n");

        // Act
        var (_, _, exitCode) = RunConfig(config);

        // Assert: the output was written relative to the config directory
        Assert.Equal(0, exitCode);
        Assert.Contains("Alpha", File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "terms.md")));
    }

    /// <summary>Test that conflicts are detected within a job but not across jobs.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConflictsDetectedPerJob()
    {
        // Arrange: two dictionaries that conflict, used by separate jobs and then by one job
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "API: Advanced Peripheral Interface\n");
        var separate = WriteConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");

        // Act: separate jobs
        var (_, _, separateExit) = RunConfig(separate);

        // Arrange: one job reading both dictionaries
        var combined = WriteConfig(tmpDir, "tables:\n  - input: [a.yaml, b.yaml]\n    output: c.md\n");

        // Act: combined job
        var (_, combinedErr, combinedExit) = RunConfig(combined);

        // Assert: only the combined job reports the conflict, labeled with the job
        Assert.Equal(0, separateExit);
        Assert.Equal(1, combinedExit);
        Assert.Contains("Error: table job 1 ('c.md'): Conflict: term 'API'", combinedErr);
    }

    /// <summary>Test that column widths reach the generated table.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ColumnWidths_AppliedToOutput()
    {
        // Arrange: a dictionary file
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(input, "Alpha: First\n");

        // Act: generate a table with column widths
        var (output, _, exitCode) = RunInputs([input], settings: new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [25, 75] });

        // Assert: the separator has 25 and 75 dashes
        Assert.Equal(0, exitCode);
        Assert.Contains($"| :{new string('-', 25)} | :{new string('-', 75)} |", output);
    }

    /// <summary>Test that a config input outside the allowed roots fails its job with file-access-denied.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigInputOutsideRoots_FileAccessDenied()
    {
        // Arrange: the input lies next to the config folder, which is the only allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: ../shared/terms.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: the job is denied and writes nothing
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('out.md'): file-access-denied: The file '", err);
        Assert.Contains("was denied by the file-access settings: it is outside the allowed folders.", err);
        Assert.Contains("Allow the file in the file-access settings, or reference a file they allow.", err);
        Assert.False(File.Exists(Path.Combine(root, "out.md")));
    }

    /// <summary>
    ///     Test that a literal config input outside the allowed roots is judged before it is looked up: a file that does
    ///     not exist there is reported as file-access-denied, not as not found, so its existence is never probed.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigLiteralInputOutsideRoots_DeniedWithoutLookup()
    {
        // Arrange: the input names a missing file next to the config folder, which is the only allowed root
        using var tmpDir = new TestDirectory();
        var config = WriteConfig(tmpDir, "tables:\n  - input: ../shared/missing.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;
        var missing = Path.Combine(tmpDir.DirectoryPath, "shared", "missing.yaml");

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: the policy refused the path as written; nothing reports whether the file exists
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('out.md'): file-access-denied: The file '", err);
        Assert.Contains("was denied by the file-access settings: it is outside the allowed folders.", err);
        Assert.DoesNotContain("was not found", err);
        Assert.DoesNotContain("Input directory", err);
        Assert.False(File.Exists(missing));
    }

    /// <summary>
    ///     Test that the denial of a config input outside the allowed roots names the path as written in the config,
    ///     never the absolute path on the host.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigInputOutsideRoots_MessageShowsWrittenPath()
    {
        // Arrange: the input is written as ../shared/terms.yaml and lies outside the only allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: ../shared/terms.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: the message shows the path as written and nothing of the host layout
        Assert.Equal(1, exitCode);
        Assert.Contains(
            "Error: table job 1 ('out.md'): file-access-denied: The file '../shared/terms.yaml' was denied by the file-access settings: it is outside the allowed folders.",
            err);
        Assert.DoesNotContain(tmpDir.DirectoryPath, err);
        Assert.DoesNotContain(Path.GetTempPath(), err);
    }

    /// <summary>
    ///     Test that a glob whose walk starts outside the allowed roots is denied before any folder outside is listed,
    ///     naming the folder relative to the job's base directory and no file name or host path.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigGlobOutsideRoots_DeniedNamingFolderRelativeToBase()
    {
        // Arrange: matches in the config folder (allowed) and a sibling folder (denied)
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms-a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "terms-b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: ../*/terms-*.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: the walk is denied at its start, shown relative to the base directory; no name outside is revealed
        Assert.Equal(1, exitCode);
        Assert.Contains("file-access-denied: The path '..' was denied by the file-access settings: it is outside the allowed folders.", err);
        Assert.DoesNotContain("terms-b.yaml", err);
        Assert.DoesNotContain(tmpDir.DirectoryPath, err);
        Assert.False(File.Exists(Path.Combine(root, "out.md")));
    }

    /// <summary>
    ///     Test that the denial of a config output outside the allowed roots names the output as written and creates
    ///     nothing.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigOutputOutsideRoots_MessageShowsWrittenPath()
    {
        // Arrange: the output is written as ../out/terms.md, outside the only allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: ../out/terms.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: refused with the output as written; the folder was not created
        Assert.Equal(1, exitCode);
        Assert.Contains("file-access-denied: The file '../out/terms.md' was denied by the file-access settings: it is outside the allowed folders.", err);
        Assert.DoesNotContain(tmpDir.DirectoryPath, err);
        Assert.False(Directory.Exists(tmpDir.GetFilePath("out")));
    }

    /// <summary>
    ///     Test that a refusal by a path-text rule (a network share named by the config root) shows the input pattern
    ///     as written, not the root joined with it.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkRootPattern_MessageShowsWrittenPattern()
    {
        // Arrange: a root naming a network share, and a relative input
        using var tmpDir = new TestDirectory();
        var config = WriteConfig(tmpDir, "root: \"//dictionarymark-test.invalid/share\"\ntables:\n  - input: terms.yaml\n    output: out.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config, DefaultRoots(config));

        // Assert: the rule is reported against the pattern as written; the host name is not echoed
        Assert.Equal(1, exitCode);
        Assert.Contains("Failed to resolve input pattern 'terms.yaml': The path 'terms.yaml' is not allowed: network paths are not permitted.", err);
        Assert.DoesNotContain("dictionarymark-test.invalid", err);
    }

    /// <summary>
    ///     Test that a command-line input that the config root key relocates is judged and denied with the path as
    ///     written on the command line, not the absolute path it was relocated to.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_RootRelocatedCommandLineInputDenied_MessageShowsWrittenPath()
    {
        // Arrange: the config root key moves the base to a folder outside the only allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "root: ../other\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunRelocated(config, ["terms.yaml"], policy: TestScopes.Within(root));

        // Assert: denied, showing the path as written
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: file-access-denied: The file 'terms.yaml' was denied by the file-access settings: it is outside the allowed folders.", err);
        Assert.DoesNotContain(tmpDir.DirectoryPath, err);
    }

    /// <summary>
    ///     Test that a conflict between two config inputs names both files as written, not by absolute path.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigInputsConflict_MessageShowsWrittenPaths()
    {
        // Arrange: two inputs that define the same term differently
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Alpha: Second\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: [a.yaml, b.yaml]\n    output: out.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the conflict names the files as written
        Assert.Equal(1, exitCode);
        Assert.Contains("Conflict: term 'Alpha' differs in definition between a.yaml and b.yaml.", err);
        Assert.DoesNotContain(tmpDir.DirectoryPath, err);
    }

    /// <summary>
    ///     Test that an operating-system failure while writing a config output names the output as written, not the
    ///     absolute path the operating system quotes.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigOutputWriteFailure_MessageShowsWrittenPath()
    {
        // Arrange: the output path names an existing directory, so the write fails
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        Directory.CreateDirectory(tmpDir.GetFilePath(Path.Combine("config", "out.md")));
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: out.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the failure is reported against the output as written
        Assert.Equal(1, exitCode);
        Assert.Contains("Failed to write output file 'out.md':", err);
        Assert.DoesNotContain(tmpDir.DirectoryPath, err);
    }

    /// <summary>
    ///     Test that a trusted command-line input that does not exist is still reported with its full path: only
    ///     paths supplied by the config file are shown as written.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_TrustedAbsoluteInputMissing_MessageKeepsFullPath()
    {
        // Arrange: an absolute command-line input that does not exist
        using var tmpDir = new TestDirectory();
        var missing = tmpDir.GetFilePath("missing.yaml");

        // Act
        var (_, err, exitCode) = RunInputs([missing]);

        // Assert: the command-line path is shown as before
        Assert.Equal(1, exitCode);
        Assert.Contains($"Input file '{missing}' was not found", err);
    }

    /// <summary>
    ///     Test that a literal config input inside the allowed roots that does not exist is reported clearly as not
    ///     found, through the resolver's outcome, with the path as written.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigLiteralMissingInputInsideRoots_ReportsNotFound()
    {
        // Arrange: the input names a missing file in a missing folder below the config folder (the allowed root)
        using var tmpDir = new TestDirectory();
        var config = WriteConfig(tmpDir, "tables:\n  - input: sub/missing.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;
        var missing = Path.Combine(root, "sub", "missing.yaml");

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: a not-found error naming the path as written (not the absolute path); no output was written
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('out.md'): Input file 'sub/missing.yaml' was not found.", err);
        Assert.DoesNotContain(missing, err);
        Assert.DoesNotContain("file-access-denied", err);
        Assert.False(File.Exists(Path.Combine(root, "out.md")));
    }

    /// <summary>
    ///     Test that a glob whose walk meets both a match inside the allowed roots and a folder link leading out of them
    ///     fails its job: the link is denied rather than skipped, and the match inside is not used alone.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigGlobMatchOutsideRoots_IsDeniedNotSkipped()
    {
        // Arrange: one match inside the config folder (the root), and config/linked leading to a sibling folder
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms-a.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "terms-b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: \"**/terms-*.yaml\"\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(root, "linked"), Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "other"));

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: the link leaving the roots fails the job, so no output is written from the inside match alone
        Assert.Equal(1, exitCode);
        Assert.Contains("file-access-denied: The path 'linked' was denied by the file-access settings", err);
        Assert.DoesNotContain("terms-b.yaml", err);
        Assert.False(File.Exists(Path.Combine(root, "out.md")));
    }

    /// <summary>Test that a glob match reached through a directory link is denied in the block link mode.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigGlobMatchThroughLinkInBlockMode_FileAccessDenied()
    {
        // Arrange: config/alias is a link to config/real, which holds the dictionary
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "real", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: alias/*.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(root, "alias"), Path.Combine(root, "real"));

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Block(root));

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("file-access-denied:", err);
        Assert.Contains("symbolic link or junction", err);
        Assert.False(File.Exists(Path.Combine(root, "out.md")));
    }

    /// <summary>Test that a config output outside the allowed roots is denied and nothing is created.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigOutputOutsideRoots_DeniedAndNothingCreated()
    {
        // Arrange: the output folder lies outside the config folder, which is the only allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: ../out/table.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert: denied, and not even the output folder was created
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('../out/table.md'): file-access-denied:", err);
        Assert.False(Directory.Exists(Path.Combine(tmpDir.DirectoryPath, "out")));
    }

    /// <summary>
    ///     Test that under the default mode a config output that breaks a never-list rule (a colon outside a drive, and
    ///     on Windows a network path) is refused before anything is accessed or created.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNeverListOutputUnderAny_RefusedWithoutAccess()
    {
        // Arrange: one output names an alternate data stream; on Windows another names a network share
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        var network = OperatingSystem.IsWindows() ? "  - input: terms.yaml\n    output: //server/share/out.md\n" : string.Empty;
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: \"out.md:stream\"\n" + network);

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: ordinary write errors naming the broken rule; nothing was written
        Assert.Equal(1, exitCode);
        Assert.Contains("Failed to write output file 'out.md:stream': The path '", err);
        Assert.Contains("is not allowed: the path contains a colon.", err);
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(config)!, "out.md")));
        if (OperatingSystem.IsWindows())
        {
            Assert.Contains("is not allowed: network paths are not permitted.", err);
        }
    }

    /// <summary>
    ///     Test that a config output naming a network share is refused on every platform before anything is accessed or
    ///     created: on Linux and macOS a leading "//" would collapse to a local "/" if normalized before the check, and
    ///     on Windows the backslash spelling is refused as well.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkOutput_RefusedBeforeNormalization()
    {
        // Arrange: a forward-slash share on every platform; on Windows also a backslash share
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        var backslash = OperatingSystem.IsWindows()
            ? "  - input: terms.yaml\n    output: '\\\\dictionarymark-test.invalid\\share\\out.md'\n"
            : string.Empty;
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: terms.yaml\n    output: \"//dictionarymark-test.invalid/share/out.md\"\n" + backslash);
        var jobs = OperatingSystem.IsWindows() ? 2 : 1;

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: every job is refused by the network-path rule, so nothing was written
        Assert.Equal(1, exitCode);
        Assert.Contains(
            "Error: table job 1 ('//dictionarymark-test.invalid/share/out.md'): Failed to write output file " +
            "'//dictionarymark-test.invalid/share/out.md': The path '//dictionarymark-test.invalid/share/out.md' is not " +
            "allowed: network paths are not permitted.",
            err);
        Assert.Contains($"Error: {jobs} of {jobs} table jobs failed.", err);
        Assert.DoesNotContain("file-access-denied", err);
    }

    /// <summary>
    ///     Test that a relative config output under a root key naming a network share is refused on every platform
    ///     before anything is accessed or created: the root is joined with the output as text, so a leading "//" is not
    ///     collapsed to a local "/" on Linux and macOS, and on Windows the backslash spelling is refused as well.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkRootRelativeOutput_RefusedBeforeNormalization()
    {
        // Arrange: one config per spelling of the share; the input is an absolute local file, so only the output is
        // rooted at the share
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath(Path.Combine("local", "terms.yaml"));
        File.WriteAllText(input, "Alpha: First\n");
        var roots = OperatingSystem.IsWindows()
            ? new[] { "\"//dictionarymark-test.invalid/share\"", "'\\\\dictionarymark-test.invalid\\share'" }
            : ["\"//dictionarymark-test.invalid/share\""];

        foreach (var root in roots)
        {
            var config = WriteConfig(tmpDir, $"root: {root}\ntables:\n  - input: '{input}'\n    output: out.md\n");

            // Act
            var (_, err, exitCode) = RunConfig(config);

            // Assert: the output is refused by the network-path rule; the input was not the problem
            Assert.Equal(1, exitCode);
            Assert.Contains("Error: table job 1 ('out.md'): Failed to write output file 'out.md': The path '", err);
            Assert.Contains("is not allowed: network paths are not permitted.", err);
            Assert.DoesNotContain("file-access-denied", err);
        }
    }

    /// <summary>
    ///     Test that a relative config input under a root key naming a network share is refused on every platform before
    ///     it is looked up: the root is joined with the pattern as text, so a leading "//" is not collapsed to a local "/"
    ///     on Linux and macOS.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkRootRelativeInput_RefusedBeforeNormalization()
    {
        // Arrange: the root names a share; the literal input and the output are relative to it
        using var tmpDir = new TestDirectory();
        var config = WriteConfig(tmpDir,
            "root: \"//dictionarymark-test.invalid/share\"\ntables:\n  - input: terms.yaml\n    output: out.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: the input pattern is refused by the network-path rule before any lookup
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('out.md'): Failed to resolve input pattern 'terms.yaml': The path '", err);
        Assert.Contains("is not allowed: network paths are not permitted.", err);
        Assert.DoesNotContain("was not found", err);
    }

    /// <summary>
    ///     Test that on Windows a config pattern with a reserved device-name component is refused before any folder is
    ///     listed, so the device is never probed, and the other job still runs.
    /// </summary>
    /// <param name="pattern">The input pattern.</param>
    [Theory]
    [InlineData("NUL/*.yaml")]
    [InlineData("C:/NUL/*.yaml")]
    [InlineData("CON/*.yaml")]
    [InlineData("AUX/*.yaml")]
    [InlineData("COM1/*.yaml")]
    [InlineData("LPT1/*.yaml")]
    public void DictionaryGenerator_Generate_ConfigDeviceNamePatternOnWindows_RefusedBeforeListing(string pattern)
    {
        // Reserved device names exist only on Windows
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip(FileTestSupport.WindowsOnly);
        }

        // Arrange
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            $"tables:\n  - input: \"{pattern}\"\n    output: a.md\n  - input: b.yaml\n    output: b.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: refused by the device-name rule, so nothing was listed; the other job wrote its output
        Assert.Equal(1, exitCode);
        Assert.Contains($"Error: table job 1 ('a.md'): Failed to resolve input pattern '{pattern}': The path '", err);
        Assert.Contains("is not allowed: the path names a device.", err);
        Assert.DoesNotContain("matched no files", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.False(File.Exists(Path.Combine(root, "a.md")));
        Assert.Contains("- **Beta**: Second", File.ReadAllText(Path.Combine(root, "b.md")));
    }

    /// <summary>Test that a config input longer than the 16 MiB size limit is an ordinary read error.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigInputOverSizeLimit_ReadError()
    {
        // Arrange: a YAML comment one byte longer than the limit
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath(Path.Combine("config", "big.yaml"));
        var bytes = new byte[(16 * 1024 * 1024) + 1];
        Array.Fill(bytes, (byte)' ');
        bytes[0] = (byte)'#';
        File.WriteAllBytes(input, bytes);
        var config = WriteConfig(tmpDir, "tables:\n  - input: big.yaml\n    output: out.md\n");

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("Failed to read file 'big.yaml': The file 'big.yaml' is larger than the allowed size.", err);
        Assert.DoesNotContain(input, err);
        Assert.DoesNotContain("file-access-denied", err);
    }

    /// <summary>Test that a denied job fails only itself: the other jobs run and the exit code is 1.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_DeniedJob_OtherJobsRunAndExitCodeIsOne()
    {
        // Arrange: the first job writes outside the allowed root; the second writes inside it
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: terms.yaml\n    output: ../out/a.md\n  - input: terms.yaml\n    output: b.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config, TestScopes.Within(root));

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("Error: table job 1 ('../out/a.md'): file-access-denied:", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(Path.Combine(root, "b.md")));
    }

    /// <summary>Test that the command-line job is never judged by the file-access policy.</summary>
    [Fact]
    public void DictionaryGenerator_Generate_CommandLineJob_IsNeverJudged()
    {
        // Arrange: the input and output lie outside the only allowed root
        using var tmpDir = new TestDirectory();
        var root = Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "root")).FullName;
        var input = tmpDir.GetFilePath(Path.Combine("outside", "terms.yaml"));
        File.WriteAllText(input, "Alpha: First\n");
        var output = Path.Combine(tmpDir.DirectoryPath, "outside", "out", "terms.md");

        // Act
        var (_, err, exitCode) = RunInputs([input], output, policy: TestScopes.Within(root));

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, err);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(output));
    }

    /// <summary>
    ///     Test that a relative command-line input that the config root key moves outside the allowed roots is denied,
    ///     and the content of the file is not read.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedInputOutsideRoots_FileAccessDenied()
    {
        // Arrange: the config (no tables) has a root key naming a folder outside the only allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "secret.yaml")), "Secret: Hidden\n");
        var config = WriteConfig(tmpDir, "root: ../other\n");
        var allowed = Path.GetDirectoryName(config)!;

        // Act
        var (output, err, exitCode) = RunRelocated(config, ["secret.yaml"], policy: TestScopes.Within(allowed));

        // Assert: denied by the policy, not read
        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: file-access-denied:", err);
        Assert.DoesNotContain("Secret", output);
    }

    /// <summary>
    ///     Test that a relocated literal command-line input outside the allowed roots is denied before any lookup, so a
    ///     file that does not exist is denied rather than reported as not found.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedLiteralInputOutsideRoots_DeniedWithoutLookup()
    {
        // Arrange: the relocated input does not exist
        using var tmpDir = new TestDirectory();
        Directory.CreateDirectory(tmpDir.GetFilePath("other"));
        var config = WriteConfig(tmpDir, "root: ../other\n");
        var allowed = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunRelocated(config, ["missing.yaml"], policy: TestScopes.Within(allowed));

        // Assert: the policy answers first
        Assert.Equal(1, exitCode);
        Assert.Contains("file-access-denied:", err);
        Assert.DoesNotContain("was not found", err);
    }

    /// <summary>
    ///     Test that a relocated command-line glob with a match outside the allowed roots is denied, not skipped.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedGlobMatchOutsideRoots_IsDeniedNotSkipped()
    {
        // Arrange: one match lies inside the allowed folder, the other outside it
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "in", "terms.yaml")), "Alpha: First\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "out", "terms.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir, "root: ../other\n");
        var allowed = tmpDir.GetFilePath(Path.Combine("other", "in"));

        // Act
        var (output, err, exitCode) = RunRelocated(config, ["*/terms.yaml"], policy: TestScopes.Within(allowed));

        // Assert: the outside match fails the job, so no output is produced from the inside match alone
        Assert.Equal(1, exitCode);
        Assert.Contains("file-access-denied:", err);
        Assert.DoesNotContain("Alpha", output);
        Assert.DoesNotContain("Beta", output);
    }

    /// <summary>
    ///     Test that a relative command-line output that the config root key moves outside the allowed roots is denied
    ///     and nothing is created.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedOutputOutsideRoots_DeniedAndNothingCreated()
    {
        // Arrange: the input is absolute and trusted; the output is moved by the root key outside the allowed root
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath(Path.Combine("config", "terms.yaml"));
        File.WriteAllText(input, "Alpha: First\n");
        var config = WriteConfig(tmpDir, "root: ../out/nested\n");
        var allowed = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunRelocated(config, [input], "result.md", TestScopes.Within(allowed));

        // Assert: denied before anything is created, not even the folder
        Assert.Equal(1, exitCode);
        Assert.StartsWith("Error: file-access-denied:", err);
        Assert.False(Directory.Exists(tmpDir.GetFilePath("out")));
    }

    /// <summary>
    ///     Test that relocated command-line paths inside the allowed roots are generated.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedPathsInsideRoots_AreGenerated()
    {
        // Arrange: the root key names a folder inside the allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "root: ../other\n");

        // Act
        var (_, err, exitCode) = RunRelocated(config, ["terms.yaml"], "out.md", TestScopes.Within(tmpDir.DirectoryPath));

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, err);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("other", "out.md"))));
    }

    /// <summary>
    ///     Test that absolute command-line paths stay trusted under a config root key, also next to a relative path
    ///     that is judged and allowed.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedAbsolutePaths_StayTrusted()
    {
        // Arrange: the allowed root holds only the relocated relative input; the absolute input and output lie outside
        using var tmpDir = new TestDirectory();
        var allowed = Directory.CreateDirectory(tmpDir.GetFilePath("other")).FullName;
        File.WriteAllText(Path.Combine(allowed, "inside.yaml"), "Alpha: First\n");
        var outside = tmpDir.GetFilePath(Path.Combine("outside", "terms.yaml"));
        File.WriteAllText(outside, "Beta: Second\n");
        var output = Path.Combine(tmpDir.DirectoryPath, "outside", "out", "terms.md");
        var config = WriteConfig(tmpDir, "root: ../other\n");

        // Act
        var (_, err, exitCode) = RunRelocated(config, [outside, "inside.yaml"], output, TestScopes.Within(allowed));

        // Assert: both inputs load and the absolute output is written
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, err);
        var content = File.ReadAllText(output);
        Assert.Contains("- **Alpha**: First", content);
        Assert.Contains("- **Beta**: Second", content);
    }

    /// <summary>
    ///     Test that --root keeps every command-line path trusted even when the config has a root key.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_RootFlagWithConfigRoot_PathsStayTrusted()
    {
        // Arrange: --root names a folder outside the only allowed root
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("cli-root", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "root: ../other\n");
        var allowed = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunWithTrustedRoot(config, tmpDir.GetFilePath("cli-root"), ["terms.yaml"], "out.md", TestScopes.Within(allowed));

        // Assert: read and written by the trusted route
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, err);
        Assert.Contains("- **Alpha**: First", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("cli-root", "out.md"))));
    }

    /// <summary>
    ///     Test that a relative command-line input under a config root key naming a network share is refused before it
    ///     is looked up, even in the default mode.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedNetworkRoot_RefusedBeforeNormalization()
    {
        // Arrange: the root names a share and the input is relative to it
        using var tmpDir = new TestDirectory();
        var config = WriteConfig(tmpDir, "root: \"//dictionarymark-test.invalid/share\"\n");

        // Act
        var (_, err, exitCode) = RunRelocated(config, ["terms.yaml"]);

        // Assert: refused by the network-path rule, no lookup
        Assert.Equal(1, exitCode);
        Assert.Contains("Failed to resolve input pattern 'terms.yaml': The path '", err);
        Assert.Contains("is not allowed: network paths are not permitted.", err);
        Assert.DoesNotContain("was not found", err);
    }

    /// <summary>
    ///     Test that a relocated command-line input reached through a directory link is denied in the block link mode.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedInputThroughLinkInBlockMode_FileAccessDenied()
    {
        // Arrange: config/alias is a link to config/real, which holds the dictionary; the root key names the link
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "real", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "root: alias\n");
        var folder = Path.GetDirectoryName(config)!;
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(folder, "alias"), Path.Combine(folder, "real"));

        // Act
        var (_, err, exitCode) = RunRelocated(config, ["terms.yaml"], policy: TestScopes.Block(folder));

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("file-access-denied:", err);
        Assert.Contains("symbolic link or junction", err);
    }

    /// <summary>
    ///     Test that in the default mode a relocated command-line input outside the working directory is still read,
    ///     so the root key keeps working.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigRootRelocatedInputUnderAny_IsRead()
    {
        // Arrange: the root key names a sibling folder; no file-access option is given
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "terms.yaml")), "Alpha: First\n");
        var config = WriteConfig(tmpDir, "root: ../other\n");

        // Act
        var (output, err, exitCode) = RunRelocated(config, ["terms.yaml"]);

        // Assert
        Assert.Equal(0, exitCode);
        Assert.Equal(string.Empty, err);
        Assert.Contains("- **Alpha**: First", output);
    }

    /// <summary>
    ///     Test that a config pattern naming a network share with forward slashes is refused before any folder is listed:
    ///     the job fails with the network-path rule (not "matched no files"), and the other job still runs.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkPatternForwardSlashes_RefusedBeforeListing()
    {
        // Arrange: on every platform the resolver's text rules treat a leading "//" as a network path
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: \"//dictionarymark-test.invalid/share/*.yaml\"\n    output: a.md\n" +
            "  - input: b.yaml\n    output: b.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert: refused by the never list, so the share was never listed; the other job wrote its output
        Assert.Equal(1, exitCode);
        Assert.Contains(
            "Error: table job 1 ('a.md'): Failed to resolve input pattern '//dictionarymark-test.invalid/share/*.yaml': " +
            "The path '//dictionarymark-test.invalid/share/*.yaml' is not allowed: network paths are not permitted.",
            err);
        Assert.DoesNotContain("matched no files", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.False(File.Exists(Path.Combine(root, "a.md")));
        Assert.Contains("- **Beta**: Second", File.ReadAllText(Path.Combine(root, "b.md")));
    }

    /// <summary>
    ///     Test that on Windows a config pattern naming a network share with backslashes is refused before any folder is
    ///     listed, and the other job still runs.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigNetworkPatternBackslashesOnWindows_RefusedBeforeListing()
    {
        // A backslash is an ordinary file-name character on Linux and macOS, so only Windows reads this as a share
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip(FileTestSupport.WindowsOnly);
        }

        // Arrange
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: '\\\\dictionarymark-test.invalid\\share\\*.yaml'\n    output: a.md\n" +
            "  - input: b.yaml\n    output: b.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains(
            "Error: table job 1 ('a.md'): Failed to resolve input pattern '\\\\dictionarymark-test.invalid\\share\\*.yaml': ",
            err);
        Assert.Contains("is not allowed: network paths are not permitted.", err);
        Assert.DoesNotContain("matched no files", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.False(File.Exists(Path.Combine(root, "a.md")));
        Assert.Contains("- **Beta**: Second", File.ReadAllText(Path.Combine(root, "b.md")));
    }

    /// <summary>
    ///     Test that a URL-like config pattern is refused by the colon rule before any folder is listed, and the other job
    ///     still runs.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_ConfigUrlPattern_RefusedBeforeListing()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "b.yaml")), "Beta: Second\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: \"https://dictionarymark-test.invalid/terms/*.yaml\"\n    output: a.md\n" +
            "  - input: b.yaml\n    output: b.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (_, err, exitCode) = RunConfig(config);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains(
            "Error: table job 1 ('a.md'): Failed to resolve input pattern 'https://dictionarymark-test.invalid/terms/*.yaml': ",
            err);
        Assert.Contains("is not allowed: the path contains a colon.", err);
        Assert.DoesNotContain("matched no files", err);
        Assert.DoesNotContain("file-access-denied", err);
        Assert.Contains("Error: 1 of 2 table jobs failed.", err);
        Assert.False(File.Exists(Path.Combine(root, "a.md")));
        Assert.Contains("- **Beta**: Second", File.ReadAllText(Path.Combine(root, "b.md")));
    }

    /// <summary>
    ///     Test that the run-level summary counts table jobs only: a failing trusted job (no index) is neither counted
    ///     as failed nor in the total.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_MixedTrustedAndTableJobs_SummaryCountsTableJobsOnly()
    {
        // Arrange: a failing trusted job, a succeeding table job, and a failing table job
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var trustedFailing = TableJob.ForInputs([tmpDir.GetFilePath("missing.yaml")], tmpDir.DirectoryPath);
        var tableSucceeding = TableJob.Create(1, ["terms.yaml"], "a.md", tmpDir.DirectoryPath, []);
        var tableFailing = TableJob.Create(2, ["none*.yaml"], "b.md", tmpDir.DirectoryPath, []);

        // Act
        var result = DictionaryGenerator.Generate([trustedFailing, tableSucceeding, tableFailing], TestScopes.Any);

        // Assert: one table job of two failed; the trusted failure is reported only as its own job error
        var summary = Assert.Single(result.Errors);
        Assert.Equal(GenerationErrorKind.JobsFailed, summary.Kind);
        Assert.Equal("1 of 2 table jobs failed.", summary.Message);
        Assert.False(result.Jobs[0].Succeeded);
        Assert.True(result.Jobs[1].Succeeded);
        Assert.False(result.Jobs[2].Succeeded);
    }

    /// <summary>
    ///     Test that a failing trusted job gives no table-job summary when every table job of the run succeeded.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_TrustedJobFailsAmongSucceedingTableJobs_NoSummary()
    {
        // Arrange: a failing trusted job and a succeeding table job
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "Alpha: First\n");
        var trustedFailing = TableJob.ForInputs([tmpDir.GetFilePath("missing.yaml")], tmpDir.DirectoryPath);
        var tableSucceeding = TableJob.Create(1, ["terms.yaml"], "a.md", tmpDir.DirectoryPath, []);

        // Act
        var result = DictionaryGenerator.Generate([trustedFailing, tableSucceeding], TestScopes.Any);

        // Assert: the run failed through its trusted job, without a summary
        Assert.False(result.Succeeded);
        Assert.Empty(result.Errors);
        Assert.Equal(GenerationErrorKind.InputNotFound, Assert.Single(result.AllErrors).Kind);
    }

    /// <summary>
    ///     Test that two input files whose names differ only in letter case are both loaded on a case-sensitive folder,
    ///     through a trusted glob and through judged literal inputs, rather than one of them being dropped. Skips where
    ///     the host cannot hold them as two files.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_InputsDifferingOnlyInCase_AreBothLoaded()
    {
        // Arrange: two case-distinct files with different terms
        using var tmpDir = new TestDirectory();
        tmpDir.WriteCaseDistinctFilesOrSkip("terms.yaml", "Alpha: First\n", "Terms.yaml", "Beta: Second\n");
        var trusted = TableJob.ForInputs(["*.yaml"], tmpDir.DirectoryPath);
        var judged = TableJob.Create(1, ["terms.yaml", "Terms.yaml"], "out.md", tmpDir.DirectoryPath, []);

        // Act
        var result = DictionaryGenerator.Generate([trusted, judged], TestScopes.Any);

        // Assert: both jobs hold both terms
        Assert.True(result.Succeeded);
        Assert.All(result.Jobs, job =>
        {
            Assert.Contains("- **Alpha**: First", job.Markdown);
            Assert.Contains("- **Beta**: Second", job.Markdown);
        });
    }

    /// <summary>
    ///     Test that redaction with the case-sensitive rule replaces each of two full paths that differ only in letter
    ///     case by its own text. Runs on every host, because the comparison is given rather than taken from the host.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Redact_CaseSensitiveRule_ReplacesEachCaseDistinctPathByItsOwnText()
    {
        // Arrange: a message naming two case-distinct files, and the text shown for each
        var shown = new Dictionary<string, string>
        {
            ["/work/glossary/terms.yaml"] = "terms.yaml",
            ["/work/glossary/Terms.yaml"] = "Terms.yaml"
        };
        const string Message = "Term 'Alpha' in '/work/glossary/Terms.yaml' conflicts with '/work/glossary/terms.yaml'.";

        // Act
        var redacted = DictionaryGenerator.Redact(Message, shown, StringComparison.Ordinal);

        // Assert: each path is named as written, and neither full path remains
        Assert.Equal("Term 'Alpha' in 'Terms.yaml' conflicts with 'terms.yaml'.", redacted);
    }

    /// <summary>
    ///     Test that on a case-sensitive folder a conflict between two judged inputs whose names differ only in letter
    ///     case names each file as it was written. Skips where the host cannot hold them as two files.
    /// </summary>
    [Fact]
    public void DictionaryGenerator_Generate_CaseDistinctJudgedInputsConflict_NamesEachFileAsWritten()
    {
        // Arrange: two case-distinct table inputs that define the same term differently
        using var tmpDir = new TestDirectory();
        tmpDir.WriteCaseDistinctFilesOrSkip("terms.yaml", "Alpha: First\n", "Terms.yaml", "Alpha: Second\n");
        var job = TableJob.Create(1, ["terms.yaml", "Terms.yaml"], "out.md", tmpDir.DirectoryPath, []);

        // Act
        var result = DictionaryGenerator.GenerateJob(job, TestScopes.Any);

        // Assert: the conflict names both files as written (unquoted, sources in ordinal order) and no full path
        var error = Assert.Single(result.Errors);
        Assert.Equal(GenerationErrorKind.Conflict, error.Kind);
        Assert.Equal("Conflict: term 'Alpha' differs in definition between Terms.yaml and terms.yaml.", error.Message);
        Assert.DoesNotContain(tmpDir.DirectoryPath, error.Message);
    }
}
