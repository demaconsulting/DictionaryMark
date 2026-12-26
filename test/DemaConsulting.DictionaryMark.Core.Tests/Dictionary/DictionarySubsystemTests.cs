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

namespace DemaConsulting.DictionaryMark.Core.Tests.Dictionary;

/// <summary>
///     Subsystem tests for the Dictionary subsystem covering YAML loading, conflict detection,
///     Markdown formatting, and end-to-end generation pipeline integration.
/// </summary>
[Collection("Sequential")]
public class DictionarySubsystemTests
{
    /// <summary>
    ///     Test that the dictionary subsystem generates a bullet list from a valid YAML file.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_BulletGeneration_ValidYaml_GeneratesBulletMarkdown()
    {
        // Arrange: YAML file with two entries; bullet-list output format
        using var tmpDir = new TestDirectory();
        var tmpFile = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(tmpFile, "API: Application Programming Interface\nCI: Continuous Integration\n");
        var options = new MarkdownOptions
        {
            Format = OutputFormat.Bullets
        };

        // Act: load entries and format as Markdown
        var entries = YamlDictionaryLoader.Load(tmpFile);
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: both entries are rendered as bullet list items
        Assert.Contains("- **API**: Application Programming Interface", result);
        Assert.Contains("- **CI**: Continuous Integration", result);
    }

    /// <summary>
    ///     Test that the dictionary subsystem generates a Markdown table from a valid YAML file.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_TableGeneration_ValidYaml_GeneratesTableMarkdown()
    {
        // Arrange: YAML file with one entry; table output format
        using var tmpDir = new TestDirectory();
        var tmpFile = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(tmpFile, "API: Application Programming Interface\n");
        var options = new MarkdownOptions
        {
            Format = OutputFormat.Table
        };

        // Act: load entries and format as Markdown table
        var entries = YamlDictionaryLoader.Load(tmpFile);
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: table header and entry row are present
        Assert.Contains("| Term |", result);
        Assert.Contains("| API |", result);
        Assert.Contains("Application Programming Interface", result);
    }

