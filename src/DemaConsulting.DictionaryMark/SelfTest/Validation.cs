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

using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using DemaConsulting.DictionaryMark.Cli;
using DemaConsulting.DictionaryMark.Utilities;
using DemaConsulting.TestResults.IO;

namespace DemaConsulting.DictionaryMark.SelfTest;

/// <summary>
///     Provides self-validation functionality for DictionaryMark.
/// </summary>
internal static partial class Validation
{
    /// <summary>Argument string for the --silent flag passed to self-test sub-invocations.</summary>
    private const string SilentArg = "--silent";

    /// <summary>Argument string for the --input flag passed to self-test sub-invocations.</summary>
    private const string InputArg = "--input";
    /// <summary>
    ///     Runs self-validation tests and optionally writes results to a file.
    /// </summary>
    /// <param name="context">The context containing command line arguments and program state.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
    /// <remarks>
    ///     If any self-test fails, <c>context.WriteError</c> is called for each failure, which sets
    ///     <c>context.ExitCode</c> to 1 as a side-effect. If a results file is requested and its
    ///     extension is unsupported, <c>context.WriteError</c> is also called, resulting in a
    ///     non-zero exit code.
    /// </remarks>
    public static void Run(Context context)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(context);

        // Print validation header
        PrintValidationHeader(context);

        // Create test results collection
        var testResults = new DemaConsulting.TestResults.TestResults
        {
            Name = "DictionaryMark Self-Validation"
        };

        // Run core functionality tests
        RunVersionTest(context, testResults);
        RunHelpTest(context, testResults);
        RunBulletGenerationTest(context, testResults);
        RunTableGenerationTest(context, testResults);
        RunCustomHeadersTest(context, testResults);
        RunConflictDetectionTest(context, testResults);
        RunHiddenEntryTest(context, testResults);
        RunDeprecatedTableTest(context, testResults);
        RunColumnWidthsTest(context, testResults);
        RunConfigTablesTest(context, testResults);
        RunFileAccessRootsTest(context, testResults);

