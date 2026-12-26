package DictionaryMark_Context {
    private import DictionaryMarkCore_ConfigFile::*;
    private import DictionaryMarkCore_TableJob::*;
    private import DictionaryMarkCore_PathResolver::*;
    private import DictionaryMarkCore_FileAccessPolicy::*;
    private import DictionaryMark_PathHelpers::*;
    private import SoftwareItemMetadata::*;

    part def Context {
        doc /* Command-line argument parser and I/O owner. */

        metadata info : SoftwareInfo {
            sourceFiles = (
                "src/DemaConsulting.DictionaryMark/Cli/Context.cs",
                "src/DemaConsulting.DictionaryMark/Cli/Context.FileAccess.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/Cli/ContextTests.cs");
            designFiles = ("docs/design/dictionary-mark/cli/context.md");
            verificationFiles = ("docs/verification/dictionary-mark/cli/context.md");
            requirementFiles = ("docs/reqstream/dictionary-mark/cli/context.yaml");
        }
    }

    // Context loads the config file, builds the generation jobs, and resolves --config and --root paths,
    // all through the public API of the DictionaryMarkCore library
    dependency Context to ConfigFile;
    dependency Context to TableJob;
    dependency Context to PathResolver;

    // Context builds the file-access policy of the run from --file-access and --allow-root with the library's factories
    dependency Context to FileAccessPolicy;

    // Context creates the missing folder of the log file before opening it
    dependency Context to PathHelpers;
}