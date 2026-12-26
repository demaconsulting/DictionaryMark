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
using System.Xml.Linq;
using DemaConsulting.DictionaryMark.Cli;
using DemaConsulting.DictionaryMark.SelfTest;
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Tests.SelfTest;

/// <summary>
///     Unit tests for the Validation class.
/// </summary>
[Collection("Sequential")]
public class ValidationTests
{
    /// <summary>The number of self-validation tests that <see cref="Validation.Run"/> performs.</summary>
    private const int SelfValidationTestCount = 18;

    /// <summary>
    ///     Reads one count of the validation summary (a line <c>{label}: {count}</c>).
    /// </summary>
    /// <param name="log">The captured output.</param>
    /// <param name="label">The label of the line, for example <c>Passed</c>.</param>
    /// <returns>The count.</returns>
    private static int SummaryCount(string log, string label)
    {
        var match = Regex.Match(log, $@"^{Regex.Escape(label)}: (\d+)\s*$", RegexOptions.Multiline);
        Assert.True(match.Success, $"The summary line '{label}: <count>' was not found.");
        return int.Parse(match.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Test that Run throws ArgumentNullException when context is null.
    /// </summary>
    [Fact]
    public void Validation_Run_NullContext_ThrowsArgumentNullException()
    {
        // Arrange: setup test conditions
        // No setup required - null is the input under test.

        // Act & Assert: invoke Run with null context and verify ArgumentNullException is thrown
        Assert.Throws<ArgumentNullException>(() => Validation.Run(null!));
    }

    /// <summary>
    ///     Test that Run prints a summary with the numeric total, passed and failed counts of the self-validation
    ///     tests, and that the total is the sum of the other two.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_PrintsSummary()
    {
        // Arrange: setup unique log file path to capture silent context output
        using var tmpDir = new TemporaryDirectory();
        var logFile = tmpDir.GetFilePath("validation_test.log");

        using (var context = Context.Create(["--silent", "--log", logFile]))
        {
            // Act: run validation with silent context and log file
            Validation.Run(context);
        }

        // Assert: the summary counts every self-validation test, all passed, and the counts are consistent
        var logContent = File.ReadAllText(logFile);
        var total = SummaryCount(logContent, "Total Tests");
        var passed = SummaryCount(logContent, "Passed");
        var failed = SummaryCount(logContent, "Failed");
        Assert.Equal(SelfValidationTestCount, total);
        Assert.Equal(SelfValidationTestCount, passed);
        Assert.Equal(0, failed);
        Assert.Equal(total, passed + failed);
    }

    /// <summary>
    ///     Test that Run exits with code zero when all self-validation tests pass.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_ExitCodeIsZero()
    {
        // Arrange: create silent context for validation run
        using var context = Context.Create(["--silent"]);

        // Act: run validation with silent context
        Validation.Run(context);

        // Assert: verify exit code is zero indicating successful validation
        Assert.Equal(0, context.ExitCode);
    }

    /// <summary>
    ///     Test that Run writes a valid TRX file when the results path ends with .trx.
    /// </summary>
    [Fact]
    public void Validation_Run_WithTrxResultsFile_WritesTrxFile()
    {
        // Arrange: setup TRX file path for test results output
        using var tmpDir = new TemporaryDirectory();
        var trxFile = tmpDir.GetFilePath("validation_test.trx");

        using var context = Context.Create(["--silent", "--results", trxFile]);

        // Act: run validation with TRX results output
        Validation.Run(context);

        // Assert: the file is a TRX document whose root is TestRun and which holds one result per self-validation test
        Assert.True(File.Exists(trxFile));
        var document = XDocument.Load(trxFile);
        Assert.Equal("TestRun", document.Root!.Name.LocalName);
        Assert.Equal(SelfValidationTestCount, document.Descendants().Count(element => element.Name.LocalName == "UnitTestResult"));
    }

    /// <summary>
    ///     Test that Run writes a valid JUnit XML file when the results path ends with .xml.
    /// </summary>
    [Fact]
    public void Validation_Run_WithXmlResultsFile_WritesXmlFile()
    {
        // Arrange: setup XML file path for JUnit results output
        using var tmpDir = new TemporaryDirectory();
        var xmlFile = tmpDir.GetFilePath("validation_test.xml");

        using var context = Context.Create(["--silent", "--results", xmlFile]);

        // Act: run validation with XML results output
        Validation.Run(context);

        // Assert: the file is a JUnit document whose root is testsuites and which holds one test case per
        // self-validation test
        Assert.True(File.Exists(xmlFile));
        var document = XDocument.Load(xmlFile);
        Assert.Equal("testsuites", document.Root!.Name.LocalName);
        Assert.Equal(SelfValidationTestCount, document.Descendants("testcase").Count());
    }

    /// <summary>
    ///     Test that Run does not write a results file when the extension is unsupported.
    /// </summary>
    [Fact]
    public void Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile()
    {
        // Arrange: setup unsupported file extension and log file to capture error output
        using var tmpDir = new TemporaryDirectory();
        var jsonFile = tmpDir.GetFilePath("validation_test.json");
        var logFile = tmpDir.GetFilePath("validation_test.log");

        using (var context = Context.Create(["--silent", "--results", jsonFile, "--log", logFile]))
        {
            // Act: run validation with unsupported results file extension
            Validation.Run(context);

            // Assert context state while still valid: no results file and non-zero exit code
            Assert.False(File.Exists(jsonFile));
            Assert.Equal(1, context.ExitCode);
        }

        // Assert log content after disposal to ensure the log writer has been closed and flushed
        Assert.True(File.Exists(logFile));
        var logContent = File.ReadAllText(logFile);
        Assert.Contains("Unsupported results file format", logContent);
    }

    /// <summary>
    ///     Test that Run includes a version display test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_VersionDisplayTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_VersionDisplay");
    }

    /// <summary>
    ///     Test that Run includes a help display test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_HelpDisplayTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_HelpDisplay");
    }

