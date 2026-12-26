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
using DemaConsulting.DictionaryMark.Dictionary;

namespace DemaConsulting.DictionaryMark.Core.Tests.Configuration;

/// <summary>
///     Unit tests for the TableJob class and its FormattingSettings layers.
/// </summary>
public class TableJobTests
{
    /// <summary>Base directory used by the tests; never accessed on disk.</summary>
    private static readonly string BaseDirectory = Path.GetTempPath();

    /// <summary>Test that ForInputs creates a trusted job without an index, label or configuration folder.</summary>
    [Fact]
    public void TableJob_ForInputs_SettingsAndOutput_CreatesTrustedJob()
    {
        // Arrange: table settings and an output file
        var settings = new FormattingSettings { Format = OutputFormat.Table, SortBy = SortOrder.Alphabetical };

        // Act
        var job = TableJob.ForInputs(["a.yaml", "b/*.yaml"], BaseDirectory, settings, "out.md");

        // Assert: the paths are kept as written and nothing is judged
        Assert.Null(job.Index);
        Assert.Null(job.Label);
        Assert.Null(job.ConfigDirectory);
        Assert.Equal(["a.yaml", "b/*.yaml"], job.InputPatterns);
        Assert.Equal("out.md", job.OutputFile);
        Assert.Equal(BaseDirectory, job.BaseDirectory);
        Assert.Equal(BaseDirectory, job.BaseDirectoryText);
        Assert.False(job.HasJudgedPaths);
        Assert.Equal(OutputFormat.Table, job.Options.Format);
        Assert.Equal(SortOrder.Alphabetical, job.Options.SortOrder);
    }

    /// <summary>Test that ForInputs without settings and output uses the built-in defaults and returns the Markdown only.</summary>
    [Fact]
    public void TableJob_ForInputs_NoSettings_UsesBuiltInDefaults()
    {
        // Act
        var job = TableJob.ForInputs(["a.yaml"], BaseDirectory);

        // Assert
        Assert.Null(job.OutputFile);
        Assert.Equal(OutputFormat.Bullets, job.Options.Format);
        Assert.Equal("Term", job.Options.TermHeader);
    }

    /// <summary>Test that ForInputs rejects an empty input list.</summary>
    [Fact]
    public void TableJob_ForInputs_NoInputs_Throws()
    {
        // Act / Assert
        Assert.Throws<ArgumentException>(() => TableJob.ForInputs([], BaseDirectory));
    }

    /// <summary>Test that Create keeps the trusted configuration folder of the job.</summary>
    [Fact]
    public void TableJob_Create_ConfigDirectory_IsKept()
    {
        // Arrange
        var configDirectory = Path.Combine(BaseDirectory, "config");

        // Act
        var job = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [], configDirectory: configDirectory);

