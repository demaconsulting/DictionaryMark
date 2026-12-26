Load glossary files, detect conflicting terms, format Markdown, and run generation jobs. `DictionaryGenerator` is the
entry point for whole jobs and returns its outcome as data (`GenerationResult`, `JobResult`, `GenerationError`); the
FileScope `ScopeOptions` passed to it decide which files the judged paths of a job may read and write.
`YamlDictionaryLoader`, `ConflictDetector` and `MarkdownFormatter` are the building blocks for callers that work with
entries directly.