    /// <summary>
    ///     Test that Run includes a bullet generation test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_BulletGenerationTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_BulletGeneration");
    }

    /// <summary>
    ///     Test that Run includes a table generation test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_TableGenerationTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_TableGeneration");
    }

    /// <summary>
    ///     Test that Run includes a custom headers test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_CustomHeadersTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_CustomHeaders");
    }

    /// <summary>
    ///     Test that Run includes a conflict detection test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_ConflictDetectionTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_ConflictDetection");
    }

    /// <summary>
    ///     Test that Run includes a hidden entry test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_HiddenEntryTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_HiddenEntry");
    }

    /// <summary>
    ///     Test that Run includes a deprecated table test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_DeprecatedTableTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_DeprecatedTable");
    }

    /// <summary>
    ///     Test that Run includes a column widths test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_ColumnWidthsTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_ColumnWidths");
    }

    /// <summary>
    ///     Test that Run includes a config tables test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_ConfigTablesTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_ConfigTables");
    }
    /// <summary>
    ///     Test that Run includes a file-access roots test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_FileAccessRootsTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_FileAccessRoots");
    }

    /// <summary>
    ///     Test that Run includes a file-access glob test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_FileAccessGlobTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_FileAccessGlob");
    }

    /// <summary>
    ///     Test that Run includes a file-access refusals test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_FileAccessRefusalsTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_FileAccessRefusals");
    }

    /// <summary>
    ///     Test that Run includes a file-access folder links test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_FileAccessLinksTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_FileAccessLinks");
    }

    /// <summary>
    ///     Test that Run includes a file-access hard links test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_FileAccessHardLinksTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_FileAccessHardLinks");
    }

    /// <summary>
    ///     Test that Run includes an atomic output test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_AtomicOutputTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_AtomicOutput");
    }

    /// <summary>
    ///     Test that Run includes a YAML parsing test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_YamlParsingTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_YamlParsing");
    }

    /// <summary>
    ///     Test that Run includes a results formats test that passes.
    /// </summary>
    [Fact]
    public void Validation_Run_WithSilentContext_ResultsFormatsTestPasses()
    {
        AssertSelfTestPasses("DictionaryMark_ResultsFormats");
    }

    /// <summary>
    ///     Runs <see cref="Validation.Run"/> with a silent context and log file and asserts
    ///     that the log output contains a "Passed" entry for the specified self-test name.
    /// </summary>
    /// <param name="selfTestName">The name of the self-test expected to appear as passed.</param>
    private static void AssertSelfTestPasses(string selfTestName)
    {
        // Arrange: setup log file to capture validation output
        using var tmpDir = new TemporaryDirectory();
        var logFile = tmpDir.GetFilePath("validation_test.log");

        using (var context = Context.Create(["--silent", "--log", logFile]))
        {
            // Act: run validation
            Validation.Run(context);
        }

        // Assert: the named self-test should appear as passed in the log
        var logContent = File.ReadAllText(logFile);
        Assert.Contains($"{selfTestName} - Passed", logContent);
    }

    /// <summary>
    ///     Test that the header, separator, and every row of the validation information table have the same width.
    /// </summary>
    [Fact]
    public void Validation_Run_InformationTable_AllRowsHaveSameWidth()
    {
        // Arrange: setup unique log file path to capture silent context output
        var logFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.log");
        try
        {
            using (var context = Context.Create(["--silent", "--log", logFile]))
            {
                // Act: run validation, which writes the information table
                Validation.Run(context);
            }

            // Assert: the header, separator, and all five value rows have one width, with aligned column breaks
            var rows = File.ReadAllLines(logFile)
                .SkipWhile(line => !line.StartsWith("| Information", StringComparison.Ordinal))
                .TakeWhile(line => line.StartsWith('|'))
                .ToList();
            Assert.Equal(7, rows.Count);
            Assert.All(rows, row => Assert.Equal(rows[0].Length, row.Length));
            Assert.All(rows, row => Assert.Equal(rows[0].IndexOf(" | ", StringComparison.Ordinal), row.IndexOf(" | ", StringComparison.Ordinal)));
            Assert.Contains(rows, row => row.StartsWith("| Time Stamp", StringComparison.Ordinal));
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
    ///     Test that Run writes the results file into a folder that does not exist yet.
    /// </summary>
    [Fact]
    public void Validation_Run_WithResultsFileInMissingFolder_WritesFile()
    {
        // Arrange: a TRX path below a folder that does not exist
        var rootDir = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}");
        var trxFile = Path.Combine(rootDir, "results", "validation.trx");
        try
        {
            using var context = Context.Create(["--silent", "--results", trxFile]);

            // Act: run validation with the results file in the missing folder
            Validation.Run(context);

            // Assert: the folder and the TRX file were created, and no error was reported
            Assert.Contains("<TestRun", File.ReadAllText(trxFile));
            Assert.Equal(0, context.ExitCode);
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
    ///     Test that Run reports an error and sets exit code 1 when the results folder cannot be created.
    /// </summary>
    [Fact]
    public void Validation_Run_WithResultsFolderBlockedByFile_ReportsError()
    {
        // Arrange: a file that stands where the folder of the results file must be, and a log to capture errors
        var blockingFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.txt");
        var logFile = Path.Combine(Path.GetTempPath(), $"validation_test_{Guid.NewGuid()}.log");
        File.WriteAllText(blockingFile, "not a folder");
        try
        {
            var trxFile = Path.Combine(blockingFile, "validation.trx");
            using (var context = Context.Create(["--silent", "--log", logFile, "--results", trxFile]))
            {
                // Act: run validation with the results file below the blocking file
                Validation.Run(context);

                // Assert: the error sets exit code 1
                Assert.Equal(1, context.ExitCode);
            }

            // Assert: the error is reported in the usual form
            Assert.Contains("Error: Failed to write results file:", File.ReadAllText(logFile));
        }
        finally
        {
            File.Delete(blockingFile);
            if (File.Exists(logFile))
            {
                File.Delete(logFile);
            }
        }
    }
}
