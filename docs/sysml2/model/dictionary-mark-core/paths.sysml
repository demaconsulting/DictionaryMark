package DictionaryMarkCore_PathsSubsystem {
    public import DictionaryMarkCore_GlobMatcher::*;
    public import DictionaryMarkCore_PathResolver::*;
    private import SoftwareItemMetadata::*;

    part def PathsSubsystem {
        doc /* Path resolution with ${VAR} expansion (public API) and glob-based file matching (internal). */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Paths/PathsSubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/paths.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/paths.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/paths.yaml");
        }

        part globMatcher : GlobMatcher;
        part pathResolver : PathResolver;
    }
}