    /// <summary>
    ///     Test that the dictionary subsystem detects conflicting definitions across files.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_ConflictDetection_ConflictingEntries_ReturnsConflicts()
    {
        // Arrange: two YAML files each defining the same term with different definitions
        using var tmpDir = new TestDirectory();
        var tmpFile1 = tmpDir.GetFilePath("first.yaml");
        var tmpFile2 = tmpDir.GetFilePath("second.yaml");
        File.WriteAllText(tmpFile1, "API: Application Programming Interface\n");
        File.WriteAllText(tmpFile2, "API: Advanced Peripheral Interface\n");

        // Act: load both files and run conflict detection
        var entries1 = YamlDictionaryLoader.Load(tmpFile1);
        var entries2 = YamlDictionaryLoader.Load(tmpFile2);
        var allEntries = entries1.Concat(entries2).ToList();
        var conflicts = ConflictDetector.Detect(allEntries);

        // Assert: conflict list is non-empty and references the conflicting term
        Assert.NotEmpty(conflicts);
        Assert.Contains(conflicts, c => c.Contains("API", StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    ///     Test that the dictionary subsystem orchestrates the end-to-end generation pipeline,
    ///     loading YAML entries and producing Markdown output.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_Generation_ValidYaml_GeneratesMarkdown()
    {
        // Arrange: YAML file with two entries in a job without an output file
        using var tmpDir = new TestDirectory();
        var tmpFile = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(tmpFile, "API: Application Programming Interface\nCI: Continuous Integration\n");
        var job = TableJob.ForInputs([tmpFile], tmpDir.DirectoryPath);

        // Act: invoke the full generation pipeline end-to-end
        var result = DictionaryGenerator.Generate([job], FileAccessPolicy.AllowAll);

        // Assert: the returned Markdown contains both entries; the run succeeded
        var output = result.Jobs[0].Markdown;
        Assert.Contains("API", output);
        Assert.Contains("CI", output);
        Assert.True(result.Succeeded);
    }

    /// <summary>
    ///     Test that the dictionary subsystem sizes table columns in proportion to the column widths.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_TableGeneration_ColumnWidths_GeneratesProportionalSeparator()
    {
        // Arrange: YAML file with one entry; table output with column widths 1:3
        using var tmpDir = new TestDirectory();
        var tmpFile = tmpDir.GetFilePath("input.yaml");
        File.WriteAllText(tmpFile, "API: Application Programming Interface\n");
        var options = new MarkdownOptions { Format = OutputFormat.Table, ColumnWidths = [1, 3] };

        // Act: load entries and format as a Markdown table
        var entries = YamlDictionaryLoader.Load(tmpFile);
        var result = MarkdownFormatter.Format(entries, options);

        // Assert: the separator has 25 and 75 dashes and the entry row follows
        Assert.Contains($"| :{new string('-', 25)} | :{new string('-', 75)} |", result);
        Assert.Contains("| API | Application Programming Interface |", result);
    }

    /// <summary>
    ///     Test that the dictionary subsystem generates one output per configured table job.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_Generation_MultipleJobs_GeneratesEachOutput()
    {
        // Arrange: a dictionary and a config with two jobs writing into a missing directory
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "API: Application Programming Interface\n");
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config,
            "tables:\n  - input: terms.yaml\n    output: out/table.md\n    format: table\n" +
            "  - input: terms.yaml\n    output: out/bullets.md\n");
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act: invoke the full generation pipeline for every job
        var result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.AllowAll);

        // Assert: both outputs exist with their own format; the run succeeded
        Assert.True(result.Succeeded);
        Assert.Contains("| API |", File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "table.md")));
        Assert.Contains("- **API**:", File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "bullets.md")));
    }

    /// <summary>
    ///     Test that the dictionary subsystem judges config-file table inputs and outputs by the file-access policy:
    ///     a table whose input lies outside the allowed folder fails with file-access-denied, while the other tables
    ///     still generate their output.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_ConfigJobOutsideRoots_DeniedAndOtherJobsRun()
    {
        // Arrange: the config folder is the only allowed root; one table reads a dictionary outside it
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "secret.yaml")), "Secret: Hidden\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "tables:\n  - input: ../other/secret.yaml\n    output: secret.md\n  - input: terms.yaml\n    output: terms.md\n");
        var root = Path.GetDirectoryName(config)!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.UnderRoots(root));

        // Assert: the denied table wrote nothing; the other table ran; the run reports the failure
        Assert.False(result.Succeeded);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(result.Jobs[0].Errors).Kind);
        Assert.False(File.Exists(Path.Combine(root, "secret.md")));
        Assert.Contains("- **API**:", File.ReadAllText(Path.Combine(root, "terms.md")));
    }

    /// <summary>
    ///     Test that a configuration table whose input pattern names a network share is refused before anything is
    ///     listed, and the other table still runs.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_NetworkPattern_RefusedAndOtherJobsRun()
    {
        // Arrange: one table names a share; the other reads a local dictionary
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "tables:\n  - input: \"//dictionarymark-test.invalid/share/*.yaml\"\n    output: share.md\n" +
            "  - input: terms.yaml\n    output: terms.md\n");
        var root = Path.GetDirectoryName(config)!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config));

        // Act
        var result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.AllowAll);

        // Assert: the refused table wrote nothing; the other table ran; the run reports the failure
        Assert.False(result.Succeeded);
        Assert.Equal(GenerationErrorKind.InvalidPattern, Assert.Single(result.Jobs[0].Errors).Kind);
        Assert.False(File.Exists(Path.Combine(root, "share.md")));
        Assert.Contains("- **API**:", File.ReadAllText(Path.Combine(root, "terms.md")));
    }

    /// <summary>
    ///     Test that a literal configuration input is judged before it is looked up: a missing file outside the allowed
    ///     root is denied (not reported as not found), a missing file inside it is not found, and the other table runs.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_LiteralInputs_JudgedBeforeLookup()
    {
        // Arrange: the config folder is the only allowed root; two tables name missing files, one outside and one inside
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "tables:\n  - input: ../other/missing.yaml\n    output: outside.md\n"
            + "  - input: missing.yaml\n    output: inside.md\n  - input: terms.yaml\n    output: terms.md\n");
        var root = Path.GetDirectoryName(config)!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.UnderRoots(root));

        // Assert: denied outside, not found inside, and the valid table ran
        var err = ErrorText(result);
        Assert.False(result.Succeeded);
        Assert.Contains("Error: table job 1 ('outside.md'): file-access-denied:", err);
        Assert.Contains("Error: table job 2 ('inside.md'): Input file 'missing.yaml' was not found.", err);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(result.Jobs[0].Errors).Kind);
        Assert.Equal(GenerationErrorKind.InputNotFound, Assert.Single(result.Jobs[1].Errors).Kind);
        Assert.DoesNotContain(root, err);
        Assert.Contains("- **API**:", File.ReadAllText(Path.Combine(root, "terms.md")));
    }

    /// <summary>
    ///     Test that the dictionary subsystem names a denied config input, a denied glob match and a denied output as
    ///     they were written (a glob match relative to the base directory), never by an absolute host path.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_DeniedConfigPaths_MessagesShowWrittenPaths()
    {
        // Arrange: the config folder is the only allowed root; one table per kind of denied path
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "more.yaml")), "CLI: Command Line Interface\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config,
            "tables:\n  - input: ../other/more.yaml\n    output: a.md\n"
            + "  - input: ../other/*.yaml\n    output: b.md\n"
            + "  - input: terms.yaml\n    output: ../out/c.md\n");
        var root = Path.GetDirectoryName(config)!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, FileAccessPolicy.UnderRoots(root));

        // Assert: every denial names the path as written and nothing of the host layout
        var err = ErrorText(result);
        Assert.False(result.Succeeded);
        Assert.Contains("table job 1 ('a.md'): file-access-denied: The file '../other/more.yaml' was denied", err);
        Assert.Contains("table job 2 ('b.md'): file-access-denied: The file '../other/more.yaml' was denied", err);
        Assert.Contains("table job 3 ('../out/c.md'): file-access-denied: The file '../out/c.md' was denied", err);
        Assert.DoesNotContain(tmpDir.DirectoryPath, err);
        Assert.False(Directory.Exists(tmpDir.GetFilePath("out")));
    }

    /// <summary>
    ///     Test that the dictionary subsystem judges the relative paths of a job whose base directory a config root key
    ///     relocates: an input and an output moved outside the allowed folder fail the job and write nothing.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_ConfigRootRelocatedCommandLineJob_DeniedOutsideRoots()
    {
        // Arrange: the config folder is the only allowed root; its root key (no tables) names a folder outside it
        using var tmpDir = new TestDirectory();
        var inside = tmpDir.GetFilePath(Path.Combine("config", "terms.yaml"));
        File.WriteAllText(inside, "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "secret.yaml")), "Secret: Hidden\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config, "root: ../other\n");
        var root = Path.GetDirectoryName(config)!;
        var file = ConfigFile.Load(config, allowEnvironmentVariables: false);
        var inputJob = TableJob.Create(
            null, ["secret.yaml"], inside + ".md", file.RootDirectory!, [file.Defaults], file.RootText, true, file.BaseDirectory);
        var outputJob = TableJob.Create(
            null, [inside], "result.md", file.RootDirectory!, [file.Defaults], file.RootText, true, file.BaseDirectory);
        var policy = FileAccessPolicy.UnderRoots(root);

        // Act
        var inputResult = DictionaryGenerator.Generate([inputJob], policy);
        var outputResult = DictionaryGenerator.Generate([outputJob], policy);

        // Assert: both are denied and nothing is written
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(inputResult.AllErrors).Kind);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(outputResult.AllErrors).Kind);
        Assert.False(File.Exists(inside + ".md"));
        Assert.False(File.Exists(tmpDir.GetFilePath(Path.Combine("other", "result.md"))));
    }

    /// <summary>
    ///     Gets every error line of a run, as <see cref="GenerationError.ToString"/> writes them, one per line.
    /// </summary>
    /// <param name="result">The generation result.</param>
    /// <returns>The error lines.</returns>
    private static string ErrorText(GenerationResult result) =>
        string.Join(Environment.NewLine, result.AllErrors.Select(error => error.ToString()));
}
