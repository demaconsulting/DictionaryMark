package DictionaryMarkCore {
    public import DictionaryMarkCore_ConfigFile::*;
    public import DictionaryMarkCore_TableJob::*;
    public import DictionaryMarkCore_DictionarySubsystem::*;
    public import DictionaryMarkCore_FilesSubsystem::*;
    public import DictionaryMarkCore_UtilitiesSubsystem::*;
    private import SoftwareItemMetadata::*;

    private import OtsDependencies::*;

    doc
    /*
     * DictionaryMark Core is the .NET library (DemaConsulting.DictionaryMark.Core) that loads YAML dictionary
     * files, detects conflicts, formats Markdown bullet lists and tables, and runs the table jobs of a
     * configuration file, for the dictionarymark tool and other .NET programs.
     */

    part def DictionaryMarkCoreSystem {
        doc /* The DictionaryMark Core library as a whole. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/DictionaryMarkCoreTests.cs");
            designFiles = ("docs/design/dictionary-mark-core.md");
            verificationFiles = ("docs/verification/dictionary-mark-core.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core.yaml");
        }

        part configFile : ConfigFile;
        part tableJob : TableJob;
        part formattingSettings : FormattingSettings;
        part dictionary : DictionarySubsystem;
        part files : FilesSubsystem;
        part utilities : UtilitiesSubsystem;
        part yamlDotNet : YamlDotNet;
        part fileSystemGlobbing : FileSystemGlobbing;
    }
}
