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

namespace DemaConsulting.DictionaryMark.Core.Tests.Configuration;

/// <summary>
///     Subsystem tests for the Configuration subsystem: a ConfigFile loaded from disk turned into runnable TableJob
///     instances, with the formatting precedence, the root key, the trusted folder and the environment-variable rules.
/// </summary>
[Collection("Sequential")]
public class ConfigurationSubsystemTests
{
    /// <summary>
    ///     Test that every table of a configuration file becomes a judged job, in file order, based on the file's folder.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_FromConfigFile_TablesBecomeJudgedJobs()
    {
        // Arrange: a configuration file with two tables
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n  - input: [b.yaml, c/*.yaml]\n    output: b.md\n");
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;

        // Act
        var jobs = TableJob.FromConfigFile(ConfigFile.Load(path));

        // Assert: one judged job per table, labeled, based on the file's folder
        Assert.Equal(2, jobs.Count);
        Assert.Equal(1, jobs[0].Index);
        Assert.Equal(2, jobs[1].Index);
        Assert.Equal("table job 1 ('a.md')", jobs[0].Label);
        Assert.Equal(["b.yaml", "c/*.yaml"], jobs[1].InputPatterns);
        Assert.All(jobs, job => Assert.True(job.HasJudgedPaths));
        Assert.All(jobs, job => Assert.Equal(folder, job.BaseDirectory));
    }

    /// <summary>
    ///     Test that a configuration file loaded through contained scope options is read when it lies inside the roots
    ///     and its tables become jobs, and is refused, naming the file, when it lies outside them.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_LoadConfig_ContainedScopeOptions_ConfinesTheFile()
    {
        // Arrange: the configuration file is inside the root "config"; a copy lies outside it
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n");
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var outside = tmpDir.GetFilePath("outside.yaml");
        File.Copy(path, outside);
        var fileAccess = new ScopeOptions { BaseDirectory = folder, LinkMode = LinkMode.Within, Roots = [folder] };

        // Act
        var jobs = TableJob.FromConfigFile(ConfigFile.Load("dictionarymark.yaml", fileAccess, allowEnvironmentVariables: false));
        var refused = Assert.Throws<InvalidOperationException>(
            () => ConfigFile.Load("../outside.yaml", fileAccess, allowEnvironmentVariables: false));

        // Assert
        var job = Assert.Single(jobs);
        Assert.Equal(folder, job.BaseDirectory);
        Assert.True(job.HasJudgedPaths);
        Assert.StartsWith($"Config file '{Path.GetFullPath(outside)}': cannot be read: ", refused.Message);
    }
    /// <summary>
    ///     Test that the caller's overrides win over a table's keys, which win over the file's defaults, and the built-in
    ///     defaults fill the rest.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_FromConfigFile_Precedence_OverridesThenTableThenDefaults()
    {
        // Arrange: defaults and a table that both set the section; the caller overrides the format
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir,
            "format: table\nsection: Defaults\nsort: alpha\n" +
            "tables:\n  - input: a.yaml\n    output: a.md\n    section: Table\n    format: bullets\n");
        var overrides = new FormattingSettings { Format = OutputFormat.Table };

        // Act
        var job = Assert.Single(TableJob.FromConfigFile(ConfigFile.Load(path), overrides));

        // Assert
        Assert.Equal(OutputFormat.Table, job.Options.Format);
        Assert.Equal("Table", job.Options.SectionHeading);
        Assert.Equal(SortOrder.Alphabetical, job.Options.SortOrder);
        Assert.Equal("Definition", job.Options.DefinitionHeader);
    }

    /// <summary>
    ///     Test that the file's root key becomes the base directory of its tables (kept as unnormalized text too), and
    ///     that a trusted root passed by the caller replaces it while the trusted folder stays the file's folder.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_FromConfigFile_RootKeyAndTrustedRoot_SetBaseDirectory()
    {
        // Arrange: a root key naming a sibling folder, and a trusted folder elsewhere
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "root: ../shared\ntables:\n  - input: a.yaml\n    output: a.md\n");
        var config = ConfigFile.Load(path);
        var trusted = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "trusted");

        // Act
        var fromKey = Assert.Single(TableJob.FromConfigFile(config));
        var fromCaller = Assert.Single(TableJob.FromConfigFile(config, rootDirectory: trusted));

        // Assert
        Assert.Equal(Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "shared"), fromKey.BaseDirectory);
        Assert.Equal(config.RootText, fromKey.BaseDirectoryText);
        Assert.Equal(trusted, fromCaller.BaseDirectory);
        Assert.Equal(trusted, fromCaller.BaseDirectoryText);
    }

    /// <summary>
    ///     Test that a configuration file without tables gives no jobs, while its defaults and root key stay available to
    ///     a job the caller builds, which then judges its relative paths.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_FromConfigFile_NoTables_CallerBuildsRelocatedJob()
    {
        // Arrange: defaults and a root key, no tables
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "format: table\nroot: ../shared\n");
        var config = ConfigFile.Load(path);

        // Act
        var jobs = TableJob.FromConfigFile(config);
        var job = TableJob.Create(
            null, ["terms.yaml"], null, config.RootDirectory!, [config.Defaults], config.RootText, true);

        // Assert: no table jobs; the caller's job takes the defaults and judges only relative paths
        Assert.Empty(jobs);
        Assert.Equal(OutputFormat.Table, job.Options.Format);
        Assert.True(job.RelativePathsJudged);
        Assert.True(job.IsJudged("terms.yaml"));
        Assert.False(job.IsJudged(Path.GetFullPath(tmpDir.DirectoryPath)));
    }

    /// <summary>
    ///     Test that a table whose column-width count does not match its table shape is reported with the file and the
    ///     table named.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_FromConfigFile_ColumnWidthMismatch_ThrowsNamingFileAndTable()
    {
        // Arrange: a terms table with three widths
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n    format: table\n    column-widths: [1, 2, 3]\n");
        var config = ConfigFile.Load(path);

        // Act
        var ex = Assert.Throws<ArgumentException>(() => TableJob.FromConfigFile(config));

        // Assert
        Assert.StartsWith($"Config file '{config.FilePath}': table job 1 ('a.md'): Column widths for terms tables", ex.Message);
    }

    /// <summary>
    ///     Test that a column width that is not positive, given by the caller's overrides for a configuration-file job, is
    ///     reported with the file and the table named.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_FromConfigFile_NonPositiveColumnWidth_ThrowsNamingFileAndTable()
    {
        // Arrange: a table rendered as a table, and caller overrides with a zero width
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n    format: table\n");
        var config = ConfigFile.Load(path);
        var overrides = new FormattingSettings { ColumnWidths = [0, 100] };

        // Act
        var ex = Assert.Throws<ArgumentException>(() => TableJob.FromConfigFile(config, overrides));

        // Assert
        Assert.Equal(
            $"Config file '{config.FilePath}': table job 1 ('a.md'): Column widths must be positive integers, but 0 was given.",
            ex.Message);
    }

    /// <summary>
    ///     Test that environment-variable references in a configuration file's paths are expanded when allowed, and are
    ///     refused with a message that names no caller option and no variable when they are disallowed.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_EnvironmentReferences_ExpandedOrRefused()
    {
        // Arrange: a root key that names a folder through a variable
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "root: ${DICTIONARYMARK_CONFIGURATION_TEST}\ntables:\n  - input: a.yaml\n    output: a.md\n");
        var target = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "target");
        Environment.SetEnvironmentVariable("DICTIONARYMARK_CONFIGURATION_TEST", target);
        try
        {
            // Act
            var allowed = Assert.Single(TableJob.FromConfigFile(ConfigFile.Load(path, allowEnvironmentVariables: true)));
            var refused = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path, allowEnvironmentVariables: false));

            // Assert
            Assert.Equal(target, allowed.BaseDirectory);
            Assert.EndsWith(
                "key 'root' must not contain environment variable references such as '${NAME}' while environment-variable " +
                "expansion is disabled for this configuration file; write the path literally",
                refused.Message);
            Assert.DoesNotContain("--", refused.Message);
            Assert.DoesNotContain("DICTIONARYMARK_CONFIGURATION_TEST", refused.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable("DICTIONARYMARK_CONFIGURATION_TEST", null);
        }
    }

    /// <summary>
    ///     Test that a refused environment-variable reference in the top-level root key is reported with the file and
    ///     the key only: a top-level root belongs to no table job, so no job is named.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_EnvironmentReferences_RootRefusalNamesFileAndKey()
    {
        // Arrange: a top-level root written through a variable
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "root: ${DICTIONARYMARK_CONFIGURATION_ROOT}/docs\ntables:\n  - input: a.yaml\n    output: a.md\n");

        // Act
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path, allowEnvironmentVariables: false));

        // Assert: the file and the key, no job, no variable
        Assert.StartsWith($"Config file '{Path.GetFullPath(path)}': key 'root' must not contain environment variable references", ex.Message);
        Assert.DoesNotContain("table job", ex.Message);
        Assert.DoesNotContain("DICTIONARYMARK_CONFIGURATION_ROOT", ex.Message);
    }

    /// <summary>
    ///     Test that a refused environment-variable reference in a table's input or output is reported with the file,
    ///     the table job and the key.
    /// </summary>
    [Fact]
    public void ConfigurationSubsystem_EnvironmentReferences_TableRefusalNamesFileTableAndKey()
    {
        // Arrange: one file whose second table names an input through a variable, one whose first table names its
        // output through a variable
        using var inputDir = new TestDirectory();
        using var outputDir = new TestDirectory();
        var inputConfig = WriteConfig(inputDir,
            "tables:\n  - input: a.yaml\n    output: a.md\n  - input: [b.yaml, \"${DICTIONARYMARK_CONFIGURATION_IN}/c.yaml\"]\n    output: b.md\n");
        var outputConfig = WriteConfig(outputDir, "tables:\n  - input: a.yaml\n    output: ${DICTIONARYMARK_CONFIGURATION_OUT}/a.md\n");

        // Act
        var input = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(inputConfig, allowEnvironmentVariables: false));
        var output = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(outputConfig, allowEnvironmentVariables: false));

        // Assert: the file, the table job and the key, never the variable
        Assert.StartsWith(
            $"Config file '{Path.GetFullPath(inputConfig)}': table job 2: key 'input' must not contain environment variable references",
            input.Message);
        Assert.StartsWith(
            $"Config file '{Path.GetFullPath(outputConfig)}': table job 1: key 'output' must not contain environment variable references",
            output.Message);
        Assert.DoesNotContain("DICTIONARYMARK_CONFIGURATION_IN", input.Message);
        Assert.DoesNotContain("DICTIONARYMARK_CONFIGURATION_OUT", output.Message);
    }

    /// <summary>Writes a configuration file into a "config" folder of the test folder and returns its path.</summary>
    /// <param name="tmpDir">The test folder.</param>
    /// <param name="content">The YAML content.</param>
    /// <returns>The path of the configuration file.</returns>
    private static string WriteConfig(TestDirectory tmpDir, string content)
    {
        var path = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(path, content);
        return path;
    }
}
