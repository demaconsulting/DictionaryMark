package OtsDependencies {
    private import SoftwareItemMetadata::*;

    doc /* Off-the-shelf (OTS) runtime dependencies used by the DictionaryMarkCore library and the DictionaryMark tool. They are verified by the self-validation of the tool (SelfTest/Validation.cs) and by its integration tests, which the testFiles list. */

    part def YamlDotNet {
        doc /* OTS: YAML parsing library used to load dictionary files. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/yaml-dot-net.md");
            verificationFiles = ("docs/verification/ots/yaml-dot-net.md");
            requirementFiles = ("docs/reqstream/ots/yaml-dot-net.yaml");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/IntegrationTests.cs");
        }
    }

    part def FileScope {
        doc /* OTS: DemaConsulting.FileScope, the confined file access (scopes, link modes and roots), glob matching, atomic writes and path validation used by the library and the tool. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/file-scope.md");
            verificationFiles = ("docs/verification/ots/file-scope.md");
            requirementFiles = ("docs/reqstream/ots/file-scope.yaml");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/IntegrationTests.cs");
        }
    }

    part def TestResults {
        doc /* OTS: DemaConsulting.TestResults, used for self-test result reporting. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/test-results.md");
            verificationFiles = ("docs/verification/ots/test-results.md");
            requirementFiles = ("docs/reqstream/ots/test-results.yaml");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/IntegrationTests.cs");
        }
    }

    part def HelpCards {
        doc /* OTS: DemaConsulting.HelpCards, the built-in help library. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/help-cards.md");
            verificationFiles = ("docs/verification/ots/help-cards.md");
            requirementFiles = ("docs/reqstream/ots/help-cards.yaml");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/IntegrationTests.cs", "test/DemaConsulting.DictionaryMark.Tests/Cli/HelpCommandTests.cs");
        }
    }
}
