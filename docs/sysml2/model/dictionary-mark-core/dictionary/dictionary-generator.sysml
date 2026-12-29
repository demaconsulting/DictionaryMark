package DictionaryMarkCore_DictionaryGenerator {
    private import DictionaryMarkCore_TableJob::*;
    private import DictionaryMarkCore_PathResolver::*;
    private import DictionaryMarkCore_FileReferenceResolver::*;
    private import SoftwareItemMetadata::*;

    part def DictionaryGenerator {
        doc /* Orchestrates dictionary generation and returns the result of every job. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/DictionaryGenerator.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/JobResult.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/GenerationResult.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/GenerationProblem.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/GenerationProblemCodes.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/GenerationProblems.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/ProblemSeverity.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/DictionaryGeneratorTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary/dictionary-generator.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary/dictionary-generator.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary/dictionary-generator.yaml");
        }
    }

    // DictionaryGenerator runs each job and resolves its output path against the job's base directory
    dependency DictionaryGenerator to TableJob;
    dependency DictionaryGenerator to PathResolver;

    // DictionaryGenerator reads and checks the files of a configuration-table job through the resolver
    dependency DictionaryGenerator to FileReferenceResolver;

    // DictionaryGenerator reports the YAML parser's syntax errors in dictionary files as job errors
    dependency DictionaryGenerator to OtsDependencies::SharpYaml;
}
