package DictionaryMarkCore_TableJob {
    private import SoftwareItemMetadata::*;

    part def TableJob {
        doc /* One resolved generation job: inputs, output, base directory and merged formatting options. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/TableJob.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/TableJobTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/table-job.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/table-job.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/table-job.yaml");
        }
    }

    part def FormattingSettings {
        doc /* Data model: one optional-valued precedence layer of formatting settings (documented as a supporting value type in the TableJob doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/FormattingSettings.cs");
            designFiles = ("docs/design/dictionary-mark-core/table-job.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/table-job.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/table-job.yaml");
        }
    }

    // TableJob merges formatting layers and produces the Markdown options used by the formatter
    dependency TableJob to FormattingSettings;
    dependency TableJob to DictionaryMarkCore_DictionarySubsystem::MarkdownOptions;
}
