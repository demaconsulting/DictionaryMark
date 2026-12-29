package DictionaryMarkCore_GlobMatcher {
    private import DictionaryMarkCore_PathResolver::*;
    private import DictionaryMarkCore_RealPath::*;
    private import SoftwareItemMetadata::*;

    part def GlobMatcher {
        doc /* File-matching via glob patterns. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark.Core/Utilities/GlobMatcher.cs",
                "src/DemaConsulting.DictionaryMark.Core/Utilities/InputFileSet.cs",
                "src/DemaConsulting.DictionaryMark.Core/Utilities/InputNotFoundException.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Utilities/GlobMatcherTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/utilities/glob-matcher.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/utilities/glob-matcher.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/utilities/glob-matcher.yaml");
        }
    }

    // GlobMatcher expands and roots each pattern against the base directory before matching
    dependency GlobMatcher to PathResolver;

    // GlobMatcher asks RealPath for the stored letter case of a path, to tell two spellings of one file from two files
    dependency GlobMatcher to RealPath;

    // GlobMatcher delegates pattern matching to the globbing library
    dependency GlobMatcher to OtsDependencies::FileSystemGlobbing;
}
