package DictionaryMarkCore_DictionaryGenerator {
    private import DictionaryMarkCore_TableJob::*;
    private import DictionaryMarkCore_YamlDictionaryLoader::*;
    private import DictionaryMarkCore_ConflictDetector::*;
    private import DictionaryMarkCore_MarkdownFormatter::*;
    private import DictionaryMarkCore_PathResolver::*;
    private import DictionaryMarkCore_GlobMatcher::*;
    private import DictionaryMarkCore_FileAccessPolicy::*;
    private import DictionaryMarkCore_FileReferenceResolver::*;
    private import SoftwareItemMetadata::*;

    part def DictionaryGenerator {
        doc /* Runs table jobs under a file-access policy and returns per-job results and errors as data (public API). */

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

    // DictionaryGenerator expands and matches the input patterns and resolves the output path of each job
    dependency DictionaryGenerator to PathResolver;
    dependency DictionaryGenerator to GlobMatcher;

    // DictionaryGenerator reads and checks the judged paths of a job through a resolver bound to the caller's policy
    dependency DictionaryGenerator to FileAccessPolicy;
    dependency DictionaryGenerator to FileReferenceResolver;

    // DictionaryGenerator returns each run and job as result data and reports failures as typed errors, never on the console
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::GenerationResult;
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::JobResult;
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::GenerationError;
    dependency DictionaryGenerator to DictionaryMarkCore_DictionarySubsystem::GenerationErrorKind;
}
