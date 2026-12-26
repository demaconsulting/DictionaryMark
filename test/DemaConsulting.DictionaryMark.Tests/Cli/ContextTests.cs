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

using DemaConsulting.DictionaryMark.Cli;
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Utilities;
using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Tests.Cli;

/// <summary>
///     Unit tests for the Context class.
/// </summary>
[Collection("Sequential")]
public class ContextTests
{
    /// <summary>
    ///     Test creating a context with no arguments.
    /// </summary>
    [Fact]
    public void Context_Create_NoArguments_ReturnsDefaultContext()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.False(context.Help);
        Assert.False(context.Silent);
        Assert.False(context.Validate);
        Assert.Null(context.ResultsFile);
        Assert.Equal(1, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the version flag.
    /// </summary>
    [Fact]
    public void Context_Create_VersionFlag_SetsVersionTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--version"]);

        // Assert: verify expected behavior
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short version flag.
    /// </summary>
    [Fact]
    public void Context_Create_ShortVersionFlag_SetsVersionTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-v"]);

        // Assert: verify expected behavior
        Assert.True(context.Version);
        Assert.False(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the help flag.
    /// </summary>
    [Fact]
    public void Context_Create_HelpFlag_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--help"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -h.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_H_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-h"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the short help flag -?.
    /// </summary>
    [Fact]
    public void Context_Create_ShortHelpFlag_Question_SetsHelpTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-?"]);

        // Assert: verify expected behavior
        Assert.False(context.Version);
        Assert.True(context.Help);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the silent flag.
    /// </summary>
    [Fact]
    public void Context_Create_SilentFlag_SetsSilentTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--silent"]);

        // Assert: verify expected behavior
        Assert.True(context.Silent);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the validate flag.
    /// </summary>
    [Fact]
    public void Context_Create_ValidateFlag_SetsValidateTrue()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--validate"]);

        // Assert: verify expected behavior
        Assert.True(context.Validate);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the results flag.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_SetsResultsFile()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--results", "test.trx"]);

        // Assert: verify expected behavior
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with the log flag.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_OpensLogFile()
    {
        // Arrange: setup test conditions
        var logFile = Path.GetTempFileName();
        try
        {
            // Act: execute the operation being tested
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
                Assert.Equal(0, context.ExitCode);
            }

            // Assert: verify expected behavior
            // Verify log file was written
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Test message", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with an unknown argument throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));
        Assert.Contains("Unsupported argument", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --log flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log"]));
        Assert.Contains("--log", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --results flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results"]));
        Assert.Contains("--results", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the --result alias flag (legacy alias for --results).
    /// </summary>
    [Fact]
    public void Context_Create_ResultAliasFlag_SetsResultsFile()
    {
        // Act: execute the operation using the legacy --result alias
        using var context = Context.Create(["--result", "test.trx"]);

        // Assert: verify --result sets ResultsFile identically to --results
        Assert.Equal("test.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with --result flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_ResultAliasFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--result"]));
        Assert.Contains("--result", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with the depth flag.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_SetsHeadingDepth()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--depth", "3"]);

        // Assert: verify expected behavior
        Assert.Equal(3, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with no depth flag returns default heading depth of 1.
    /// </summary>
    [Fact]
    public void Context_Create_NoDepthFlag_ReturnsDefaultHeadingDepth()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify default depth is 1
        Assert.Equal(1, context.HeadingDepth);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test creating a context with --depth flag but no value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and non-integer value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_NonIntegerValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "abc"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and zero value throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_ZeroValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "0"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test creating a context with --depth flag and value exceeding maximum throws exception.
    /// </summary>
    [Fact]
    public void Context_Create_DepthFlag_ExceedsMaxValue_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--depth", "7"]));
        Assert.Contains("--depth", exception.Message);
    }

    /// <summary>
    ///     Test WriteLine writes to console output when not silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_NotSilent_WritesToConsole()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteLine("Test message");

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteLine does not write to console when silent.
    /// </summary>
    [Fact]
    public void Context_WriteLine_Silent_DoesNotWriteToConsole()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            context.WriteLine("Test message");

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.DoesNotContain("Test message", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test WriteError does not write to console when silent.
    /// </summary>
    [Fact]
    public void Context_WriteError_Silent_DoesNotWriteToConsole()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create(["--silent"]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert - error output should be suppressed in silent mode
            var output = errWriter.ToString();
            Assert.DoesNotContain("Test error message", output);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that a warning goes to the error output and the log, leaves the exit code at 0, and is kept off the
    ///     console in silent mode while still reaching the log.
    /// </summary>
    [Fact]
    public void Context_WriteWarning_WritesErrorStreamAndLogWithoutSettingExitCode()
    {
        // Arrange: capture the error output; one context writes a log, another is silent with a log
        using var tmpDir = new TemporaryDirectory();
        var log = tmpDir.GetFilePath("run.log");
        var silentLog = tmpDir.GetFilePath("silent.log");
        var originalError = Console.Error;
        using var errWriter = new StringWriter();
        int exitCode;
        int silentExitCode;
        try
        {
            Console.SetError(errWriter);

            // Act
            using (var context = Context.Create(["--log", log]))
            {
                context.WriteWarning("Warning: shown");
                exitCode = context.ExitCode;
            }

            using (var silent = Context.Create(["--silent", "--log", silentLog]))
            {
                silent.WriteWarning("Warning: hidden");
                silentExitCode = silent.ExitCode;
            }
        }
        finally
        {
            Console.SetError(originalError);
        }

        // Assert
        Assert.Contains("Warning: shown", errWriter.ToString());
        Assert.DoesNotContain("Warning: hidden", errWriter.ToString());
        Assert.Contains("Warning: shown", File.ReadAllText(log));
        Assert.Contains("Warning: hidden", File.ReadAllText(silentLog));
        Assert.Equal(0, exitCode);
        Assert.Equal(0, silentExitCode);
    }

    /// <summary>
    ///     Test WriteError sets exit code to 1.
    /// </summary>
    [Fact]
    public void Context_WriteError_SetsErrorExitCode()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert: verify expected behavior
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError writes message to console when not silent.
    /// </summary>
    [Fact]
    public void Context_WriteError_NotSilent_WritesToConsole()
    {
        // Arrange: setup test conditions
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            context.WriteError("Test error message");

            // Assert: verify expected behavior
            var output = errWriter.ToString();
            Assert.Contains("Test error message", output);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test WriteError writes message to log file when logging is enabled.
    /// </summary>
    [Fact]
    public void Context_WriteError_WritesToLogFile()
    {
        // Arrange: setup test conditions
        var logFile = Path.GetTempFileName();
        try
        {
            // Act - use silent to avoid console output; verify the error still goes to the log
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                context.WriteError("Test error in log");
                Assert.Equal(1, context.ExitCode);
            }

            // Assert - log file should contain the error message
            Assert.True(File.Exists(logFile));
            var logContent = File.ReadAllText(logFile);
            Assert.Contains("Test error in log", logContent);
        }
        finally
        {
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }

    /// <summary>
    ///     Test creating a context with --log flag pointing to an invalid path throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_InvalidPath_ThrowsInvalidOperationException()
    {
        // Arrange: a path that cannot be opened as a file (directory or invalid characters)
        // Use a directory path so it cannot be opened as a file
        var invalidLogPath = Path.GetTempPath(); // temp directory itself, not a file

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => Context.Create(["--log", invalidLogPath]));
    }

    /// <summary>Test creating a context with the --input flag adds the pattern.</summary>
    [Fact]
    public void Context_Create_InputFlag_AddsPattern()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--input", "*.yaml"]);

        // Assert: verify expected behavior
        Assert.Single(context.InputPatterns);
        Assert.Equal("*.yaml", context.InputPatterns[0]);
    }

    /// <summary>Test creating a context with the short -i flag adds the pattern.</summary>
    [Fact]
    public void Context_Create_ShortInputFlag_AddsPattern()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["-i", "*.yaml"]);

        // Assert: verify expected behavior
        Assert.Single(context.InputPatterns);
        Assert.Equal("*.yaml", context.InputPatterns[0]);
    }

    /// <summary>Test creating a context with multiple --input flags adds all patterns.</summary>
    [Fact]
    public void Context_Create_MultipleInputFlags_AddsAllPatterns()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--input", "file1.yaml", "--input", "file2.yaml"]);

        // Assert: verify expected behavior
        Assert.Equal(2, context.InputPatterns.Count);
    }

    /// <summary>Test creating a context with the --output flag sets output file.</summary>
    [Fact]
    public void Context_Create_OutputFlag_SetsOutputFile()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--output", "output.md"]);

        // Assert: verify expected behavior
        Assert.Equal("output.md", context.OutputFile);
    }

    /// <summary>Test creating a context with --format table sets table format.</summary>
    [Fact]
    public void Context_Create_FormatFlag_Table_SetsTableFormat()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--format", "table"]);

        // Assert: verify expected behavior
        Assert.Equal(OutputFormat.Table, context.Format);
    }

    /// <summary>Test creating a context with --format bullets sets bullets format.</summary>
    [Fact]
    public void Context_Create_FormatFlag_Bullets_SetsBulletsFormat()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--format", "bullets"]);

        // Assert: verify expected behavior
        Assert.Equal(OutputFormat.Bullets, context.Format);
    }

    /// <summary>Test creating a context with --section sets section heading.</summary>
    [Fact]
    public void Context_Create_SectionFlag_SetsSectionHeading()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--section", "Glossary"]);

        // Assert: verify expected behavior
        Assert.Equal("Glossary", context.SectionHeading);
    }

