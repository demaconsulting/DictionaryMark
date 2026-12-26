package DictionaryMarkCore_ConfigFile {
    private import DictionaryMarkCore_PathResolver::*;
    private import DictionaryMarkCore_TableJob::*;
    private import SoftwareItemMetadata::*;

    part def ConfigFile {
        doc /* YAML configuration file loader and validator: formatting defaults, root directory and table jobs. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/ConfigFile.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/ConfigFileTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/config-file.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/config-file.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/config-file.yaml");
        }
    }

    // ConfigFile builds formatting layers, parses YAML, and resolves the root key against the file's directory
    dependency ConfigFile to FormattingSettings;
    dependency ConfigFile to OtsDependencies::YamlDotNet;
    dependency ConfigFile to PathResolver;
}
