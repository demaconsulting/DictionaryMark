package DictionaryMarkCore_RealPath {
    private import SoftwareItemMetadata::*;

    part def RealPath {
        doc /* Operating-system facts of an open file, folder locations and path comparison. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark.Core/Files/RealPath.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/RealPath.Windows.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/RealPath.Unix.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/NativeMethods.cs",
                "src/DemaConsulting.DictionaryMark.Core/Files/FileOpenHooks.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Files/RealPathTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/files/real-path.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/files/real-path.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/files/real-path.yaml");
        }
    }
}
