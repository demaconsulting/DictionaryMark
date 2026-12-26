package DictionaryMarkCore_ConfigFile {
    private import DictionaryMarkCore_PathResolver::*;
    private import SoftwareItemMetadata::*;

    part def ConfigFile {
        doc /* YAML configuration file loader and validator: formatting defaults, root directory and tables (public API). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Configuration/ConfigFile.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Configuration/ConfigFileTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/configuration/config-file.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/configuration/config-file.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/configuration/config-file.yaml");
        }
    }

    // ConfigFile builds formatting layers and tables, parses YAML, and resolves the root key against the file's directory
    dependency ConfigFile to DictionaryMarkCore_ConfigurationSubsystem::FormattingSettings;
    dependency ConfigFile to DictionaryMarkCore_ConfigurationSubsystem::ConfigTable;
    dependency ConfigFile to OtsDependencies::YamlDotNet;
    dependency ConfigFile to PathResolver;

    // ConfigFile reads the configuration file through a trusted FileScope scope
    dependency ConfigFile to OtsDependencies::FileScope;

    // ConfigFile parses the format, sort and kind keys into the Dictionary subsystem's formatting enums
    dependency ConfigFile to DictionaryMarkCore_DictionarySubsystem::OutputFormat;
    dependency ConfigFile to DictionaryMarkCore_DictionarySubsystem::SortOrder;
    dependency ConfigFile to DictionaryMarkCore_DictionarySubsystem::InputKind;
}
