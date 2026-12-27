package DictionaryMarkCore_UtilitiesSubsystem {
    public import DictionaryMarkCore_GlobMatcher::*;
    public import DictionaryMarkCore_PathResolver::*;
    private import SoftwareItemMetadata::*;

    part def UtilitiesSubsystem {
        doc /* Path resolution and glob file matching shared by the library units. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Utilities/UtilitiesSubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/utilities.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/utilities.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/utilities.yaml");
        }

        part globMatcher : GlobMatcher;
        part pathResolver : PathResolver;
    }
}
