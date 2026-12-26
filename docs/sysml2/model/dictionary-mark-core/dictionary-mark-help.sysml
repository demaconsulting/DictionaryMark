package DictionaryMarkCore_DictionaryMarkHelp {
    private import SoftwareItemMetadata::*;

    part def DictionaryMarkHelp {
        doc /* Public help cards (API): the library help topics on the file formats, output, configuration file, file access and troubleshooting, embedded in the assembly without command-line text, as a HelpCards source and catalog that a host shows or imports and extends with overlays. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark.Core/DictionaryMarkHelp.cs",
                "src/DemaConsulting.DictionaryMark.Core/Help/");
            testFiles = (
                "test/DemaConsulting.DictionaryMark.Core.Tests/DictionaryMarkHelpTests.cs",
                "test/DemaConsulting.DictionaryMark.Core.Tests/TestSupport/NoCommandLineTextRule.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary-mark-help.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary-mark-help.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary-mark-help.yaml");
        }
    }

    // DictionaryMarkHelp exposes the embedded cards as a HelpCards source and composes their catalog
    dependency DictionaryMarkHelp to OtsDependencies::HelpCards;
}
