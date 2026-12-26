package DictionaryMarkCore_DictionarySubsystem {
    public import DictionaryMarkCore_ConflictDetector::*;
    public import DictionaryMarkCore_DictionaryGenerator::*;
    public import DictionaryMarkCore_JobFileAccess::*;
    public import DictionaryMarkCore_MarkdownFormatter::*;
    public import DictionaryMarkCore_YamlDictionaryLoader::*;
    private import SoftwareItemMetadata::*;

    part def DictionarySubsystem {
        doc /* Loads, validates, and formats dictionary data, and runs table jobs into results (public API). */

        metadata info : SoftwareInfo {
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/DictionarySubsystemTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }

        part dictionaryGenerator : DictionaryGenerator;
        part jobFileAccess : JobFileAccess;
        part yamlDictionaryLoader : YamlDictionaryLoader;
        part conflictDetector : ConflictDetector;
        part markdownFormatter : MarkdownFormatter;
        part dictionaryEntry : DictionaryEntry;
        part deprecatedEntry : DeprecatedEntry;
        part inputKind : InputKind;
        part markdownOptions : MarkdownOptions;
        part outputFormat : OutputFormat;
        part sortOrder : SortOrder;
        part generationResult : GenerationResult;
        part jobResult : JobResult;
        part generationError : GenerationError;
        part generationErrorKind : GenerationErrorKind;
        part dictionaryFormatException : DictionaryFormatException;
    }

    part def DictionaryEntry {
        doc /* Data model: term-definition pair. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/DictionaryEntry.cs");
            testFiles = ("test/DemaConsulting.DictionaryMark.Core.Tests/Dictionary/DictionaryEntryTests.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def DeprecatedEntry {
        doc /* Data model: deprecated term with the replacement to use instead. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/DeprecatedEntry.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def InputKind {
        doc /* Data model: input kind enum (terms or deprecated). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/InputKind.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def MarkdownOptions {
        doc /* Data model: Markdown output options. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/MarkdownOptions.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def OutputFormat {
        doc /* Data model: output format enum. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/OutputFormat.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def SortOrder {
        doc /* Data model: sort order enum. */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/SortOrder.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def GenerationResult {
        doc /* Data model: the result of a generation run - per-job results and run-level errors (documented as a supporting value type in the subsystem doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/GenerationResult.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def JobResult {
        doc /* Data model: the result of one job - its Markdown, whether the output was written, and its errors (documented as a supporting value type in the subsystem doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/JobResult.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def GenerationError {
        doc /* Data model: one generation error - its kind, message and optional job label (documented as a supporting value type in the subsystem doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/GenerationError.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def GenerationErrorKind {
        doc /* Data model: generation error kind enum (documented as a supporting value type in the subsystem doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/GenerationErrorKind.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }

    part def DictionaryFormatException {
        doc /* Data model: the exception for invalid dictionary content, naming the file when known (documented as a supporting value type in the subsystem doc). */

        metadata info : SoftwareInfo {
            sourceFiles = ("src/DemaConsulting.DictionaryMark.Core/Dictionary/DictionaryFormatException.cs");
            designFiles = ("docs/design/dictionary-mark-core/dictionary.md");
            verificationFiles = ("docs/verification/dictionary-mark-core/dictionary.md");
            requirementFiles = ("docs/reqstream/dictionary-mark-core/dictionary.yaml");
        }
    }
}
