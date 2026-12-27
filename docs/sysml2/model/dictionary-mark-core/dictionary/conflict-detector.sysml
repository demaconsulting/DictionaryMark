package DictionaryMarkCore_ConflictDetector {
    private import SoftwareItemMetadata::*;

    part def ConflictDetector {
        doc /* Detects term conflicts across files. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/ConflictDetector.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/ConflictDetectorTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary/conflict-detector.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary/conflict-detector.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary/conflict-detector.yaml");
        }
    }
}