        // Assert
        Assert.Equal(configDirectory, job.ConfigDirectory);
    }

    /// <summary>Test that Create copies the input list, so a later change of the caller's list does not change the job.</summary>
    [Fact]
    public void TableJob_Create_InputList_IsCopied()
    {
        // Arrange
        var inputs = new List<string> { "a.yaml" };

        // Act
        var job = TableJob.Create(null, inputs, null, BaseDirectory, []);
        inputs.Add("b.yaml");

        // Assert
        Assert.Equal(["a.yaml"], job.InputPatterns);
    }

    /// <summary>Test that FromConfigFile rejects a null configuration.</summary>
    [Fact]
    public void TableJob_FromConfigFile_NullConfig_ThrowsArgumentNullException()
    {
        // Act / Assert
        Assert.Throws<ArgumentNullException>(() => TableJob.FromConfigFile(null!));
    }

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

    /// <summary>Test that a table whose widths hold zero or a negative value is rejected, naming the job.</summary>
    /// <param name="kind">The input kind of the table.</param>
    /// <param name="widths">The column widths, holding one non-positive value.</param>
    /// <param name="shown">The non-positive value the message names.</param>
    [Theory]
    [InlineData(InputKind.Terms, new[] { 0, 100 }, 0)]
    [InlineData(InputKind.Terms, new[] { 0, 0 }, 0)]
    [InlineData(InputKind.Terms, new[] { 25, -1 }, -1)]
    [InlineData(InputKind.Deprecated, new[] { 1, 0, 1 }, 0)]
    public void TableJob_Create_NonPositiveColumnWidth_ThrowsNamingJob(InputKind kind, int[] widths, int shown)
    {
        // Arrange: a table layer with a non-positive width and the right count
        var layer = new FormattingSettings { Format = OutputFormat.Table, Kind = kind, ColumnWidths = widths };

        // Act
        var ex = Assert.Throws<ArgumentException>(() => TableJob.Create(2, ["a.yaml"], "out.md", BaseDirectory, [layer]));

        // Assert: the message names the job and the offending width
        Assert.Equal($"table job 2 ('out.md'): Column widths must be positive integers, but {shown} was given.", ex.Message);
    }

    /// <summary>Test that the smallest positive width (1) is accepted at the boundary.</summary>
    [Fact]
    public void TableJob_Create_ColumnWidthOfOne_IsAccepted()
    {
        // Arrange: a terms table whose widths are both the smallest positive value
        var layer = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = [1, 1] };

        // Act
        var job = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [layer]);

        // Assert
        Assert.Equal([1, 1], job.Options.ColumnWidths!);
    }

    /// <summary>Test that the input patterns a job exposes cannot be changed through the exposed list.</summary>
    [Fact]
    public void TableJob_InputPatterns_CannotBeChangedThroughTheExposedList()
    {
        // Arrange
        var job = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, []);

        // Act / Assert: writing through a cast to a mutable list throws, and the job keeps its patterns
        var list = Assert.IsAssignableFrom<IList<string>>(job.InputPatterns);
        Assert.Throws<NotSupportedException>(() => list[0] = "other.yaml");
        Assert.Throws<NotSupportedException>(() => list.Add("b.yaml"));
        Assert.Equal(["a.yaml"], job.InputPatterns);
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

    /// <summary>Test that a null input list is rejected with ArgumentNullException.</summary>
    [Fact]
    public void TableJob_Create_NullInputList_ThrowsArgumentNullException()
    {
        // Act / Assert: a null input list is rejected and named
        var ex = Assert.Throws<ArgumentNullException>(() => TableJob.Create(1, null!, "out.md", BaseDirectory, []));
        Assert.Equal("inputPatterns", ex.ParamName);
    }

    /// <summary>Test that an input list holding null is rejected with ArgumentException by both factories.</summary>
    [Fact]
    public void TableJob_Create_NullInputPattern_ThrowsArgumentException()
    {
        // Arrange: a list whose second pattern is null
        string[] inputs = ["a.yaml", null!];

        // Act / Assert: both factories reject it and name the list
        var created = Assert.Throws<ArgumentException>(() => TableJob.Create(1, inputs, "out.md", BaseDirectory, []));
        var forInputs = Assert.Throws<ArgumentException>(() => TableJob.ForInputs(inputs, BaseDirectory));
        Assert.Equal("inputPatterns", created.ParamName);
        Assert.Equal("inputPatterns", forInputs.ParamName);
    }

    /// <summary>Test that an index below 1 is rejected with ArgumentOutOfRangeException.</summary>
    /// <param name="index">The index.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TableJob_Create_IndexBelowOne_ThrowsArgumentOutOfRangeException(int index)
    {
        // Act / Assert: the index is rejected and named
        var ex = Assert.Throws<ArgumentOutOfRangeException>(
            () => TableJob.Create(index, ["a.yaml"], "out.md", BaseDirectory, []));
        Assert.Equal("index", ex.ParamName);
    }

    /// <summary>
    ///     Test that the column widths of a layer and of the job's options are copies, so a later change of the
    ///     caller's list changes neither.
    /// </summary>
    [Fact]
    public void TableJob_Create_ColumnWidths_AreCopied()
    {
        // Arrange: a table layer built from a list the caller keeps
        var widths = new List<int> { 25, 75 };
        var layer = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = widths };

        // Act: create the job, then change the caller's list
        var job = TableJob.Create(1, ["a.yaml"], "out.md", BaseDirectory, [layer]);
        widths[0] = 50;
        widths.Add(10);

        // Assert: neither the layer nor the job's options see the change
        Assert.Equal([25, 75], layer.ColumnWidths);
        Assert.Equal([25, 75], job.Options.ColumnWidths!);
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

    /// <summary>Test that layers with equal column widths in different lists are equal and hash alike.</summary>
    [Fact]
    public void FormattingSettings_Equals_SameColumnWidthsContent_AreEqual()
    {
        // Arrange: two layers built from separate lists with the same widths, and one with different widths
        var first = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = new List<int> { 25, 75 } };
        var second = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = new List<int> { 25, 75 } };
        var other = new FormattingSettings { Format = OutputFormat.Table, ColumnWidths = new List<int> { 75, 25 } };

        // Act / Assert: equality follows the content of the widths
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, other);
        Assert.NotEqual(first, first with { ColumnWidths = null });
    }
}
