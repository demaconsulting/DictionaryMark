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
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Core.Tests;

/// <summary>
///     Unit tests for the TableJob class and its FormattingSettings layers.
/// </summary>
[Collection("Sequential")]
public class TableJobTests
{
    /// <summary>Base directory used by the tests; never accessed on disk.</summary>
    private static readonly string BaseDirectory = Path.GetTempPath();

    /// <summary>Test that the command-line layer overrides the job and default layers.</summary>
    [Fact]
    public void TableJob_Create_CommandLineLayer_OverridesJobAndDefaults()
    {
        // Arrange: three layers that all set the format and section heading
        var commandLine = new FormattingSettings { Format = OutputFormat.Table, SectionHeading = "CLI" };
        var job = new FormattingSettings { Format = OutputFormat.Bullets, SectionHeading = "Job", SortBy = SortOrder.Alphabetical };
        var defaults = new FormattingSettings { SectionHeading = "Defaults", HeadingDepth = 3 };

        // Act: create the job with the layers in precedence order
        var result = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [commandLine, job, defaults]);

        // Assert: the command line wins where it is set; lower layers fill the rest
        Assert.Equal(OutputFormat.Table, result.Options.Format);
        Assert.Equal("CLI", result.Options.SectionHeading);
        Assert.Equal(SortOrder.Alphabetical, result.Options.SortOrder);
        Assert.Equal(3, result.Options.HeadingDepth);
    }

    /// <summary>Test that the job layer overrides the default layer.</summary>
    [Fact]
    public void TableJob_Create_JobLayer_OverridesDefaults()
    {
        // Arrange: a job layer and a default layer that both set the definition header
        var job = new FormattingSettings { DefinitionHeader = "Meaning" };
        var defaults = new FormattingSettings { DefinitionHeader = "Description", UseHeader = "Prefer" };

        // Act: create the job without a command-line layer
        var result = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [null, job, defaults]);

        // Assert: the job wins; the defaults fill the rest
        Assert.Equal("Meaning", result.Options.DefinitionHeader);
        Assert.Equal("Prefer", result.Options.UseHeader);
    }

    /// <summary>Test that the built-in defaults apply when no layer sets a value.</summary>
    [Fact]
    public void TableJob_Create_NoLayers_UsesBuiltInDefaults()
    {
        // Act: create a command-line job without any layer
        var result = TableJob.Create(null, ["a.yaml"], null, BaseDirectory, []);

        // Assert: every option has its built-in default
        Assert.Equal(OutputFormat.Bullets, result.Options.Format);
        Assert.Null(result.Options.SectionHeading);
        Assert.Equal(1, result.Options.HeadingDepth);
        Assert.Equal(SortOrder.FileOrder, result.Options.SortOrder);
        Assert.Equal(InputKind.Terms, result.Options.Kind);
        Assert.Equal("Term", result.Options.TermHeader);
        Assert.Equal("Definition", result.Options.DefinitionHeader);
        Assert.Equal("Use instead", result.Options.UseHeader);
        Assert.Equal("Where it was used", result.Options.WhereHeader);
        Assert.Null(result.Options.ColumnWidths);
        Assert.Null(result.OutputFile);
        Assert.Equal(BaseDirectory, result.BaseDirectory);
    }

    /// <summary>Test that the deprecated kind uses "Not used" when no layer sets the term header.</summary>
    [Fact]
    public void TableJob_Create_DeprecatedWithoutTermHeader_UsesNotUsed()
    {
        // Arrange: a default layer selecting the deprecated kind
        var defaults = new FormattingSettings { Kind = InputKind.Deprecated };

        // Act: create jobs with and without an explicit term header
        var implicitHeader = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [null, null, defaults]);
        var explicitHeader = TableJob.Create(
            1, ["a.yaml"], "out.md", BaseDirectory, [null, new FormattingSettings { TermHeader = "Avoid" }, defaults]);

        // Assert: "Not used" applies only when no term header was given
        Assert.Equal("Not used", implicitHeader.Options.TermHeader);
        Assert.Equal("Avoid", explicitHeader.Options.TermHeader);
    }

    /// <summary>Test that a terms table with three widths is rejected.</summary>
    [Fact]
    public void TableJob_Create_TermsWithThreeWidths_Throws()
    {
        // Arrange: a terms table with three widths
        var layer = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [1, 2, 3] };

        // Act: create the job
        var ex = Assert.Throws<ArgumentException>(() => TableJob.Create(2, ["a.yaml"], "out.md", BaseDirectory, [layer]));

        // Assert: the message names the job and the required count
        Assert.Contains("table job 2 ('out.md')", ex.Message);
        Assert.Contains("terms tables require exactly 2 values", ex.Message);
    }

    /// <summary>Test that a deprecated table with two widths is rejected.</summary>
    [Fact]
    public void TableJob_Create_DeprecatedWithTwoWidths_Throws()
    {
        // Arrange: a deprecated table with two widths
        var layer = new FormattingSettings { Format = OutputFormat.Table, Kind = InputKind.Deprecated, ColumnWidths = [1, 2] };

        // Act: create the command-line job
        var ex = Assert.Throws<ArgumentException>(() => TableJob.Create(null, ["a.yaml"], null, BaseDirectory, [layer]));

        // Assert: the message names the required count
        Assert.Contains("deprecated tables require exactly 3 values", ex.Message);
    }

    /// <summary>Test that bullet output silently ignores widths of any count.</summary>
    [Fact]
    public void TableJob_Create_BulletsWithMismatchedWidths_IgnoresWidths()
    {
        // Arrange: bullet output with three widths for a terms dictionary
        var layer = new FormattingSettings { Format = OutputFormat.Bullets, ColumnWidths = [1, 2, 3] };

        // Act: create the job
        var result = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [layer]);

        // Assert: no error and no widths reach the formatter
        Assert.Null(result.Options.ColumnWidths);
    }

    /// <summary>Test that a matching width count reaches the formatting options.</summary>
    [Fact]
    public void TableJob_Create_TableWithMatchingWidths_SetsColumnWidths()
    {
        // Arrange: a terms table with two widths
        var layer = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [25, 75] };

        // Act: create the job
        var result = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [layer]);

        // Assert: the widths are passed on
        Assert.Equal([25, 75], result.Options.ColumnWidths!);
    }

    /// <summary>Test that a config job is labeled with its index and output, and a command-line job is not.</summary>
    [Fact]
    public void TableJob_Create_Label_NamesIndexAndOutput()
    {
        // Act: create a config job and a command-line job
        var configJob = TableJob.Create(3, ["a.yaml", "b.yaml"], "docs/out.md", BaseDirectory, []);
        var commandLineJob = TableJob.Create(null, ["a.yaml"], "out.md", BaseDirectory, []);

        // Assert: only the config job has a label, naming its index and output as written
        Assert.Equal("table job 3 ('docs/out.md')", configJob.Label);
        Assert.Equal(3, configJob.Index);
        Assert.Equal(["a.yaml", "b.yaml"], configJob.InputPatterns);
        Assert.Null(commandLineJob.Label);
        Assert.Null(commandLineJob.Index);
    }

    /// <summary>Test that a job without inputs is rejected.</summary>
    [Fact]
    public void TableJob_Create_NoInputs_Throws()
    {
        // Act / Assert: an empty input list is rejected
        Assert.Throws<ArgumentException>(() => TableJob.Create(1, [], "out.md", BaseDirectory, []));
    }

    /// <summary>Test that a config-table job judges every path, relative or absolute.</summary>
    [Fact]
    public void TableJob_IsJudged_ConfigTableJob_JudgesEveryPath()
    {
        // Arrange: a configuration-table job
        var job = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, []);

        // Act: ask about a relative and an absolute path
        var relative = job.IsJudged("a.yaml");
        var absolute = job.IsJudged(Path.GetFullPath("a.yaml"));

        // Assert: both are judged and the job has judged paths
        Assert.True(relative);
        Assert.True(absolute);
        Assert.True(job.HasJudgedPaths);
    }

    /// <summary>Test that a command-line job under the config root judges only the relative paths.</summary>
    [Fact]
    public void TableJob_IsJudged_CommandLineJobUnderConfigRoot_JudgesRelativePathsOnly()
    {
        // Arrange: a command-line job whose base directory is the config file's root key
        var job = TableJob.Create(null, ["a.yaml"], "out.md", BaseDirectory, [], null, true);

        // Act: ask about a relative and an absolute path
        var relative = job.IsJudged("a.yaml");
        var absolute = job.IsJudged(Path.GetFullPath("a.yaml"));

        // Assert: only the path the root key would move is judged
        Assert.True(relative);
        Assert.False(absolute);
        Assert.True(job.RelativePathsJudged);
        Assert.True(job.HasJudgedPaths);
    }

    /// <summary>Test that a command-line job without a config root judges nothing.</summary>
    [Fact]
    public void TableJob_IsJudged_CommandLineJobWithoutConfigRoot_JudgesNothing()
    {
        // Arrange: a command-line job whose base directory is not the config file's root key
        var job = TableJob.Create(null, ["a.yaml"], "out.md", BaseDirectory, []);

        // Act: ask about a relative and an absolute path
        var relative = job.IsJudged("a.yaml");
        var absolute = job.IsJudged(Path.GetFullPath("a.yaml"));

        // Assert: nothing is judged
        Assert.False(relative);
        Assert.False(absolute);
        Assert.False(job.RelativePathsJudged);
        Assert.False(job.HasJudgedPaths);
    }

    /// <summary>Test that the non-null members of the higher layer win in a merge.</summary>
    [Fact]
    public void FormattingSettings_Over_NonNullWins()
    {
        // Arrange: a higher and a lower layer with overlapping members
        var higher = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [1, 2] };
        var lower = new FormattingSettings { Format = OutputFormat.Bullets, Kind = InputKind.Deprecated, WhereHeader = "Seen" };

        // Act: merge the higher layer over the lower one
        var merged = higher.Over(lower);

        // Assert: higher values win; lower values fill the gaps
        Assert.Equal(OutputFormat.Table, merged.Format);
        Assert.Equal(InputKind.Deprecated, merged.Kind);
        Assert.Equal("Seen", merged.WhereHeader);
        Assert.Equal([1, 2], merged.ColumnWidths!);
        Assert.Null(merged.TermHeader);
    }

    /// <summary>Test that a layer keeps a read-only copy of the column widths it was given.</summary>
    [Fact]
    public void FormattingSettings_ColumnWidths_MutableSource_KeepsReadOnlyCopy()
    {
        // Arrange: a layer built from a list the caller still holds
        var source = new List<int> { 1, 2 };
        var layer = new FormattingSettings { ColumnWidths = source };

        // Act: change the caller's list after the layer was built
        source[0] = 9;

        // Assert: the layer is unchanged and its widths cannot be cast back to a mutable list
        Assert.NotNull(layer.ColumnWidths);
        Assert.Equal([1, 2], layer.ColumnWidths);
        Assert.False(layer.ColumnWidths is List<int>);
        Assert.True(((ICollection<int>)layer.ColumnWidths).IsReadOnly);
    }

    /// <summary>Test that a job keeps a read-only copy of the input patterns it was given.</summary>
    [Fact]
    public void TableJob_Create_MutableSource_KeepsReadOnlyInputPatterns()
    {
        // Arrange: a job built from an array the caller still holds
        var source = new[] { "a.yaml" };
        var job = TableJob.Create(null, source, null, BaseDirectory, []);

        // Act: change the caller's array after the job was built
        source[0] = "b.yaml";

        // Assert: the job is unchanged and its patterns cannot be cast back to a mutable array
        Assert.Equal(["a.yaml"], job.InputPatterns);
        Assert.False(job.InputPatterns is string[]);
        Assert.True(((ICollection<string>)job.InputPatterns).IsReadOnly);
    }

    /// <summary>Test that a zero or negative column width is rejected even when the count matches.</summary>
    [Fact]
    public void TableJob_Create_NonPositiveWidth_Throws()
    {
        // Arrange: a terms table with a zero width and one with a negative width
        var zero = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [0, 75] };
        var negative = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [25, -1] };

        // Act: create the jobs
        var zeroEx = Assert.Throws<ArgumentException>(() => TableJob.Create(3, ["a.yaml"], "out.md", BaseDirectory, [zero]));
        var negativeEx = Assert.Throws<ArgumentException>(() => TableJob.Create(null, ["a.yaml"], null, BaseDirectory, [negative]));

        // Assert: the messages name the job when it has a label and the offending width
        Assert.Equal("table job 3 ('out.md'): Column widths must be positive integers, but 0 was given.", zeroEx.Message);
        Assert.Equal("Column widths must be positive integers, but -1 was given.", negativeEx.Message);
    }

    /// <summary>
    ///     Test that a configuration file becomes one job per table, layered as overrides, table and defaults, with the
    ///     configuration root key as the base directory unless a root directory is given.
    /// </summary>
    [Fact]
    public void TableJob_FromConfigFile_Tables_CreatesJobPerTableWithLayersAndRoot()
    {
        // Arrange: a configuration with defaults, a root key and two tables, one of which sets its own format
        using var tmpDir = new TemporaryDirectory();
        var path = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(path,
            "root: ../data\nsection: Defaults\nsort: alpha\n" +
            "tables:\n  - input: a.yaml\n    output: a.md\n    format: table\n    section: Table\n" +
            "  - input: b.yaml\n    output: b.md\n");
        var config = ConfigFile.Load(path);
        var overrides = new FormattingSettings { SectionHeading = "Override" };
        var other = tmpDir.GetFilePath("other");

        // Act: create the jobs with and without a root directory
        var jobs = TableJob.FromConfigFile(config, overrides);
        var rooted = TableJob.FromConfigFile(config, rootDirectory: other);

        // Assert: one labeled job per table; overrides win over the table, which wins over the defaults
        Assert.Equal(2, jobs.Count);
        Assert.Equal("table job 1 ('a.md')", jobs[0].Label);
        Assert.Equal("table job 2 ('b.md')", jobs[1].Label);
        Assert.Equal(OutputFormat.Table, jobs[0].Options.Format);
        Assert.Equal(OutputFormat.Bullets, jobs[1].Options.Format);
        Assert.All(jobs, job => Assert.Equal("Override", job.Options.SectionHeading));
        Assert.All(jobs, job => Assert.Equal(SortOrder.Alphabetical, job.Options.SortOrder));
        Assert.All(jobs, job => Assert.Equal(config.RootDirectory, job.BaseDirectory));
        Assert.Equal("Table", rooted[0].Options.SectionHeading);
        Assert.All(rooted, job => Assert.Equal(other, job.BaseDirectory));
    }

    /// <summary>Test that a table job error from a configuration file is prefixed with the configuration file path.</summary>
    [Fact]
    public void TableJob_FromConfigFile_InvalidTable_PrefixesConfigPath()
    {
        // Arrange: a table whose column-width count does not match its table shape
        using var tmpDir = new TemporaryDirectory();
        var path = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(path, "tables:\n  - input: a.yaml\n    output: a.md\n    format: table\n    column-widths: [1, 2, 3]\n");
        var config = ConfigFile.Load(path);

        // Act: create the jobs
        var ex = Assert.Throws<ArgumentException>(() => TableJob.FromConfigFile(config));

        // Assert: the message names the configuration file and the job
        Assert.StartsWith($"Config file '{config.FilePath}': table job 1 ('a.md'): ", ex.Message);
    }
}
