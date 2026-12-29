package DictionaryMarkCore_YamlDictionaryLoader {
    private import SoftwareItemMetadata::*;

    part def YamlDictionaryLoader {
        doc /* Loads YAML approved-term and deprecated-term files. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/YamlDictionaryLoader.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/YamlDictionaryLoader.Yaml.cs",
                "src/DemaConsulting.DictionaryMark.Core/Dictionary/InvalidEntryException.cs"
            );
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/YamlDictionaryLoaderTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary/yaml-loader.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary/yaml-loader.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary/yaml-loader.yaml");
        }
    }

    // YamlDictionaryLoader parses approved-term and deprecated-term files as YAML documents
    dependency YamlDictionaryLoader to OtsDependencies::SharpYaml;
}
