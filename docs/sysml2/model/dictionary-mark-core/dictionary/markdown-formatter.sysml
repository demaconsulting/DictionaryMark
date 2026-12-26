package DictionaryMarkCore_MarkdownFormatter {
    private import SoftwareItemMetadata::*;

    part def MarkdownFormatter {
        doc /* Formats entries as Markdown. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/MarkdownFormatter.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/MarkdownFormatterTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary/markdown-formatter.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary/markdown-formatter.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary/markdown-formatter.yaml");
        }
    }
}
