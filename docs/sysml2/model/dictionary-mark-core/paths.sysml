package DictionaryMarkCore_PathsSubsystem {
    public import DictionaryMarkCore_PathResolver::*;
    private import SoftwareItemMetadata::*;

    part def PathsSubsystem {
        doc /* ${VAR} expansion and the expand-then-resolve path helpers built on FileScope's FsPath (public API). */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Paths/PathsSubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/paths.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/paths.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/paths.yaml");
        }

        part pathResolver : PathResolver;
    }
}
