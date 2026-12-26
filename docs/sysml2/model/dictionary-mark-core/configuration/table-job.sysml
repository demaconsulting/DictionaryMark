package DictionaryMarkCore_TableJob {
    private import DictionaryMarkCore_ConfigFile::*;
    private import SoftwareItemMetadata::*;

    part def TableJob {
        doc /* One resolved generation job: inputs, output, base directory, judged paths and merged formatting options (public API). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Configuration/TableJob.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Configuration/TableJobTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/configuration/table-job.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/configuration/table-job.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/configuration/table-job.yaml");
        }
    }

    // TableJob merges formatting layers and produces the Markdown options used by the formatter
    dependency TableJob to DictionaryMarkCore_ConfigurationSubsystem::FormattingSettings;
    dependency TableJob to DictionaryMarkCore_DictionarySubsystem::MarkdownOptions;
    dependency TableJob to DictionaryMarkCore_DictionarySubsystem::OutputFormat;
    dependency TableJob to DictionaryMarkCore_DictionarySubsystem::SortOrder;
    dependency TableJob to DictionaryMarkCore_DictionarySubsystem::InputKind;

    // TableJob.FromConfigFile makes one job per table of a loaded configuration file
    dependency TableJob to ConfigFile;
    dependency TableJob to DictionaryMarkCore_ConfigurationSubsystem::ConfigTable;
}
