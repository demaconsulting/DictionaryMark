package DictionaryMarkCore_GlobMatcher {
    private import DictionaryMarkCore_PathResolver::*;
    private import SoftwareItemMetadata::*;

    part def GlobMatcher {
        doc /* Internal file matching via glob patterns (not part of the public API). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Paths/GlobMatcher.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Paths/GlobMatcherTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/paths/glob-matcher.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/paths/glob-matcher.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/paths/glob-matcher.yaml");
        }
    }

    // GlobMatcher expands and roots each pattern against the base directory before matching
    dependency GlobMatcher to PathResolver;

    // GlobMatcher delegates pattern matching to the globbing library
    dependency GlobMatcher to OtsDependencies::FileSystemGlobbing;
}
