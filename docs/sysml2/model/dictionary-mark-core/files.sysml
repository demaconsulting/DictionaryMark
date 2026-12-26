package DictionaryMarkCore_FilesSubsystem {
    public import DictionaryMarkCore_FileAccessPolicy::*;
    public import DictionaryMarkCore_FileReferenceResolver::*;
    public import DictionaryMarkCore_RealPath::*;
    private import SoftwareItemMetadata::*;

    part def FilesSubsystem {
        doc /* File-access confinement of the judged inputs and outputs of table jobs (adapted from CanvasNet); only the closed FileAccessPolicy is public API. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Files/FilesSubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/files.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/files.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/files.yaml");
        }

        part fileReferenceResolver : FileReferenceResolver;
        part fileAccessPolicy : FileAccessPolicy;
        part realPath : RealPath;
    }
}
