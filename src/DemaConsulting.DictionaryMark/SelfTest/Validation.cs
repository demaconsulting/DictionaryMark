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
using System.Xml.Linq;
using DemaConsulting.DictionaryMark.Cli;
using DemaConsulting.DictionaryMark.Utilities;
using DemaConsulting.FileScope;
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

    /// <summary>Argument string for the --log flag passed to self-test sub-invocations.</summary>
    private const string LogArg = "--log";

    /// <summary>Argument string for the --config flag passed to self-test sub-invocations.</summary>
    private const string ConfigArg = "--config";

    /// <summary>Argument string for the --allow-root flag passed to self-test sub-invocations.</summary>
    private const string AllowRootArg = "--allow-root";

    /// <summary>
    ///     The advice added to a self-test failure when the temporary folder is not on a file system known to be local,
    ///     where the contained file-access modes that the file-access self-tests use cannot be applied.
    /// </summary>
    private const string LocalTempFolderAdvice =
        "Self-validation needs a temporary folder on a local file system: in a container, set TMPDIR (TEMP on Windows) "
        + "to a bind-mounted volume or a tmpfs.";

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
        RunCheckedTest(context, testResults, "DictionaryMark_FileAccessGlob", CheckFileAccessGlob);
        RunCheckedTest(context, testResults, "DictionaryMark_FileAccessRefusals", CheckFileAccessRefusals);
        RunCheckedTest(context, testResults, "DictionaryMark_FileAccessLinks", CheckFileAccessLinks);
        RunCheckedTest(context, testResults, "DictionaryMark_FileAccessHardLinks", CheckFileAccessHardLinks);
        RunCheckedTest(context, testResults, "DictionaryMark_AtomicOutput", CheckAtomicOutput);
        RunCheckedTest(context, testResults, "DictionaryMark_YamlParsing", CheckYamlParsing);
        RunCheckedTest(context, testResults, "DictionaryMark_ResultsFormats", CheckResultsFormats);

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

            var exitCode = RunTool(SilentArg, LogArg, logFile, ConfigArg, configFile, AllowRootArg, configFolder);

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
    ///     Checks that a contained glob lists the files its wildcards select: <c>**</c>, <c>*</c>, <c>?</c> and
    ///     <c>[...]</c> select files ignoring letter case, in the ordinal order of their relative paths, inside the
    ///     allowed folder; a pattern that selects no file, a <c>**</c> that is not a whole segment, and a pattern that
    ///     starts outside the allowed folder each fail their own table and write nothing.
    /// </summary>
    /// <returns><see langword="null"/> when every check passed; otherwise the checks that failed.</returns>
    private static string? CheckFileAccessGlob()
    {
        using var tempDir = new TemporaryDirectory(Path.GetTempPath());
        var configFolder = Path.Combine(tempDir.DirectoryPath, "config");
        WriteFile(tempDir, "config/terms/a/alpha-1.yaml", "Alpha: First letter");
        WriteFile(tempDir, "config/terms/b/beta-2.yaml", "Beta: Second letter");
        WriteFile(tempDir, "config/terms/b/deep/gamma-1.yaml", "Gamma: Third letter");
        WriteFile(tempDir, "config/terms/b/delta-9.yaml", "Delta: Not selected by the class");
        WriteFile(tempDir, "config/terms/b/epsilon-1.txt", "Epsilon: Not selected by the extension");
        WriteFile(tempDir, "config/terms/zeta.yaml", "Zeta: Last letter");
        WriteFile(tempDir, "outside/omega.yaml", "Omega: Outside the allowed folder");

        // The wildcard segments are written in another letter case than the files; sort: file keeps the listed order
        var configFile = WriteFile(
            tempDir,
            "config/dictionarymark.yaml",
            Lines(
                "format: bullets",
                "sort: file",
                "tables:",
                "  - input: [\"terms/**/*-[12].YAML\", \"terms/Z?TA.yaml\"]",
                "    output: out/glob.md",
                "  - input: \"terms/*.none\"",
                "    output: out/none.md",
                "  - input: \"terms/a**/x.yaml\"",
                "    output: out/invalid.md",
                "  - input: \"../outside/*.yaml\"",
                "    output: out/outside.md"));
        var logFile = tempDir.GetFilePath("glob.log");

        var exitCode = RunTool(SilentArg, LogArg, logFile, ConfigArg, configFile, AllowRootArg, configFolder);

        var outFolder = Path.Combine(configFolder, "out");
        var selected = ReadLines(Path.Combine(outFolder, "glob.md"));
        var log = ReadIfExists(logFile);
        var failures = new List<string>();
        Expect(failures, exitCode == 1, $"exit code {exitCode} instead of 1");
        Expect(
            failures,
            selected.SequenceEqual(
                ["- **Alpha**: First letter", "- **Beta**: Second letter", "- **Gamma**: Third letter", "- **Zeta**: Last letter"]),
            $"the glob table holds [{string.Join(" | ", selected)}]");
        Expect(failures, log.Contains("Input pattern 'terms/*.none' matched no files."), "no-match error not logged");
        Expect(failures, log.Contains("Invalid input pattern:"), "invalid-pattern error not logged");
        Expect(
            failures,
            log.Contains("file-access-denied: The path '../outside' was denied by the file-access settings: it is outside the allowed folders."),
            "glob outside the allowed folder not denied");
        Expect(
            failures,
            !File.Exists(Path.Combine(outFolder, "none.md")) && !File.Exists(Path.Combine(outFolder, "invalid.md"))
                && !File.Exists(Path.Combine(outFolder, "outside.md")),
            "a failed table wrote its output");
        return Outcome(failures);
    }

    /// <summary>
    ///     Checks that a contained table refuses what it may not read: a literal input outside the allowed folder is
    ///     denied with <c>file-access-denied</c>, a folder is not a regular file, a missing file is not found, and a
    ///     network pattern is refused; each failed table writes nothing, while a table inside the folder is generated.
    /// </summary>
    /// <returns><see langword="null"/> when every check passed; otherwise the checks that failed.</returns>
    private static string? CheckFileAccessRefusals()
    {
        using var tempDir = new TemporaryDirectory(Path.GetTempPath());
        var configFolder = Path.Combine(tempDir.DirectoryPath, "config");
        WriteFile(tempDir, "config/terms.yaml", "Alpha: First letter");
        Directory.CreateDirectory(Path.Combine(configFolder, "folder"));
        WriteFile(tempDir, "outside/secret.yaml", "Secret: Outside the allowed folder");
        var configFile = WriteFile(
            tempDir,
            "config/dictionarymark.yaml",
            Lines(
                "format: bullets",
                "tables:",
                "  - input: terms.yaml",
                "    output: out/control.md",
                "  - input: ../outside/secret.yaml",
                "    output: out/outside.md",
                "  - input: folder",
                "    output: out/folder.md",
                "  - input: missing.yaml",
                "    output: out/missing.md",
                "  - input: \"//dictionarymark-test.invalid/share/*.yaml\"",
                "    output: out/network.md"));
        var logFile = tempDir.GetFilePath("refusals.log");

        var exitCode = RunTool(SilentArg, LogArg, logFile, ConfigArg, configFile, AllowRootArg, configFolder);

        var outFolder = Path.Combine(configFolder, "out");
        var log = ReadIfExists(logFile);
        var failures = new List<string>();
        Expect(failures, exitCode == 1, $"exit code {exitCode} instead of 1");
        Expect(failures, ReadIfExists(Path.Combine(outFolder, "control.md")).Contains("- **Alpha**: First letter"), "control table not generated");
        Expect(
            failures,
            log.Contains("file-access-denied: The file '../outside/secret.yaml' was denied by the file-access settings: it is outside the allowed folders."),
            "input outside the allowed folder not denied");
        Expect(failures, log.Contains("The file 'folder' is not a regular file."), "folder not refused as not a regular file");
        Expect(failures, log.Contains("Input file 'missing.yaml' was not found."), "missing file not reported as not found");
        Expect(failures, log.Contains("network paths are not permitted"), "network pattern not refused");
        Expect(
            failures,
            new[] { "outside.md", "folder.md", "missing.md", "network.md" }.All(name => !File.Exists(Path.Combine(outFolder, name))),
            "a failed table wrote its output");
        return Outcome(failures);
    }

    /// <summary>
    ///     Checks how folder links (a symbolic link, or a junction on Windows) are handled: the roots mode follows a link
    ///     that stays inside the allowed folder, also while walking <c>**</c> (visiting each folder once, so a link loop
    ///     does not repeat), and denies one that leaves it; the no-symlinks mode denies every link below the allowed
    ///     folder; and the default mode follows a link wherever it leads.
    /// </summary>
    /// <returns><see langword="null"/> when every check passed; otherwise the checks that failed.</returns>
    private static string? CheckFileAccessLinks()
    {
        using var scratch = ScratchDirectory.Create("dictionarymark-validation-");
        scratch.WriteText("config/real/inside.yaml", "Alpha: First letter\n");
        scratch.WriteText("outside/far.yaml", "Omega: Last letter\n");
        CreateFolderLink(scratch, "config/in-link", "config/real");
        CreateFolderLink(scratch, "config/out-link", "outside");
        CreateFolderLink(scratch, "config/walk/in", "config/real");
        CreateFolderLink(scratch, "config/real/loop", "config/real");
        CreateFolderLink(scratch, "config/walk-out/out", "outside");
        var configFolder = scratch.PathOf("config");
        var rootsConfig = scratch.WriteText(
            "config/roots.yaml",
            Lines(
                "format: bullets",
                "tables:",
                "  - input: in-link/inside.yaml",
                "    output: out/inside.md",
                "  - input: out-link/far.yaml",
                "    output: out/leaving.md",
                "  - input: \"walk/**/*.yaml\"",
                "    output: out/walk.md",
                "  - input: \"walk-out/**/*.yaml\"",
                "    output: out/walk-out.md"));
        var blockConfig = scratch.WriteText(
            "config/block.yaml",
            Lines("format: bullets", "tables:", "  - input: in-link/inside.yaml", "    output: out/block.md"));
        var anyConfig = scratch.WriteText(
            "config/any.yaml",
            Lines("format: bullets", "tables:", "  - input: out-link/far.yaml", "    output: out/any.md"));
        var rootsLog = scratch.PathOf("roots.log");
        var blockLog = scratch.PathOf("block.log");
        var anyLog = scratch.PathOf("any.log");

        var rootsExit = RunTool(SilentArg, LogArg, rootsLog, ConfigArg, rootsConfig, AllowRootArg, configFolder);
        var blockExit = RunTool(
            SilentArg, LogArg, blockLog, ConfigArg, blockConfig, AllowRootArg, configFolder, "--file-access", "no-symlinks");
        var anyExit = RunTool(SilentArg, LogArg, anyLog, ConfigArg, anyConfig);

        var outFolder = Path.Combine(configFolder, "out");
        var roots = ReadIfExists(rootsLog);
        var failures = new List<string>();
        Expect(failures, rootsExit == 1, $"roots mode exit code {rootsExit} instead of 1");
        Expect(failures, ReadIfExists(Path.Combine(outFolder, "inside.md")).Contains("**Alpha**"), "link inside the allowed folder not followed");
        Expect(
            failures,
            roots.Contains("file-access-denied: The file 'out-link/far.yaml' was denied by the file-access settings")
                && !File.Exists(Path.Combine(outFolder, "leaving.md")),
            "link leaving the allowed folder not denied");
        var walk = ReadIfExists(Path.Combine(outFolder, "walk.md"));
        Expect(
            failures,
            walk.Split("**Alpha**").Length == 2,
            "glob walk did not enter the link inside exactly once (a link loop must not repeat a folder)");
        Expect(
            failures,
            roots.Contains("file-access-denied: The path 'walk-out/out' was denied by the file-access settings")
                && !File.Exists(Path.Combine(outFolder, "walk-out.md")),
            "glob walk did not report the link leaving the allowed folder");
        Expect(failures, blockExit == 1, $"no-symlinks mode exit code {blockExit} instead of 1");
        Expect(
            failures,
            ReadIfExists(blockLog).Contains(
                "file-access-denied: The file 'in-link/inside.yaml' was denied by the file-access settings: it is reached through a symbolic link or junction.")
                && !File.Exists(Path.Combine(outFolder, "block.md")),
            "no-symlinks mode did not deny the link");
        Expect(failures, anyExit == 0, $"default mode exit code {anyExit} instead of 0");
        Expect(failures, ReadIfExists(Path.Combine(outFolder, "any.md")).Contains("**Omega**"), "default mode did not follow the link");
        return Outcome(failures);
    }

    /// <summary>
    ///     Checks how hard links are handled: the roots mode denies an input with a second hard link, the default mode
    ///     reads it, and an output that is a hard link is replaced by a new file, leaving the other name unchanged.
    /// </summary>
    /// <returns><see langword="null"/> when every check passed; otherwise the checks that failed.</returns>
    private static string? CheckFileAccessHardLinks()
    {
        using var scratch = ScratchDirectory.Create("dictionarymark-validation-");
        scratch.WriteText("config/terms.yaml", "Alpha: First letter\n");
        var keepFile = scratch.WriteText("config/out/keep.md", "kept\n");
        CreateLink(scratch, LinkKind.HardLink, "config/alias.yaml", "config/terms.yaml");
        CreateLink(scratch, LinkKind.HardLink, "config/out/linked.md", "config/out/keep.md");
        var configFolder = scratch.PathOf("config");
        var rootsConfig = scratch.WriteText(
            "config/roots.yaml",
            Lines("format: bullets", "tables:", "  - input: alias.yaml", "    output: out/roots.md"));
        var anyConfig = scratch.WriteText(
            "config/any.yaml",
            Lines("format: bullets", "tables:", "  - input: alias.yaml", "    output: out/linked.md"));
        var rootsLog = scratch.PathOf("roots.log");

        var rootsExit = RunTool(SilentArg, LogArg, rootsLog, ConfigArg, rootsConfig, AllowRootArg, configFolder);
        var anyExit = RunTool(SilentArg, ConfigArg, anyConfig);

        var outFolder = Path.Combine(configFolder, "out");
        var failures = new List<string>();
        Expect(failures, rootsExit == 1, $"roots mode exit code {rootsExit} instead of 1");
        Expect(
            failures,
            ReadIfExists(rootsLog).Contains(
                "file-access-denied: The file 'alias.yaml' was denied by the file-access settings: it has more than one hard link.")
                && !File.Exists(Path.Combine(outFolder, "roots.md")),
            "roots mode did not deny the hard-linked input");
        Expect(failures, anyExit == 0, $"default mode exit code {anyExit} instead of 0");
        Expect(failures, ReadIfExists(Path.Combine(outFolder, "linked.md")).Contains("**Alpha**"), "default mode did not read the hard-linked input");
        Expect(failures, ReadIfExists(keepFile) == "kept\n", "the output was written through its hard link");
        return Outcome(failures);
    }

    /// <summary>
    ///     Checks that a contained table output is written atomically: its missing folders are created, a second run
    ///     replaces the existing output with the new content, and no temporary file is left beside it.
    /// </summary>
    /// <returns><see langword="null"/> when every check passed; otherwise the checks that failed.</returns>
    private static string? CheckAtomicOutput()
    {
        using var tempDir = new TemporaryDirectory(Path.GetTempPath());
        var configFolder = Path.Combine(tempDir.DirectoryPath, "config");
        var inputFile = WriteFile(tempDir, "config/terms.yaml", "Alpha: First letter");
        var configFile = WriteFile(
            tempDir,
            "config/dictionarymark.yaml",
            Lines("format: bullets", "tables:", "  - input: terms.yaml", "    output: out/a/b/terms.md"));
        var outputFolder = Path.Combine(configFolder, "out", "a", "b");
        var outputFile = Path.Combine(outputFolder, "terms.md");

        var firstExit = RunTool(SilentArg, ConfigArg, configFile, AllowRootArg, configFolder);
        var first = ReadIfExists(outputFile);
        File.WriteAllText(inputFile, "Alpha: Changed letter\n");
        var secondExit = RunTool(SilentArg, ConfigArg, configFile, AllowRootArg, configFolder);
        var second = ReadIfExists(outputFile);

        var failures = new List<string>();
        Expect(failures, firstExit == 0 && first.Contains("- **Alpha**: First letter"), "output not written into its missing folders");
        Expect(
            failures,
            secondExit == 0 && second.Contains("- **Alpha**: Changed letter") && !second.Contains("First letter"),
            "existing output not replaced");
        Expect(
            failures,
            Directory.Exists(outputFolder) && Directory.GetFileSystemEntries(outputFolder).Length == 1,
            "a temporary file was left beside the output");
        return Outcome(failures);
    }

    /// <summary>
    ///     Checks the YAML forms that the dictionary and configuration file readers rely on: the entries of a block
    ///     mapping keep their order, block and flow mappings and sequences are read, plain numbers and booleans keep
    ///     their text, a quoted <c>'null'</c> is text while <c>~</c> and an empty value are missing, a file of only
    ///     comments holds no entries, and malformed YAML and a repeated key are errors that write nothing.
    /// </summary>
    /// <returns><see langword="null"/> when every check passed; otherwise the checks that failed.</returns>
    private static string? CheckYamlParsing()
    {
        using var tempDir = new TemporaryDirectory(Path.GetTempPath());
        var configFolder = Path.Combine(tempDir.DirectoryPath, "config");
        WriteFile(
            tempDir,
            "config/terms.yaml",
            string.Join(
                '\n',
                "Gamma: Third letter",
                "Alpha: First letter",
                "Literal: 'null'",
                "Count: 042",
                "Flag: yes",
                "Block:",
                "  definition: Block entry",
                "  pos:",
                "    - noun",
                "    - verb",
                "Flow: { definition: Flow entry, pos: [noun], variants: [Flows] }",
                "Hidden:",
                "  definition: Not shown",
                "  visible: false"));
        WriteFile(tempDir, "config/empty.yaml", "# A dictionary that holds only a comment");
        WriteFile(tempDir, "config/tilde.yaml", "Tilde: ~");
        WriteFile(tempDir, "config/blank.yaml", "Blank:");
        WriteFile(tempDir, "config/malformed.yaml", "Alpha: [First letter");
        var configFile = WriteFile(
            tempDir,
            "config/dictionarymark.yaml",
            Lines(
                "format: bullets",
                "tables:",
                "  - input: [terms.yaml, empty.yaml]",
                "    output: out/terms.md",
                "  - input: tilde.yaml",
                "    output: out/tilde.md",
                "  - input: blank.yaml",
                "    output: out/blank.md",
                "  - input: malformed.yaml",
                "    output: out/malformed.md"));
        var duplicateConfig = WriteFile(
            tempDir,
            "config/duplicate.yaml",
            Lines(
                "format: bullets",
                "format: table",
                "tables:",
                "  - input: terms.yaml",
                "    output: out/duplicate.md"));
        var logFile = tempDir.GetFilePath("yaml.log");

        var exitCode = RunTool(SilentArg, LogArg, logFile, ConfigArg, configFile);

        // A configuration file that cannot be loaded stops the run with an exception, which Program.Main reports
        string duplicateError;
        try
        {
            duplicateError = $"exit code {RunTool(SilentArg, ConfigArg, duplicateConfig)}";
        }
        catch (InvalidOperationException ex)
        {
            duplicateError = ex.Message;
        }

        var outFolder = Path.Combine(configFolder, "out");
        var lines = ReadLines(Path.Combine(outFolder, "terms.md"));
        var log = ReadIfExists(logFile);
        var failures = new List<string>();
        Expect(failures, exitCode == 1, $"exit code {exitCode} instead of 1");
        Expect(
            failures,
            lines.SequenceEqual(
            [
                "- **Gamma**: Third letter", "- **Alpha**: First letter", "- **Literal**: null", "- **Count**: 042",
                "- **Flag**: yes", "- **Block**: Block entry", "- **Flow**: Flow entry"
            ]),
            $"the table holds [{string.Join(" | ", lines)}]");
        Expect(failures, log.Contains("Term 'Tilde' in '"), "a ~ value was not reported as a missing definition");
        Expect(failures, log.Contains("Term 'Blank' in '"), "an empty value was not reported as a missing definition");
        Expect(failures, log.Contains("table job 4 ('out/malformed.md')"), "malformed YAML was not reported");
        Expect(
            failures,
            !File.Exists(Path.Combine(outFolder, "tilde.md")) && !File.Exists(Path.Combine(outFolder, "blank.md"))
                && !File.Exists(Path.Combine(outFolder, "malformed.md")),
            "a failed table wrote its output");
        Expect(
            failures,
            duplicateError.Contains("invalid YAML") && duplicateError.Contains("Duplicate key")
                && !File.Exists(Path.Combine(outFolder, "duplicate.md")),
            $"a repeated configuration key was not refused ({duplicateError})");
        return Outcome(failures);
    }

    /// <summary>
    ///     Checks the two results formats on a sample of one passed and one failed result: the TRX document holds each
    ///     result with its name and outcome in order and the message of the failure, and the JUnit document holds each
    ///     test case in order, marks only the failed one with a failure that holds its message, and counts the tests
    ///     and failures of the suite.
    /// </summary>
    /// <returns><see langword="null"/> when every check passed; otherwise the checks that failed.</returns>
    private static string? CheckResultsFormats()
    {
        const string FailureMessage = "Sample failure message";
        var sample = new DemaConsulting.TestResults.TestResults { Name = "DictionaryMark Results Sample" };
        var passed = CreateTestResult("Sample_Passed");
        passed.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
        var failed = CreateTestResult("Sample_Failed");
        failed.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
        failed.ErrorMessage = FailureMessage;
        sample.Results.Add(passed);
        sample.Results.Add(failed);
        string[] names = ["Sample_Passed", "Sample_Failed"];

        var failures = new List<string>();
        var trx = XDocument.Parse(SerializeResults(".trx", sample) ?? string.Empty).Root!;
        var results = trx.Descendants().Where(element => element.Name.LocalName == "UnitTestResult").ToList();
        Expect(failures, trx.Name.LocalName == "TestRun", "the TRX root is not TestRun");
        Expect(
            failures,
            results.Select(result => (string?)result.Attribute("testName")).SequenceEqual(names),
            "TRX names or order differ");
        Expect(
            failures,
            results.Select(result => (string?)result.Attribute("outcome")).SequenceEqual(["Passed", "Failed"]),
            "TRX outcomes differ");
        Expect(
            failures,
            results.Count == 2
                && results[1].Descendants().Any(element =>
                    element.Name.LocalName == "Message" && element.Value.Contains(FailureMessage)),
            "the TRX failure has no message");

        var junit = XDocument.Parse(SerializeResults(".xml", sample) ?? string.Empty).Root!;
        var cases = junit.Descendants("testcase").ToList();
        var suite = junit.Elements("testsuite").SingleOrDefault();
        Expect(failures, junit.Name.LocalName == "testsuites", "the JUnit root is not testsuites");
        Expect(
            failures,
            cases.Select(testCase => (string?)testCase.Attribute("name")).SequenceEqual(names),
            "JUnit names or order differ");
        Expect(
            failures,
            cases.Count == 2
                && !cases[0].Elements("failure").Any()
                && (cases[1].Element("failure")?.ToString().Contains(FailureMessage) ?? false),
            "the JUnit failure is missing, misplaced or has no message");
        Expect(
            failures,
            (string?)suite?.Attribute("tests") == "2" && (string?)suite?.Attribute("failures") == "1",
            "the JUnit suite counts differ");
        return Outcome(failures);
    }

    /// <summary>
    ///     Runs one self-test whose check returns <see langword="null"/> when it passed or the reason it failed, and
    ///     records its outcome.
    /// </summary>
    /// <param name="context">The context for output.</param>
    /// <param name="testResults">The test results collection.</param>
    /// <param name="testName">The name of the self-test.</param>
    /// <param name="check">The check.</param>
    private static void RunCheckedTest(
        Context context, DemaConsulting.TestResults.TestResults testResults, string testName, Func<string?> check)
    {
        var startTime = DateTime.UtcNow;
        var test = CreateTestResult(testName);

        try
        {
            var failure = check();
            if (failure == null)
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Passed;
                context.WriteLine($"✓ {testName} - Passed");
            }
            else
            {
                test.Outcome = DemaConsulting.TestResults.TestOutcome.Failed;
                test.ErrorMessage = failure;
                context.WriteError($"✗ {testName} - Failed: {failure}");
            }
        }
        // Generic catch is justified here as this is a test framework - any exception should be
        // recorded as a test failure to ensure robust test execution and reporting.
        catch (Exception ex)
        {
            HandleTestException(test, context, testName, ex);
        }

        FinalizeTestResult(test, startTime, testResults);
    }

    /// <summary>
    ///     Runs the tool in-process with the given arguments and returns its exit code.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code of the run.</returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when an allowed folder is not on a file system known to be local, with the advice to place the
    ///     temporary folder on a local file system.
    /// </exception>
    private static int RunTool(params string[] args)
    {
        try
        {
            using var testContext = Context.Create(args);
            Program.Run(testContext);
            return testContext.ExitCode;
        }
        catch (ArgumentException ex) when (ex.InnerException is PathAccessException { Fault: PathFault.NetworkRefused })
        {
            throw new InvalidOperationException($"{ex.Message} {LocalTempFolderAdvice}", ex);
        }
    }

    /// <summary>
    ///     Writes a text file below a temporary folder, creating its folders, with a final line break.
    /// </summary>
    /// <param name="tempDir">The temporary folder.</param>
    /// <param name="relativePath">The file below the folder, with <c>/</c> separators.</param>
    /// <param name="text">The text without its final line break.</param>
    /// <returns>The full path of the file.</returns>
    private static string WriteFile(TemporaryDirectory tempDir, string relativePath, string text)
    {
        var path = tempDir.GetFilePath(relativePath.Replace('/', Path.DirectorySeparatorChar));
        File.WriteAllText(path, text + "\n");
        return path;
    }

    /// <summary>
    ///     Joins lines of YAML with line breaks, ending with one.
    /// </summary>
    /// <param name="lines">The lines.</param>
    /// <returns>The text.</returns>
    private static string Lines(params string[] lines) => string.Join('\n', lines) + "\n";

    /// <summary>
    ///     Reads a file, or gives an empty text when it does not exist.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <returns>The text of the file, or an empty text.</returns>
    private static string ReadIfExists(string path) => File.Exists(path) ? File.ReadAllText(path) : string.Empty;

    /// <summary>
    ///     Reads the lines of a file that are not empty, or none when it does not exist.
    /// </summary>
    /// <param name="path">The full path of the file.</param>
    /// <returns>The lines.</returns>
    private static string[] ReadLines(string path) =>
        ReadIfExists(path).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    ///     Adds the description of a failed check to the list when the condition does not hold.
    /// </summary>
    /// <param name="failures">The failed checks so far.</param>
    /// <param name="condition">The condition the check expects.</param>
    /// <param name="description">What failed when the condition does not hold.</param>
    private static void Expect(List<string> failures, bool condition, string description)
    {
        if (!condition)
        {
            failures.Add(description);
        }
    }

    /// <summary>
    ///     Gives the outcome of a check from its failed checks.
    /// </summary>
    /// <param name="failures">The failed checks.</param>
    /// <returns><see langword="null"/> when none failed; otherwise the failed checks, separated by semicolons.</returns>
    private static string? Outcome(List<string> failures) => failures.Count == 0 ? null : string.Join("; ", failures);

    /// <summary>
    ///     Creates a folder link below a scratch folder: a junction on Windows, which needs no privilege, and a symbolic
    ///     link elsewhere.
    /// </summary>
    /// <param name="scratch">The scratch folder.</param>
    /// <param name="link">The link below the folder.</param>
    /// <param name="target">The target folder below the folder.</param>
    /// <exception cref="InvalidOperationException">Thrown when the link cannot be created.</exception>
    private static void CreateFolderLink(ScratchDirectory scratch, string link, string target) =>
        CreateLink(scratch, OperatingSystem.IsWindows() ? LinkKind.Junction : LinkKind.SymbolicLinkFolder, link, target);

    /// <summary>
    ///     Creates a link of a kind below a scratch folder.
    /// </summary>
    /// <param name="scratch">The scratch folder.</param>
    /// <param name="kind">The kind of link.</param>
    /// <param name="link">The link below the folder.</param>
    /// <param name="target">The target below the folder.</param>
    /// <exception cref="InvalidOperationException">Thrown when the link cannot be created.</exception>
    private static void CreateLink(ScratchDirectory scratch, LinkKind kind, string link, string target)
    {
        if (!scratch.TryCreateLink(kind, link, target, out _, out var reason))
        {
            throw new InvalidOperationException($"The link '{link}' ({kind}) cannot be created in the temporary folder: {reason}");
        }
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
            var content = SerializeResults(extension, testResults);
            if (content == null)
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
    ///     Serializes test results in the format that a results file extension selects.
    /// </summary>
    /// <param name="extension">The lower-case extension of the results file, with its dot.</param>
    /// <param name="testResults">The test results to serialize.</param>
    /// <returns>
    ///     TRX XML for <c>.trx</c>, JUnit XML for <c>.xml</c>, or <see langword="null"/> for any other extension.
    /// </returns>
    private static string? SerializeResults(string extension, DemaConsulting.TestResults.TestResults testResults) =>
        extension switch
        {
            ".trx" => TrxSerializer.Serialize(testResults),
            ".xml" => JUnitSerializer.Serialize(testResults),
            _ => null
        };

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
