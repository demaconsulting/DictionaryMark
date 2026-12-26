Load glossary files, detect conflicting terms, format Markdown, and run generation jobs. `DictionaryGenerator` is the
entry point for whole jobs and returns its outcome as data (`GenerationResult`, `JobResult`, `GenerationError`);
`YamlDictionaryLoader`, `ConflictDetector` and `MarkdownFormatter` are the building blocks for callers that work with
entries directly.
