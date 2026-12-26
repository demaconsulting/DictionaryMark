package DictionaryMark {
    public import DictionaryMark_Program::*;
    public import DictionaryMark_CliSubsystem::*;
    public import DictionaryMark_SelfTestSubsystem::*;
    public import DictionaryMark_UtilitiesSubsystem::*;
    private import SoftwareItemMetadata::*;

    private import OtsDependencies::*;

    doc
    /*
     * DictionaryMark is a .NET command-line application that reads YAML dictionary
     * files and generates formatted Markdown output as bullet lists or tables.
     */

    part def DictionaryMarkSystem {
        doc /* The DictionaryMark system as a whole. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/dictionary-mark.md");
            verificationFiles = ("docs/verification/dictionary-mark.md");
            requirementFiles = ("docs/reqstream/dictionary-mark.yaml");
        }

        part program : Program;
        part cli : CliSubsystem;
        part selfTest : SelfTestSubsystem;
        part utilities : UtilitiesSubsystem;
        part yamlDotNet : YamlDotNet;
        part testResults : TestResults;
        part helpCards : HelpCards;
    }

    // The tool runs the dictionary generation of the DictionaryMark Core library through its public API
    dependency DictionaryMarkSystem to DictionaryMarkCore::DictionaryMarkCoreSystem;
}
