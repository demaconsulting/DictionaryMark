package DictionaryMarkCore_FileReferenceResolver {
    private import DictionaryMarkCore_FileAccessPolicy::*;
    private import DictionaryMarkCore_RealPath::*;
    private import SoftwareItemMetadata::*;

    part def FileReferenceResolver {
        doc /* Internal: reads policy-approved files a table job names, and checks its output paths and input patterns. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReferenceResolver.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReferenceResolver.Paths.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReferenceResolver.Output.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReferenceResolver.Patterns.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReferenceOptions.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReference.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReferenceException.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileReferenceFailureKind.cs");
            testFiles = (
                "test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileReferenceResolverTests.cs",
                "test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileReferenceResolverLinkTests.cs",
                "test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileReferenceResolverRaceTests.cs",
                "test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileReferenceResolverOutputTests.cs",
                "test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileReferenceResolverPatternTests.cs",
                "test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileReferenceExceptionTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/files/file-reference-resolver.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/files/file-reference-resolver.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/files/file-reference-resolver.yaml");
        }
    }

    // The resolver asks the policy about every opened file and output, and opens and inspects files through RealPath
    dependency FileReferenceResolver to FileAccessPolicy;
    dependency FileReferenceResolver to RealPath;
}
