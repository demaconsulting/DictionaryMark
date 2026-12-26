Describe what to generate: `ConfigFile` loads and validates a DictionaryMark YAML configuration file, `TableJob` is one
runnable unit of work (created from your own paths with `TableJob.ForInputs` or from a configuration file with
`TableJob.FromConfigFile`), and `FormattingSettings` layers combine into the effective Markdown options of a job.
