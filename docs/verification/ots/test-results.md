## TestResults

### Verification Approach

DemaConsulting.TestResults is a runtime OTS item used only by the `Validation` unit of the DictionaryMark tool, to
accumulate the outcomes of the self-tests and write them as a TRX or JUnit XML results file. It is qualified by the
integration tests in `test/OtsSoftwareTests/TestResultsTests.cs`, which call the package directly: they build a result
collection the way `Validation` does (a named collection, and results with a name, class name, code base, outcome,
duration and, for a failed test, an error message, added in run order), serialize it with `TrxSerializer` and
`JUnitSerializer`, and parse the XML. No local code is involved and nothing is mocked. Each OTS requirement in
`docs/reqstream/ots/test-results.yaml` names one serialization feature and links only these tests.

The `Validation` tests that write results files are supplemental evidence of the integration and are listed under
*Supplemental Evidence*. When this OTS dependency is updated, the version in the OTS test project is updated with it
and all scenarios must pass before the update is accepted.

### Test Environment

The tests serialize results held in memory and parse the XML text. They need no files, network access or
configuration beyond the standard test runner.

### Acceptance Criteria

The OTS item is accepted when every test in `TestResultsTests.cs` passes with zero failures and zero skips on every
platform and target framework of the CI run.

### Test Scenarios

**TRX names and outcomes in order**: a passed and a failed result serialize to well-formed TRX XML whose root is
`TestRun` and whose `UnitTestResult` elements give the names and outcomes of the two tests in the order added. This
scenario is tested by `TestResults_TrxSerializer_PassedAndFailedResults_WritesNamesAndOutcomesInOrder`.

**TRX error message**: the TRX result of the failed test holds a `Message` with its error message. This scenario is
tested by `TestResults_TrxSerializer_FailedResult_WritesErrorMessage`.

**JUnit test cases in order**: the same results serialize to well-formed JUnit XML whose root is `testsuites` and whose
`testcase` elements give the names of the two tests in the order added. This scenario is tested by
`TestResults_JUnitSerializer_PassedAndFailedResults_WritesTestCasesInOrder`.

**JUnit failure and counts**: only the failed test case has a `failure` element, which holds its error message, and
the test suite counts two tests and one failure. This scenario is tested by
`TestResults_JUnitSerializer_FailedResult_WritesFailureAndCounts`.

### Supplemental Evidence

These `Validation` tests write results files through the production path and are verified as part of the `Validation`
unit: `Validation_Run_WithTrxResultsFile_WritesTrxFile`, `Validation_Run_WithXmlResultsFile_WritesXmlFile` and
`Validation_Run_WithSilentContext_PrintsSummary`. The choice of format by file extension, and the error for an
unsupported extension (`Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile`), are behavior of `Validation`,
not of the package.
