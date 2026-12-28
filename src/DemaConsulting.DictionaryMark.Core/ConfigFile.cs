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

using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Utilities;
using SharpYaml;
using SharpYaml.Model;
using Path = System.IO.Path;

namespace DemaConsulting.DictionaryMark;

/// <summary>
///     A validated YAML configuration file: formatting defaults, an optional root directory, and
///     optional table jobs.
/// </summary>
/// <remarks>
///     This is the only code that knows the configuration file schema. Loading is fail-fast: the
///     first problem stops loading with an <see cref="InvalidOperationException"/> whose message
///     starts with <c>Config file '{full path}': </c> and, for problems inside a job,
///     <c>table job {n}: </c>, and names the offending key. Input and output strings are kept as
///     written, because they are resolved when the job runs so that a failure in one job does not
///     stop the others. Instances are immutable and therefore thread-safe. Turn the tables into jobs with
///     <see cref="TableJob.FromConfigFile"/>. Messages name the <c>dictionarymark</c> command-line options where
///     they apply.
/// </remarks>
public sealed class ConfigFile
{
    /// <summary>Description of the root key used in path-resolution error messages.</summary>
    private const string RootKeyDescription = "root key";

    /// <summary>
    ///     Tail of the message for a path key that uses a <c>${VAR}</c> reference while that is not allowed. It
    ///     never contains a variable name or value, so the same text is produced whether or not the variable is
    ///     defined.
    /// </summary>
    private const string EnvironmentReferenceRefusal =
        "must not contain environment variable references such as '${NAME}' while a restrictive file-access mode " +
        "is in effect (--file-access roots or no-symlinks, or --allow-root); write the path literally or run " +
        "with --file-access any";

    /// <summary>Command-line-only options that may not appear as configuration keys.</summary>
    private static readonly string[] CommandLineOnlyKeys = ["log", "results", "validate", "silent", "version", "help"];

    /// <summary>
    ///     One table job as written in the configuration file.
    /// </summary>
    /// <param name="Index">The 1-based position of the job in the <c>tables</c> sequence.</param>
    /// <param name="Inputs">The input patterns as written (at least one, each non-empty).</param>
    /// <param name="Output">The output path as written (non-empty).</param>
    /// <param name="Settings">The formatting keys given in the job.</param>
    /// <remarks>The record keeps a read-only copy of <paramref name="Inputs"/>, so it stays immutable.</remarks>
    public sealed record ConfigTable(int Index, IReadOnlyList<string> Inputs, string Output, FormattingSettings Settings)
    {
        /// <summary>The read-only copy of the input patterns.</summary>
        private readonly IReadOnlyList<string> _inputs = ReadOnlyCopy(Inputs);

        /// <summary>Gets the input patterns as written, as a read-only copy of the given patterns.</summary>
        public IReadOnlyList<string> Inputs
        {
            get => _inputs;
            init => _inputs = ReadOnlyCopy(value);
        }

        /// <summary>Copies the input patterns into a read-only list.</summary>
        /// <param name="inputs">The input patterns, or null.</param>
        /// <returns>A read-only copy of the patterns, or null when <paramref name="inputs"/> is null.</returns>
        private static IReadOnlyList<string> ReadOnlyCopy(IReadOnlyList<string> inputs) =>
            inputs == null ? null! : Array.AsReadOnly([.. inputs]);
    }

    /// <summary>Gets the full path of the configuration file.</summary>
    public string FilePath { get; }

    /// <summary>Gets the directory that contains the configuration file.</summary>
    public string BaseDirectory { get; }

    /// <summary>
    ///     Gets the full path of the top-level <c>root</c> key, resolved as text only, or null when the key
    ///     is absent. The folder is never probed, so it may not exist.
    /// </summary>
    public string? RootDirectory { get; }

