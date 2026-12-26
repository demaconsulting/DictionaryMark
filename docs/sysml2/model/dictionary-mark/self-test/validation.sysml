package DictionaryMark_Validation {
    private import DictionaryMark_PathHelpers::*;
    private import SoftwareItemMetadata::*;

    part def Validation {
        doc /* Self-validation test runner. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark/SelfTest/Validation.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/SelfTest/ValidationTests.cs");
            designFiles = ("docs/design/dictionary-mark/self-test/validation.md");
            verificationFiles = ("docs/verification/dictionary-mark/self-test/validation.md");
            requirementFiles = ("docs/reqstream/dictionary-mark/self-test/validation.yaml");
        }
    }

    // Validation records the self-test outcomes and writes them as a TRX or JUnit results file
    dependency Validation to OtsDependencies::TestResults;

    // Validation creates the missing folder of the results file before writing it
    dependency Validation to PathHelpers;

    // Validation creates the folder links and hard links of the file-access self-tests with FileScope's scratch folder
    dependency Validation to OtsDependencies::FileScope;
}
