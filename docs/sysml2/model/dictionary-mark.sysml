package DictionaryMark {
    public import DictionaryMark_Program::*;
    public import DictionaryMark_CliSubsystem::*;
    public import DictionaryMark_SelfTestSubsystem::*;
    public import DictionaryMark_UtilitiesSubsystem::*;
    private import SoftwareItemMetadata::*;

    private import OtsDependencies::*;

    doc
    /*
     * DictionaryMark is the .NET command-line application (command dictionarymark) that reads
     * YAML dictionary files and generates formatted Markdown output as bullet lists or tables.
     * It is a thin front end: argument parsing, console and log output, exit codes, the built-in
     * help, and self-validation. All dictionary logic lives in the DictionaryMarkCore library,
     * which the tool calls through its public API only.
     */

    part def DictionaryMarkSystem {
        doc /* The DictionaryMark system as a whole: the thin command-line front end over the DictionaryMarkCore library. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/IntegrationTests.cs");
            designFiles = ("docs/design/dictionary-mark.md");
            verificationFiles = ("docs/verification/dictionary-mark.md");
            requirementFiles = (
                "docs/reqstream/dictionary-mark.yaml",
                "docs/reqstream/dictionary-mark/platform-requirements.yaml");
        }

        part program : Program;
        part cli : CliSubsystem;
        part selfTest : SelfTestSubsystem;
        part utilities : UtilitiesSubsystem;
        part testResults : TestResults;
        part helpCards : HelpCards;
        part fileScope : FileScope;
    }

    // The tool is a thin command-line front end: every dictionary capability lives in the
    // DemaConsulting.DictionaryMark.Core library, a separate dependency system in this repository
    // that the tool references through its public API but does not contain.
    dependency DictionaryMarkDependsOnDictionaryMarkCore from DictionaryMarkSystem to DictionaryMarkCore::DictionaryMarkCoreSystem;
}