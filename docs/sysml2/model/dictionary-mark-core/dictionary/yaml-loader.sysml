package DictionaryMarkCore_YamlDictionaryLoader {
    private import SoftwareItemMetadata::*;

    part def YamlDictionaryLoader {
        doc /* Loads YAML approved-term and deprecated-term files and reports invalid content as a DictionaryFormatException (public API). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/YamlDictionaryLoader.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/YamlDictionaryLoaderTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary/yaml-loader.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary/yaml-loader.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary/yaml-loader.yaml");
        }
    }

    // YamlDictionaryLoader parses approved-term and deprecated-term files as YAML documents and wraps parser errors
    dependency YamlDictionaryLoader to OtsDependencies::YamlDotNet;

    // YamlDictionaryLoader reads a dictionary file named by path through a trusted FileScope scope
    dependency YamlDictionaryLoader to OtsDependencies::FileScope;

    // YamlDictionaryLoader reports invalid dictionary content, naming the file when known, as a DictionaryFormatException
    dependency YamlDictionaryLoader to DictionaryMarkCore_DictionarySubsystem::DictionaryFormatException;
}