        // Calculate totals
        var totalTests = testResults.Results.Count;
        var passedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Passed);
        var failedTests = testResults.Results.Count(t => t.Outcome == DemaConsulting.TestResults.TestOutcome.Failed);

        // Print summary
        context.WriteLine("");
        context.WriteLine($"Total Tests: {totalTests}");
        context.WriteLine($"Passed: {passedTests}");
        if (failedTests > 0)
        {
            context.WriteError($"Failed: {failedTests}");
        }
        else
        {
            context.WriteLine($"Failed: {failedTests}");
        }

        // Write results file if requested
        if (context.ResultsFile != null)
        {
            WriteResultsFile(context, testResults);
        }
    }

    /// <summary>
    ///     Minimum width of the name column of the validation information table.
    /// </summary>
    private const int MinimumNameWidth = 19;

    /// <summary>
    ///     Minimum width of the value column of the validation information table.
    /// </summary>
    /// <remarks>
    ///     Typical values fit in 50 characters; a longer value widens the whole column so every row
    ///     of the table keeps the same width.
    /// </remarks>
    private const int MinimumValueWidth = 50;

    /// <summary>
    ///     Prints the validation header with system information.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <remarks>
    ///     The header, the separator, and every row use the same computed name and value column widths, so the
    ///     table keeps one width even when a value (for example a long OS description) exceeds the minimum.
    /// </remarks>
    private static void PrintValidationHeader(Context context)
    {
        var heading = new string('#', context.HeadingDepth);
        context.WriteLine($"{heading} DEMA Consulting DictionaryMark");
        context.WriteLine("");

        // Collect the rows first so each column can be as wide as its longest entry
        (string Name, string Value)[] rows =
        [
            ("Tool Version", Program.Version),
            ("Machine Name", Environment.MachineName),
            ("OS Version", RuntimeInformation.OSDescription),
            ("DotNet Runtime", RuntimeInformation.FrameworkDescription),
            ("Time Stamp", $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC")
        ];
        const string nameHeader = "Information";
        const string valueHeader = "Value";
        var nameWidth = Math.Max(MinimumNameWidth, Math.Max(nameHeader.Length, rows.Max(row => row.Name.Length)));
        var valueWidth = Math.Max(MinimumValueWidth, Math.Max(valueHeader.Length, rows.Max(row => row.Value.Length)));

        // Write the header, separator, and rows with every cell padded to its column width
        context.WriteLine($"| {nameHeader.PadRight(nameWidth)} | {valueHeader.PadRight(valueWidth)} |");
        context.WriteLine($"| :{new string('-', nameWidth - 1)} | :{new string('-', valueWidth - 1)} |");
        foreach (var (name, value) in rows)
        {
            context.WriteLine($"| {name.PadRight(nameWidth)} | {value.PadRight(valueWidth)} |");
        }

        context.WriteLine("");
    }

    /// <summary>
    ///     Runs a test for version display functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunVersionTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("DictionaryMark_VersionDisplay");

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var logFile = tempDir.GetFilePath("version-test.log");

            // Build command line arguments
            var args = new List<string>
            {
                SilentArg,
                "--log", logFile,
                "--version"
            };

            // Run the program
            int exitCode;
            using (var testContext = Context.Create([.. args]))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // Check if execution succeeded
            if (exitCode == 0)
            {
                // Read log content
                var logContent = File.ReadAllText(logFile);

                // Verify version string is in log (version contains dots like 0.0.0)
                if (!string.IsNullOrWhiteSpace(logContent) &&
                    VersionPattern().IsMatch(logContent))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ DictionaryMark_VersionDisplay - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Version string not found in log";
                    context.WriteError($"✗ DictionaryMark_VersionDisplay - Failed: Version string not found in log");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode}";
                context.WriteError($"✗ DictionaryMark_VersionDisplay - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "DictionaryMark_VersionDisplay", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test for help display functionality.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunHelpTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult("DictionaryMark_HelpDisplay");

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var logFile = tempDir.GetFilePath("help-test.log");

            // Build command line arguments
            var args = new List<string>
            {
                SilentArg,
                "--log", logFile,
                "--help"
            };

            // Run the program
            int exitCode;
            using (var testContext = Context.Create([.. args]))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // Check if execution succeeded
            if (exitCode == 0)
            {
                // Read log content
                var logContent = File.ReadAllText(logFile);

                // Verify help text is in log
                if (logContent.Contains("Usage:") && logContent.Contains("Options:"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ DictionaryMark_HelpDisplay - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Help text not found in log";
                    context.WriteError($"✗ DictionaryMark_HelpDisplay - Failed: Help text not found in log");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode}";
                context.WriteError($"✗ DictionaryMark_HelpDisplay - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, "DictionaryMark_HelpDisplay", ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test for bullet list generation from a YAML input file.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunBulletGenerationTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_BulletGeneration";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var inputFile = tempDir.GetFilePath("input.yaml");
            var outputFile = tempDir.GetFilePath("output.md");

            File.WriteAllText(inputFile, $"Alpha: First letter{Environment.NewLine}Beta: Second letter{Environment.NewLine}");

            var args = new[] { SilentArg, InputArg, inputFile, "--format", "bullets", "--output", outputFile };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode == 0 && File.Exists(outputFile))
            {
                var content = File.ReadAllText(outputFile);
                if (content.Contains("**Alpha**: First letter") &&
                    content.Contains("**Beta**: Second letter"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {TestName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Expected bullet entries not found in output";
                    context.WriteError($"✗ {TestName} - Failed: Expected bullet entries not found in output");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode} or output file not created";
                context.WriteError($"✗ {TestName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test for Markdown table generation from a YAML input file.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunTableGenerationTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_TableGeneration";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var inputFile = tempDir.GetFilePath("input.yaml");
            var outputFile = tempDir.GetFilePath("output.md");

            File.WriteAllText(inputFile, $"Alpha: First letter{Environment.NewLine}Beta: Second letter{Environment.NewLine}");

            var args = new[] { SilentArg, InputArg, inputFile, "--format", "table", "--output", outputFile };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode == 0 && File.Exists(outputFile))
            {
                var content = File.ReadAllText(outputFile);
                if (content.Contains("| Term") && content.Contains("| Definition") &&
                    content.Contains("Alpha") && content.Contains("First letter"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {TestName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Expected table content not found in output";
                    context.WriteError($"✗ {TestName} - Failed: Expected table content not found in output");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode} or output file not created";
                context.WriteError($"✗ {TestName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test for custom column header generation in table format.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunCustomHeadersTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_CustomHeaders";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var inputFile = tempDir.GetFilePath("input.yaml");
            var outputFile = tempDir.GetFilePath("output.md");

            File.WriteAllText(inputFile, $"Alpha: First letter{Environment.NewLine}");

            var args = new[]
            {
                SilentArg, InputArg, inputFile, "--format", "table",
                "--term-header", "Abbreviation", "--def-header", "Meaning",
                "--output", outputFile
            };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode == 0 && File.Exists(outputFile))
            {
                var content = File.ReadAllText(outputFile);
                if (content.Contains("Abbreviation") && content.Contains("Meaning"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {TestName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Custom headers not found in output";
                    context.WriteError($"✗ {TestName} - Failed: Custom headers not found in output");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode} or output file not created";
                context.WriteError($"✗ {TestName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test that conflict detection reports an error for conflicting definitions.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunConflictDetectionTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_ConflictDetection";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var fileA = tempDir.GetFilePath("a.yaml");
            var fileB = tempDir.GetFilePath("b.yaml");

            File.WriteAllText(fileA, $"Alpha: First letter{Environment.NewLine}");
            File.WriteAllText(fileB, $"Alpha: Different definition{Environment.NewLine}");

            var args = new[] { SilentArg, InputArg, fileA, InputArg, fileB };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // Conflicting definitions must produce a non-zero exit code
            if (exitCode != 0)
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                context.WriteLine($"✓ {TestName} - Passed");
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = "Conflict was not detected (expected non-zero exit code)";
                context.WriteError($"✗ {TestName} - Failed: Conflict was not detected");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test that an entry with <c>visible: false</c> is omitted from the generated Markdown.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunHiddenEntryTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_HiddenEntry";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var inputFile = tempDir.GetFilePath("input.yaml");
            var outputFile = tempDir.GetFilePath("output.md");

            File.WriteAllText(
                inputFile,
                $"Alpha: First letter{Environment.NewLine}Prime:{Environment.NewLine}  definition: Hidden definition{Environment.NewLine}  pos: verb{Environment.NewLine}  visible: false{Environment.NewLine}");

            var args = new[] { SilentArg, InputArg, inputFile, "--output", outputFile };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode == 0 && File.Exists(outputFile))
            {
                var content = File.ReadAllText(outputFile);
                if (content.Contains("Alpha") && !content.Contains("Prime"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {TestName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Hidden entry was rendered or visible entry was missing";
                    context.WriteError($"✗ {TestName} - Failed: Hidden entry was rendered or visible entry was missing");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode} or output file not created";
                context.WriteError($"✗ {TestName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test that <c>--kind deprecated</c> generates a deprecated-terms table.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunDeprecatedTableTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_DeprecatedTable";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var inputFile = tempDir.GetFilePath("deprecated.yaml");
            var outputFile = tempDir.GetFilePath("output.md");

            File.WriteAllText(inputFile, $"bench mode: {{ use: Test Mode, where: Product A }}{Environment.NewLine}");

            var args = new[] { SilentArg, InputArg, inputFile, "--kind", "deprecated", "--format", "table", "--output", outputFile };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode == 0 && File.Exists(outputFile))
            {
                var content = File.ReadAllText(outputFile);
                if (content.Contains("| Not used") && content.Contains("| Use instead") &&
                    content.Contains("Where it was used") && content.Contains("bench mode") && content.Contains("Test Mode"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {TestName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Expected deprecated table content not found in output";
                    context.WriteError($"✗ {TestName} - Failed: Expected deprecated table content not found in output");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode} or output file not created";
                context.WriteError($"✗ {TestName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test that <c>--column-widths</c> sizes the table separator in proportion to the weights.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunColumnWidthsTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_ColumnWidths";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var inputFile = tempDir.GetFilePath("input.yaml");
            var outputFile = tempDir.GetFilePath("output.md");

            File.WriteAllText(inputFile, $"Alpha: First letter{Environment.NewLine}");

            var args = new[] { SilentArg, InputArg, inputFile, "--format", "table", "--column-widths", "25,75", "--output", outputFile };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // Weights 25 and 75 scale to exactly 25 and 75 dashes
            var expectedSeparator = $"| :{new string('-', 25)} | :{new string('-', 75)} |";
            if (exitCode == 0 && File.Exists(outputFile))
            {
                var content = File.ReadAllText(outputFile);
                if (content.Contains(expectedSeparator) && content.Contains("| Alpha | First letter |"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {TestName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Expected proportional table separator not found in output";
                    context.WriteError($"✗ {TestName} - Failed: Expected proportional table separator not found in output");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode} or output file not created";
                context.WriteError($"✗ {TestName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test that a <c>--config</c> file with <c>tables</c> generates every table, resolving
    ///     relative paths (including <c>..</c>) from the config file's directory and creating missing
    ///     output directories.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunConfigTablesTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_ConfigTables";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var inputFile = tempDir.GetFilePath(Path.Combine("shared", "terms.yaml"));
            var configFile = tempDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));

            // The output directory is deliberately not created, so the tool must create it
            var tableFile = Path.Combine(tempDir.DirectoryPath, "out", "table.md");
            var bulletFile = Path.Combine(tempDir.DirectoryPath, "out", "bullets.md");

            File.WriteAllText(inputFile, $"Alpha: First letter{Environment.NewLine}");

            // Two jobs share a format default; the second overrides it, and both write to a missing directory
            var nl = Environment.NewLine;
            File.WriteAllText(
                configFile,
                $"format: table{nl}tables:{nl}" +
                $"  - input: ../shared/*.yaml{nl}    output: ../out/table.md{nl}" +
                $"  - input: ../shared/terms.yaml{nl}    output: ../out/bullets.md{nl}    format: bullets{nl}");

            var args = new[] { SilentArg, "--config", configFile };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            if (exitCode == 0 && File.Exists(tableFile) && File.Exists(bulletFile))
            {
                var table = File.ReadAllText(tableFile);
                var bullets = File.ReadAllText(bulletFile);
                if (table.Contains("| Alpha | First letter |") && bullets.Contains("- **Alpha**: First letter"))
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                    context.WriteLine($"✓ {TestName} - Passed");
                }
                else
                {
                    test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                    test.ErrorMessage = "Expected table job content not found in outputs";
                    context.WriteError($"✗ {TestName} - Failed: Expected table job content not found in outputs");
                }
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = $"Program exited with code {exitCode} or output files not created";
                context.WriteError($"✗ {TestName} - Failed: Exit code {exitCode}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs a test that <c>--allow-root</c> confines the outputs of a <c>--config</c> file: a table whose
    ///     output is outside the allowed folder is denied with <c>file-access-denied</c> and writes nothing (not
    ///     even its folder), while a table whose output is inside the folder is still generated.
    /// </summary>
    /// <remarks>
    ///     The table inside the folder is a positive control: it proves that the allowed folder is not simply
    ///     refusing everything (for example where the temporary folder is reached through a link).
    /// </remarks>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    private static void RunFileAccessRootsTest(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        const string TestName = "DictionaryMark_FileAccessRoots";
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(TestName);

        try
        {
            using var tempDir = new TemporaryDirectory(Path.GetTempPath());
            var configFolder = Path.Combine(tempDir.DirectoryPath, "config");
            var inputFile = tempDir.GetFilePath(Path.Combine("config", "terms.yaml"));
            var configFile = tempDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
            var logFile = tempDir.GetFilePath("file-access.log");
            var insideFile = Path.Combine(configFolder, "inside.md");
            var outsideFolder = Path.Combine(tempDir.DirectoryPath, "out");
            var outsideFile = Path.Combine(outsideFolder, "table.md");

            File.WriteAllText(inputFile, $"Alpha: First letter{Environment.NewLine}");

            // The first table writes inside the allowed folder; the second writes outside it
            var nl = Environment.NewLine;
            File.WriteAllText(
                configFile,
                $"tables:{nl}" +
                $"  - input: terms.yaml{nl}    output: inside.md{nl}" +
                $"  - input: terms.yaml{nl}    output: ../out/table.md{nl}");

            var args = new[] { SilentArg, "--log", logFile, "--config", configFile, "--allow-root", configFolder };
            int exitCode;
            using (var testContext = Context.Create(args))
            {
                Program.Run(testContext);
                exitCode = testContext.ExitCode;
            }

            // The denied table fails the run, writes nothing, and is reported as file-access-denied
            var insideWritten = File.Exists(insideFile) && File.ReadAllText(insideFile).Contains("- **Alpha**");
            var nothingOutside = !File.Exists(outsideFile) && !Directory.Exists(outsideFolder);
            var deniedLogged = File.Exists(logFile) && File.ReadAllText(logFile).Contains("file-access-denied");
            if (exitCode == 1 && insideWritten && nothingOutside && deniedLogged)
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                context.WriteLine($"✓ {TestName} - Passed");
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage =
                    $"Exit code {exitCode}, inside output written: {insideWritten}, " +
                    $"nothing written outside: {nothingOutside}, denial logged: {deniedLogged}";
                context.WriteError($"✗ {TestName} - Failed: {test.ErrorMessage}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, TestName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Writes test results to a file in TRX or JUnit format.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results to write.</param>
    private static void WriteResultsFile(Context context, DemaConsulting.TestResults.TestResults testResults)
    {
        if (context.ResultsFile == null)
        {
            return;
        }

        try
        {
            var extension = Path.GetExtension(context.ResultsFile).ToLowerInvariant();
            string content;

            if (extension == ".trx")
            {
                content = TrxSerializer.Serialize(testResults);
            }
            else if (extension == ".xml")
            {
                // Assume JUnit format for .xml extension
                content = JUnitSerializer.Serialize(testResults);
            }
            else
            {
                context.WriteError($"Error: Unsupported results file format '{extension}'. Use .trx or .xml extension.");
                return;
            }

            // Create the folder of the results file when it does not exist, then write the file; the catch below
            // reports a folder or file that cannot be written (including a malformed path) as an error
            PathHelpers.CreateParentDirectory(context.ResultsFile);
            File.WriteAllText(context.ResultsFile, content);
            context.WriteLine($"Results written to {context.ResultsFile}");
        }
        // Generic catch is justified here as a top-level handler to log file write errors
        catch (Exception ex)
        {
            context.WriteError($"Error: Failed to write results file: {ex.Message}");
        }
    }

    /// <summary>
    ///     Creates a new test result object with common properties.
    /// </summary>
    /// <param name="testName">The name of the test.</param>
    /// <returns>A new test result object.</returns>
    private static DemaConsulting.TestResults.TestResult CreateTestResult(string testName)
    {
        return new DemaConsulting.TestResults.TestResult
        {
            Name = testName,
            ClassName = "Validation",
            CodeBase = "DictionaryMark"
        };
    }

    /// <summary>
    ///     Finalizes a test result by setting its duration and adding it to the collection.
    /// </summary>
    /// <param name="test">The test result to finalize.</param>
    /// <param name="startTime">The start time of the test.</param>
    /// <param name="testResults">The test results collection to add to.</param>
    private static void FinalizeTestResult(
        DemaConsulting.TestResults.TestResult test,
        DateTime startTime,
        DemaConsulting.TestResults.TestResults testResults)
    {
        test.Duration = DateTime.UtcNow - startTime;
        testResults.Results.Add(test);
    }

    /// <summary>
    ///     Handles test exceptions by setting failure information and logging the error.
    /// </summary>
    /// <param name="test">The test result to update.</param>
    /// <param name="context">The context for output.</param>
    /// <param name="testName">The name of the test for error messages.</param>
    /// <param name="ex">The exception that occurred.</param>
    private static void HandleTestException(
        DemaConsulting.TestResults.TestResult test,
        Context context,
        string testName,
        Exception ex)
    {
        test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
        test.ErrorMessage = $"Exception: {ex.Message}";
        context.WriteError($"✗ {testName} - FAILED: {ex.Message}");
    }

    /// <summary>
    ///     Gets a compiled regular expression for matching version strings (e.g., 1.2.3).
    /// </summary>
    /// <returns>A <see cref="Regex"/> that matches version strings.</returns>
    [GeneratedRegex(@"\b\d+\.\d+\.\d+")]
    private static partial Regex VersionPattern();
}
