package DictionaryMarkCore_GlobMatcher {
    private import DictionaryMarkCore_PathResolver::*;
    private import SoftwareItemMetadata::*;

    part def GlobMatcher {
        doc /* File-matching via glob patterns. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Utilities/GlobMatcher.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Utilities/GlobMatcherTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/utilities/glob-matcher.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/utilities/glob-matcher.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/utilities/glob-matcher.yaml");
        }
    }

    // GlobMatcher expands and roots each pattern against the base directory before matching
    dependency GlobMatcher to PathResolver;

    // GlobMatcher delegates pattern matching to the globbing library
    dependency GlobMatcher to OtsDependencies::FileSystemGlobbing;
}
