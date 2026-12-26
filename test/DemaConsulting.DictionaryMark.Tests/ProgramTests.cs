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

using System.Text.RegularExpressions;
using DemaConsulting.DictionaryMark.Cli;
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Tests;

/// <summary>
///     Unit tests for the Program class.
/// </summary>
[Collection("Sequential")]
public class ProgramTests
{
    /// <summary>
    ///     Test that Run with version flag displays version only.
    /// </summary>
    [Fact]
    public void Program_Run_WithVersionFlag_DisplaysVersionOnly()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--version"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains(Program.Version, output);
            Assert.DoesNotContain("Copyright", output);
            Assert.DoesNotContain("DictionaryMark version", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with help flag displays usage information.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_DisplaysUsageInformation()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--help"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Contains("--version", output);
            Assert.Contains("--help", output);
            Assert.Contains("--config FILE", output);
            Assert.Contains("--column-widths LIST", output);
            Assert.Contains("--root DIR", output);
            Assert.Contains("--file-access MODE", output);
            Assert.Contains("roots,no-symlinks", output);
            Assert.Contains("--allow-root DIR", output);
            Assert.Contains("--accept-reduced-guarantees", output);
            Assert.Contains($"{HelpCommand.ToolName} help [topic]", output);
            Assert.EndsWith(HelpCommand.Default.Footer, output.TrimEnd());
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that the reduced-guarantee warning starts with <c>Warning:</c>, names the job when it has a label, and
    ///     names the option and what the reduced guarantees weaken.
    /// </summary>
    [Fact]
    public void Program_ReducedGuaranteesWarning_NamesTheJobAndTheOption()
    {
        // Act
        var labeled = Program.ReducedGuaranteesWarning("table job 1 ('out.md')");
        var unlabeled = Program.ReducedGuaranteesWarning(null);

        // Assert
        Assert.Equal(
            "Warning: table job 1 ('out.md'): file access ran with reduced guarantees (--accept-reduced-guarantees): a file "
            + "or folder it used is not on a file system known to be local, so a link or hard link changed there by another "
            + "computer or program may go unnoticed.",
            labeled);
        Assert.StartsWith("Warning: file access ran with reduced guarantees (--accept-reduced-guarantees): ", unlabeled);
    }

    /// <summary>
    ///     Test that every line of the usage information fits an 80-column terminal.
    /// </summary>
    [Fact]
    public void Program_Run_WithHelpFlag_FitsEightyColumns()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--help"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: no line of the usage information is wider than 80 columns
            var lines = outWriter.ToString().Split('\n').Select(line => line.TrimEnd('\r')).ToList();
            Assert.Contains(lines, line => line.StartsWith("Usage:", StringComparison.Ordinal));
            Assert.All(lines, line => Assert.True(line.Length <= 80, $"Line is {line.Length} columns: {line}"));
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main answers the help verb from the help cards before the options are parsed.
    /// </summary>
    [Fact]
    public void Program_Main_WithHelpVerb_PrintsHelpIndex()
    {
        // Arrange: capture console output
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);

            // Act: invoke Main with the help verb, which is not an option
            var result = Program.Main(["help"]);

            // Assert: the topic index is printed without the banner, and the exit code is success
            var output = outWriter.ToString();
            Assert.Equal(0, result);
            Assert.Contains($"Help topics ({HelpCommand.ToolName} help <topic>):", output);
            Assert.Matches($@"(?m)^[ \t]*{Regex.Escape(HelpCommand.RootCardIds[0])}[ \t]{{2,}}\S", output);
            Assert.DoesNotContain("Copyright", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with validate flag runs validation.
    /// </summary>
    [Fact]
    public void Program_Run_WithValidateFlag_RunsValidation()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--validate"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Total Tests:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with no arguments displays the banner and the usage hint.
    /// </summary>
    [Fact]
    public void Program_Run_NoArguments_DisplaysUsageHint()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create([]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: the banner, then both lines of the usage hint, with exit code 0
            var output = outWriter.ToString();
            Assert.Contains("DictionaryMark version", output);
            Assert.Contains("Copyright", output);
            Assert.Contains("No input files specified. Use --input (-i) to specify input YAML files.", output);
            Assert.Contains("Run with --help for usage information.", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with input patterns invokes dictionary generation.
    /// </summary>
    /// <remarks>
    ///     Requirement: DictionaryMark-Program-GenerateDictionary
    /// </remarks>
    [Fact]
    public void Program_Run_WithInputPatterns_InvokesDictionaryGeneration()
    {
        // Arrange: create a temporary YAML file with a dictionary entry
        using var tmpDir = new TemporaryDirectory();
        var tmpFile = tmpDir.GetFilePath("input.yaml");
        var originalOut = Console.Out;
        try
        {
            File.WriteAllText(tmpFile, "API: Application Programming Interface\n");

            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["--input", tmpFile]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior - dictionary generation output is present
            var output = outWriter.ToString();
            Assert.Contains("API", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with config-file table jobs invokes dictionary generation.
    /// </summary>
    [Fact]
    public void Program_Run_WithConfigTables_InvokesDictionaryGeneration()
    {
        // Arrange: a dictionary and a config file with one table job
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("input.yaml"), "API: Application Programming Interface\n");
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(config, "tables:\n  - input: input.yaml\n    output: out.md\n");
        using var context = Context.Create(["--silent", "--config", config]);

        // Act: execute the operation being tested
        Program.Run(context);

        // Assert: the job output was generated
        Assert.Equal(0, context.ExitCode);
        Assert.Contains("API", File.ReadAllText(tmpDir.GetFilePath("out.md")));
    }

    /// <summary>
    ///     Test that version property returns non-empty version string.
    /// </summary>
    [Fact]
    public void Program_Version_Read_ReturnsNonEmptyString()
    {
        // Act: execute the operation being tested
        var version = Program.Version;

        // Assert: verify expected behavior
        Assert.False(string.IsNullOrWhiteSpace(version));
    }

    /// <summary>
    ///     Test that Main with invalid arguments returns non-zero exit code.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReturnsNonZeroExitCode()
    {
        // Arrange: redirect stderr to suppress error output during test
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: invalid arguments produce a non-zero exit code
            Assert.Equal(1, result);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Run with short version flag -v displays version.
    /// </summary>
    [Fact]
    public void Program_Run_WithShortVersionFlag_DisplaysVersion()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-v"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains(Program.Version, output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with short help flag -h displays usage.
    /// </summary>
    [Fact]
    public void Program_Run_WithShortHelpFlag_DisplaysUsage()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-h"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Run with short help flag -? displays usage.
    /// </summary>
    [Fact]
    public void Program_Run_WithQuestionMarkFlag_DisplaysUsage()
    {
        // Arrange: setup test conditions
        var originalOut = Console.Out;
        try
        {
            using var outWriter = new StringWriter();
            Console.SetOut(outWriter);
            using var context = Context.Create(["-?"]);

            // Act: execute the operation being tested
            Program.Run(context);

            // Assert: verify expected behavior
            var output = outWriter.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
            Assert.Equal(0, context.ExitCode);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Main prints an argument error as exactly 'Error: ' and the intended message.
    /// </summary>
    [Fact]
    public void Program_Main_WithInvalidArgs_ReportsErrorWithoutParameterName()
    {
        // Arrange: capture stderr
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with an invalid argument
            var result = Program.Main(["--invalid-argument"]);

            // Assert: exit code 1 and the message carries no "(Parameter 'args')" suffix
            Assert.Equal(1, result);
            Assert.Equal("Error: Unsupported argument '--invalid-argument'", errWriter.ToString().Trim());
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Main reports a file failure (a log file that cannot be opened) as one 'Error:' line with exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_WithBlockedLogFolder_ReportsErrorAndReturnsOne()
    {
        // Arrange: a file that stands where the folder of the log file must be; capture stderr
        using var tmpDir = new TemporaryDirectory();
        var blockingFile = tmpDir.GetFilePath("blocker.txt");
        File.WriteAllText(blockingFile, "not a folder");
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke Main with a log file that cannot be created
            var result = Program.Main(["--log", Path.Combine(blockingFile, "tool.log")]);

            // Assert: Main's expected-error catch printed one 'Error:' line and returned 1
            var error = errWriter.ToString().Trim();
            Assert.Equal(1, result);
            Assert.StartsWith("Error: Failed to open log file", error);
            Assert.Single(error.Split('\n'));
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that the classification used by Main's expected-error catch includes every argument, file, and
    ///     data failure type (no YAML parser exception reaches the tool; the Core library reports those).
    /// </summary>
    /// <remarks>
    ///     Only the classification is verified here. Main's catch, stderr format, and exit code are verified
    ///     end to end by the Program_Main_* tests, with an argument failure and a file failure.
    /// </remarks>
    [Fact]
    public void Program_IsExpectedError_ExpectedFailure_ReturnsTrue()
    {
        // Arrange: one failure of every expected kind, including IOException subclasses
        Exception[] failures =
        [
            new ArgumentException("message"),
            new InvalidOperationException("message"),
            new IOException("message"),
            new FileNotFoundException("message"),
            new DirectoryNotFoundException("message"),
            new UnauthorizedAccessException("message"),
            new FormatException("message"),
            new InvalidDataException("message")
        ];

        // Act & Assert: each is classed as an expected error
        Assert.All(failures, failure => Assert.True(Program.IsExpectedError(failure), failure.GetType().Name));
    }

    /// <summary>
    ///     Test that Run reports the errors of several table jobs in job order, followed by the run-level summary, and
    ///     still generates the job that succeeded.
    /// </summary>
    [Fact]
    public void Program_Run_MultipleTableJobs_ReportsErrorsInJobOrderThenRunErrors()
    {
        // Arrange: three table jobs; the first and the third name inputs that do not exist
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "API: Application Programming Interface\n");
        var config = tmpDir.GetFilePath("dictionarymark.yaml");
        File.WriteAllText(
            config,
            "tables:\n  - input: first.yaml\n    output: a.md\n  - input: terms.yaml\n    output: b.md\n"
            + "  - input: third.yaml\n    output: c.md\n");
        using var context = Context.Create(["--config", config]);

        // Act
        var (output, error) = CaptureRun(context);

        // Assert: job 1, then job 3, then the summary; job 2 written; exit code 1
        var first = error.IndexOf("Error: table job 1 ('a.md'): Input file 'first.yaml' was not found.", StringComparison.Ordinal);
        var third = error.IndexOf("Error: table job 3 ('c.md'): Input file 'third.yaml' was not found.", StringComparison.Ordinal);
        var summary = error.IndexOf("Error: 2 of 3 table jobs failed.", StringComparison.Ordinal);
        Assert.True(first >= 0, error);
        Assert.True(third > first, error);
        Assert.True(summary > third, error);
        Assert.DoesNotContain("table job 2", error);
        Assert.DoesNotContain("API", output);
        Assert.Contains("API", File.ReadAllText(tmpDir.GetFilePath("b.md")));
        Assert.Equal(1, context.ExitCode);
    }

    /// <summary>
    ///     Test that Run writes the Markdown of a successful job without an output file to standard output, after the
    ///     banner, and writes nothing to standard error.
    /// </summary>
    [Fact]
    public void Program_Run_SuccessfulJobWithoutOutput_MarkdownWritten()
    {
        // Arrange: a command-line job without --output
        using var tmpDir = new TemporaryDirectory();
        var input = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(input, "API: Application Programming Interface\n");
        using var context = Context.Create(["--input", input]);

        // Act
        var (output, error) = CaptureRun(context);

        // Assert: the Markdown follows the banner on stdout; stderr is empty; exit code 0
        var banner = output.IndexOf("DictionaryMark version", StringComparison.Ordinal);
        var markdown = output.IndexOf("- **API**: Application Programming Interface", StringComparison.Ordinal);
        Assert.True(banner >= 0, output);
        Assert.True(markdown > banner, output);
        Assert.True(string.IsNullOrWhiteSpace(error), error);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that an action flag given together with inputs and an output runs only that action and skips
    ///     generation, so no output file is written.
    /// </summary>
    /// <param name="action">The action flag.</param>
    /// <param name="expected">Text that only the action writes.</param>
    [Theory]
    [InlineData("--version", null)]
    [InlineData("--help", "Usage:")]
    [InlineData("--validate", "Total Tests:")]
    public void Program_Run_ActionFlagWithInputs_SkipsGeneration(string action, string? expected)
    {
        // Arrange: a valid command-line job that would write out.md
        using var tmpDir = new TemporaryDirectory();
        var input = tmpDir.GetFilePath("terms.yaml");
        File.WriteAllText(input, "API: Application Programming Interface\n");
        var outputFile = Path.Combine(tmpDir.DirectoryPath, "out.md");
        using var context = Context.Create([action, "--input", input, "--output", outputFile]);

        // Act
        var (output, _) = CaptureRun(context);

        // Assert: the action ran, generation did not, and the exit code is 0
        Assert.Contains(expected ?? Program.Version, output);
        Assert.False(File.Exists(outputFile), "Generation must be skipped when an action flag is given");
        Assert.DoesNotContain("- **API**:", output);
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that an invalid dictionary input, run end to end through Main, is reported as an 'Error:' line naming
    ///     the file on stderr, writes no Markdown to stdout, and returns exit code 1.
    /// </summary>
    [Fact]
    public void Program_Main_InvalidDictionaryInput_ReportsErrorOnStderrAndExitsOne()
    {
        // Arrange: a malformed YAML dictionary; capture stdout and stderr
        using var tmpDir = new TemporaryDirectory();
        var input = tmpDir.GetFilePath("bad.yaml");
        File.WriteAllText(input, "API: [Application Programming Interface\n");
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);

            // Act
            var exitCode = Program.Main(["--input", input]);

            // Assert: one error line naming the file on stderr, no Markdown on stdout, exit code 1
            var error = errWriter.ToString();
            Assert.Equal(1, exitCode);
            Assert.StartsWith("Error: ", error.TrimStart());
            Assert.Contains(input, error);
            Assert.DoesNotContain("Unexpected error", error);
            Assert.DoesNotContain("- **", outWriter.ToString());
            Assert.DoesNotContain("API", outWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>Runs <see cref="Program.Run"/> with captured standard output and standard error.</summary>
    /// <param name="context">The context to run.</param>
    /// <returns>The captured standard output and standard error.</returns>
    private static (string Output, string Error) CaptureRun(Context context)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            Program.Run(context);
            return (outWriter.ToString(), errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that a programming fault is not classed as an expected error.
    /// </summary>
    [Fact]
    public void Program_IsExpectedError_UnexpectedFailure_ReturnsFalse()
    {
        // Arrange: a failure that indicates a defect, not bad input
        var exception = new NullReferenceException("message");

        // Act: classify the failure
        var expected = Program.IsExpectedError(exception);

        // Assert: it is not classed as expected, so it stays on the unexpected-error path
        Assert.False(expected);
    }
}
