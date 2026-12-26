## TestResults

### Verification Approach

DemaConsulting.TestResults is a runtime OTS item used only by the `Validation` unit of the DictionaryMark tool, to
accumulate the outcomes of the self-tests and write them as a TRX or JUnit XML results file. It is verified through
evidence that CI already produces for the tool that ships it:

- **Self-validation**: the `DictionaryMark_ResultsFormats` self-test builds one passed and one failed result the way
  `Validation` does, serializes them through `SerializeResults` (the code that writes the results file) for `.trx` and
  `.xml`, and parses both documents. It runs in every CI integration job, on every operating system and .NET version,
  with the package version that ships. A passing self-validation never writes a failure, so this self-test is the only
  run evidence of the failure output.
- **Integration tests of the tool**: the built tool writes each results format with `--validate --results`.

Each OTS requirement in `docs/reqstream/ots/test-results.yaml` names one serialization feature and links these tests.
When this OTS dependency is updated, the self-validation of every CI integration job and the linked integration tests
must pass before the update is accepted.

### Test Environment

The self-test serializes results held in memory and parses the XML text. The integration tests run the built tool in a
temporary folder. No network access is needed.

### Acceptance Criteria

The OTS item is accepted when `DictionaryMark_ResultsFormats` passes in the self-validation results of every CI
integration job, and the linked integration tests pass on every platform and target framework of the CI run.

### Test Scenarios

**TRX names and outcomes in order**: a passed and a failed result serialize to well-formed TRX XML whose root is
`TestRun` and whose `UnitTestResult` elements give the names and outcomes of the two tests in the order added, and the
built tool writes a TRX results file. This scenario is tested by `DictionaryMark_ResultsFormats` and
`DictionaryMark_ValidateWithTrxResults_Requested_GeneratesTrxFile`.

**TRX error message**: the TRX result of the failed test holds a `Message` with its error message. This scenario is
tested by `DictionaryMark_ResultsFormats`.

**JUnit test cases in order**: the same results serialize to well-formed JUnit XML whose root is `testsuites` and whose
`testcase` elements give the names of the two tests in the order added, and the built tool writes a JUnit results file.
This scenario is tested by `DictionaryMark_ResultsFormats` and
`DictionaryMark_ValidateWithXmlResults_Requested_GeneratesJUnitFile`.

**JUnit failure**: only the failed test case has a `failure` element, and it holds the error message of the test.
This scenario is tested by `DictionaryMark_ResultsFormats`.

**JUnit suite counts**: the test suite counts two tests and one failure. This scenario is tested by
`DictionaryMark_ResultsFormats`.

### Supplemental Evidence

These `Validation` tests write results files through the production path and are verified as part of the `Validation`
unit: `Validation_Run_WithTrxResultsFile_WritesTrxFile`, `Validation_Run_WithXmlResultsFile_WritesXmlFile` and
`Validation_Run_WithSilentContext_PrintsSummary`. The choice of format by file extension, and the error for an
unsupported extension (`Validation_Run_WithUnsupportedResultsFormat_DoesNotWriteFile`), are behavior of `Validation`,
not of the package.
