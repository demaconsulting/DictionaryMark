package DictionaryMarkCore_DictionaryGenerator {
    private import DictionaryMarkCore_TableJob::*;
    private import DictionaryMarkCore_YamlDictionaryLoader::*;
    private import DictionaryMarkCore_ConflictDetector::*;
    private import DictionaryMarkCore_MarkdownFormatter::*;
    private import DictionaryMarkCore_JobFileAccess::*;
    private import SoftwareItemMetadata::*;

    part def DictionaryGenerator {
        doc /* Runs table jobs under the caller's FileScope options and returns per-job results and errors as data (public API). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/DictionaryGenerator.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/DictionaryGeneratorTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary/dictionary-generator.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary/dictionary-generator.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary/dictionary-generator.yaml");
        }
    }

    // DictionaryGenerator runs each job: it loads the job's files, checks them for conflicts, and formats the table
    dependency DictionaryGenerator to TableJob;
    dependency DictionaryGenerator to YamlDictionaryLoader;
    dependency DictionaryGenerator to ConflictDetector;
    dependency DictionaryGenerator to MarkdownFormatter;

    // DictionaryGenerator resolves, reads and writes the files of each job through the job's file access
    dependency DictionaryGenerator to JobFileAccess;

    // DictionaryGenerator takes the caller's FileScope options in its public API and compares paths by the host rule
    dependency DictionaryGenerator to OtsDependencies::FileScope;

    // DictionaryGenerator returns each run and job as result data and reports failures as typed errors, never on the console
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::GenerationResult;
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::JobResult;
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::GenerationError;
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::GenerationErrorKind;
}