    /// <summary>Test creating a context with --term-header sets term header.</summary>
    [Fact]
    public void Context_Create_TermHeaderFlag_SetsTermHeader()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--term-header", "Word"]);

        // Assert: verify expected behavior
        Assert.Equal("Word", context.TermHeader);
    }

    /// <summary>Test creating a context with --def-header sets definition header.</summary>
    [Fact]
    public void Context_Create_DefinitionHeaderFlag_SetsDefinitionHeader()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--def-header", "Meaning"]);

        // Assert: verify expected behavior
        Assert.Equal("Meaning", context.DefinitionHeader);
    }

    /// <summary>Test creating a context with --sort alpha sets alphabetical sort.</summary>
    [Fact]
    public void Context_Create_SortFlag_Alpha_SetsAlphabetical()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--sort", "alpha"]);

        // Assert: verify expected behavior
        Assert.Equal(SortOrder.Alphabetical, context.SortBy);
    }

    /// <summary>Test creating a context with --sort file sets file order sort.</summary>
    [Fact]
    public void Context_Create_SortFlag_File_SetsFileOrder()
    {
        // Act: execute the operation being tested
        using var context = Context.Create(["--sort", "file"]);

        // Assert: verify expected behavior
        Assert.Equal(SortOrder.FileOrder, context.SortBy);
    }

    /// <summary>Test creating a context with --input without value throws exception.</summary>
    [Fact]
    public void Context_Create_InputFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert: missing value causes ArgumentException mentioning the flag name
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--input"]));
        Assert.Contains("--input", exception.Message);
    }

    /// <summary>Test creating a context with --output without value throws exception.</summary>
    [Fact]
    public void Context_Create_OutputFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act & Assert: missing value causes ArgumentException mentioning the flag name
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--output"]));
        Assert.Contains("--output", exception.Message);
    }

    /// <summary>Test creating a context with --format with invalid value throws exception.</summary>
    [Fact]
    public void Context_Create_FormatFlag_InvalidValue_ThrowsArgumentException()
    {
        // Act & Assert: unrecognized format value causes ArgumentException
        Assert.Throws<ArgumentException>(() => Context.Create(["--format", "invalid"]));
    }

    /// <summary>Test creating a context with --sort with invalid value throws exception.</summary>
    [Fact]
    public void Context_Create_SortFlag_InvalidValue_ThrowsArgumentException()
    {
        // Act & Assert: unrecognized sort value causes ArgumentException
        Assert.Throws<ArgumentException>(() => Context.Create(["--sort", "invalid"]));
    }

    /// <summary>Test creating a context with no --input flag leaves InputPatterns empty.</summary>
    [Fact]
    public void Context_Create_NoInputFlag_InputPatternsEmpty()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify expected behavior
        Assert.Empty(context.InputPatterns);
    }

    /// <summary>Test creating a context with no --output flag leaves OutputFile null.</summary>
    [Fact]
    public void Context_Create_NoOutputFlag_OutputFileNull()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify expected behavior
        Assert.Null(context.OutputFile);
    }

    /// <summary>Test that the default format is Bullets.</summary>
    [Fact]
    public void Context_Create_DefaultFormat_IsBullets()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify expected behavior
        Assert.Equal(OutputFormat.Bullets, context.Format);
    }

    /// <summary>Test that the default sort order is FileOrder.</summary>
    [Fact]
    public void Context_Create_DefaultSort_IsFileOrder()
    {
        // Act: execute the operation being tested
        using var context = Context.Create([]);

        // Assert: verify expected behavior
        Assert.Equal(SortOrder.FileOrder, context.SortBy);
    }

    /// <summary>Test that the new option defaults are as documented.</summary>
    [Fact]
    public void Context_Create_Defaults_KindTermsAndHeaders()
    {
        // Act
        using var context = Context.Create([]);

        // Assert
        Assert.Equal(InputKind.Terms, context.Kind);
        Assert.Equal("Use instead", context.UseHeader);
        Assert.Equal("Where it was used", context.WhereHeader);
        Assert.False(context.TermHeaderSpecified);
    }

    /// <summary>Test that --kind, header options are parsed.</summary>
    [Fact]
    public void Context_Create_DeprecatedOptions_AreParsed()
    {
        // Act
        using var context = Context.Create(
        [
            "--kind", "Deprecated", "--term-header", "Avoid", "--use-header", "Prefer", "--where-header", "Seen in"
        ]);

        // Assert
        Assert.Equal(InputKind.Deprecated, context.Kind);
        Assert.True(context.TermHeaderSpecified);
        Assert.Equal("Avoid", context.TermHeader);
        Assert.Equal("Prefer", context.UseHeader);
        Assert.Equal("Seen in", context.WhereHeader);
    }

    /// <summary>Test that --kind selects the input kind, in any letter case.</summary>
    [Fact]
    public void Context_Create_KindOption_SelectsInputKind()
    {
        // Act
        using var deprecated = Context.Create(["--kind", "DEPRECATED"]);
        using var terms = Context.Create(["--kind", "terms"]);

        // Assert
        Assert.Equal(InputKind.Deprecated, deprecated.Kind);
        Assert.Equal(InputKind.Terms, terms.Kind);
    }

    /// <summary>Test that --use-header and --where-header set the deprecated-table headers.</summary>
    [Fact]
    public void Context_Create_UseAndWhereHeaderOptions_SetHeaders()
    {
        // Act
        using var context = Context.Create(["--use-header", "Prefer", "--where-header", "Seen in"]);

        // Assert
        Assert.Equal("Prefer", context.UseHeader);
        Assert.Equal("Seen in", context.WhereHeader);
    }

    /// <summary>Test that the context records whether --term-header was given, so a default can depend on the kind.</summary>
    [Fact]
    public void Context_Create_TermHeaderOption_TrackedAsSpecified()
    {
        // Act
        using var given = Context.Create(["--term-header", "Avoid"]);
        using var notGiven = Context.Create(["--kind", "deprecated"]);

        // Assert
        Assert.True(given.TermHeaderSpecified);
        Assert.Equal("Avoid", given.TermHeader);
        Assert.False(notGiven.TermHeaderSpecified);
    }
    /// <summary>Test that an invalid --kind value is rejected.</summary>
    [Fact]
    public void Context_Create_InvalidKind_ThrowsArgumentException()
    {
        // Act / Assert
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--kind", "other"]));
        Assert.Contains("--kind requires 'terms' or 'deprecated'", ex.Message);
    }

    /// <summary>Name of the environment variable used by the config and root tests.</summary>
    private const string VariableName = "DICTIONARYMARK_CONTEXT_TEST";

    /// <summary>A config file with one table job.</summary>
    private const string OneTableConfig = "format: table\ntables:\n  - input: a.yaml\n    output: a.md\n";

    /// <summary>Writes a config file into a sub-directory of the temporary directory.</summary>
    /// <param name="tmpDir">The temporary directory.</param>
    /// <param name="content">The YAML content.</param>
    /// <returns>The full path of the config file.</returns>
    private static string WriteConfig(TemporaryDirectory tmpDir, string content)
    {
        var path = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Creates a sub-directory of the temporary directory and returns its full path.</summary>
    /// <param name="tmpDir">The temporary directory.</param>
    /// <param name="name">The sub-directory name.</param>
    /// <returns>The full path of the new directory.</returns>
    private static string CreateDirectory(TemporaryDirectory tmpDir, string name) =>
        Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, name)).FullName;

    /// <summary>Test that --column-widths is parsed into the column widths.</summary>
    [Fact]
    public void Context_Create_ColumnWidthsFlag_SetsColumnWidths()
    {
        // Act: parse two and three widths, with surrounding spaces
        using var two = Context.Create(["--column-widths", "25,75"]);
        using var three = Context.Create(["--column-widths", " 20 , 50 , 30 "]);

        // Assert: the widths are parsed in order
        Assert.Equal([25, 75], two.ColumnWidths!);
        Assert.Equal([20, 50, 30], three.ColumnWidths!);
        Assert.Equal([25, 75], two.CommandLineFormatting.ColumnWidths!);
    }

    /// <summary>Test that invalid --column-widths values are rejected.</summary>
    /// <param name="value">The invalid value.</param>
    [Theory]
    [InlineData("0,1")]
    [InlineData("-1,2")]
    [InlineData("1.5,2")]
    [InlineData("a,b")]
    [InlineData("25,")]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("1,2,3,4")]
    public void Context_Create_ColumnWidthsFlag_InvalidValue_ThrowsArgumentException(string value)
    {
        // Act / Assert: the value is rejected with the expected message
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--column-widths", value]));
        Assert.Contains("--column-widths requires 2 or 3 comma-separated positive integers", ex.Message);
    }

    /// <summary>Test that --column-widths without a value is rejected.</summary>
    [Fact]
    public void Context_Create_ColumnWidthsFlag_WithoutValue_ThrowsArgumentException()
    {
        // Act / Assert
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--column-widths"]));
        Assert.Contains("--column-widths requires", ex.Message);
    }

    /// <summary>Test that a widths count that does not match the table is rejected.</summary>
    [Fact]
    public void Context_Create_ColumnWidthsCountMismatch_ThrowsArgumentException()
    {
        // Act / Assert: a terms table with three widths is rejected
        var ex = Assert.Throws<ArgumentException>(
            () => Context.Create(["--input", "a.yaml", "--format", "table", "--column-widths", "1,2,3"]));
        Assert.Contains("terms tables require exactly 2 values", ex.Message);
    }

    /// <summary>Test that --config loads the table jobs.</summary>
    [Fact]
    public void Context_Create_ConfigFlag_LoadsTableJobs()
    {
        // Arrange: a config with two jobs
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, OneTableConfig + "  - input: [b.yaml, c.yaml]\n    output: b.md\n    format: bullets\n");

        // Act: create the context
        using var context = Context.Create(["--config", path]);

        // Assert: one job per table, with the merged formatting
        Assert.Equal(path, context.ConfigFilePath);
        Assert.True(context.UsesConfigTables);
        Assert.Equal(2, context.Jobs.Count);
        Assert.Equal(OutputFormat.Table, context.Jobs[0].Options.Format);
        Assert.Equal(OutputFormat.Bullets, context.Jobs[1].Options.Format);
        Assert.Equal(["b.yaml", "c.yaml"], context.Jobs[1].InputPatterns);
        Assert.Equal("table job 2 ('b.md')", context.Jobs[1].Label);
    }

    /// <summary>Test that --config given twice is rejected.</summary>
    [Fact]
    public void Context_Create_ConfigFlagTwice_ThrowsArgumentException()
    {
        // Act / Assert
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--config", "a.yaml", "--config", "b.yaml"]));
        Assert.Contains("--config can only be specified once", ex.Message);
    }

    /// <summary>Test that --input with a config that defines tables is rejected.</summary>
    [Fact]
    public void Context_Create_ConfigWithTablesAndInput_ThrowsArgumentException()
    {
        // Arrange: a config with tables
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, OneTableConfig);

        // Act / Assert: the error names the option and the config file
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--config", path, "--input", "x.yaml"]));
        Assert.Contains($"--input cannot be used with config file '{path}'", ex.Message);
    }

    /// <summary>Test that --output with a config that defines tables is rejected.</summary>
    [Fact]
    public void Context_Create_ConfigWithTablesAndOutput_ThrowsArgumentException()
    {
        // Arrange: a config with tables
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, OneTableConfig);

        // Act / Assert: the error names the option and the config file
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--config", path, "--output", "x.md"]));
        Assert.Contains($"--output cannot be used with config file '{path}'", ex.Message);
    }

    /// <summary>Test that a config without tables supplies defaults to the command-line job.</summary>
    [Fact]
    public void Context_Create_ConfigWithoutTables_AppliesDefaultsToCommandLineJob()
    {
        // Arrange: a config with formatting defaults only
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "format: table\nsection: Glossary\ndepth: 3\n");

        // Act: create a context with a command-line input and an overriding depth
        using var context = Context.Create(["--config", path, "--input", "a.yaml", "--depth", "2"]);

        // Assert: one command-line job; config defaults apply where the command line is silent
        var job = Assert.Single(context.Jobs);
        Assert.False(context.UsesConfigTables);
        Assert.Null(job.Label);
        Assert.Equal(OutputFormat.Table, job.Options.Format);
        Assert.Equal("Glossary", job.Options.SectionHeading);
        Assert.Equal(2, job.Options.HeadingDepth);
        Assert.Equal(OutputFormat.Table, context.Format);
        Assert.Equal(2, context.HeadingDepth);
    }

    /// <summary>Test that explicitly given formatting options form the command-line layer.</summary>
    [Fact]
    public void Context_Create_FormattingFlags_RecordedAsCommandLineLayer()
    {
        // Act: give several formatting options
        using var context = Context.Create(
            ["--format", "table", "--sort", "alpha", "--def-header", "Meaning", "--depth", "4", "--section", "S"]);

        // Assert: exactly the given options are recorded
        var layer = context.CommandLineFormatting;
        Assert.Equal(OutputFormat.Table, layer.Format);
        Assert.Equal(SortOrder.Alphabetical, layer.SortBy);
        Assert.Equal("Meaning", layer.DefinitionHeader);
        Assert.Equal(4, layer.HeadingDepth);
        Assert.Equal("S", layer.SectionHeading);
        Assert.Null(layer.Kind);
        Assert.Null(layer.TermHeader);
        Assert.Null(layer.ColumnWidths);
    }

    /// <summary>Test that the command-line layer is empty when no formatting option is given.</summary>
    [Fact]
    public void Context_Create_NoFormattingFlags_CommandLineLayerEmpty()
    {
        // Act
        using var context = Context.Create(["--input", "a.yaml"]);

        // Assert: nothing was recorded, and no config or root applies
        Assert.Equal(FormattingSettings.Empty, context.CommandLineFormatting);
        Assert.Null(context.ConfigFilePath);
        Assert.Null(context.RootDirectory);
        Assert.Null(context.ColumnWidths);
    }

    /// <summary>Test that ${VAR} references in the --config path are expanded.</summary>
    [Fact]
    public void Context_Create_ConfigPathEnvironmentVariable_Expanded()
    {
        // Arrange: a variable naming the config directory
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, OneTableConfig);
        Environment.SetEnvironmentVariable(VariableName, Path.GetDirectoryName(path));
        try
        {
            // Act: reference the config through the variable
            using var context = Context.Create(["--config", "${" + VariableName + "}/dictionarymark.yaml"]);

            // Assert: the expanded config was loaded
            Assert.Equal(path, context.ConfigFilePath);
            Assert.Single(context.Jobs);
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>
    ///     Test that a restrictive file-access mode (each spelling, and the mode implied by --allow-root) refuses a
    ///     ${VAR} reference in the config file's table output, naming the file, job and key but never the variable's
    ///     name or value, and creates nothing.
    /// </summary>
    [Theory]
    [InlineData("--file-access", "roots")]
    [InlineData("--file-access", "no-symlinks")]
    [InlineData("--file-access", "roots,no-symlinks")]
    [InlineData("--allow-root", ".")]
    public void Context_Create_RestrictiveModeWithEnvironmentOutput_ThrowsWithoutLeak(string option, string value)
    {
        // Arrange: a table output that would expand to a secret-named file; the variable is defined
        using var tmpDir = new TemporaryDirectory();
        var secret = "DM_SECRET_" + Guid.NewGuid().ToString("N");
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: ${" + VariableName + "}.md\n");
        Environment.SetEnvironmentVariable(VariableName, secret);
        try
        {
            // Act
            var ex = Assert.Throws<InvalidOperationException>(() => Context.Create(["--config", path, option, value]));

            // Assert: refused naming file, job and key; nothing leaked or created
            Assert.StartsWith($"Config file '{path}': table job 1: key 'output' must not contain environment variable references", ex.Message);
            Assert.DoesNotContain(secret, ex.Message);
            Assert.DoesNotContain(VariableName, ex.Message);
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(path)!, secret + ".md")));
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>
    ///     Test that a restrictive file-access mode refuses a ${VAR} reference in the config file's table input.
    /// </summary>
    [Theory]
    [InlineData("--file-access", "roots")]
    [InlineData("--file-access", "no-symlinks")]
    [InlineData("--file-access", "roots,no-symlinks")]
    [InlineData("--allow-root", ".")]
    public void Context_Create_RestrictiveModeWithEnvironmentInput_ThrowsWithoutLeak(string option, string value)
    {
        // Arrange: a table input that references a defined variable
        using var tmpDir = new TemporaryDirectory();
        var secret = "DM_SECRET_" + Guid.NewGuid().ToString("N");
        var path = WriteConfig(tmpDir, "tables:\n  - input: ${" + VariableName + "}/*.yaml\n    output: a.md\n");
        Environment.SetEnvironmentVariable(VariableName, secret);
        try
        {
            // Act
            var ex = Assert.Throws<InvalidOperationException>(() => Context.Create(["--config", path, option, value]));

            // Assert: refused naming file, job and key; nothing leaked
            Assert.StartsWith($"Config file '{path}': table job 1: key 'input' must not contain environment variable references", ex.Message);
            Assert.DoesNotContain(secret, ex.Message);
            Assert.DoesNotContain(VariableName, ex.Message);
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>
    ///     Test that a restrictive file-access mode refuses a ${VAR} reference in the config file's root key, and
    ///     that the answer does not depend on whether the variable is defined.
    /// </summary>
    [Theory]
    [InlineData("--file-access", "roots")]
    [InlineData("--file-access", "no-symlinks")]
    [InlineData("--file-access", "roots,no-symlinks")]
    [InlineData("--allow-root", ".")]
    public void Context_Create_RestrictiveModeWithEnvironmentRoot_ThrowsWhetherDefinedOrNot(string option, string value)
    {
        // Arrange: a root that references a variable
        using var tmpDir = new TemporaryDirectory();
        var secret = "DM_SECRET_" + Guid.NewGuid().ToString("N");
        var path = WriteConfig(tmpDir, "root: ${" + VariableName + "}\n" + OneTableConfig);

        // Act: once with the variable defined, once undefined
        Environment.SetEnvironmentVariable(VariableName, secret);
        string defined;
        try
        {
            defined = Assert.Throws<InvalidOperationException>(() => Context.Create(["--config", path, option, value])).Message;
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }

        var undefined = Assert.Throws<InvalidOperationException>(() => Context.Create(["--config", path, option, value])).Message;

        // Assert: the same refusal, which reveals neither the value nor whether the variable is defined
        Assert.StartsWith($"Config file '{path}': key 'root' must not contain environment variable references", defined);
        Assert.Equal(defined, undefined);
        Assert.DoesNotContain(secret, defined);
        Assert.DoesNotContain("is not defined", undefined);
    }

    /// <summary>
    ///     Test that the refusal also applies when the config root key would relocate a command-line --input and
    ///     --output (the load fails, so no relocated path is ever judged or created), and when --root overrides it.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Context_Create_RootsWithEnvironmentRootAndCommandLinePaths_Throws(bool withCommandLineRoot)
    {
        // Arrange: a config whose root references a variable, with command-line input and output (and --root or not)
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: ${" + VariableName + "}\n");
        var args = new List<string> { "--config", path, "--file-access", "roots", "--input", "a.yaml", "--output", "a.md" };
        if (withCommandLineRoot)
        {
            args.AddRange(["--root", tmpDir.DirectoryPath]);
        }

        // Act / Assert: refused naming the config file and the root key
        var ex = Assert.Throws<InvalidOperationException>(() => Context.Create([.. args]));
        Assert.StartsWith($"Config file '{path}': key 'root' must not contain environment variable references", ex.Message);
    }

    /// <summary>
    ///     Test that with no file-access option, and with --file-access any, ${VAR} references in the config file's
    ///     root, input and output are accepted and expanded exactly as before.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Context_Create_AnyModeWithEnvironmentConfigPaths_Expands(bool explicitAny)
    {
        // Arrange: a config that uses a variable in its root, input and output
        using var tmpDir = new TemporaryDirectory();
        using var rootDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir,
            "root: ${" + VariableName + "}\ntables:\n  - input: ${" + VariableName + "}/a.yaml\n    output: ${" + VariableName + "}/a.md\n");
        Environment.SetEnvironmentVariable(VariableName, rootDir.DirectoryPath);
        try
        {
            // Act
            using var context = explicitAny
                ? Context.Create(["--config", path, "--file-access", "any"])
                : Context.Create(["--config", path]);

            // Assert: the root is expanded and the job keeps its paths as written for expansion when it runs
            var job = Assert.Single(context.Jobs);
            Assert.Equal(Path.GetFullPath(rootDir.DirectoryPath), context.RootDirectory);
            Assert.Equal(["${" + VariableName + "}/a.yaml"], job.InputPatterns);
            Assert.Equal("${" + VariableName + "}/a.md", job.OutputFile);
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>
    ///     Test that command-line paths (--config, --root, --input, --output) still expand ${VAR} under a restrictive
    ///     mode: only the untrusted config file content is refused.
    /// </summary>
    [Fact]
    public void Context_Create_RootsWithCommandLineEnvironmentPaths_StillExpanded()
    {
        // Arrange: a variable naming the temporary directory, used in every command-line path
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "format: table\n");
        Environment.SetEnvironmentVariable(VariableName, tmpDir.DirectoryPath);
        try
        {
            // Act
            using var context = Context.Create([
                "--config", "${" + VariableName + "}/config/dictionarymark.yaml",
                "--file-access", "roots",
                "--root", "${" + VariableName + "}",
                "--input", "${" + VariableName + "}/a.yaml",
                "--output", "${" + VariableName + "}/a.md"]);

            // Assert: the config path and root were expanded; the job's paths are expanded when it runs, not refused
            Assert.Equal(path, context.ConfigFilePath);
            Assert.Equal(Path.GetFullPath(tmpDir.DirectoryPath), context.RootDirectory);
            var job = Assert.Single(context.Jobs);
            Assert.Equal(["${" + VariableName + "}/a.yaml"], job.InputPatterns);
            Assert.Equal(LinkMode.Within, context.FileAccess.LinkMode);
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>Test that --root sets the root directory.</summary>
    [Fact]
    public void Context_Create_RootFlag_SetsRootDirectory()
    {
        // Arrange: an existing directory
        using var tmpDir = new TemporaryDirectory();
        var root = CreateDirectory(tmpDir, "root");

        // Act
        using var context = Context.Create(["--root", root]);

        // Assert
        Assert.Equal(root, context.RootDirectory);
    }

    /// <summary>Test that a relative --root with '..' resolves against the working directory.</summary>
    [Fact]
    public void Context_Create_RootFlagRelativeWithParentSegments_ResolvedAgainstWorkingDirectory()
    {
        // Arrange: a uniquely named directory under the working directory
        var name = "root-" + Guid.NewGuid().ToString("N");
        var full = Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, name)).FullName;
        try
        {
            // Act: reference it through a path that climbs out of a sub-directory
            using var context = Context.Create(["--root", $"sub/../{name}"]);

            // Assert: the normalized full path is the root
            Assert.Equal(full, context.RootDirectory);
        }
        finally
        {
            Directory.Delete(full, recursive: true);
        }
    }

    /// <summary>Test that ${VAR} references in --root are expanded.</summary>
    [Fact]
    public void Context_Create_RootFlagEnvironmentVariable_Expanded()
    {
        // Arrange: a variable naming an existing directory
        using var tmpDir = new TemporaryDirectory();
        Environment.SetEnvironmentVariable(VariableName, tmpDir.DirectoryPath);
        try
        {
            // Act
            using var context = Context.Create(["--root", "${" + VariableName + "}"]);

            // Assert
            Assert.Equal(Path.GetFullPath(tmpDir.DirectoryPath), context.RootDirectory);
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>Test that a missing --root directory is rejected.</summary>
    [Fact]
    public void Context_Create_RootFlagMissingDirectory_ThrowsInvalidOperationException()
    {
        // Arrange: a directory that does not exist
        using var tmpDir = new TemporaryDirectory();
        var missing = Path.Combine(tmpDir.DirectoryPath, "missing");

        // Act / Assert: the error names the directory and the option
        var ex = Assert.Throws<InvalidOperationException>(() => Context.Create(["--root", missing]));
        Assert.Equal($"Directory '{missing}' specified by --root option '{missing}' does not exist.", ex.Message);
    }

    /// <summary>Test that a --root value with a character invalid on every platform is reported cleanly.</summary>
    [Fact]
    public void Context_Create_RootFlagInvalidCharacter_ThrowsInvalidOperationException()
    {
        // Arrange: a root containing a null character
        const string root = "bad\0dir";

        // Act / Assert: the error names the option and the value instead of escaping as a raw path exception
        var ex = Assert.Throws<InvalidOperationException>(() => Context.Create(["--root", root]));
        Assert.StartsWith($"Invalid --root option '{root}': ", ex.Message);
    }

    /// <summary>Test that a --config value with a character invalid on every platform is reported cleanly.</summary>
    [Fact]
    public void Context_Create_ConfigFlagInvalidCharacter_ThrowsInvalidOperationException()
    {
        // Arrange: a config file path containing a null character
        const string config = "bad\0config.yaml";

        // Act / Assert: the error names the config file path and the value
        var ex = Assert.Throws<InvalidOperationException>(() => Context.Create(["--config", config]));
        Assert.StartsWith($"Invalid config file path '{config}': ", ex.Message);
    }

    /// <summary>Test that --root given twice is rejected.</summary>
    [Fact]
    public void Context_Create_RootFlagTwice_ThrowsArgumentException()
    {
        // Act / Assert
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--root", ".", "--root", "."]));
        Assert.Contains("--root can only be specified once", ex.Message);
    }

    /// <summary>Test that --root without a value is rejected.</summary>
    [Fact]
    public void Context_Create_RootFlagWithoutValue_ThrowsArgumentException()
    {
        // Act / Assert
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--root"]));
        Assert.Contains("--root requires a directory path", ex.Message);
    }

    /// <summary>Test that an empty --root value is rejected.</summary>
    [Fact]
    public void Context_Create_RootFlagEmpty_ThrowsArgumentException()
    {
        // Act / Assert
        var ex = Assert.Throws<ArgumentException>(() => Context.Create(["--root", " "]));
        Assert.Contains("--root requires a non-empty directory path", ex.Message);
    }

    /// <summary>Test that --root is the base directory of the command-line job.</summary>
    [Fact]
    public void Context_Create_RootFlag_AppliedToCommandLineJob()
    {
        // Arrange: an existing root directory
        using var tmpDir = new TemporaryDirectory();
        var root = CreateDirectory(tmpDir, "root");

        // Act
        using var context = Context.Create(["--root", root, "--input", "a.yaml"]);

        // Assert
        Assert.Equal(root, Assert.Single(context.Jobs).BaseDirectory);
    }

    /// <summary>Test that --root is the base directory of config table jobs.</summary>
    [Fact]
    public void Context_Create_RootFlag_AppliedToConfigTables()
    {
        // Arrange: a config with tables and a separate root
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, OneTableConfig);
        var root = CreateDirectory(tmpDir, "root");

        // Act
        using var context = Context.Create(["--config", path, "--root", root]);

        // Assert
        Assert.Equal(root, Assert.Single(context.Jobs).BaseDirectory);
    }

    /// <summary>Test that --root overrides the config file's root key.</summary>
    [Fact]
    public void Context_Create_RootFlag_OverridesConfigRoot()
    {
        // Arrange: a config whose root key names one directory, and --root naming another
        using var tmpDir = new TemporaryDirectory();
        CreateDirectory(tmpDir, "config-root");
        var path = WriteConfig(tmpDir, "root: ../config-root\n" + OneTableConfig);
        var root = CreateDirectory(tmpDir, "cli-root");

        // Act
        using var context = Context.Create(["--config", path, "--root", root]);

        // Assert: --root wins for the effective root and the job
        Assert.Equal(root, context.RootDirectory);
        Assert.Equal(root, Assert.Single(context.Jobs).BaseDirectory);
    }

    /// <summary>Test that the config root key is the base directory of config table jobs.</summary>
    [Fact]
    public void Context_Create_ConfigRoot_AppliedToConfigTables()
    {
        // Arrange: a config whose root key names a sibling directory
        using var tmpDir = new TemporaryDirectory();
        var root = CreateDirectory(tmpDir, "config-root");
        var path = WriteConfig(tmpDir, "root: ../config-root\n" + OneTableConfig);

        // Act
        using var context = Context.Create(["--config", path]);

        // Assert
        Assert.Equal(root, context.RootDirectory);
        Assert.Equal(root, Assert.Single(context.Jobs).BaseDirectory);
    }

    /// <summary>Test that the config root key is the base directory of the command-line job.</summary>
    [Fact]
    public void Context_Create_ConfigRoot_AppliedToCommandLineJob()
    {
        // Arrange: a config with a root key and no tables
        using var tmpDir = new TemporaryDirectory();
        var root = CreateDirectory(tmpDir, "config-root");
        var path = WriteConfig(tmpDir, "root: ../config-root\n");

        // Act
        using var context = Context.Create(["--config", path, "--input", "a.yaml"]);

        // Assert
        Assert.Equal(root, Assert.Single(context.Jobs).BaseDirectory);
    }

    /// <summary>Test that a config root key without tables marks the relative command-line paths as judged.</summary>
    [Fact]
    public void Context_Create_ConfigRootWithoutTables_CommandLineJobPathsAreJudged()
    {
        // Arrange: a config with a root key and no tables
        using var tmpDir = new TemporaryDirectory();
        CreateDirectory(tmpDir, "config-root");
        var path = WriteConfig(tmpDir, "root: ../config-root\n");

        // Act
        using var context = Context.Create(["--config", path, "--input", "a.yaml"]);

        // Assert: the command-line job's relative paths are judged
        var job = Assert.Single(context.Jobs);
        Assert.True(job.RelativePathsJudged);
        Assert.True(job.HasJudgedPaths);
        Assert.True(job.IsJudged("a.yaml"));
        Assert.False(job.IsJudged(Path.GetFullPath("a.yaml")));
    }

    /// <summary>Test that --root keeps the command-line job trusted even when the config has a root key.</summary>
    [Fact]
    public void Context_Create_ConfigRootAndRootFlag_CommandLineJobStaysTrusted()
    {
        // Arrange: a config with a root key and no tables, and --root naming another directory
        using var tmpDir = new TemporaryDirectory();
        CreateDirectory(tmpDir, "config-root");
        var path = WriteConfig(tmpDir, "root: ../config-root\n");
        var root = CreateDirectory(tmpDir, "cli-root");

        // Act
        using var context = Context.Create(["--config", path, "--root", root, "--input", "a.yaml"]);

        // Assert: the command-line job is trusted
        var job = Assert.Single(context.Jobs);
        Assert.False(job.RelativePathsJudged);
        Assert.False(job.HasJudgedPaths);
        Assert.False(job.IsJudged("a.yaml"));
    }

    /// <summary>Test that the command-line job stays trusted without a config root key or without a config file.</summary>
    [Fact]
    public void Context_Create_ConfigWithoutRoot_CommandLineJobStaysTrusted()
    {
        // Arrange: a config without a root key and without tables
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "format: table\n");

        // Act: one run with the config, one without any config
        using var withConfig = Context.Create(["--config", path, "--input", "a.yaml"]);
        using var withoutConfig = Context.Create(["--input", "a.yaml"]);

        // Assert: neither command-line job judges any path
        Assert.False(Assert.Single(withConfig.Jobs).HasJudgedPaths);
        Assert.False(Assert.Single(withoutConfig.Jobs).HasJudgedPaths);
    }

    /// <summary>Test that the command-line job keeps the config root's text before normalization.</summary>
    [Fact]
    public void Context_Create_ConfigRoot_CommandLineJobKeepsRootTextBeforeNormalization()
    {
        // Arrange: a root key with relative segments that normalization collapses
        using var tmpDir = new TemporaryDirectory();
        var root = CreateDirectory(tmpDir, "config-root");
        var path = WriteConfig(tmpDir, "root: ../config-root/../config-root\n");

        // Act
        using var context = Context.Create(["--config", path, "--input", "a.yaml"]);

        // Assert: the text keeps the ".." segments; the base directory is normalized
        var job = Assert.Single(context.Jobs);
        Assert.Equal(root, job.BaseDirectory);
        Assert.Contains("..", job.BaseDirectoryText);
        Assert.NotEqual(job.BaseDirectory, job.BaseDirectoryText);
    }

    /// <summary>Test that, without a root, config table jobs use the config file's directory.</summary>
    [Fact]
    public void Context_Create_NoRoot_ConfigTablesUseConfigDirectory()
    {
        // Arrange: a config with tables and no root
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, OneTableConfig);

        // Act
        using var context = Context.Create(["--config", path]);

        // Assert
        Assert.Null(context.RootDirectory);
        Assert.Equal(Path.GetDirectoryName(path), Assert.Single(context.Jobs).BaseDirectory);
    }

    /// <summary>Test that, without a root, the command-line job uses the working directory.</summary>
    [Fact]
    public void Context_Create_NoRoot_CommandLineJobUsesWorkingDirectory()
    {
        // Act
        using var context = Context.Create(["--input", "a.yaml"]);

        // Assert
        Assert.Equal(Environment.CurrentDirectory, Assert.Single(context.Jobs).BaseDirectory);
    }

    /// <summary>Test that --config is resolved against the working directory, not the root.</summary>
    [Fact]
    public void Context_Create_RootFlag_ConfigPathNotResolvedAgainstRoot()
    {
        // Arrange: a config under a unique working-directory folder, and a root that does not contain it
        using var tmpDir = new TemporaryDirectory();
        var root = CreateDirectory(tmpDir, "root");
        var name = "config-" + Guid.NewGuid().ToString("N");
        var configDirectory = Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory, name)).FullName;
        try
        {
            var configPath = Path.Combine(configDirectory, "dictionarymark.yaml");
            File.WriteAllText(configPath, OneTableConfig);

            // Act: give the config as a working-directory-relative path together with --root
            using var context = Context.Create(["--root", root, "--config", $"{name}/dictionarymark.yaml"]);

            // Assert: the config was found relative to the working directory
            Assert.Equal(configPath, context.ConfigFilePath);
            Assert.Equal(root, Assert.Single(context.Jobs).BaseDirectory);
        }
        finally
        {
            Directory.Delete(configDirectory, recursive: true);
        }
    }

    /// <summary>
    ///     Reads the file-access scope options of a run whose only input is one file.
    /// </summary>
    /// <param name="workingDirectory">The working directory a relative input or folder is taken from.</param>
    /// <param name="input">The input as written.</param>
    /// <param name="mode">The value of <c>--file-access</c>, or <see langword="null"/>.</param>
    /// <param name="allowRoots">The values of <c>--allow-root</c>.</param>
    /// <returns>The scope options.</returns>
    private static ScopeOptions ReadFileAccess(string workingDirectory, string input, string? mode, params string[] allowRoots) =>
        Context.ReadFileAccess(mode, allowRoots, [input], workingDirectory);

    /// <summary>
    ///     Determines whether scope options allow a file, observed through the library's public generation API: a
    ///     configuration-table job (one with an index, so its input is judged) reads the file under the options.
    /// </summary>
    /// <remarks>
    ///     A one-term dictionary is written at the path when no file is there, so a denial is the only expected
    ///     failure; any other failure fails the calling test rather than counting as "allowed". The file is deleted
    ///     again afterwards only when this helper created it. The input is written relative to the base folder, as a
    ///     configuration file writes it, so a short (8.3) segment of the temporary folder's spelling is never part of
    ///     the written path.
    /// </remarks>
    /// <param name="options">The scope options.</param>
    /// <param name="baseDirectory">The folder the job's relative input is taken from.</param>
    /// <param name="path">The full path of the file; its folder must exist.</param>
    /// <returns><see langword="true"/> when the options allow it and the job succeeds.</returns>
    private static bool Allows(ScopeOptions options, string baseDirectory, string path)
    {
        // Give the job a valid dictionary to read when the file does not exist yet
        var created = !File.Exists(path);
        if (created)
        {
            File.WriteAllText(path, "Term: Definition\n");
        }

        try
        {
            // An indexed job is judged by the options; a denial counts as "not allowed"
            var job = TableJob.Create(1, [Path.GetRelativePath(baseDirectory, path)], null, baseDirectory, []);
            var result = DictionaryGenerator.GenerateJob(job, options);
            if (result.Errors.Any(error => error.Kind == GenerationErrorKind.FileAccessDenied))
            {
                return false;
            }

            // Without a denial the job must succeed, so an unrelated failure cannot pass as "allowed"
            Assert.True(
                result.Succeeded,
                $"Unexpected failure for '{path}': {string.Join("; ", result.Errors.Select(error => error.ToString()))}");
            return true;
        }
        finally
        {
            if (created)
            {
                File.Delete(path);
            }
        }
    }

    /// <summary>
    ///     Test that without either option the scope options are FileScope's follow mode without roots, with the
    ///     working directory as base folder.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_WithoutOptions_IsFollowModeWithoutRoots()
    {
        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var options = ReadFileAccess(directory.DirectoryPath, "in.yaml", null);

        // Assert
        Assert.Equal(LinkMode.Follow, options.LinkMode);
        Assert.Empty(options.Roots);
        Assert.Equal(Path.GetFullPath(directory.DirectoryPath), options.BaseDirectory);
    }

    /// <summary>
    ///     Test that each mode, in any letter case and with spaces around its tokens, maps onto its FileScope link mode:
    ///     any onto follow (no roots), roots onto within, and no-symlinks and roots,no-symlinks onto block, the contained
    ///     modes with the default allowed folders as roots.
    /// </summary>
    /// <param name="mode">The value of <c>--file-access</c>.</param>
    /// <param name="expected">The FileScope link mode.</param>
    [Theory]
    [InlineData("any", LinkMode.Follow)]
    [InlineData("roots", LinkMode.Within)]
    [InlineData("no-symlinks", LinkMode.Block)]
    [InlineData("roots,no-symlinks", LinkMode.Block)]
    [InlineData("NO-SYMLINKS, roots", LinkMode.Block)]
    public void Context_ReadFileAccess_EachMode_MapsOntoItsLinkMode(string mode, LinkMode expected)
    {
        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var options = ReadFileAccess(directory.DirectoryPath, "in.yaml", mode);

        // Assert: the link mode, and the working directory as the only default root of a contained mode
        Assert.Equal(expected, options.LinkMode);
        if (expected == LinkMode.Follow)
        {
            Assert.Empty(options.Roots);
        }
        else
        {
            Assert.Equal([Path.GetFullPath(directory.DirectoryPath)], options.Roots);
        }
    }

    /// <summary>
    ///     Test that a value that is not a mode is a usage error that lists the modes.
    /// </summary>
    /// <param name="mode">The value of <c>--file-access</c>.</param>
    [Theory]
    [InlineData("all")]
    [InlineData("any,roots")]
    [InlineData("")]
    [InlineData("roots,,no-symlinks")]
    [InlineData("roots;no-symlinks")]
    [InlineData("roots,roots")]
    [InlineData("no-symlinks,NO-SYMLINKS")]
    public void Context_ReadFileAccess_InvalidMode_IsUsageErrorListingTheModes(string mode)
    {
        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var failure = Assert.Throws<ArgumentException>(() => ReadFileAccess(directory.DirectoryPath, "in.yaml", mode));

        // Assert
        Assert.Equal(
            $"'{mode}' is not a value of --file-access. Use any (the default), roots, no-symlinks, or roots,no-symlinks.",
            failure.Message);
    }

    /// <summary>
    ///     Test that <c>--allow-root</c> alone selects the within mode confined to the folders it names (a relative
    ///     folder taken from the working directory), which replace the default folders.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_AllowRootAlone_ConfinesToTheNamedFolders()
    {
        // Arrange: two folders, the second named by its full path, and the input in a third
        using var directory = new TemporaryDirectory();
        var a = CreateDirectory(directory, "a");
        var b = CreateDirectory(directory, "b");
        var inputFolder = CreateDirectory(directory, "input");
        var input = Path.Combine(inputFolder, "in.yaml");

        // Act
        var options = ReadFileAccess(directory.DirectoryPath, input, null, "a", b);

        // Assert: the mode is within; files in both folders are allowed; the folder of the input and the working
        // directory are not default folders any more
        Assert.Equal(LinkMode.Within, options.LinkMode);
        Assert.Equal([Path.GetFullPath(a), Path.GetFullPath(b)], options.Roots);
        Assert.True(Allows(options, directory.DirectoryPath, Path.Combine(a, "x.yaml")));
        Assert.True(Allows(options, directory.DirectoryPath, Path.Combine(b, "y.yaml")));
        Assert.False(Allows(options, directory.DirectoryPath, Path.Combine(inputFolder, "z.yaml")));
        Assert.False(Allows(options, directory.DirectoryPath, Path.Combine(directory.DirectoryPath, "w.yaml")));
    }

    /// <summary>
    ///     Test that <c>--allow-root</c> with <c>--file-access no-symlinks</c> is accepted and selects the block mode
    ///     confined to the named folders, as <c>roots,no-symlinks</c> does.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_AllowRootWithNoSymlinks_IsBlockModeWithTheNamedFolders()
    {
        // Arrange
        using var directory = new TemporaryDirectory();
        var a = CreateDirectory(directory, "a");

        // Act
        var noSymlinks = ReadFileAccess(directory.DirectoryPath, "in.yaml", "no-symlinks", "a");
        var both = ReadFileAccess(directory.DirectoryPath, "in.yaml", "roots,no-symlinks", "a");

        // Assert
        Assert.Equal(LinkMode.Block, noSymlinks.LinkMode);
        Assert.Equal([Path.GetFullPath(a)], noSymlinks.Roots);
        Assert.Equal(both, noSymlinks);
    }

    /// <summary>
    ///     Test that <c>--allow-root</c> with <c>--file-access any</c>, which confines nothing, is a usage error that names
    ///     the conflict.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_AllowRootWithAny_IsUsageErrorNamingTheConflict()
    {
        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var failure = Assert.Throws<ArgumentException>(() => ReadFileAccess(directory.DirectoryPath, "in.yaml", "ANY", "."));

        // Assert
        Assert.Equal(
            "The options --file-access any and --allow-root cannot be used together. "
            + "--allow-root confines references to the folders it names: drop --file-access any, or write --file-access roots.",
            failure.Message);
    }

    /// <summary>
    ///     Test that an <c>--allow-root</c> folder that does not exist (or is a file) is a usage error.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_AllowRootThatDoesNotExist_IsUsageError()
    {
        // Arrange: a file where a folder is expected
        using var directory = new TemporaryDirectory();
        File.WriteAllText(directory.GetFilePath("file.txt"), "x");

        // Act
        var missing = Assert.Throws<ArgumentException>(() => ReadFileAccess(directory.DirectoryPath, "in.yaml", null, "missing"));
        var file = Assert.Throws<ArgumentException>(() => ReadFileAccess(directory.DirectoryPath, "in.yaml", null, "file.txt"));

        // Assert
        Assert.Equal(
            "The folder 'missing' of --allow-root does not exist. Name an existing folder; a relative folder is taken from the current folder.",
            missing.Message);
        Assert.StartsWith("The folder 'file.txt' of --allow-root does not exist.", file.Message, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Test that an <c>--allow-root</c> naming a network location is a usage error, decided from its text so no host
    ///     is contacted.
    /// </summary>
    /// <param name="root">The value of <c>--allow-root</c>.</param>
    [Theory]
    [InlineData("//dictionarymark-test.invalid/share")]
    [InlineData(@"\\dictionarymark-test.invalid\share")]
    public void Context_ReadFileAccess_AllowRootNetworkLocation_IsUsageError(string root)
    {
        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var failure = Assert.Throws<ArgumentException>(() => ReadFileAccess(directory.DirectoryPath, "in.yaml", null, root));

        // Assert
        Assert.Equal(
            $"The folder '{root}' of --allow-root is a network location, and the contained file-access modes allow only "
            + "folders on a local file system. Name a local folder, or use --file-access any.",
            failure.Message);
    }

    /// <summary>
    ///     Test that an <c>--allow-root</c> folder on a file system that is not known to be local (Linux's <c>/proc</c>)
    ///     is a usage error naming the folder and the workaround. Linux only.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_AllowRootOnFileSystemNotLocal_IsUsageError()
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self"))
        {
            Assert.Skip("This scenario needs Linux and its /proc file system.");
        }

        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var failure = Assert.Throws<ArgumentException>(() => ReadFileAccess(directory.DirectoryPath, "in.yaml", "roots", "/proc"));

        // Assert
        Assert.StartsWith("The folder '/proc' of --allow-root is not on a file system known to be local", failure.Message, StringComparison.Ordinal);
        Assert.Contains("--accept-reduced-guarantees", failure.Message);
        Assert.Contains("use --file-access any.", failure.Message);
    }

    /// <summary>
    ///     Test that <c>--accept-reduced-guarantees</c> with a contained mode sets the opt-in on the scope options.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_AcceptReducedGuaranteesInContainedMode_SetsTheOption()
    {
        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var accepted = Context.ReadFileAccess("roots", [directory.DirectoryPath], [], directory.DirectoryPath, acceptReducedGuarantees: true);
        var plain = Context.ReadFileAccess("roots", [directory.DirectoryPath], [], directory.DirectoryPath);

        // Assert
        Assert.Equal(LinkMode.Within, accepted.LinkMode);
        Assert.True(accepted.AcceptReducedGuarantees);
        Assert.False(plain.AcceptReducedGuarantees);
    }

    /// <summary>
    ///     Test that <c>--accept-reduced-guarantees</c> lets an <c>--allow-root</c> folder on a file system that is not
    ///     known to be local (Linux's <c>/proc</c>) be accepted instead of being a usage error. Linux only.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_AcceptReducedGuaranteesWithRootNotLocal_IsAccepted()
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self"))
        {
            Assert.Skip("This scenario needs Linux and its /proc file system.");
        }

        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var options = Context.ReadFileAccess("roots", ["/proc"], [], directory.DirectoryPath, acceptReducedGuarantees: true);

        // Assert
        Assert.Equal(["/proc"], options.Roots);
        Assert.True(options.AcceptReducedGuarantees);
    }

    /// <summary>
    ///     Test that <c>--accept-reduced-guarantees</c> without a contained mode (the default mode, or an explicit
    ///     <c>any</c>) is a usage error that names the option and the ways out.
    /// </summary>
    /// <param name="mode">The value of <c>--file-access</c>, or null when it is not given.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("any")]
    public void Context_ReadFileAccess_AcceptReducedGuaranteesWithoutContainedMode_IsUsageError(string? mode)
    {
        // Arrange
        using var directory = new TemporaryDirectory();

        // Act
        var failure = Assert.Throws<ArgumentException>(
            () => Context.ReadFileAccess(mode, [], [], directory.DirectoryPath, acceptReducedGuarantees: true));

        // Assert
        Assert.Equal(
            "The option --accept-reduced-guarantees applies only to the contained file-access modes. "
            + "Name the allowed folders with --allow-root, or choose --file-access roots or no-symlinks, "
            + "or drop --accept-reduced-guarantees.",
            failure.Message);
    }

    /// <summary>
    ///     Test that the default folders of the contained modes are the working directory and the folder of each input
    ///     outside it, once each.
    /// </summary>
    [Fact]
    public void Context_DefaultRoots_AreTheWorkingDirectoryAndEachInputFolderOutsideIt()
    {
        // Arrange: the working directory, an input inside it, and two inputs in one other folder
        using var directory = new TemporaryDirectory();
        var work = CreateDirectory(directory, "work");
        var inputs = new[]
        {
            Path.Combine(work, "sub", "a.yaml"),
            "relative.yaml",
            Path.Combine(directory.DirectoryPath, "other", "b.yaml"),
            Path.Combine(directory.DirectoryPath, "other", "c.yaml")
        };

        // Act
        var roots = Context.DefaultRoots(inputs, work);

        // Assert
        Assert.Equal([work, Path.Combine(directory.DirectoryPath, "other")], roots);
    }

    /// <summary>
    ///     Test that <c>--file-access roots</c> without <c>--allow-root</c> allows the working directory and the folder of
    ///     the input, and nothing else.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_RootsWithoutAllowRoot_UsesTheDefaultRoots()
    {
        // Arrange: the input outside the working directory (the roots are opened when the options are read, so the
        // folders exist)
        using var directory = new TemporaryDirectory();
        var work = CreateDirectory(directory, "work");
        var site = CreateDirectory(directory, "site");
        var input = Path.Combine(site, "in.yaml");

        // Act
        var options = ReadFileAccess(work, input, "roots");

        // Assert
        Assert.Equal(LinkMode.Within, options.LinkMode);
        Assert.True(Allows(options, work, Path.Combine(work, "x.yaml")));
        Assert.True(Allows(options, work, Path.Combine(site, "y.yaml")));
        Assert.False(Allows(options, work, Path.Combine(directory.DirectoryPath, "z.yaml")));
    }

    /// <summary>
    ///     Test that <c>--file-access no-symlinks</c> without <c>--allow-root</c> also confines references to the default
    ///     folders: a file outside them is denied.
    /// </summary>
    [Fact]
    public void Context_ReadFileAccess_NoSymlinksWithoutAllowRoot_ConfinesToTheDefaultRoots()
    {
        // Arrange
        using var directory = new TemporaryDirectory();
        var work = CreateDirectory(directory, "work");

        // Act
        var options = ReadFileAccess(work, "in.yaml", "no-symlinks");

        // Assert
        Assert.Equal(LinkMode.Block, options.LinkMode);
        Assert.True(Allows(options, work, Path.Combine(work, "x.yaml")));
        Assert.False(Allows(options, work, Path.Combine(directory.DirectoryPath, "z.yaml")));
    }

    /// <summary>Test that without --file-access and --allow-root the context's options are the follow mode.</summary>
    [Fact]
    public void Context_Create_NoFileAccessOptions_IsFollowMode()
    {
        // Act
        using var context = Context.Create(["--input", "a.yaml"]);

        // Assert
        Assert.Equal(LinkMode.Follow, context.FileAccess.LinkMode);
        Assert.Empty(context.FileAccess.Roots);
    }

    /// <summary>Test that a repeated --file-access keeps the value of its last occurrence.</summary>
    [Fact]
    public void Context_Create_FileAccessRepeated_LastValueWins()
    {
        // Act
        using var context = Context.Create(["--file-access", "roots", "--file-access", "no-symlinks"]);

        // Assert
        Assert.Equal(LinkMode.Block, context.FileAccess.LinkMode);
    }

    /// <summary>Test that a repeated --allow-root allows every folder it names.</summary>
    [Fact]
    public void Context_Create_AllowRootRepeated_AllFoldersAllowed()
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var a = CreateDirectory(tmpDir, "a");
        var b = CreateDirectory(tmpDir, "b");

        // Act
        using var context = Context.Create(["--allow-root", a, "--allow-root", b]);

        // Assert
        Assert.Equal(LinkMode.Within, context.FileAccess.LinkMode);
        Assert.True(Allows(context.FileAccess, a, Path.Combine(a, "x.yaml")));
        Assert.True(Allows(context.FileAccess, b, Path.Combine(b, "y.yaml")));
        Assert.False(Allows(context.FileAccess, tmpDir.DirectoryPath, Path.Combine(tmpDir.DirectoryPath, "z.yaml")));
    }

    /// <summary>Test that a mistake in the file-access options is reported before the config file is loaded.</summary>
    [Fact]
    public void Context_Create_FileAccessMistake_ReportedBeforeConfigIsLoaded()
    {
        // Arrange: a config file that does not exist
        using var tmpDir = new TemporaryDirectory();
        var missingConfig = Path.Combine(tmpDir.DirectoryPath, "missing.yaml");

        // Act
        var ex = Assert.Throws<ArgumentException>(
            () => Context.Create(["--config", missingConfig, "--file-access", "bogus"]));

        // Assert: the file-access mistake is reported, not the missing config file
        Assert.StartsWith("'bogus' is not a value of --file-access.", ex.Message, StringComparison.Ordinal);
    }

    /// <summary>Test that --file-access roots without --allow-root allows the working directory and the config file's folder.</summary>
    [Fact]
    public void Context_Create_RootsWithConfig_DefaultRootsIncludeConfigFolder()
    {
        // Arrange: a config file in a folder outside the working directory
        using var tmpDir = new TemporaryDirectory(Path.GetTempPath());
        var path = WriteConfig(tmpDir, OneTableConfig);
        var configFolder = Path.GetDirectoryName(path)!;
        var other = CreateDirectory(tmpDir, "other");

        // Act
        using var context = Context.Create(["--config", path, "--file-access", "roots"]);

        // Assert
        Assert.Equal(LinkMode.Within, context.FileAccess.LinkMode);
        Assert.True(Allows(context.FileAccess, configFolder, Path.Combine(configFolder, "a.yaml")));
        Assert.True(Allows(context.FileAccess, Environment.CurrentDirectory, Path.Combine(Environment.CurrentDirectory, $"b-{Guid.NewGuid():N}.yaml")));
        Assert.False(Allows(context.FileAccess, configFolder, Path.Combine(other, "c.yaml")));
    }
    /// <summary>
    ///     Test that an argument error message is exactly the intended text, with no parameter-name suffix.
    /// </summary>
    [Fact]
    public void Context_Create_UnknownArgument_MessageHasNoParameterName()
    {
        // Act: parse an unknown argument
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--unknown"]));

        // Assert: the message is the intended text only, as Program prints it to the user
        Assert.Equal("Unsupported argument '--unknown'", exception.Message);
    }

    /// <summary>
    ///     Test that an invalid option value is reported without a parameter-name suffix.
    /// </summary>
    [Fact]
    public void Context_Create_InvalidFormatValue_MessageHasNoParameterName()
    {
        // Act: parse a format option with a value it does not accept
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--format", "html"]));

        // Assert: the message is the intended text only
        Assert.Equal("--format requires 'table' or 'bullets'", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --log value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the log file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--log", "--silent"]));

        // Assert: the usual missing-value error is reported instead of taking '--silent' as the file name
        Assert.Equal("--log requires a filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that an option of the tool given in place of the --results value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_FollowedByOption_ThrowsArgumentException()
    {
        // Act: give another option of the tool where the results file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--results", "--validate"]));

        // Assert: the usual missing-value error is reported
        Assert.Equal("--results requires a results filename argument", exception.Message);
    }

    /// <summary>
    ///     Test that a short option of the tool given in place of the --output value is reported as a missing value.
    /// </summary>
    [Fact]
    public void Context_Create_OutputFlag_FollowedByShortOption_ThrowsArgumentException()
    {
        // Act: give the short input option where the output file name belongs
        var exception = Assert.Throws<ArgumentException>(() => Context.Create(["--output", "-i", "terms.yaml"]));

        // Assert: the usual missing-value error is reported
        Assert.Equal("--output requires an output file path", exception.Message);
    }

    /// <summary>
    ///     Test that a value starting with '-' that is not an option of the tool is still accepted.
    /// </summary>
    [Fact]
    public void Context_Create_ResultsFlag_DashPrefixedValue_SetsResultsFile()
    {
        // Act: give a file name that starts with '-' but is not an option name
        using var context = Context.Create(["--results", "-results.trx"]);

        // Assert: the value is taken as the file name
        Assert.Equal("-results.trx", context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that --log creates the folder of the log file when it does not exist.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_MissingFolder_CreatesLogFile()
    {
        // Arrange: a log file path below a folder that does not exist
        var rootDir = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}");
        var logFile = Path.Combine(rootDir, "missing", "output.log");
        try
        {
            // Act: open the log and write to it
            using (var context = Context.Create(["--log", logFile]))
            {
                context.WriteLine("Test message");
            }

            // Assert: the folder and the log file were created
            Assert.Contains("Test message", File.ReadAllText(logFile));
        }
        finally
        {
            if (Directory.Exists(rootDir))
            {
                Directory.Delete(rootDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that --log reports an InvalidOperationException when the folder of the log file cannot be created.
    /// </summary>
    [Fact]
    public void Context_Create_LogFlag_FolderCannotBeCreated_ThrowsInvalidOperationException()
    {
        // Arrange: a file that stands where the folder of the log file must be
        var blockingFile = Path.Combine(Path.GetTempPath(), $"context_test_{Guid.NewGuid()}.txt");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            // Act & Assert: the usual log-open error is reported
            var exception = Assert.Throws<InvalidOperationException>(() =>
                Context.Create(["--log", Path.Combine(blockingFile, "output.log")]));
            Assert.StartsWith("Failed to open log file", exception.Message);
        }
        finally
        {
            File.Delete(blockingFile);
        }
    }
}
