package DictionaryMarkCore_JobFileAccess {
    private import DictionaryMarkCore_TableJob::*;
    private import DictionaryMarkCore_PathResolver::*;
    private import SoftwareItemMetadata::*;

    part def JobFileAccess {
        doc /* Internal: the file access of one table job through FileScope scopes - resolving its input patterns, reading its inputs and writing its output atomically - with every refusal reported as a job error that names the path as written. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/JobFileAccess.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/JobFileAccessTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary/job-file-access.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary/job-file-access.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary/job-file-access.yaml");
        }
    }

    // JobFileAccess reads the job's input patterns, output, base directory and which of its paths are judged
    dependency JobFileAccess to TableJob;

    // JobFileAccess expands ${VAR} references, resolves the output path and sorts the matched files
    dependency JobFileAccess to PathResolver;

    // JobFileAccess opens a trusted scope and a scope from the caller's options per job, and lists, reads and
    // writes every file through them
    dependency JobFileAccess to OtsDependencies::FileScope;

    // JobFileAccess reports each failure of the job as a typed generation error
    dependency JobFileAccess to DictionaryMarkCore_DictionarySubsystem::GenerationErrorKind;
}
