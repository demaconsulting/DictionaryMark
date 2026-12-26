package DictionaryMarkCore_ConfigurationSubsystem {
    public import DictionaryMarkCore_ConfigFile::*;
    public import DictionaryMarkCore_TableJob::*;
    private import SoftwareItemMetadata::*;

    part def ConfigurationSubsystem {
        doc /* Configuration files, formatting-setting layers, and the table jobs the generator runs (public API). */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Configuration/ConfigurationSubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/configuration.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/configuration.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/configuration.yaml");
        }

        part configFile : ConfigFile;
        part tableJob : TableJob;
        part configTable : ConfigTable;
        part formattingSettings : FormattingSettings;
    }

    part def ConfigTable {
        doc /* Data model: one validated table of a configuration file (documented as a supporting value type in the ConfigFile doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Configuration/ConfigTable.cs");
            designFiles = ("docs/design/dictionary-mark-core/configuration/config-file.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/configuration/config-file.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/configuration/config-file.yaml");
        }
    }

    part def FormattingSettings {
        doc /* Data model: one optional-valued precedence layer of formatting settings (documented as a supporting value type in the subsystem doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Configuration/FormattingSettings.cs");
            designFiles = ("docs/design/dictionary-mark-core/configuration.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/configuration.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/configuration/table-job.yaml");
        }
    }
}