    /// <summary>
    ///     Gets the top-level <c>root</c> key with <c>${VAR}</c> references expanded and rooted at the file's
    ///     directory, but not normalized, or null when the key is absent.
    /// </summary>
    /// <remarks>
    ///     Normalization can change what the text names (on Linux and macOS a leading <c>//</c> collapses to
    ///     <c>/</c>), so the file-access resolver's text rules are given the paths built on this text rather than on
    ///     <see cref="RootDirectory"/>.
    /// </remarks>
    public string? RootText { get; }

    /// <summary>Gets the top-level formatting defaults.</summary>
    public FormattingSettings Defaults { get; }

    /// <summary>Gets the table jobs in file order; empty when the file has no <c>tables</c> key.</summary>
    public IReadOnlyList<ConfigTable> Tables { get; }

    /// <summary>
    ///     Private constructor - use <see cref="Load"/> instead.
    /// </summary>
    /// <param name="filePath">The full path of the file.</param>
    /// <param name="root">The resolved root directory and its unnormalized text, or null.</param>
    /// <param name="defaults">The top-level formatting defaults.</param>
    /// <param name="tables">The table jobs.</param>
    private ConfigFile(
        string filePath,
        (string Directory, string Text)? root,
        FormattingSettings defaults,
        IReadOnlyList<ConfigTable> tables)
    {
        FilePath = filePath;
        BaseDirectory = Path.GetDirectoryName(filePath) ?? filePath;
        RootDirectory = root?.Directory;
        RootText = root?.Text;
        Defaults = defaults;
        Tables = Array.AsReadOnly([.. tables]);
    }

