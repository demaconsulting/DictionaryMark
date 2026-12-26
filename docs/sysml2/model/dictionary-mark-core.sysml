package DictionaryMarkCore {
    public import DictionaryMarkCore_DictionarySubsystem::*;
    public import DictionaryMarkCore_ConfigurationSubsystem::*;
    public import DictionaryMarkCore_FilesSubsystem::*;
    public import DictionaryMarkCore_PathsSubsystem::*;
    private import SoftwareItemMetadata::*;

    private import OtsDependencies::*;

    doc
    /*
     * DictionaryMarkCore is the DemaConsulting.DictionaryMark.Core .NET library. It owns all
     * dictionary logic - loading YAML dictionary and configuration files, detecting conflicts,
     * formatting Markdown, running table jobs under a file-access policy, and resolving paths -
     * behind a documented public API. It never writes to the console and never depends on the
     * dictionarymark tool, which is a thin front end over it.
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
        part files : FilesSubsystem;
        part paths : PathsSubsystem;
        part yamlDotNet : YamlDotNet;
        part fileSystemGlobbing : FileSystemGlobbing;
    }
}
