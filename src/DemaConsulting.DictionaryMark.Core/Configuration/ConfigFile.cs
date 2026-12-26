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
using System.Text;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Paths;
using DemaConsulting.FileScope;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace DemaConsulting.DictionaryMark.Configuration;

/// <summary>
///     A validated DictionaryMark YAML configuration file: formatting defaults, an optional root directory, and
///     optional table jobs.
/// </summary>
/// <remarks>
///     <para>
///         A configuration file describes several dictionary tables to generate in one run. Its top-level keys are
///         formatting defaults (<c>format</c>, <c>section</c>, <c>depth</c>, <c>sort</c>, <c>term-header</c>,
///         <c>def-header</c> or <c>definition-header</c>, <c>kind</c>, <c>use-header</c>, <c>where-header</c>,
///         <c>column-widths</c>), an optional <c>root</c> folder that relative job paths are taken from, and an
///         optional <c>tables</c> sequence whose items each have an <c>input</c> (a path or glob pattern, or a list of
///         them), an <c>output</c> path and any formatting keys of their own. For example:
///     </para>
///     <code>
///     format: table
///     sort: alpha
///     tables:
///       - input: glossary/*.yaml
///         output: docs/glossary.md
///       - input: retired.yaml
///         output: docs/retired.md
///         kind: deprecated
///     </code>
///     <para>
///         <c>Load</c> (two overloads) is the only way to get an instance. Loading is fail-fast: the first problem stops it
///         with an <see cref="InvalidOperationException"/> whose message starts with <c>Config file '{full path}': </c>
///         (and <c>table job {n}: </c> for a problem inside a table) and names the offending key. Input and output
///         strings are kept as written, because they are resolved only when a job runs, so a failure in one job does
///         not stop the others; <see cref="TableJob.FromConfigFile"/> turns the tables into runnable jobs.
///     </para>
///     <para>
///         <b>Scalar text.</b> A key whose value is text (<c>root</c>, <c>input</c>, <c>output</c>, <c>section</c>
///         and the header keys) accepts any YAML scalar and reads it as its text exactly as written, so a number or a
///         boolean is not rejected: <c>section: 2024</c> gives the heading <c>2024</c>, <c>output: 2024.md</c> the
///         path <c>2024.md</c>, and <c>term-header: true</c> the header <c>true</c>. Quote a value only when YAML
///         syntax requires it.
///     </para>
///     <para>
///         The content of a configuration file is treated as untrusted: the <c>root</c> key is resolved as text and
///         never probed, and the files the tables read and write are judged by the FileScope
///         <see cref="ScopeOptions"/> passed to <see cref="DictionaryGenerator.Generate"/>. The file itself is read
///         through a trusted scope by <see cref="Load(string, bool)"/> (for a path the user typed), or confined by
///         the caller's <see cref="ScopeOptions"/> with <see cref="Load(string, ScopeOptions, bool)"/> (for a file
///         whose location is not fully trusted).
///     </para>
///     <para>Instances are immutable and therefore thread-safe.</para>
/// </remarks>
public sealed class ConfigFile
{
    /// <summary>Description of the root key used in path-resolution error messages.</summary>
    private const string RootKeyDescription = "root key";

    /// <summary>
    ///     Tail of the message for a path key that uses a <c>${VAR}</c> reference while that is not allowed. It
    ///     never contains a variable name or value, so the same text is produced whether or not the variable is
    ///     defined. It names no caller option, because the caller decides why expansion is disabled.
    /// </summary>
    private const string EnvironmentReferenceRefusal =
        "must not contain environment variable references such as '${NAME}' while environment-variable expansion " +
        "is disabled for this configuration file; write the path literally";

    /// <summary>Command-line-only options that may not appear as configuration keys.</summary>
    private static readonly string[] CommandLineOnlyKeys = ["log", "results", "validate", "silent", "version", "help"];

    /// <summary>Gets the full path of the configuration file.</summary>
    public string FilePath { get; }

    /// <summary>
    ///     Gets the full path of the folder that contains the configuration file: the default base of relative table
    ///     paths. It is not trusted or allowed by itself: a caller that confines the jobs of this file names it among
    ///     its roots when it should be allowed.
    /// </summary>
    public string BaseDirectory { get; }