    /// <summary>
    ///     Loads and validates a configuration file.
    /// </summary>
    /// <remarks>
    ///     Reads the first YAML document of the file. Its root must be a mapping. Allowed top-level
    ///     keys are the formatting keys (<c>format</c>, <c>section</c>, <c>depth</c>, <c>sort</c>,
    ///     <c>term-header</c>, <c>def-header</c> or <c>definition-header</c>, <c>kind</c>,
    ///     <c>use-header</c>, <c>where-header</c>, <c>column-widths</c>), <c>root</c> and
    ///     <c>tables</c>. The <c>root</c> value is untrusted content whose only role is the base that relative
    ///     job paths are combined with: it is resolved as text relative to the file's directory, with
    ///     <c>${VAR}</c> expansion and <c>..</c> normalization, and is never probed, so a folder that does not
    ///     exist (or a network location) is left to the file-access resolver when the jobs run. When
    ///     <paramref name="allowEnvironmentVariables"/> is false (a restrictive file-access mode), a <c>${VAR}</c>
    ///     reference in <c>root</c>, a table <c>input</c> or a table <c>output</c> is refused before anything is
    ///     expanded: the file's content is untrusted, and expanding it would let a configuration read the process
    ///     environment. Reads the configuration file itself; stateless and thread-safe.
    /// </remarks>
    /// <param name="path">Path of the configuration file; normally already a full path. Must not be null.</param>
    /// <param name="allowEnvironmentVariables">
    ///     True (the default) when <c>${VAR}</c> references in the file's paths may be expanded; false to refuse
    ///     them. The <c>dictionarymark</c> tool passes false unless its file access is <see cref="Files.FileAccessOptions.Any"/>.
    /// </param>
    /// <returns>The validated configuration.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the path is malformed, the file is missing or unreadable, is not valid YAML, is empty, does not have a
    ///     mapping root, or contains an unknown, disallowed, missing or invalid key (including a malformed root, one with
    ///     an undefined variable or one with wildcard characters), or when <paramref name="allowEnvironmentVariables"/>
    ///     is false and a path key contains a <c>${VAR}</c> reference; the message names the file, the key, and the
    ///     job when the problem is inside one.
    /// </exception>
    public static ConfigFile Load(string path, bool allowEnvironmentVariables = true)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);

        // Read and parse the file into its root mapping (a malformed path is reported with the file's context)
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex) when (PathResolver.IsInvalidPathException(ex))
        {
            throw new InvalidOperationException($"Config file '{path}': invalid path: {ex.Message}", ex);
        }

        var prefix = $"Config file '{fullPath}': ";
        var root = ReadRootMapping(fullPath, prefix);

        // Interpret each top-level key
        var defaults = FormattingSettings.Empty;
        IReadOnlyList<ConfigTable> tables = [];
        string? rawRoot = null;
        foreach (var (keyNode, value) in YamlDictionaryLoader.EntriesOf(root))
        {
            var key = ReadKey(keyNode, prefix);
            switch (key)
            {
                case "tables":
                    tables = ReadTables(value, prefix);
                    break;

                case "root":
                    rawRoot = ReadRequiredString(value, key, prefix);
                    break;

                case "input":
                case "output":
                    throw new InvalidOperationException($"{prefix}key '{key}' is only allowed inside a table job");

                default:
                    if (CommandLineOnlyKeys.Contains(key, StringComparer.Ordinal))
                    {
                        throw new InvalidOperationException(
                            $"{prefix}key '{key}' is a command-line option and is not allowed in a config file");
                    }

                    defaults = ApplyFormattingKey(defaults, key, value, prefix)
                        ?? throw new InvalidOperationException($"{prefix}unknown key '{key}'");
                    break;
            }
        }

        // Under a restrictive mode refuse ${VAR} in every path key before anything is expanded; checking first
        // matters because resolving the root would otherwise report an undefined variable, revealing whether it is set
        if (!allowEnvironmentVariables)
        {
            RejectEnvironmentReferences(rawRoot, tables, prefix);
        }

        // Resolve and validate the root directory relative to the configuration file
        (string Directory, string Text)? rootPaths = rawRoot != null ? ResolveRoot(rawRoot, fullPath, prefix) : null;

        return new ConfigFile(fullPath, rootPaths, defaults, tables);
    }

    /// <summary>
    ///     Refuses any <c>${VAR}</c> reference in the root and in the table input and output paths.
    /// </summary>
    /// <remarks>
    ///     Runs in file order (root, then each table's inputs, then its output) and stops at the first hit, like
    ///     every other validation here. The message names the file, the job and the key but never the variable
    ///     name, its value or whether it is defined, and does not echo the offending text.
    /// </remarks>
    /// <param name="rawRoot">The top-level <c>root</c> as written, or null.</param>
    /// <param name="tables">The table jobs.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <exception cref="InvalidOperationException">Thrown when a path key contains a <c>${VAR}</c> reference.</exception>
    private static void RejectEnvironmentReferences(string? rawRoot, IReadOnlyList<ConfigTable> tables, string prefix)
    {
        // The top-level root
        if (rawRoot != null && PathResolver.ContainsEnvironmentReference(rawRoot))
        {
            throw new InvalidOperationException($"{prefix}key 'root' {EnvironmentReferenceRefusal}");
        }

        // Each table's inputs, then its output
        foreach (var table in tables)
        {
            var jobPrefix = $"{prefix}table job {table.Index}: ";
            if (table.Inputs.Any(PathResolver.ContainsEnvironmentReference))
            {
                throw new InvalidOperationException($"{jobPrefix}key 'input' {EnvironmentReferenceRefusal}");
            }

            if (PathResolver.ContainsEnvironmentReference(table.Output))
            {
                throw new InvalidOperationException($"{jobPrefix}key 'output' {EnvironmentReferenceRefusal}");
            }
        }
    }

    /// <summary>
    ///     Reads the file and returns the root mapping of its one YAML document.
    /// </summary>
    /// <param name="fullPath">The full path of the file.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <returns>The root mapping node.</returns>
    /// <exception cref="InvalidOperationException">Thrown for read, parse, empty or non-mapping errors.</exception>
    private static YamlMapping ReadRootMapping(string fullPath, string prefix)
    {
        // Read the file, reporting a missing file separately from other read failures
        string content;
        try
        {
            content = File.ReadAllText(fullPath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new InvalidOperationException($"{prefix}file not found", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException || PathResolver.IsInvalidPathException(ex))
        {
            throw new InvalidOperationException($"{prefix}cannot be read: {ex.Message}", ex);
        }

        // Parse the YAML text
        YamlElement? root;
        try
        {
            root = YamlDictionaryLoader.LoadDocument(content);
        }
        catch (YamlException ex)
        {
            throw new InvalidOperationException($"{prefix}invalid YAML: {ex.Message}", ex);
        }

        // Require a non-empty document whose root is a mapping
        if (root is null || IsEmptyScalar(root))
        {
            throw new InvalidOperationException($"{prefix}file is empty");
        }

        return root as YamlMapping
            ?? throw new InvalidOperationException($"{prefix}root must be a YAML mapping, but found {YamlDictionaryLoader.NodeType(root)}");
    }

    /// <summary>
    ///     Reads the table jobs from the value of the <c>tables</c> key.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <returns>The table jobs in file order.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value or any job is invalid.</exception>
    private static List<ConfigTable> ReadTables(YamlElement value, string prefix)
    {
        if (value is not YamlSequence sequence || sequence.Count == 0)
        {
            throw new InvalidOperationException($"{prefix}key 'tables' must be a non-empty sequence of table jobs");
        }

        var tables = new List<ConfigTable>();
        for (var i = 0; i < sequence.Count; i++)
        {
            tables.Add(ReadTable(sequence[i], i + 1, prefix));
        }

        return tables;
    }

    /// <summary>
    ///     Reads one table job.
    /// </summary>
    /// <param name="node">The job node.</param>
    /// <param name="index">The 1-based job index.</param>
    /// <param name="filePrefix">The error-message prefix naming the file.</param>
    /// <returns>The table job.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the job is invalid.</exception>
    private static ConfigTable ReadTable(YamlElement node, int index, string filePrefix)
    {
        var prefix = $"{filePrefix}table job {index}: ";
        if (node is not YamlMapping mapping)
        {
            throw new InvalidOperationException($"{prefix}must be a mapping, but found {YamlDictionaryLoader.NodeType(node)}");
        }

        // Interpret each job key
        IReadOnlyList<string>? inputs = null;
        string? output = null;
        var settings = FormattingSettings.Empty;
        foreach (var (keyNode, value) in YamlDictionaryLoader.EntriesOf(mapping))
        {
            var key = ReadKey(keyNode, prefix);
            switch (key)
            {
                case "input":
                    inputs = ReadInputs(value, prefix);
                    break;

                case "output":
                    output = ReadRequiredString(value, key, prefix);
                    break;

                case "root":
                    throw new InvalidOperationException($"{prefix}key 'root' is only allowed at the top level");

                default:
                    settings = ApplyFormattingKey(settings, key, value, prefix)
                        ?? throw new InvalidOperationException($"{prefix}unknown key '{key}'");
                    break;
            }
        }

        // Require the input and output keys
        if (inputs == null)
        {
            throw new InvalidOperationException($"{prefix}missing required key 'input'");
        }

        if (output == null)
        {
            throw new InvalidOperationException($"{prefix}missing required key 'output'");
        }

        return new ConfigTable(index, inputs, output, settings);
    }

    /// <summary>
    ///     Reads the <c>input</c> value: a non-empty string or a non-empty sequence of non-empty strings.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix naming the file and job.</param>
    /// <returns>The input patterns.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value has the wrong shape.</exception>
    private static List<string> ReadInputs(YamlElement value, string prefix)
    {
        var error = $"{prefix}key 'input' must be a non-empty string or a non-empty sequence of non-empty strings";
        if (value is YamlValue scalar)
        {
            return IsBlankString(scalar) ? throw new InvalidOperationException(error) : [YamlDictionaryLoader.TextOf(scalar)];
        }

        if (value is not YamlSequence sequence || sequence.Count == 0)
        {
            throw new InvalidOperationException(error);
        }

        var inputs = new List<string>();
        foreach (var item in sequence)
        {
            if (item is not YamlValue itemScalar || IsBlankString(itemScalar))
            {
                throw new InvalidOperationException(error);
            }

            inputs.Add(YamlDictionaryLoader.TextOf(itemScalar));
        }

        return inputs;
    }

    /// <summary>
    ///     Applies one formatting key to a settings layer.
    /// </summary>
    /// <param name="settings">The layer to extend.</param>
    /// <param name="key">The key name.</param>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix naming the file and job.</param>
    /// <returns>The extended layer, or null when <paramref name="key"/> is not a formatting key.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is invalid for the key.</exception>
    private static FormattingSettings? ApplyFormattingKey(FormattingSettings settings, string key, YamlElement value, string prefix) =>
        key switch
        {
            "format" => settings with
            {
                Format = ReadChoice(value, key, prefix, ("table", OutputFormat.Table), ("bullets", OutputFormat.Bullets))
            },
            "section" => settings with { SectionHeading = ReadRequiredScalar(value, key, prefix) },
            "depth" => settings with { HeadingDepth = ReadDepth(value, prefix) },
            "sort" => settings with
            {
                SortBy = ReadChoice(value, key, prefix, ("file", SortOrder.FileOrder), ("alpha", SortOrder.Alphabetical))
            },
            "term-header" => settings with { TermHeader = ReadRequiredScalar(value, key, prefix) },
            "def-header" or "definition-header" => settings with
            {
                DefinitionHeader = settings.DefinitionHeader == null
                    ? ReadRequiredScalar(value, key, prefix)
                    : throw new InvalidOperationException(
                        $"{prefix}keys 'def-header' and 'definition-header' are aliases and cannot both be given")
            },
            "kind" => settings with
            {
                Kind = ReadChoice(value, key, prefix, ("terms", InputKind.Terms), ("deprecated", InputKind.Deprecated))
            },
            "use-header" => settings with { UseHeader = ReadRequiredScalar(value, key, prefix) },
            "where-header" => settings with { WhereHeader = ReadRequiredScalar(value, key, prefix) },
            "column-widths" => settings with { ColumnWidths = ReadColumnWidths(value, prefix) },
            _ => null
        };

    /// <summary>
    ///     Reads a case-insensitive choice value.
    /// </summary>
    /// <typeparam name="T">The value type of the choices.</typeparam>
    /// <param name="value">The value node.</param>
    /// <param name="key">The key name.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <param name="choices">The allowed names and their values.</param>
    /// <returns>The value of the matching choice.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value matches no choice.</exception>
    private static T ReadChoice<T>(YamlElement value, string key, string prefix, params (string Name, T Value)[] choices)
    {
        var text = value is YamlValue scalar ? YamlDictionaryLoader.TextOf(scalar) : null;
        foreach (var (name, choice) in choices)
        {
            if (string.Equals(text, name, StringComparison.OrdinalIgnoreCase))
            {
                return choice;
            }
        }

        var allowed = string.Join(" or ", choices.Select(c => $"'{c.Name}'"));
        throw new InvalidOperationException($"{prefix}key '{key}' must be {allowed}");
    }

    /// <summary>
    ///     Reads the <c>depth</c> value: an integer from 1 to 6, written as a plain decimal Core integer.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The heading depth.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is not an integer from 1 to 6.</exception>
    private static int ReadDepth(YamlElement value, string prefix)
    {
        if (YamlDictionaryLoader.TryReadInt(value, out var depth) && depth is >= 1 and <= 6)
        {
            return depth;
        }

        throw new InvalidOperationException($"{prefix}key 'depth' must be an integer between 1 and 6");
    }

    /// <summary>
    ///     Reads the <c>column-widths</c> value: a sequence of 2 or 3 positive integers, each a plain decimal Core
    ///     integer.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The column widths.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value has the wrong shape or values.</exception>
    private static List<int> ReadColumnWidths(YamlElement value, string prefix)
    {
        var error = $"{prefix}key 'column-widths' must be a sequence of 2 or 3 positive integers (e.g. [25, 75])";
        if (value is not YamlSequence sequence || sequence.Count is < 2 or > 3)
        {
            throw new InvalidOperationException(error);
        }

        var widths = new List<int>();
        foreach (var item in sequence)
        {
            if (!YamlDictionaryLoader.TryReadInt(item, out var width) || width <= 0)
            {
                throw new InvalidOperationException(error);
            }

            widths.Add(width);
        }

        return widths;
    }

    /// <summary>
    ///     Reads a scalar value that must be present (an explicitly quoted empty string is allowed).
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="key">The key name.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The scalar text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is missing or not a scalar.</exception>
    private static string ReadRequiredScalar(YamlElement value, string key, string prefix)
    {
        if (value is not YamlValue scalar || IsEmptyScalar(scalar))
        {
            throw new InvalidOperationException($"{prefix}key '{key}' must be a string value");
        }

        return YamlDictionaryLoader.TextOf(scalar);
    }

    /// <summary>
    ///     Reads a scalar value that must be a non-empty, non-whitespace string (and not a null of the Core schema).
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="key">The key name.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The scalar text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is missing, empty, null or not a scalar.</exception>
    private static string ReadRequiredString(YamlElement value, string key, string prefix)
    {
        if (value is not YamlValue scalar || IsBlankString(scalar))
        {
            throw new InvalidOperationException($"{prefix}key '{key}' must be a non-empty string");
        }

        return YamlDictionaryLoader.TextOf(scalar);
    }

    /// <summary>
    ///     Determines whether a scalar is not a usable string: a null of the Core schema (a plain <c>~</c>,
    ///     <c>null</c>, <c>Null</c> or <c>NULL</c>, or nothing), or text that is empty or only white space.
    /// </summary>
    /// <param name="scalar">The scalar node.</param>
    /// <returns>True when the scalar is a null or blank.</returns>
    private static bool IsBlankString(YamlValue scalar) =>
        YamlDictionaryLoader.IsCoreNull(scalar) || string.IsNullOrWhiteSpace(YamlDictionaryLoader.TextOf(scalar));

    /// <summary>
    ///     Reads a mapping key, which must be a scalar.
    /// </summary>
    /// <param name="keyNode">The key node.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The key text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the key is not a scalar.</exception>
    private static string ReadKey(YamlElement keyNode, string prefix) =>
        keyNode is YamlValue scalar
            ? YamlDictionaryLoader.TextOf(scalar)
            : throw new InvalidOperationException($"{prefix}contains a non-scalar key");

    /// <summary>
    ///     Resolves the <c>root</c> value relative to the configuration file's directory, as text only.
    /// </summary>
    /// <remarks>
    ///     The value is untrusted content, so it is never probed: it only decides where relative job paths
    ///     point, and the file-access resolver judges those paths when the jobs run. The unnormalized text is
    ///     returned as well, because the resolver's text rules must see the paths before normalization.
    /// </remarks>
    /// <param name="rawRoot">The root value as written.</param>
    /// <param name="fullPath">The full path of the configuration file.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <returns>
    ///     The full path of the root directory, which may not exist, and the expanded and rooted text before
    ///     normalization.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the root is malformed, contains wildcard characters or references an undefined
    ///     variable; the message starts with <paramref name="prefix"/>.
    /// </exception>
    private static (string Directory, string Text) ResolveRoot(string rawRoot, string fullPath, string prefix)
    {
        // PathResolver reports every root problem (undefined variable, wildcard, malformed or
        // overlong path) as InvalidOperationException; add the file's context
        try
        {
            var configDirectory = Path.GetDirectoryName(fullPath) ?? fullPath;
            var directory = PathResolver.ResolveDirectory(rawRoot, configDirectory, RootKeyDescription);
            return (directory, PathResolver.Combine(rawRoot, configDirectory, RootKeyDescription));
        }
        catch (InvalidOperationException ex)
        {
            throw new InvalidOperationException($"{prefix}{ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Determines whether a node is a null of the Core schema, written plain (for example <c>key:</c> or <c>~</c>).
    /// </summary>
    /// <param name="node">The node to test.</param>
    /// <returns>True when the node is an unquoted empty or null scalar.</returns>
    private static bool IsEmptyScalar(YamlElement node) =>
        node is YamlValue scalar && YamlDictionaryLoader.IsCoreNull(scalar);
}
