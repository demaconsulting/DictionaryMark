## PrintMark

### Verification Approach

DemaConsulting.PrintMark.Tool compiles the Markdown source documents to PDF as part of the documentation build
pipeline. PrintMark is verified by evidence from the CI pipeline. Each scenario is a FileAssert assertion that runs
after PrintMark compiles a specific documentation collection to PDF with `--strict`. FileAssert validates that each
generated PDF file exists, carries the expected title, author, and subject metadata, contains at least one page, and
includes expected document content. A passing pipeline run for all scenarios constitutes evidence that PrintMark
executed correctly and produced meaningful output. When this OTS dependency is updated, the full CI pipeline is
re-executed and all test scenarios must continue to pass before the update is accepted.

### Test Scenarios

**PrintMark_BuildNotesPdf**: FileAssert asserts the build-notes PDF file exists, carries the expected metadata,
contains at least one page, and includes expected document content (including the SBOM section: "Dependency Report"
and "Shipped Components"). FileAssert is expected to exit 0 for the build-notes PDF document.
This scenario is tested by `PrintMark_BuildNotesPdf`.

**PrintMark_CodeQualityPdf**: FileAssert asserts the code-quality PDF file exists, carries the expected metadata,
contains at least one page, and includes expected document content. FileAssert is expected to exit 0 for the
code-quality PDF document.
This scenario is tested by `PrintMark_CodeQualityPdf`.

**PrintMark_ReviewPlanPdf**: FileAssert asserts the review plan PDF file exists, carries the expected metadata,
contains at least one page, and includes expected document content. FileAssert is expected to exit 0 for the review
plan PDF document.
This scenario is tested by `PrintMark_ReviewPlanPdf`.

**PrintMark_ReviewReportPdf**: FileAssert asserts the review report PDF file exists, carries the expected metadata,
contains at least one page, and includes expected document content. FileAssert is expected to exit 0 for the review
report PDF document.
This scenario is tested by `PrintMark_ReviewReportPdf`.

**PrintMark_DesignPdf**: FileAssert asserts the design document PDF file exists, carries the expected metadata,
contains at least three pages, includes expected document content, and contains no placeholder for a diagram that
PrintMark could not find or read. FileAssert is expected to exit 0 for the design PDF document.
This scenario is tested by `PrintMark_DesignPdf`.

**PrintMark_VerificationPdf**: FileAssert asserts the verification PDF file exists, carries the expected metadata,
contains at least three pages, and includes expected verification document content. FileAssert is expected to exit 0
for the verification PDF document.
This scenario is tested by `PrintMark_VerificationPdf`.

**PrintMark_UserGuidePdf**: FileAssert asserts the user guide PDF file exists, carries the expected metadata, contains
at least three pages, includes expected document content, and contains no placeholder for a picture that PrintMark
could not find or read. FileAssert is expected to exit 0 for the user guide PDF document.
This scenario is tested by `PrintMark_UserGuidePdf`.

**PrintMark_RequirementsPdf**: FileAssert asserts the requirements PDF file exists, carries the expected metadata,
contains at least one page, and includes expected document content. The requirements documents are compiled after
ReqStream pass 1, so this result is available to the final ReqStream enforcement. FileAssert is expected to exit 0
for the requirements PDF document.
This scenario is tested by `PrintMark_RequirementsPdf`.

**PrintMark_TraceMatrixPdf**: FileAssert asserts the trace matrix PDF file exists, carries the expected metadata,
contains at least one page, and includes expected document content. Like the requirements document, it is compiled
after ReqStream pass 1 and its result is available to the final ReqStream enforcement. FileAssert is expected to
exit 0 for the trace matrix PDF document.
This scenario is tested by `PrintMark_TraceMatrixPdf`.
