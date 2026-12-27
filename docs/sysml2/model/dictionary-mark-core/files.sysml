package DictionaryMarkCore_FilesSubsystem {
    public import DictionaryMarkCore_FileAccessPolicy::*;
    public import DictionaryMarkCore_FileReferenceResolver::*;
    public import DictionaryMarkCore_RealPath::*;
    private import SoftwareItemMetadata::*;

    part def FilesSubsystem {
        doc /* File-access confinement of configuration-file table inputs and outputs (adapted from CanvasNet). */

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