    /// <summary>
    ///     Gets the full path of the top-level <c>root</c> key, resolved as text only against
    ///     <see cref="BaseDirectory"/>, or null when the key is absent.
    /// </summary>
    /// <remarks>
    ///     When present, relative table inputs and outputs are taken from this folder instead of
    ///     <see cref="BaseDirectory"/>. The folder is never probed, so it may not exist.
    /// </remarks>
    public string? RootDirectory { get; }

    /// <summary>
    ///     Gets the top-level <c>root</c> key with <c>${VAR}</c> references expanded and rooted at the file's
    ///     directory, but not normalized, or null when the key is absent.
    /// </summary>
    /// <remarks>
    ///     Normalization can change what the text names (on Linux and macOS a leading <c>//</c> collapses to
    ///     <c>/</c>), so the never-list rules of the file-access checks are applied to paths built on this text rather
    ///     than on <see cref="RootDirectory"/>. Pass it as the <c>baseDirectoryText</c> of
    ///     <see cref="TableJob.Create"/> when building a job on the root yourself.
    /// </remarks>
    public string? RootText { get; }
    /// <summary>Gets the top-level formatting defaults; <see cref="FormattingSettings.Empty"/> when the file gives none.</summary>
    public FormattingSettings Defaults { get; }

    /// <summary>Gets the table jobs in file order; empty when the file has no <c>tables</c> key.</summary>
    public IReadOnlyList<ConfigTable> Tables { get; }

    /// <summary>
    ///     Gets a value indicating whether the configuration file itself was read with reduced guarantees.
    /// </summary>
    /// <remarks>
    ///     True only for <see cref="Load(string, ScopeOptions, bool)"/> with a contained
    ///     <see cref="ScopeOptions"/> that sets <see cref="ScopeOptions.AcceptReducedGuarantees"/>, when the scope had
    ///     no race safety or the file was on a file system that is not known to be local; a link changed there by
    ///     another computer or program while the file was read may have gone unnoticed, so the caller shows a warning.
    ///     Always false for <see cref="Load(string, bool)"/>, which reads through a trusted scope.
    /// </remarks>
    public bool ReducedGuarantees { get; }

    /// <summary>
    ///     Private constructor - use <see cref="Load(string, bool)"/> or <see cref="Load(string, ScopeOptions, bool)"/>
    ///     instead.
    /// </summary>
    /// <param name="filePath">The full path of the file.</param>
    /// <param name="root">The resolved root directory and its unnormalized text, or null.</param>
    /// <param name="defaults">The top-level formatting defaults.</param>
    /// <param name="tables">The table jobs.</param>
    /// <param name="reducedGuarantees">True when the file was read with reduced guarantees.</param>
    private ConfigFile(
        string filePath,
        (string Directory, string Text)? root,
        FormattingSettings defaults,
        IReadOnlyList<ConfigTable> tables,
        bool reducedGuarantees)
    {
        FilePath = filePath;
        BaseDirectory = Path.GetDirectoryName(filePath) ?? filePath;
        RootDirectory = root?.Directory;
        RootText = root?.Text;
        Defaults = defaults;
        Tables = [.. tables];
        ReducedGuarantees = reducedGuarantees;
    }

