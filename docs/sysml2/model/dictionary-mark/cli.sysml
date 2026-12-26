package DictionaryMark_CliSubsystem {
    public import DictionaryMark_Context::*;
    public import DictionaryMark_HelpCommand::*;
    private import SoftwareItemMetadata::*;

    part def CliSubsystem {
        doc /* Command-line interface: argument parsing, building the library's table jobs and file-access options, I/O ownership, and the built-in help command. */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Tests/Cli/CliSubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark/cli.md");
            verificationFiles = ("docs/verification/dictionary-mark/cli.md");
            requirementFiles = ("docs/reqstream/dictionary-mark/cli.yaml");
        }

        part context : Context;
        part helpCommand : HelpCommand;
    }
}