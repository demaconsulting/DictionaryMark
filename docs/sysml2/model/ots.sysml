package OtsDependencies {
    private import SoftwareItemMetadata::*;

    doc /* Off-the-shelf (OTS) dependencies used by DictionaryMark. */

    part def SharpYaml {
        doc /* OTS: YAML parsing library used to load dictionary files and the configuration file. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/sharp-yaml.md");
            verificationFiles = ("docs/verification/ots/sharp-yaml.md");
            requirementFiles = ("docs/reqstream/ots/sharp-yaml.yaml");
        }
    }

    part def FileSystemGlobbing {
        doc /* OTS: Microsoft.Extensions.FileSystemGlobbing, used for glob-based file matching. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/file-system-globbing.md");
            verificationFiles = ("docs/verification/ots/file-system-globbing.md");
            requirementFiles = ("docs/reqstream/ots/file-system-globbing.yaml");
        }
    }

    part def TestResults {
        doc /* OTS: DemaConsulting.TestResults, used for self-test result reporting. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/test-results.md");
            verificationFiles = ("docs/verification/ots/test-results.md");
            requirementFiles = ("docs/reqstream/ots/test-results.yaml");
        }
    }

    part def HelpCards {
        doc /* OTS: DemaConsulting.HelpCards, the built-in help library. */

        metadata info : SoftwareInfo {
            designFiles = ("docs/design/ots/help-cards.md");
            verificationFiles = ("docs/verification/ots/help-cards.md");
            requirementFiles = ("docs/reqstream/ots/help-cards.yaml");
        }
    }
}
