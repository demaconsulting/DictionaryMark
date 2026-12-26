package DictionaryMark_UtilitiesSubsystem {
    public import DictionaryMark_PathHelpers::*;
    public import DictionaryMark_TemporaryDirectory::*;
    private import SoftwareItemMetadata::*;

    part def UtilitiesSubsystem {
        doc /* Tool-side helper utilities: safe path combination, parent-folder creation, and temporary directories. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/Utilities/UtilitiesSubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark/utilities.md");
            verificationFiles = ("docs/verification/dictionary-mark/utilities.md");
            requirementFiles = ("docs/reqstream/dictionary-mark/utilities.yaml");
        }

        part pathHelpers : PathHelpers;
        part temporaryDirectory : TemporaryDirectory;
    }
}