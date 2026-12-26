// Copyright (c) DEMA Consulting
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System.Globalization;
using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Paths;
using DemaConsulting.DictionaryMark.Utilities;
using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Cli;

/// <summary>
///     Context class that handles command-line arguments and program output.
/// </summary>
internal sealed partial class Context : IDisposable
{
    /// <summary>
    ///     Log file stream writer (if logging is enabled).
    /// </summary>
    private StreamWriter? _logWriter;

    /// <summary>
    ///     Indicates whether errors have been reported.
    /// </summary>
    private bool _hasErrors;

    /// <summary>
    ///     Gets a value indicating whether the version flag was specified.
    /// </summary>
    public bool Version { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the help flag was specified.
    /// </summary>
    public bool Help { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the silent flag was specified.
    /// </summary>
    public bool Silent { get; private init; }

    /// <summary>
    ///     Gets a value indicating whether the validate flag was specified.
    /// </summary>
    public bool Validate { get; private init; }

    /// <summary>
    ///     Gets the validation results file path.
    /// </summary>
    public string? ResultsFile { get; private init; }

    /// <summary>
    ///     Gets the heading depth for markdown output (default is 1).
    /// </summary>
    public int HeadingDepth { get; private init; } = 1;

    /// <summary>Gets the input file patterns (can be specified multiple times with --input or -i).</summary>
    public List<string> InputPatterns { get; } = [];

    /// <summary>Gets the output file path (--output or -o). Null means write to stdout.</summary>
    public string? OutputFile { get; private init; }

    /// <summary>Gets the output format (--format or -f). Default is Bullets.</summary>
    public OutputFormat Format { get; private init; } = OutputFormat.Bullets;

    /// <summary>Gets the optional section heading text (--section or -s).</summary>
    public string? SectionHeading { get; private init; }

    /// <summary>Gets the term column header for table format (--term-header). Default is "Term".</summary>
    public string TermHeader { get; private init; } = "Term";

    /// <summary>Gets the definition column header for table format (--def-header or --definition-header). Default is "Definition".</summary>
    public string DefinitionHeader { get; private init; } = "Definition";

    /// <summary>Gets the sort order (--sort). Default is FileOrder.</summary>
    public SortOrder SortBy { get; private init; } = SortOrder.FileOrder;

    /// <summary>Gets the kind of input (--kind): Terms (default) or Deprecated.</summary>
    public InputKind Kind { get; private init; } = InputKind.Terms;

    /// <summary>Gets a value indicating whether a term header was given on the command line or in the config file defaults.</summary>
    public bool TermHeaderSpecified { get; private init; }

    /// <summary>Gets the "use instead" column header for deprecated table format (--use-header). Default is "Use instead".</summary>
    public string UseHeader { get; private init; } = "Use instead";

    /// <summary>Gets the "where used" column header for deprecated table format (--where-header). Default is "Where it was used".</summary>
    public string WhereHeader { get; private init; } = "Where it was used";

    /// <summary>
    ///     Gets the effective top-level relative table column widths (--column-widths or the config
    ///     file's <c>column-widths</c>), or null when none were given.
    /// </summary>
    public IReadOnlyList<int>? ColumnWidths { get; private init; }

    /// <summary>
    ///     Gets the resolved full path of the configuration file (--config), or null when none was given.
    /// </summary>
    public string? ConfigFilePath { get; private init; }

    /// <summary>
    ///     Gets the effective root directory for relative input and output paths: the resolved
    ///     --root value, else the config file's resolved <c>root</c> key, else null.
    /// </summary>
    public string? RootDirectory { get; private init; }

    /// <summary>
    ///     Gets the formatting options given explicitly on the command line; members that were not
    ///     given are null. This is the highest-precedence formatting layer.
    /// </summary>
    public FormattingSettings CommandLineFormatting { get; private init; } = FormattingSettings.Empty;

    /// <summary>
    ///     Gets the generation jobs to run: one per config-file table, or one command-line job when
    ///     --input was given, or none.
    /// </summary>
    public IReadOnlyList<TableJob> Jobs { get; private init; } = [];

    /// <summary>
    ///     Gets a value indicating whether the jobs come from the <c>tables</c> of a config file.
    /// </summary>
    public bool UsesConfigTables { get; private init; }

    /// <summary>
    ///     Gets the FileScope scope options that judge the inputs and outputs of config-file table jobs and the
    ///     relative command-line paths a config <c>root</c> key relocates, built from --file-access, --allow-root and
    ///     --accept-reduced-guarantees (which sets <see cref="ScopeOptions.AcceptReducedGuarantees"/>): the
    ///     <see cref="LinkMode.Follow"/> mode without roots, with the working directory as base folder, when none was
    ///     given.
    /// </summary>
    public ScopeOptions FileAccess { get; private init; } = new() { BaseDirectory = Environment.CurrentDirectory };

    /// <summary>
    ///     Gets the proposed exit code for the application (0 for success, 1 for errors).
    /// </summary>
    public int ExitCode => _hasErrors ? 1 : 0;

    /// <summary>
    ///     Private constructor - use Create factory method instead.
    /// </summary>
    private Context()
    {
    }

    /// <summary>
    ///     Creates a Context instance from command-line arguments.
    /// </summary>
    /// <remarks>
    ///     Uses the factory pattern to keep the constructor private, preventing partial initialization. Parsing is
    ///     delegated to the inner <c>ArgumentParser</c> helper so that validation and default-setting logic are
    ///     isolated from the immutable <c>Context</c> properties. This separation means <c>Context</c> is always
    ///     fully initialized or never created. The steps are, in order: parse the arguments; resolve --root
    ///     against the working directory; resolve --config against the working directory (never the root);
    ///     build the file-access scope options from --file-access, --allow-root and --accept-reduced-guarantees, so a
    ///     mistake there is reported
    ///     before any input is opened; load the config, which also resolves its <c>root</c> key as text only (the
    ///     key is untrusted content and is never probed) and, when a restrictive file-access mode is in effect
    ///     (anything but <c>any</c>, including the mode implied by --allow-root), refuses <c>${VAR}</c> in the
    ///     config's root, input and output paths so that untrusted content cannot read the environment
    ///     (command-line paths still expand in every mode); reject
    ///     --input/--output when the config defines tables; build the jobs with the base directory --root, else
    ///     config <c>root</c>, else the path's origin default; and finally open the log file. Every validation failure stops the run before any job runs.
    ///     Performs file-system I/O (--root existence, config file, log file). Stateless after construction;
    ///     thread-safe for concurrent reads.
    /// </remarks>
    /// <param name="args">Command-line arguments. Must not be null.</param>
    /// <returns>A fully initialized <see cref="Context"/> with all parsed properties set.</returns>
    /// <exception cref="ArgumentException">
    ///     Thrown when arguments are invalid, an option is repeated, --input or --output is combined with a
    ///     config file that defines tables, the column-width count does not match the table shape, or the
    ///     file-access options are invalid (an unknown mode, --allow-root with any, --accept-reduced-guarantees
    ///     without a contained mode, an --allow-root folder that does not exist or is a network location, and, without
    ///     --accept-reduced-guarantees, an allowed folder that is not on a file system known to be local or a
    ///     contained mode on a platform without race-safe file operations).
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the --root directory or config file path is malformed, invalid or missing, the config file is
    ///     missing or invalid, or the specified log file cannot be opened.
    /// </exception>
    public static Context Create(string[] args)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(args);

        var parser = new ArgumentParser();
        parser.ParseArguments(args);

        // Resolve the command-line root against the working directory
        var commandLineRoot = parser.RootDirectory != null
            ? PathResolver.ResolveExistingDirectory(parser.RootDirectory, Environment.CurrentDirectory, "--root option")
            : null;

        // Locate the config file (relative to the working directory, never the root)
        var configPath = parser.ConfigPath != null
            ? PathResolver.ResolvePath(parser.ConfigPath, Environment.CurrentDirectory, "config file path")
            : null;

        // Build the file-access scope options before any input is opened; the default roots are the working
        // directory and the config file's folder
        var fileAccess = ReadFileAccess(
            parser.FileAccessMode,
            parser.AllowRoots,
            configPath is null ? [] : [configPath],
            Environment.CurrentDirectory,
            parser.AcceptReducedGuarantees);

        // Load the config file; its content is untrusted, so ${VAR} in its paths is expanded only when no contained
        // file-access mode is in effect (the follow mode for no options and for --file-access any). Command-line
        // paths are trusted and are expanded in every mode by the resolver calls above and in the jobs
        var config = configPath != null
            ? ConfigFile.Load(configPath, allowEnvironmentVariables: fileAccess.LinkMode == LinkMode.Follow)
            : null;

        // Select the effective root (and its text before normalization) and the effective top-level formatting settings
        var rootDirectory = commandLineRoot ?? config?.RootDirectory;
        var rootText = commandLineRoot ?? config?.RootText;
        var commandLine = parser.Formatting;
        var effective = commandLine.Over(config?.Defaults ?? FormattingSettings.Empty);

        // Build the generation jobs; a command-line path that the config root key relocates is untrusted content
        // (no --root option, the config file has a root key), so the command-line job is told its base is that key
        var rootFromConfig = commandLineRoot == null && config?.RootDirectory != null;
        var jobs = BuildJobs(parser, config, commandLineRoot, rootDirectory, rootText, rootFromConfig);

        var result = new Context
        {
            Version = parser.Version,
            Help = parser.Help,
            Silent = parser.Silent,
            Validate = parser.Validate,
            ResultsFile = parser.ResultsFile,
            HeadingDepth = effective.HeadingDepth ?? 1,
            OutputFile = parser.OutputFile,
            Format = effective.Format ?? OutputFormat.Bullets,
            SectionHeading = effective.SectionHeading,
            TermHeader = effective.TermHeader ?? "Term",
            DefinitionHeader = effective.DefinitionHeader ?? "Definition",
            SortBy = effective.SortBy ?? SortOrder.FileOrder,
            Kind = effective.Kind ?? InputKind.Terms,
            TermHeaderSpecified = effective.TermHeader != null,
            UseHeader = effective.UseHeader ?? "Use instead",
            WhereHeader = effective.WhereHeader ?? "Where it was used",
            ColumnWidths = effective.ColumnWidths,
            ConfigFilePath = configPath,
            RootDirectory = rootDirectory,
            CommandLineFormatting = commandLine,
            Jobs = jobs,
            UsesConfigTables = config is { Tables.Count: > 0 },
            FileAccess = fileAccess
        };

        // Copy input patterns
        result.InputPatterns.AddRange(parser.InputPatterns);

        // Open log file if specified
        if (parser.LogFile != null)
        {
            result.OpenLogFile(parser.LogFile);
        }

        return result;
    }

    /// <summary>
    ///     Builds the generation jobs from the config file tables or the command-line inputs.
    /// </summary>
    /// <remarks>
    ///     When the config file defines tables, the library's <see cref="TableJob.FromConfigFile"/> makes one job per
    ///     table, with the command line as the highest formatting layer and --root (when given) replacing the config
    ///     file's root and folder as the base directory. Otherwise, when --input was given, a single command-line job is
    ///     created with the command line and config defaults as layers and the root or else the working directory as
    ///     base directory. The command-line job receives the root's text before normalization, so the never-list
    ///     rules of the file-access checks see its paths as written, and is told when its base directory is the
    ///     config file's <c>root</c> key (no --root option), which makes the relative paths that key moves judged by
    ///     the file-access scope options.
    /// </remarks>
    /// <param name="parser">The parsed arguments.</param>
    /// <param name="config">The loaded config file, or null.</param>
    /// <param name="commandLineRoot">The resolved --root directory, or null.</param>
    /// <param name="rootDirectory">The effective root directory, or null.</param>
    /// <param name="rootText">The effective root directory as text before normalization, or null.</param>
    /// <param name="rootFromConfig">True when the effective root is the config file's <c>root</c> key.</param>
    /// <returns>The jobs; empty when there is nothing to generate.</returns>
    /// <exception cref="ArgumentException">
    ///     Thrown when --input or --output is combined with config tables, or a job's column-width count does
    ///     not match its table shape.
    /// </exception>
    private static IReadOnlyList<TableJob> BuildJobs(
        ArgumentParser parser,
        ConfigFile? config,
        string? commandLineRoot,
        string? rootDirectory,
        string? rootText,
        bool rootFromConfig)
    {
        var commandLine = parser.Formatting;

        // Config tables: the file decides the inputs and outputs of every job
        if (config is { Tables.Count: > 0 })
        {
            if (parser.InputPatterns.Count > 0)
            {
                throw new ArgumentException(
                    $"--input cannot be used with config file '{config.FilePath}' because it defines table jobs");
            }

            if (parser.OutputFile != null)
            {
                throw new ArgumentException(
                    $"--output cannot be used with config file '{config.FilePath}' because it defines table jobs");
            }

            return TableJob.FromConfigFile(config, commandLine, commandLineRoot);
        }

        // Command-line job: inputs and output come from --input and --output
        if (parser.InputPatterns.Count > 0)
        {
            var baseDirectory = SelectBaseDirectory(rootDirectory, Environment.CurrentDirectory);
            var baseDirectoryText = SelectBaseDirectory(rootText, Environment.CurrentDirectory);
            return
            [
                TableJob.Create(
                    null,
                    parser.InputPatterns,
                    parser.OutputFile,
                    baseDirectory,
                    [commandLine, config?.Defaults],
                    baseDirectoryText,
                    rootFromConfig)
            ];
        }

        return [];
    }

    /// <summary>
    ///     Selects the base directory for relative input and output paths.
    /// </summary>
    /// <remarks>
    ///     States the base-directory precedence in one place: a root directory (from --root or the config
    ///     <c>root</c> key, already selected by the caller) wins over the default for the path's origin, which
    ///     is the config file's directory for paths from the file and the working directory for command-line
    ///     paths.
    /// </remarks>
    /// <param name="rootDirectory">The effective root directory, or null.</param>
    /// <param name="originDefault">The default directory for the path's origin.</param>
    /// <returns>The base directory.</returns>
    private static string SelectBaseDirectory(string? rootDirectory, string originDefault) =>
        rootDirectory ?? originDefault;

    /// <summary>
    ///     Opens the log file for writing
    /// </summary>
    /// <param name="logFile">Log file path</param>
    /// <remarks>
    ///     The folder of the log file is created when it does not exist.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the folder cannot be created or the file at <paramref name="logFile"/> cannot be opened for
    ///     writing, wrapping
    ///     any underlying file-system exception (e.g. <see cref="IOException"/>,
    ///     <see cref="UnauthorizedAccessException"/>).
    /// </exception>
    private void OpenLogFile(string logFile)
    {
        try
        {
            // Create the folder of the log file when it does not exist
            PathHelpers.CreateParentDirectory(logFile);

            // Open with AutoFlush enabled so log entries are immediately written to disk
            // even if the application terminates unexpectedly before Dispose is called
            _logWriter = new StreamWriter(logFile, append: false) { AutoFlush = true };
        }
        // Generic catch is justified here to wrap any file system exception with context.
        // Expected exceptions include IOException, UnauthorizedAccessException, ArgumentException,
        // NotSupportedException, and other file system-related exceptions.
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Failed to open log file '{logFile}': {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Helper class for parsing command-line arguments
    /// </summary>
    private sealed class ArgumentParser
    {
        /// <summary>Description of a valid --column-widths value, used in error messages.</summary>
        private const string ColumnWidthsDescription = "2 or 3 comma-separated positive integers (e.g. 25,75)";

        /// <summary>
        ///     Every option name the parser accepts; keep in step with <see cref="ParseArgument"/> and
        ///     <see cref="ParseFormattingArgument"/>.
        /// </summary>
        /// <remarks>
        ///     An option that takes a value must not swallow another option of the tool as that value
        ///     (for example <c>--log --silent</c>), so the next token is checked against this exact list.
        ///     Other values that start with <c>-</c> are still accepted.
        /// </remarks>
        private static readonly HashSet<string> KnownOptions = new(StringComparer.Ordinal)
        {
            "-v", "--version",
            "-?", "-h", "--help",
            "--silent",
            "--validate",
            "--log",
            "--results", "--result",
            "-i", "--input",
            "-o", "--output",
            "--config",
            "--root",
            FileAccessOption,
            AllowRootOption,
            AcceptReducedGuaranteesOption,
            "--depth",
            "-f", "--format",
            "-s", "--section",
            "--term-header",
            "--use-header",
            "--where-header",
            "--kind",
            "--def-header", "--definition-header",
            "--sort",
            "--column-widths"
        };

        /// <summary>
        ///     Gets a value indicating whether the version flag was specified.
        /// </summary>
        public bool Version { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the help flag was specified.
        /// </summary>
        public bool Help { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the silent flag was specified.
        /// </summary>
        public bool Silent { get; private set; }

        /// <summary>
        ///     Gets a value indicating whether the validate flag was specified.
        /// </summary>
        public bool Validate { get; private set; }

        /// <summary>
        ///     Gets the log file path.
        /// </summary>
        public string? LogFile { get; private set; }

        /// <summary>
        ///     Gets the validation results file path.
        /// </summary>
        public string? ResultsFile { get; private set; }

        /// <summary>Gets the input file patterns.</summary>
        public List<string> InputPatterns { get; } = [];

        /// <summary>Gets the output file path.</summary>
        public string? OutputFile { get; private set; }

        /// <summary>Gets the config file path as written, or null when --config was not given.</summary>
        public string? ConfigPath { get; private set; }

        /// <summary>Gets the root directory as written, or null when --root was not given.</summary>
        public string? RootDirectory { get; private set; }

        /// <summary>
        ///     Gets the file-access mode as written, or null when --file-access was not given; when it is
        ///     repeated, the last value wins.
        /// </summary>
        public string? FileAccessMode { get; private set; }

        /// <summary>Gets the --allow-root folders as written, in order (repeatable).</summary>
        public List<string> AllowRoots { get; } = [];

        /// <summary>Gets a value indicating whether --accept-reduced-guarantees was specified.</summary>
        public bool AcceptReducedGuarantees { get; private set; }

        /// <summary>
        ///     Gets the formatting options that were given explicitly; members not given remain null so that
        ///     lower-precedence layers (config file, built-in defaults) can supply them.
        /// </summary>
        public FormattingSettings Formatting { get; private set; } = FormattingSettings.Empty;

        /// <summary>
        ///     Iterates over the argument list, dispatching each token to <see cref="ParseArgument"/> so that
        ///     recognized flags set their corresponding properties and unknown flags throw immediately.
        /// </summary>
        /// <param name="args">Command-line arguments. Must not be null.</param>
        public void ParseArguments(string[] args)
        {
            // Validate input
            ArgumentNullException.ThrowIfNull(args);

            int i = 0;
            while (i < args.Length)
            {
                var arg = args[i++];
                i = ParseArgument(arg, args, i);
            }
        }

        /// <summary>
        ///     Handles a single recognized argument token, updating the appropriate property and returning the
        ///     updated index so the caller can advance past any consumed value tokens.
        /// </summary>
        /// <param name="arg">Argument to parse</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>Updated index after consuming this argument and any associated value.</returns>
        private int ParseArgument(string arg, string[] args, int index)
        {
            switch (arg)
            {
                case "-v":
                case "--version":
                    Version = true;
                    return index;

                case "-?":
                case "-h":
                case "--help":
                    Help = true;
                    return index;

                case "--silent":
                    Silent = true;
                    return index;

                case "--validate":
                    Validate = true;
                    return index;

                case "--log":
                    LogFile = GetRequiredStringArgument(arg, args, index, "a filename argument");
                    return index + 1;

                case "--results":
                case "--result":
                    ResultsFile = GetRequiredStringArgument(arg, args, index, "a results filename argument");
                    return index + 1;

                case "-i":
                case "--input":
                    InputPatterns.Add(GetRequiredStringArgument(arg, args, index, "an input file pattern"));
                    return index + 1;

                case "-o":
                case "--output":
                    OutputFile = GetRequiredStringArgument(arg, args, index, "an output file path");
                    return index + 1;

                case "--config":
                    if (ConfigPath != null)
                    {
                        throw new ArgumentException("--config can only be specified once");
                    }

                    ConfigPath = GetRequiredStringArgument(arg, args, index, "a config file path");
                    return index + 1;

                case "--root":
                    RootDirectory = ParseRootArgument(arg, args, index);
                    return index + 1;

                case FileAccessOption:
                    FileAccessMode = GetRequiredStringArgument(arg, args, index, "a file-access mode");
                    return index + 1;

                case AllowRootOption:
                    AllowRoots.Add(GetRequiredStringArgument(arg, args, index, "a folder path"));
                    return index + 1;

                case AcceptReducedGuaranteesOption:
                    AcceptReducedGuarantees = true;
                    return index;

                default:
                    return ParseFormattingArgument(arg, args, index);
            }
        }

        /// <summary>
        ///     Parses the value of the --root option, which may be given once with a non-empty value.
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Index of the value</param>
        /// <returns>The root directory as written.</returns>
        /// <exception cref="ArgumentException">Thrown when --root is repeated, has no value, or has an empty value.</exception>
        private string ParseRootArgument(string arg, string[] args, int index)
        {
            if (RootDirectory != null)
            {
                throw new ArgumentException("--root can only be specified once");
            }

            var value = GetRequiredStringArgument(arg, args, index, "a directory path");
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("--root requires a non-empty directory path");
            }

            return value;
        }

        /// <summary>
        ///     Handles a formatting option, recording it in <see cref="Formatting"/> so that only options the
        ///     user actually gave take part in the precedence merge.
        /// </summary>
        /// <param name="arg">Argument to parse</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <returns>Updated index after consuming this argument and its value.</returns>
        /// <exception cref="ArgumentException">Thrown when the argument is unknown or its value is invalid.</exception>
        private int ParseFormattingArgument(string arg, string[] args, int index)
        {
            Formatting = arg switch
            {
                "--depth" => Formatting with
                {
                    HeadingDepth = GetRequiredIntArgument(arg, args, index, "a heading depth argument", 1, 6)
                },
                "-f" or "--format" => Formatting with
                {
                    Format = GetRequiredStringArgument(arg, args, index, "a format value (table or bullets)").ToLowerInvariant() switch
                    {
                        "table" => OutputFormat.Table,
                        "bullets" => OutputFormat.Bullets,
                        _ => throw new ArgumentException($"{arg} requires 'table' or 'bullets'")
                    }
                },
                "-s" or "--section" => Formatting with
                {
                    SectionHeading = GetRequiredStringArgument(arg, args, index, "a section heading")
                },
                "--term-header" => Formatting with
                {
                    TermHeader = GetRequiredStringArgument(arg, args, index, "a term header")
                },
                "--use-header" => Formatting with
                {
                    UseHeader = GetRequiredStringArgument(arg, args, index, "a use header")
                },
                "--where-header" => Formatting with
                {
                    WhereHeader = GetRequiredStringArgument(arg, args, index, "a where header")
                },
                "--kind" => Formatting with
                {
                    Kind = GetRequiredStringArgument(arg, args, index, "a kind value (terms or deprecated)").ToLowerInvariant() switch
                    {
                        "terms" => InputKind.Terms,
                        "deprecated" => InputKind.Deprecated,
                        _ => throw new ArgumentException($"{arg} requires 'terms' or 'deprecated'")
                    }
                },
                "--def-header" or "--definition-header" => Formatting with
                {
                    DefinitionHeader = GetRequiredStringArgument(arg, args, index, "a definition header")
                },
                "--sort" => Formatting with
                {
                    SortBy = GetRequiredStringArgument(arg, args, index, "a sort value (file or alpha)").ToLowerInvariant() switch
                    {
                        "file" => SortOrder.FileOrder,
                        "alpha" => SortOrder.Alphabetical,
                        _ => throw new ArgumentException($"{arg} requires 'file' or 'alpha'")
                    }
                },
                "--column-widths" => Formatting with
                {
                    ColumnWidths = ParseColumnWidths(GetRequiredStringArgument(arg, args, index, ColumnWidthsDescription))
                },
                // No parameter name: Program prints the message, which must not end in "(Parameter 'args')"
                _ => throw new ArgumentException($"Unsupported argument '{arg}'")
            };

            return index + 1;
        }

        /// <summary>
        ///     Parses a --column-widths value: 2 or 3 comma-separated positive integers.
        /// </summary>
        /// <remarks>
        ///     Items are trimmed and parsed with <see cref="NumberStyles.None"/>, which rejects signs, decimal
        ///     points and blanks, so zero, negative, non-integer and empty values (including a trailing comma)
        ///     are all rejected. The count is checked against the table shape later, once the effective kind
        ///     and format are known.
        /// </remarks>
        /// <param name="value">The option value.</param>
        /// <returns>The parsed widths.</returns>
        /// <exception cref="ArgumentException">Thrown when the value is not 2 or 3 positive integers.</exception>
        private static List<int> ParseColumnWidths(string value)
        {
            var items = value.Split(',');
            var widths = new List<int>();
            foreach (var item in items)
            {
                if (!int.TryParse(item.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var width) || width <= 0)
                {
                    throw new ArgumentException($"--column-widths requires {ColumnWidthsDescription}");
                }

                widths.Add(width);
            }

            if (widths.Count is < 2 or > 3)
            {
                throw new ArgumentException($"--column-widths requires {ColumnWidthsDescription}");
            }

            return widths;
        }

        /// <summary>
        ///     Gets a required string argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <returns>Argument value</returns>
        /// <exception cref="ArgumentException">
        ///     Thrown when the value is missing or is one of the tool's own option names.
        /// </exception>
        private static string GetRequiredStringArgument(string arg, string[] args, int index, string description)
        {
            // A missing value, or another option of the tool in its place, is a missing value
            if (index >= args.Length || KnownOptions.Contains(args[index]))
            {
                throw new ArgumentException($"{arg} requires {description}");
            }

            return args[index];
        }

        /// <summary>
        ///     Gets a required integer argument value
        /// </summary>
        /// <param name="arg">Argument name</param>
        /// <param name="args">All arguments</param>
        /// <param name="index">Current index</param>
        /// <param name="description">Description of what's required</param>
        /// <param name="min">Minimum valid value (inclusive)</param>
        /// <param name="max">Maximum valid value (inclusive)</param>
        /// <returns>Argument value as an integer in [min, max]</returns>
        private static int GetRequiredIntArgument(string arg, string[] args, int index, string description, int min = 1, int max = int.MaxValue)
        {
            var value = GetRequiredStringArgument(arg, args, index, description);
            if (!int.TryParse(value, out var result) || result < min || result > max)
            {
                throw new ArgumentException($"{arg} requires an integer between {min} and {max} for {description}");
            }

            return result;
        }
    }

    /// <summary>
    ///     Writes a line of output to the console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The message to write.</param>
    /// <remarks>
    ///     Output is written to stdout. When <see cref="Silent"/> is <c>true</c>, stdout output is
    ///     suppressed, but the message is still written to the log file when one is open.
    /// </remarks>
    public void WriteLine(string message)
    {
        // Write to console unless silent mode is enabled
        if (!Silent)
        {
            Console.WriteLine(message);
        }

        // Write to log file if logging is enabled
        _logWriter?.WriteLine(message);
    }

    /// <summary>
    ///     Writes an error message to the error console and log file (if logging is enabled).
    /// </summary>
    /// <param name="message">The error message to write.</param>
    /// <remarks>
    ///     <c>_hasErrors</c> is set to <c>true</c> unconditionally, so <see cref="ExitCode"/> will
    ///     return 1 regardless of whether <see cref="Silent"/> suppresses the console output.
    ///     Stderr output is suppressed when <see cref="Silent"/> is <c>true</c>, but the message
    ///     is still written to the log file when one is open.
    /// </remarks>
    public void WriteError(string message)
    {
        // Mark that we have encountered errors
        _hasErrors = true;

        // Write to error console unless silent mode is enabled
        if (!Silent)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine(message);
            Console.ForegroundColor = previousColor;
        }

        // Write to log file if logging is enabled
        _logWriter?.WriteLine(message);
    }

    /// <summary>
    ///     Writes a warning to the error console and log file (if logging is enabled); the exit code keeps reflecting
    ///     errors only.
    /// </summary>
    /// <param name="message">The warning to write, including its <c>Warning:</c> prefix.</param>
    /// <remarks>
    ///     A warning tells the user about something that worked but deserves attention (for example file access that
    ///     ran with reduced guarantees), so <see cref="ExitCode"/> keeps reflecting only the errors recorded by
    ///     <see cref="WriteError"/>. It goes to stderr in yellow, so stdout carries only Markdown. Stderr output is
    ///     suppressed when <see cref="Silent"/> is <c>true</c>, but the warning is still written to the log file when
    ///     one is open.
    /// </remarks>
    public void WriteWarning(string message)
    {
        // Write to error console unless silent mode is enabled
        if (!Silent)
        {
            var previousColor = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Error.WriteLine(message);
            Console.ForegroundColor = previousColor;
        }

        // Write to log file if logging is enabled
        _logWriter?.WriteLine(message);
    }

    /// <summary>
    ///     Disposes resources used by the Context.
    /// </summary>
    public void Dispose()
    {
        // Close and dispose the log file writer if it exists
        _logWriter?.Dispose();
        _logWriter = null;
    }
}
