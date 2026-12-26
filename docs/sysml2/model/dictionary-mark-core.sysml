package DictionaryMarkCore {
    public import DictionaryMarkCore_DictionarySubsystem::*;
    public import DictionaryMarkCore_ConfigurationSubsystem::*;
    public import DictionaryMarkCore_PathsSubsystem::*;
    public import DictionaryMarkCore_DictionaryMarkHelp::*;
    private import SoftwareItemMetadata::*;

    private import OtsDependencies::*;

    doc
    /*
     * DictionaryMarkCore is the DemaConsulting.DictionaryMark.Core .NET library. It owns all
     * dictionary logic - loading YAML dictionary and configuration files, detecting conflicts,
     * formatting Markdown, running table jobs with their file access through FileScope scopes,
     * and resolving paths - behind a documented public API, with help cards that describe it for
     * a host. It never writes to the console and never depends on the dictionarymark tool, which
     * is a thin front end over it.
     */

    part def DictionaryMarkCoreSystem {
        doc /* The DemaConsulting.DictionaryMark.Core library system as a whole: the home of all dictionary logic. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/DictionaryMarkCoreTests.cs");
            designFiles = ("docs/design/dictionary-mark-core.md");
            verificationFiles = ("docs/verification/dictionary-mark-core.md");
            requirementFiles = (
                "docs/reqstream/dictionary-mark-core.yaml",
                "docs/reqstream/dictionary-mark-core/platform-requirements.yaml");
        }

        part dictionary : DictionarySubsystem;
        part configuration : ConfigurationSubsystem;
        part paths : PathsSubsystem;
        part dictionaryMarkHelp : DictionaryMarkHelp;
        part yamlDotNet : YamlDotNet;
        part fileScope : FileScope;
        part helpCards : HelpCards;
    }
}
