## DemaConsulting.TestResults

DemaConsulting.TestResults is an OTS package produced by DemaConsulting that provides structured
test result collection and serialization to TRX and JUnit XML formats. DictionaryMark uses it
exclusively in `Validation` to record and export self-validation results.

### Purpose

`DemaConsulting.TestResults` is used exclusively in `Validation` to accumulate per-test outcomes
during the self-validation run and to serialize the results to an output file when the user
supplies `--results <file>`. It provides the data model (`TestResults`, `TestResult`) and the
serializers (`TrxSerializer`, `JUnitSerializer`) required to produce standard test result files
that CI pipelines and test dashboards can consume.

### Features Used

DictionaryMark uses the following APIs from the `DemaConsulting.TestResults` and
`DemaConsulting.TestResults.IO` namespaces:

- **`DemaConsulting.TestResults.TestResults`** — container for the full set of self-validation results
- **`TestResults.Name`** — set to `"DictionaryMark Self-Validation"` to label the result set
- **`TestResults.Results.Add(TestResult)`** — records the outcome of each individual self-test
- **`DemaConsulting.TestResults.TestResult`** — represents the outcome of a single named test;
  properties used: `Name`, `ClassName`, `CodeBase`, `Outcome`, `Duration`, and `ErrorMessage` (the
  reason of a failed test)
- **`DemaConsulting.TestResults.TestOutcome`** — enum with `Passed` and `Failed` values used to
  set `TestResult.Outcome`
- **`TestResults.IO.TrxSerializer`** — serializes the result set to a TRX-format string when the
  output path extension is `.trx`
- **`TestResults.IO.JUnitSerializer`** — serializes the result set to a JUnit XML-format string
  when the output path extension is `.xml`

Features not used: result filtering, merging multiple result sets, custom serialization formats,
and parallel test scheduling primitives.

The features relied on are verified by the `DictionaryMark_ResultsFormats` self-test and the integration tests of the
tool (see *TestResults Verification*): a TRX document with one result per accumulated test, in the order added, with
its name and outcome and the error message of a failed test; and a JUnit XML document with one test
case per test, in the order added, a failure element holding the error message of a failed test, and
the test and failure counts of the suite.

### Integration Pattern

`Validation.Run` creates a single `TestResults` instance at the start of the validation run and
passes it to each test method:

```csharp
var testResults = new DemaConsulting.TestResults.TestResults
{
    Name = "DictionaryMark Self-Validation"
};
RunVersionTest(context, testResults);
// ... additional tests ...
```

Each private test method creates a `TestResult`, sets `test.Outcome` to `TestOutcome.Passed` or
`TestOutcome.Failed`, then delegates to `FinalizeTestResult`, which records the elapsed duration
and appends the entry to the collection:

```csharp
test.Duration = DateTime.UtcNow - startTime;
testResults.Results.Add(test);
```

After all tests complete, `WriteResultsFile` passes the lowercased file extension of `context.ResultsFile`
to `SerializeResults`, which chooses the serializer and returns the formatted string, or `null` for an
unsupported extension; the string is then written to disk via `File.WriteAllText`. The
`DictionaryMark_ResultsFormats` self-test calls `SerializeResults` as well, so it checks the serialization that
writes the results file:

```csharp
private static string? SerializeResults(string extension, TestResults testResults) => extension switch
{
    ".trx" => TrxSerializer.Serialize(testResults),
    ".xml" => JUnitSerializer.Serialize(testResults),
    _ => null
};
```

### Error Handling

`WriteResultsFile` wraps all serialization and file-write operations in a `try/catch (Exception)`
block. Serialization failures from `TrxSerializer` or `JUnitSerializer` and file-system errors
from `File.WriteAllText` are both caught within `WriteResultsFile`; the exception message is
forwarded to `context.WriteError`, which sets the exit code to 1, and no exception propagates to
`Validation.Run`. An unsupported file extension causes `WriteResultsFile` to call
`context.WriteError` with an appropriate message.

### Design Constraints

- `TrxSerializer` and `JUnitSerializer` are consumed from `DemaConsulting.TestResults.IO`; the
  exact serialization format is determined by the advertised contract of that package, not
  reimplemented locally.
- The internal design of `DemaConsulting.TestResults` is not replicated here; only the advertised
  public API is referenced.
