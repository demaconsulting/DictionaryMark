package DictionaryMark_Program {
    private import DictionaryMarkCore_DictionaryGenerator::*;
    private import SoftwareItemMetadata::*;

    part def Program {
        doc /* Entry point and execution orchestrator. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark/Program.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/ProgramTests.cs");
            designFiles = ("docs/design/dictionary-mark/program.md");
            verificationFiles = ("docs/verification/dictionary-mark/program.md");
            requirementFiles = ("docs/reqstream/dictionary-mark/program.yaml");
        }
    }

    // Program reports YAML parser errors that reach it as expected errors
    dependency Program to OtsDependencies::YamlDotNet;

    // Program runs the generation jobs with the library and prints each job result as it finishes
    dependency Program to DictionaryGenerator;
}
