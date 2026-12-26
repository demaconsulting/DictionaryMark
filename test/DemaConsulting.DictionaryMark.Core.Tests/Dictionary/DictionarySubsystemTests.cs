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
using DemaConsulting.FileScope;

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
        var result = DictionaryGenerator.Generate([job], TestScopes.Any);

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
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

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
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(root));

        // Assert: the denied table wrote nothing; the other table ran; the run reports the failure
        Assert.False(result.Succeeded);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, Assert.Single(result.Jobs[0].Errors).Kind);
        Assert.False(File.Exists(Path.Combine(root, "secret.md")));
        Assert.Contains("- **API**:", File.ReadAllText(Path.Combine(root, "terms.md")));
    }

    /// <summary>
    ///     Test that a configuration-table job whose allowed folder is on a file system that is not known to be local
    ///     (Linux's <c>/proc</c>) runs when the caller accepts reduced guarantees and reports them. Linux only.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees()
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self"))
        {
            Assert.Skip("This scenario needs Linux and its /proc file system.");
        }

        // Arrange: a configuration file with one table that reads /proc/meminfo and writes in the config folder
        using var tmpDir = new TestDirectory();
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config, "tables:\n  - input: /proc/meminfo\n    output: memory.md\n");
        var root = Path.GetDirectoryName(Path.GetFullPath(config))!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));
        var fileAccess = TestScopes.Within("/proc", root) with { AcceptReducedGuarantees = true };

        // Act
        var result = DictionaryGenerator.Generate(jobs, fileAccess);

        // Assert: the table ran, its output was written, and the reduced guarantees are reported
        Assert.True(result.Succeeded, string.Join(Environment.NewLine, result.AllErrors));
        Assert.True(result.Jobs[0].ReducedGuarantees);
        Assert.True(result.ReducedGuarantees);
        Assert.Contains("MemTotal", File.ReadAllText(Path.Combine(root, "memory.md")));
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
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Any);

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
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(root));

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
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(root));

        // Assert: every denial names the path as written and nothing of the host layout
        var err = ErrorText(result);
        Assert.False(result.Succeeded);
        Assert.Contains("table job 1 ('a.md'): file-access-denied: The file '../other/more.yaml' was denied", err);
        Assert.Contains("table job 2 ('b.md'): file-access-denied: The path '../other' was denied", err);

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
            null, ["secret.yaml"], inside + ".md", file.RootDirectory!, [file.Defaults], file.RootText, true);
        var outputJob = TableJob.Create(
            null, [inside], "result.md", file.RootDirectory!, [file.Defaults], file.RootText, true);
        var policy = TestScopes.Within(root);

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
    ///     Test that a deprecated-terms table uses all three column widths when any entry has a where value, and rescales
    ///     the first two over their own total when the Where column is dropped.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_DeprecatedTable_ColumnWidths_RescaledWithoutWhereAndAllThreeWithWhere()
    {
        // Arrange: one deprecated file with a where value and one without; widths 20:30:50
        using var tmpDir = new TestDirectory();
        var withWhere = tmpDir.GetFilePath("with-where.yaml");
        var withoutWhere = tmpDir.GetFilePath("without-where.yaml");
        File.WriteAllText(withWhere, "bench mode: { use: Test Mode, where: Product A }\n");
        File.WriteAllText(withoutWhere, "bench mode: { use: Test Mode }\n");
        var settings = new FormattingSettings { Kind = InputKind.Deprecated, Format = OutputFormat.Table, ColumnWidths = [20, 30, 50] };

        // Act
        var three = DictionaryGenerator.GenerateJob(TableJob.ForInputs([withWhere], tmpDir.DirectoryPath, settings), TestScopes.Any);
        var two = DictionaryGenerator.GenerateJob(TableJob.ForInputs([withoutWhere], tmpDir.DirectoryPath, settings), TestScopes.Any);

        // Assert: 20/30/50 dashes with the Where column; 20:30 rescaled to 40/60 dashes without it
        Assert.True(three.Succeeded);
        Assert.Contains($"| :{new string('-', 20)} | :{new string('-', 30)} | :{new string('-', 50)} |", three.Markdown);
        Assert.Contains("| bench mode | Test Mode | Product A |", three.Markdown);
        Assert.True(two.Succeeded);
        Assert.Contains($"| :{new string('-', 40)} | :{new string('-', 60)} |{Environment.NewLine}", two.Markdown);
        Assert.Contains("| bench mode | Test Mode |", two.Markdown);
        Assert.DoesNotContain("Where", two.Markdown);
    }

    /// <summary>
    ///     Test that invalid YAML in a judged input (a configuration table's glob match) is reported with the match as
    ///     written relative to the base folder, never with the host path the YAML loader quotes.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_InvalidYamlInJudgedInput_MessageShowsWrittenPath()
    {
        // Arrange: a table whose glob matches a malformed glossary
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "glossary", "bad.yaml")), "Alpha: [unclosed\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config, "tables:\n  - input: glossary/*.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(root));

        // Assert
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.InvalidDictionary, error.Kind);
        Assert.StartsWith("Invalid YAML in file 'glossary/bad.yaml': ", error.Message);
        Assert.DoesNotContain(tmpDir.DirectoryPath, error.Message);
    }

    /// <summary>
    ///     Test that a conflict between two judged inputs matched by a glob names both files as written relative to the
    ///     base folder, never by their host paths.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_ConflictBetweenJudgedInputs_MessageShowsWrittenPaths()
    {
        // Arrange: a table whose glob matches two glossaries defining one term differently
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "glossary", "a.yaml")), "API: One\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "glossary", "b.yaml")), "API: Two\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config, "tables:\n  - input: glossary/*.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(root));

        // Assert
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.Conflict, error.Kind);
        Assert.Equal("Conflict: term 'API' differs in definition between glossary/a.yaml and glossary/b.yaml.", error.Message);
        Assert.False(File.Exists(Path.Combine(root, "out.md")));
    }

    /// <summary>
    ///     Test that a judged input that exists but cannot be opened (no read permission) is a read failure naming the
    ///     input as written, not a missing input and not its host path. Linux and macOS only, where a file's read
    ///     permission can be removed without changing access-control lists; skipped where permissions are not enforced.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_UnreadableJudgedInput_MessageShowsWrittenPath()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip(FileTestSupport.UnixOnly);
            return;
        }

        // Arrange: a table input whose owner may not read it
        using var tmpDir = new TestDirectory();
        var input = tmpDir.GetFilePath(Path.Combine("config", "terms.yaml"));
        File.WriteAllText(input, "API: Application Programming Interface\n");
        File.SetUnixFileMode(input, UnixFileMode.None);
        try
        {
            if (CanRead(input))
            {
                Assert.Skip(FileTestSupport.PermissionsNotEnforced);
            }

            var root = Path.GetFullPath(tmpDir.GetFilePath("config"));
            var job = TableJob.Create(1, ["terms.yaml"], "out.md", root, []);

            // Act
            var result = DictionaryGenerator.GenerateJob(job, TestScopes.Within(root));

            // Assert
            var error = Assert.Single(result.Errors);
            Assert.Equal(GenerationErrorKind.ReadFailed, error.Kind);
            Assert.Equal("Failed to read file 'terms.yaml': The file 'terms.yaml' cannot be read.", error.Message);
            Assert.False(File.Exists(Path.Combine(root, "out.md")));
        }
        finally
        {
            File.SetUnixFileMode(input, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    /// <summary>
    ///     Test that every failure of a job whose relative paths a configuration file's root key relocates names the
    ///     paths as written: a missing input, invalid YAML, a conflict, an input that is a folder and an output that
    ///     cannot be written; no message reveals where the root sits on the host.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_RootRelocatedJobFailures_MessagesShowWrittenPaths()
    {
        // Arrange: a configuration file whose root key names a sibling folder holding the fixtures
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "bad.yaml")), "Alpha: [unclosed\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "a.yaml")), "API: One\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "b.yaml")), "API: Two\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "good.yaml")), "API: One\n");
        Directory.CreateDirectory(tmpDir.GetFilePath(Path.Combine("shared", "folder.yaml")));
        Directory.CreateDirectory(tmpDir.GetFilePath(Path.Combine("shared", "out.md")));
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config, "root: ../shared\n");
        var file = ConfigFile.Load(config, allowEnvironmentVariables: false);
        TableJob Relocated(IReadOnlyList<string> inputs, string? output = null) => TableJob.Create(
            null, inputs, output, file.RootDirectory!, [file.Defaults], file.RootText, true);

        // Act
        var result = DictionaryGenerator.Generate(
            [
                Relocated(["missing.yaml"]),
                Relocated(["bad.yaml"]),
                Relocated(["a.yaml", "b.yaml"]),
                Relocated(["folder.yaml"]),
                Relocated(["good.yaml"], "out.md"),
            ],
            TestScopes.Any);

        // Assert: each message names the paths as written and none names the root folder
        Assert.Equal("Input file 'missing.yaml' was not found.", Assert.Single(result.Jobs[0].Errors).Message);
        Assert.StartsWith("Invalid YAML in file 'bad.yaml': ", Assert.Single(result.Jobs[1].Errors).Message);
        Assert.Equal("Conflict: term 'API' differs in definition between a.yaml and b.yaml.", Assert.Single(result.Jobs[2].Errors).Message);
        Assert.Equal("Failed to read file 'folder.yaml': The file 'folder.yaml' is not a regular file.", Assert.Single(result.Jobs[3].Errors).Message);
        Assert.StartsWith("Failed to write output file 'out.md': ", Assert.Single(result.Jobs[4].Errors).Message);
        Assert.All(result.AllErrors, error => Assert.DoesNotContain(tmpDir.DirectoryPath, error.Message));
    }

    /// <summary>
    ///     Test that a judged output the operating system refuses to write is reported with the output as written, not
    ///     with the host path the operating system quotes.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_FailedJudgedOutput_MessageShowsWrittenPath()
    {
        // Arrange: the output names an existing folder, so the write fails
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        Directory.CreateDirectory(tmpDir.GetFilePath(Path.Combine("config", "out", "terms.md")));
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config, "tables:\n  - input: terms.yaml\n    output: out/terms.md\n");
        var root = Path.GetDirectoryName(config)!;
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(config, allowEnvironmentVariables: false));

        // Act
        var result = DictionaryGenerator.Generate(jobs, TestScopes.Within(root));

        // Assert
        var error = Assert.Single(result.Jobs[0].Errors);
        Assert.Equal(GenerationErrorKind.OutputFailed, error.Kind);
        Assert.StartsWith("Failed to write output file 'out/terms.md': ", error.Message);
        Assert.DoesNotContain(tmpDir.DirectoryPath, error.Message);
    }

    /// <summary>
    ///     Test that a fully trusted job (paths from the caller, never judged) names its files by their full paths in
    ///     every message: a missing input, invalid YAML, a conflict and a failed output.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_TrustedJobPaths_MessagesShowFullPath()
    {
        // Arrange: trusted jobs given absolute paths, one per kind of failure
        using var tmpDir = new TestDirectory();
        var missing = Path.GetFullPath(tmpDir.GetFilePath("missing.yaml"));
        var bad = Path.GetFullPath(tmpDir.GetFilePath("bad.yaml"));
        var a = Path.GetFullPath(tmpDir.GetFilePath("a.yaml"));
        var b = Path.GetFullPath(tmpDir.GetFilePath("b.yaml"));
        var good = Path.GetFullPath(tmpDir.GetFilePath("good.yaml"));
        var folderOutput = Path.GetFullPath(tmpDir.GetFilePath("out.md"));
        File.WriteAllText(bad, "Alpha: [unclosed\n");
        File.WriteAllText(a, "API: One\n");
        File.WriteAllText(b, "API: Two\n");
        File.WriteAllText(good, "API: One\n");
        Directory.CreateDirectory(folderOutput);

        // Act
        var result = DictionaryGenerator.Generate(
            [
                TableJob.ForInputs([missing], tmpDir.DirectoryPath),
                TableJob.ForInputs([bad], tmpDir.DirectoryPath),
                TableJob.ForInputs([a, b], tmpDir.DirectoryPath),
                TableJob.ForInputs([good], tmpDir.DirectoryPath, outputFile: folderOutput),
            ],
            TestScopes.Any);

        // Assert: each message names the full path
        Assert.Equal($"Input file '{missing}' was not found.", Assert.Single(result.Jobs[0].Errors).Message);
        Assert.StartsWith($"Invalid YAML in file '{bad}': ", Assert.Single(result.Jobs[1].Errors).Message);
        Assert.Equal($"Conflict: term 'API' differs in definition between {a} and {b}.", Assert.Single(result.Jobs[2].Errors).Message);
        Assert.StartsWith($"Failed to write output file '{folderOutput}': ", Assert.Single(result.Jobs[3].Errors).Message);
    }

    /// <summary>
    ///     Test that the dictionary subsystem does not judge trusted paths: a caller's own job, and the absolute paths of
    ///     a job whose base directory a config root key relocates, read and write outside the allowed folder.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_FileAccess_TrustedPaths_AreNotJudged()
    {
        // Arrange: the config folder is the only allowed root; the dictionary and the outputs lie outside it
        using var tmpDir = new TestDirectory();
        var outside = Path.GetFullPath(tmpDir.GetFilePath(Path.Combine("other", "terms.yaml")));
        File.WriteAllText(outside, "API: Application Programming Interface\n");
        var config = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(config, "root: ../shared\n");
        var root = Path.GetDirectoryName(Path.GetFullPath(config))!;
        var file = ConfigFile.Load(config, allowEnvironmentVariables: false);
        var callerOutput = Path.Combine(Path.GetDirectoryName(outside)!, "caller", "terms.md");
        var relocatedOutput = Path.Combine(Path.GetDirectoryName(outside)!, "relocated", "terms.md");
        var callerJob = TableJob.ForInputs([outside], tmpDir.DirectoryPath, outputFile: callerOutput);
        var relocatedJob = TableJob.Create(
            null, [outside], relocatedOutput, file.RootDirectory!, [file.Defaults], file.RootText, true);

        // Act
        var result = DictionaryGenerator.Generate([callerJob, relocatedJob], TestScopes.Within(root));

        // Assert: both jobs read the outside dictionary and wrote their outside outputs
        Assert.True(result.Succeeded);
        Assert.Contains("- **API**:", File.ReadAllText(callerOutput));
        Assert.Contains("- **API**:", File.ReadAllText(relocatedOutput));
    }

    /// <summary>
    ///     Test that the dictionary subsystem writes a job's output atomically: an existing output is replaced by the new
    ///     Markdown, and an output path that is a second hard link of another file is replaced without changing that
    ///     file.
    /// </summary>
    [Fact]
    public void DictionarySubsystem_Output_ExistingFileAndHardLink_ReplacedAtomically()
    {
        // Arrange: an old output, and a second output that is a hard link of keep.md
        using var scratch = ScratchDirectory.Create("dictionarymark-");
        var input = scratch.WriteText("terms.yaml", "API: Application Programming Interface\n");
        var existing = scratch.WriteText("existing.md", "old\n");
        scratch.WriteText("keep.md", "kept\n");
        if (!scratch.TryCreateLink(LinkKind.HardLink, "linked.md", "keep.md", out var linked, out var reason))
        {
            Assert.Skip("Hard links cannot be created in this environment: " + reason);
        }

        // Act
        var result = DictionaryGenerator.Generate(
            [
                TableJob.ForInputs([input], scratch.Path, outputFile: existing),
                TableJob.ForInputs([input], scratch.Path, outputFile: linked),
            ],
            TestScopes.Any);

        // Assert: both outputs hold the Markdown; keep.md is unchanged
        Assert.True(result.Succeeded);
        Assert.Contains("- **API**:", File.ReadAllText(existing));
        Assert.Contains("- **API**:", File.ReadAllText(linked));
        Assert.Equal("kept\n", File.ReadAllText(scratch.PathOf("keep.md")));
    }
    /// <summary>
    ///     Determines whether the current user can open a file for reading.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <returns><see langword="true"/> when the file can be opened.</returns>
    private static bool CanRead(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Gets every error line of a run, as <see cref="GenerationError.ToString"/> writes them, one per line.
    /// </summary>
    /// <param name="result">The generation result.</param>
    /// <returns>The error lines.</returns>
    private static string ErrorText(GenerationResult result) =>
        string.Join(Environment.NewLine, result.AllErrors.Select(error => error.ToString()));
}
