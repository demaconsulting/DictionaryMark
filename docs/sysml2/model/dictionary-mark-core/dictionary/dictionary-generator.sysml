package DictionaryMark_DictionaryGenerator {
    private import DictionaryMark_TableJob::*;
    private import DictionaryMark_PathResolver::*;
    private import DictionaryMark_FileReferenceResolver::*;
    private import DictionaryMark_PathHelpers::*;
    private import SoftwareItemMetadata::*;

    part def DictionaryGenerator {
        doc /* Orchestrates dictionary generation. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark/Dictionary/DictionaryGenerator.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/Dictionary/DictionaryGeneratorTests.cs");
            designFiles = ("docs/design/dictionary-mark/dictionary/dictionary-generator.md");
            verificationFiles = ("docs/verification/dictionary-mark/dictionary/dictionary-generator.md");
            requirementFiles = ("docs/reqstream/dictionary-mark/dictionary/dictionary-generator.yaml");
        }
    }

    // DictionaryGenerator runs each job and resolves its output path against the job's base directory
    dependency DictionaryGenerator to TableJob;
    dependency DictionaryGenerator to PathResolver;

    // DictionaryGenerator reads and checks the files of a configuration-table job through the resolver
    dependency DictionaryGenerator to FileReferenceResolver;

    // DictionaryGenerator reports the YAML parser's syntax errors in dictionary files as job errors
    dependency DictionaryGenerator to OtsDependencies::YamlDotNet;

    // DictionaryGenerator creates the missing folder of each output file before writing it
    dependency DictionaryGenerator to PathHelpers;
}
