package DictionaryMarkCore_FileAccessPolicy {
    private import DictionaryMarkCore_RealPath::*;
    private import SoftwareItemMetadata::*;

    part def FileAccessPolicy {
        doc /* The closed, public file-access policy and its built-in modes: any, roots, no-symlinks and their combination. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark.Core/Files/FileAccessPolicy.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileAccessPolicy.BuiltIns.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileAccessRequest.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileAccessDecision.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Files/FileAccessPolicyTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/files/file-access-policy.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/files/file-access-policy.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/files/file-access-policy.yaml");
        }
    }

    // The built-in policies compare paths and capture the real location of their folders through RealPath
    dependency FileAccessPolicy to RealPath;
}