    /// <summary>
    ///     Loads and validates a configuration file.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Reads the first YAML document of the file. Its root must be a mapping of the keys listed on
    ///         <see cref="ConfigFile"/>; the command-line-only names <c>log</c>, <c>results</c>, <c>validate</c>,
    ///         <c>silent</c>, <c>version</c> and <c>help</c>, and <c>input</c>/<c>output</c> outside a table, are
    ///         refused. The <c>root</c> value is untrusted content whose only role is the base that relative job paths
    ///         are combined with: it is resolved as text relative to the file's folder, with <c>${VAR}</c> expansion and
    ///         <c>..</c> normalization, and is never probed, so a folder that does not exist (or a network location) is
    ///         left to the file-access checks when the jobs run.
    ///     </para>
    ///     <para>
    ///         Pass <paramref name="allowEnvironmentVariables"/> as <see langword="false"/> whenever the file may come
    ///         from someone you do not fully trust (typically whenever a contained FileScope link mode,
    ///         <see cref="LinkMode.Within"/> or <see cref="LinkMode.Block"/>, is used): a <c>${VAR}</c> reference in
    ///         <c>root</c>, a table
    ///         <c>input</c> or a table <c>output</c> is then refused before anything is expanded, because expanding it
    ///         would let the configuration read the process environment. The refusal message never names the variable
    ///         or reveals whether it is defined.
    ///     </para>
    ///     <para>
    ///         Side effects: reads the configuration file through a trusted FileScope scope, which accepts only a
    ///         regular file, and, only when expansion is allowed, the process environment. The outcome is the returned
    ///         <see cref="ConfigFile"/>, or an <see cref="InvalidOperationException"/>. Stateless and thread-safe.
    ///     </para>
    /// </remarks>
    /// <param name="path">
    ///     Path of the configuration file; a relative path is taken from the current directory. Must not be null.
    /// </param>
    /// <param name="allowEnvironmentVariables">
    ///     True (the default) when <c>${VAR}</c> references in the file's path keys may be expanded; false to refuse
    ///     them.
    /// </param>
    /// <returns>The validated configuration.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the path is malformed, the file is missing or unreadable, is not valid YAML, is empty, does not
    ///     have a mapping root, or contains an unknown, disallowed, missing or invalid key (including a malformed root,
    ///     one with an undefined variable or one with wildcard characters), or when
    ///     <paramref name="allowEnvironmentVariables"/> is false and a path key contains a <c>${VAR}</c> reference. The
    ///     message starts with <c>Config file '{full path}': </c> and names the key, and the table when the problem is
    ///     inside one; it is suitable to show to the user as is. YAML syntax errors are reported this way too (the
    ///     parser's exception is the inner exception).
    /// </exception>
    public static ConfigFile Load(string path, bool allowEnvironmentVariables = true)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);

        // Read the file through a trusted scope (a malformed path is reported with the file's context), then parse it
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex) when (PathResolver.IsInvalidPathException(ex))
        {
            throw new InvalidOperationException($"Config file '{path}': invalid path: {ex.Message}", ex);
        }

        var content = ReadTrusted(fullPath, $"Config file '{fullPath}': ");
        return FromContent(fullPath, content, allowEnvironmentVariables, reducedGuarantees: false);
    }

    /// <summary>
    ///     Loads and validates a configuration file, reading it through a FileScope scope built from the caller's
    ///     options.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Use this overload when the location of the configuration file is itself not fully trusted, for example a
    ///         file found inside a workspace or named by other untrusted content, so the file must lie inside the
    ///         allowed folders like the files its tables use; pass the same <see cref="ScopeOptions"/> to
    ///         <see cref="DictionaryGenerator.Generate"/>. A path that the person running the program typed (a
    ///         command-line option) is trusted, and <see cref="Load(string, bool)"/> reads it through a trusted scope,
    ///         as FileScope recommends for command-line paths.
    ///     </para>
    ///     <para>
    ///         The file is opened with <see cref="Scope.TryOpenRead"/> on a scope created from
    ///         <paramref name="fileAccess"/>, with <paramref name="path"/> as written, so a contained scope
    ///         (<see cref="LinkMode.Within"/> or <see cref="LinkMode.Block"/> with <see cref="ScopeOptions.Roots"/>)
    ///         judges the written path and the opened file: a file outside the roots, reached through a refused link,
    ///         hard-linked, or on a file system that is not known to be local is refused. With
    ///         <see cref="ScopeOptions.AcceptReducedGuarantees"/> such a file system is accepted, and
    ///         <see cref="ReducedGuarantees"/> reports it. The content is then validated exactly as by
    ///         <see cref="Load(string, bool)"/>.
    ///     </para>
    ///     <para>
    ///         <paramref name="allowEnvironmentVariables"/> has no default, so that a caller that confines the file
    ///         decides explicitly whether its <c>${VAR}</c> references may read the process environment; pass
    ///         <see langword="false"/> for a file you do not fully trust.
    ///     </para>
    ///     <para>
    ///         Side effects: reads the configuration file through the scope created from
    ///         <paramref name="fileAccess"/> (a contained scope holds handles to its roots until the method returns)
    ///         and, only when <paramref name="allowEnvironmentVariables"/> is true, the process environment. The
    ///         outcome is the returned <see cref="ConfigFile"/>, or an <see cref="InvalidOperationException"/>.
    ///         Stateless and thread-safe.
    ///     </para>
    /// </remarks>
    /// <param name="path">
    ///     Path of the configuration file; a relative path is taken from the <see cref="ScopeOptions.BaseDirectory"/>
    ///     of <paramref name="fileAccess"/>. Must not be null.
    /// </param>
    /// <param name="fileAccess">The FileScope options that decide whether the file may be read. Must not be null.</param>
    /// <param name="allowEnvironmentVariables">
    ///     True when <c>${VAR}</c> references in the file's path keys may be expanded; false to refuse them.
    /// </param>
    /// <returns>The validated configuration.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="path"/> or <paramref name="fileAccess"/> is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown for every problem that <see cref="Load(string, bool)"/> reports, with the same messages, and also when
    ///     the options cannot be applied (<c>Config file '{full path}': the file-access settings cannot be applied:
    ///     {reason}</c>, for example a root that does not exist) or when the scope refuses the file
    ///     (<c>Config file '{full path}': cannot be read: {reason}</c>, for example a file outside the allowed
    ///     folders). The FileScope exception, when there is one, is the inner exception.
    /// </exception>
    public static ConfigFile Load(string path, ScopeOptions fileAccess, bool allowEnvironmentVariables)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(fileAccess);

        // A relative path is taken from the base folder of the options, as FileScope resolves it
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path, fileAccess.BaseDirectory);
        }
        catch (Exception ex) when (PathResolver.IsInvalidPathException(ex))
        {
            throw new InvalidOperationException($"Config file '{path}': invalid path: {ex.Message}", ex);
        }

        // Read the file through the caller's scope, then parse it
        var (content, reducedGuarantees) = ReadConfined(path, fileAccess, $"Config file '{fullPath}': ");
        return FromContent(fullPath, content, allowEnvironmentVariables, reducedGuarantees);
    }

    /// <summary>
    ///     Parses and validates the content of a configuration file that has been read.
    /// </summary>
    /// <remarks>
    ///     The common second half of both <c>Load</c> overloads, so a file is validated the same way however it was
    ///     read; internal so that tests can give it content directly.
    /// </remarks>
    /// <param name="fullPath">The full path of the file.</param>
    /// <param name="content">The text of the file.</param>
    /// <param name="allowEnvironmentVariables">True when <c>${VAR}</c> references in path keys may be expanded.</param>
    /// <param name="reducedGuarantees">True when the file was read with reduced guarantees.</param>
    /// <returns>The validated configuration.</returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown for every content problem described on <see cref="Load(string, bool)"/>.
    /// </exception>
    internal static ConfigFile FromContent(string fullPath, string content, bool allowEnvironmentVariables, bool reducedGuarantees)
    {
        var prefix = $"Config file '{fullPath}': ";
        var root = ParseRootMapping(content, prefix);

        // Interpret each top-level key
        var defaults = FormattingSettings.Empty;
        IReadOnlyList<ConfigTable> tables = [];
        string? rawRoot = null;
        foreach (var (keyNode, value) in root.Children)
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

        return new ConfigFile(fullPath, rootPaths, defaults, tables, reducedGuarantees);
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
    ///     Reads the text of a configuration file through a trusted scope.
    /// </summary>
    /// <param name="fullPath">The full path of the file.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <returns>The text of the file.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the file is missing or cannot be read.</exception>
    private static string ReadTrusted(string fullPath, string prefix)
    {
        // Report a missing file separately from other read failures
        try
        {
            using var scope = Scope.Trusted(Path.GetDirectoryName(fullPath) ?? fullPath);
            return Decode(new MemoryStream(scope.ReadAllBytes(fullPath)));
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new InvalidOperationException($"{prefix}file not found", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException || PathResolver.IsInvalidPathException(ex))
        {
            throw new InvalidOperationException($"{prefix}cannot be read: {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Reads the text of a configuration file through a scope created from the caller's options.
    /// </summary>
    /// <remarks>
    ///     Only the <c>Try</c> form of FileScope is used, so a contained scope that accepts reduced guarantees reads
    ///     the file and reports it instead of refusing it.
    /// </remarks>
    /// <param name="path">The path as written, handed to the scope so that it judges the written text.</param>
    /// <param name="fileAccess">The caller's options.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <returns>The text of the file, and whether it was read with reduced guarantees.</returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the options cannot be applied, or when the file is missing, refused or cannot be read.
    /// </exception>
    private static (string Content, bool ReducedGuarantees) ReadConfined(string path, ScopeOptions fileAccess, string prefix)
    {
        // Create the scope; options that cannot be applied are a problem of the caller's settings
        Scope scope;
        try
        {
            scope = Scope.Create(fileAccess);
        }
        catch (Exception ex) when (ex is PathException or PathAccessException or IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException($"{prefix}the file-access settings cannot be applied: {ex.Message}", ex);
        }

        // Open the file as written, so the scope judges the written path and the opened handle, then read it whole
        using (scope)
        {
            try
            {
                if (!scope.TryOpenRead(path, out var file, out var decision))
                {
                    throw new InvalidOperationException(
                        decision.Fault == PathFault.NotFound ? $"{prefix}file not found" : $"{prefix}cannot be read: {decision.Message}");
                }

                using (file)
                {
                    return (Decode(file.Stream), !scope.HasRaceSafety || decision.ReducedGuarantees || file.ReducedGuarantees);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PathException)
            {
                throw new InvalidOperationException($"{prefix}cannot be read: {ex.Message}", ex);
            }
        }
    }

    /// <summary>
    ///     Decodes the bytes of a configuration file as UTF-8, unless a byte order mark names another encoding.
    /// </summary>
    /// <param name="stream">The content; it is read to its end.</param>
    /// <returns>The text.</returns>
    private static string Decode(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    /// <summary>
    ///     Parses the text of a configuration file and returns the root mapping of its first YAML document.
    /// </summary>
    /// <param name="content">The text of the file.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <returns>The root mapping node.</returns>
    /// <exception cref="InvalidOperationException">Thrown for parse, empty or non-mapping errors.</exception>
    private static YamlMappingNode ParseRootMapping(string content, string prefix)
    {
        // Parse the YAML text
        var yaml = new YamlStream();
        try
        {
            using var reader = new StringReader(content);
            yaml.Load(reader);
        }
        catch (YamlException ex)
        {
            throw new InvalidOperationException($"{prefix}invalid YAML: {ex.Message}", ex);
        }

        // Require a non-empty document whose root is a mapping
        if (yaml.Documents.Count == 0 || IsEmptyScalar(yaml.Documents[0].RootNode))
        {
            throw new InvalidOperationException($"{prefix}file is empty");
        }

        var root = yaml.Documents[0].RootNode;
        return root as YamlMappingNode
            ?? throw new InvalidOperationException($"{prefix}root must be a YAML mapping, but found {root.NodeType}");
    }

    /// <summary>
    ///     Reads the table jobs from the value of the <c>tables</c> key.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix naming the file.</param>
    /// <returns>The table jobs in file order.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value or any job is invalid.</exception>
    private static List<ConfigTable> ReadTables(YamlNode value, string prefix)
    {
        if (value is not YamlSequenceNode sequence || sequence.Children.Count == 0)
        {
            throw new InvalidOperationException($"{prefix}key 'tables' must be a non-empty sequence of table jobs");
        }

        var tables = new List<ConfigTable>();
        for (var i = 0; i < sequence.Children.Count; i++)
        {
            tables.Add(ReadTable(sequence.Children[i], i + 1, prefix));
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
    private static ConfigTable ReadTable(YamlNode node, int index, string filePrefix)
    {
        var prefix = $"{filePrefix}table job {index}: ";
        if (node is not YamlMappingNode mapping)
        {
            throw new InvalidOperationException($"{prefix}must be a mapping, but found {node.NodeType}");
        }

        // Interpret each job key
        IReadOnlyList<string>? inputs = null;
        string? output = null;
        var settings = FormattingSettings.Empty;
        foreach (var (keyNode, value) in mapping.Children)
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
    /// <remarks>
    ///     Any scalar counts as a string and is read as its text exactly as written, so a number or boolean pattern
    ///     (for example <c>2024</c>) is accepted; only a blank scalar, a non-scalar item or an empty sequence is
    ///     rejected.
    /// </remarks>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix naming the file and job.</param>
    /// <returns>The input patterns.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value has the wrong shape.</exception>
    private static List<string> ReadInputs(YamlNode value, string prefix)
    {
        var error = $"{prefix}key 'input' must be a non-empty string or a non-empty sequence of non-empty strings";
        if (value is YamlScalarNode scalar)
        {
            return string.IsNullOrWhiteSpace(scalar.Value) ? throw new InvalidOperationException(error) : [scalar.Value];
        }

        if (value is not YamlSequenceNode sequence || sequence.Children.Count == 0)
        {
            throw new InvalidOperationException(error);
        }

        var inputs = new List<string>();
        foreach (var item in sequence.Children)
        {
            if (item is not YamlScalarNode itemScalar || string.IsNullOrWhiteSpace(itemScalar.Value))
            {
                throw new InvalidOperationException(error);
            }

            inputs.Add(itemScalar.Value);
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
    private static FormattingSettings? ApplyFormattingKey(FormattingSettings settings, string key, YamlNode value, string prefix) =>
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
    private static T ReadChoice<T>(YamlNode value, string key, string prefix, params (string Name, T Value)[] choices)
    {
        var text = value is YamlScalarNode scalar ? scalar.Value : null;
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
    ///     Reads the <c>depth</c> value: an integer from 1 to 6.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The heading depth.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is not an integer from 1 to 6.</exception>
    private static int ReadDepth(YamlNode value, string prefix)
    {
        if (value is YamlScalarNode scalar &&
            int.TryParse(scalar.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var depth) &&
            depth is >= 1 and <= 6)
        {
            return depth;
        }

        throw new InvalidOperationException($"{prefix}key 'depth' must be an integer between 1 and 6");
    }

    /// <summary>
    ///     Reads the <c>column-widths</c> value: a sequence of 2 or 3 positive integers.
    /// </summary>
    /// <param name="value">The value node.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The column widths.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value has the wrong shape or values.</exception>
    private static List<int> ReadColumnWidths(YamlNode value, string prefix)
    {
        var error = $"{prefix}key 'column-widths' must be a sequence of 2 or 3 positive integers (e.g. [25, 75])";
        if (value is not YamlSequenceNode sequence || sequence.Children.Count is < 2 or > 3)
        {
            throw new InvalidOperationException(error);
        }

        var widths = new List<int>();
        foreach (var item in sequence.Children)
        {
            if (item is not YamlScalarNode scalar ||
                !int.TryParse(scalar.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var width) ||
                width <= 0)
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
    /// <remarks>
    ///     Any YAML scalar is accepted and read as its text exactly as written: a number or boolean such as
    ///     <c>2024</c> or <c>true</c> is not rejected. Only a missing value (a plain empty, <c>~</c> or <c>null</c>
    ///     scalar) or a mapping or sequence is an error.
    /// </remarks>
    /// <param name="value">The value node.</param>
    /// <param name="key">The key name.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The scalar text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is missing or not a scalar.</exception>
    private static string ReadRequiredScalar(YamlNode value, string key, string prefix)
    {
        if (value is not YamlScalarNode scalar || scalar.Value == null || IsEmptyScalar(scalar))
        {
            throw new InvalidOperationException($"{prefix}key '{key}' must be a string value");
        }

        return scalar.Value;
    }

    /// <summary>
    ///     Reads a scalar value that must be a non-empty, non-whitespace string.
    /// </summary>
    /// <remarks>
    ///     Any YAML scalar is accepted and read as its text exactly as written: a number or boolean such as
    ///     <c>2024</c> or <c>true</c> is not rejected. Only a blank scalar or a mapping or sequence is an error.
    /// </remarks>
    /// <param name="value">The value node.</param>
    /// <param name="key">The key name.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The scalar text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the value is missing, empty or not a scalar.</exception>
    private static string ReadRequiredString(YamlNode value, string key, string prefix)
    {
        if (value is not YamlScalarNode scalar || string.IsNullOrWhiteSpace(scalar.Value))
        {
            throw new InvalidOperationException($"{prefix}key '{key}' must be a non-empty string");
        }

        return scalar.Value;
    }

    /// <summary>
    ///     Reads a mapping key, which must be a scalar.
    /// </summary>
    /// <param name="keyNode">The key node.</param>
    /// <param name="prefix">The error-message prefix.</param>
    /// <returns>The key text.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the key is not a scalar.</exception>
    private static string ReadKey(YamlNode keyNode, string prefix) =>
        keyNode is YamlScalarNode { Value: not null } scalar
            ? scalar.Value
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
    ///     Determines whether a node is a plain scalar with no value (for example <c>key:</c> or <c>~</c>).
    /// </summary>
    /// <param name="node">The node to test.</param>
    /// <returns>True when the node is an unquoted empty or null scalar.</returns>
    private static bool IsEmptyScalar(YamlNode node) =>
        node is YamlScalarNode { Style: ScalarStyle.Plain } scalar &&
        (string.IsNullOrEmpty(scalar.Value) || scalar.Value == "~" || scalar.Value == "null");
}
