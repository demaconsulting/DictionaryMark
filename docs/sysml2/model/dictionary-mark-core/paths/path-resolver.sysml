package DictionaryMarkCore_PathResolver {
    private import SoftwareItemMetadata::*;

    part def PathResolver {
        doc /* Public path resolution (API): resolves user paths and directories against a base directory with ${VAR} expansion and parent-directory support, refusing drive-relative, root-relative and device paths, and detects ${VAR} references without reading the environment. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Paths/PathResolver.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Paths/PathResolverTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/paths/path-resolver.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/paths/path-resolver.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/paths/path-resolver.yaml");
        }
    }

    // PathResolver validates and normalizes each expanded path with FileScope's FsPath
    dependency PathResolver to OtsDependencies::FileScope;
}
