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

using System.Xml.Linq;
using DemaConsulting.TestResults;
using DemaConsulting.TestResults.IO;
using TestResultCollection = DemaConsulting.TestResults.TestResults;
using TestResultEntry = DemaConsulting.TestResults.TestResult;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the DemaConsulting.TestResults OTS package: they pin the accumulation of test outcomes
///     and their serialization to the TRX and JUnit XML formats that the self-validation of the DictionaryMark tool
///     relies on to write its results file, so that a library update that changes the output is noticed.
/// </summary>
public class TestResultsTests
{
    /// <summary>
    ///     The message of the failed test result.
    /// </summary>
    private const string FailureMessage = "Expected bullet entries not found in output";

    /// <summary>
    ///     Creates a collection with one passed and one failed result, built the way the self-validation of the tool
    ///     builds them: a named collection, and results with a name, class name, code base, outcome, and duration
    ///     added in run order.
    /// </summary>
    /// <returns>The test results.</returns>
    private static TestResultCollection CreateResults()
    {
        var results = new TestResultCollection { Name = "DictionaryMark Self-Validation" };
        results.Results.Add(new TestResultEntry
        {
            Name = "DictionaryMark_VersionDisplay",
            ClassName = "Validation",
            CodeBase = "DictionaryMark",
            Outcome = TestOutcome.Passed,
            Duration = TimeSpan.FromMilliseconds(12)
        });
        results.Results.Add(new TestResultEntry
        {
            Name = "DictionaryMark_BulletGeneration",
            ClassName = "Validation",
            CodeBase = "DictionaryMark",
            Outcome = TestOutcome.Failed,
            Duration = TimeSpan.FromMilliseconds(34),
            ErrorMessage = FailureMessage
        });
        return results;
    }

    /// <summary>
    ///     Validates that the TRX serializer writes well-formed TRX XML with one result for each accumulated test, in
    ///     the order the tests were added, with the name and outcome of the test.
    /// </summary>
    [Fact]
    public void TestResults_TrxSerializer_PassedAndFailedResults_WritesNamesAndOutcomesInOrder()
    {
        // Arrange: one passed and one failed test result, accumulated in run order
        var results = CreateResults();

        // Act: serialize to TRX and parse the XML, which fails for a malformed document
        var root = XDocument.Parse(TrxSerializer.Serialize(results)).Root!;
        var written = root.Descendants().Where(e => e.Name.LocalName == "UnitTestResult").ToList();

        // Assert: the root is a test run, and each result has the name and the outcome of its test, in order
        Assert.Equal("TestRun", root.Name.LocalName);
        Assert.Equal(
            ["DictionaryMark_VersionDisplay", "DictionaryMark_BulletGeneration"],
            written.Select(r => (string?)r.Attribute("testName")));
        Assert.Equal(["Passed", "Failed"], written.Select(r => (string?)r.Attribute("outcome")));
    }

    /// <summary>
    ///     Validates that the TRX serializer writes the error message of a failed test into the result of that test.
    /// </summary>
    [Fact]
    public void TestResults_TrxSerializer_FailedResult_WritesErrorMessage()
    {
        // Arrange: one passed and one failed test result
        var results = CreateResults();

        // Act: serialize to TRX and find the result of the failed test
        var root = XDocument.Parse(TrxSerializer.Serialize(results)).Root!;
        var failed = root.Descendants()
            .Single(e => e.Name.LocalName == "UnitTestResult" && (string?)e.Attribute("outcome") == "Failed");

        // Assert: the failed result holds the message of the failure
        Assert.Contains(
            failed.Descendants().Where(e => e.Name.LocalName == "Message"),
            message => message.Value.Contains(FailureMessage, StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that the JUnit serializer writes well-formed JUnit XML with one test case for each accumulated
    ///     test, in the order the tests were added, with the name of the test.
    /// </summary>
    [Fact]
    public void TestResults_JUnitSerializer_PassedAndFailedResults_WritesTestCasesInOrder()
    {
        // Arrange: one passed and one failed test result, accumulated in run order
        var results = CreateResults();

        // Act: serialize to JUnit XML and parse it, which fails for a malformed document
        var root = XDocument.Parse(JUnitSerializer.Serialize(results)).Root!;
        var cases = root.Descendants("testcase").ToList();

        // Assert: the root is a list of test suites holding one case per test, in order
        Assert.Equal("testsuites", root.Name.LocalName);
        Assert.Equal(
            ["DictionaryMark_VersionDisplay", "DictionaryMark_BulletGeneration"],
            cases.Select(c => (string?)c.Attribute("name")));
    }

    /// <summary>
    ///     Validates that the JUnit serializer marks only the failed test case with a failure element holding the
    ///     error message, and counts the tests and failures in the test suite.
    /// </summary>
    [Fact]
    public void TestResults_JUnitSerializer_FailedResult_WritesFailureAndCounts()
    {
        // Arrange: one passed and one failed test result
        var results = CreateResults();

        // Act: serialize to JUnit XML and read the cases and the suite
        var root = XDocument.Parse(JUnitSerializer.Serialize(results)).Root!;
        var cases = root.Descendants("testcase").ToList();
        var suite = Assert.Single(root.Elements("testsuite"));

        // Assert: only the failed case has a failure with the message, and the suite counts the tests and the
        // failure
        Assert.Empty(cases[0].Elements("failure"));
        Assert.Contains(FailureMessage, cases[1].Element("failure")!.ToString(), StringComparison.Ordinal);
        Assert.Equal(2, (int)suite.Attribute("tests")!);
        Assert.Equal(1, (int)suite.Attribute("failures")!);
    }
}
