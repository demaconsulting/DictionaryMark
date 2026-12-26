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

namespace DemaConsulting.DictionaryMark.Configuration;

/// <summary>
///     One fully resolved unit of generation work: which dictionary files to read, where to write, and how to format
///     the Markdown.
/// </summary>
/// <remarks>
///     <para>
///         A job is the input of <see cref="DictionaryGenerator"/>. Create one with <see cref="ForInputs"/> (a trusted
///         job built from your own paths), with <see cref="FromConfigFile"/> (one job per table of a
///         <see cref="ConfigFile"/>), or with <see cref="Create"/> for full control. This class is the single place
///         where the formatting precedence is applied (the layers given, highest first, then the built-in defaults)
///         and where the column widths are checked against the effective table shape, so every job is validated
///         the same way regardless of where it came from.
///     </para>
///     <para>
///         <b>Trust model.</b> A job either trusts its paths or has them judged by the
///         <see cref="Files.FileAccessPolicy"/> passed to the generator. A configuration-table job (one with an
///         <see cref="Index"/>) has every input and output judged, because it comes from file content that may be
///         untrusted. A job without an index is trusted, except that, when it was created with
///         <c>baseIsConfigRoot</c>, its relative paths are judged: they are relocated by a configuration file's
///         <c>root</c> key and so are controlled by that file. See <see cref="IsJudged"/>.
///     </para>
///     <para>
///         Paths are kept as written; <c>${NAME}</c> environment-variable references in them are expanded only when
///         the job runs (see <see cref="Paths.PathResolver.ExpandEnvironmentVariables"/>), and relative paths are
///         taken from <see cref="BaseDirectory"/>. Instances are immutable and therefore thread-safe.
///     </para>
/// </remarks>
public sealed class TableJob
{
    /// <summary>Term column header used for deprecated tables when no layer gives one.</summary>
    private const string DeprecatedTermHeader = "Not used";

    /// <summary>
    ///     Gets the 1-based position of the job in the configuration file, or null for a job that did not come from a
    ///     configuration table. A non-null index makes every path of the job judged by the file-access policy.
    /// </summary>
    public int? Index { get; }

    /// <summary>
    ///     Gets the input file paths and glob patterns (for example <c>glossary/*.yaml</c>), exactly as written; never
    ///     empty.
    /// </summary>
    /// <remarks>
    ///     The list is the job's own read-only copy: it cannot be changed through this property (writing through a
    ///     cast to <see cref="IList{T}"/> throws <see cref="NotSupportedException"/>), and changing the list given
    ///     to <see cref="Create"/> afterwards does not change the job.
    /// </remarks>
    public IReadOnlyList<string> InputPatterns { get; }

    /// <summary>
    ///     Gets the output file path as written, or null when the Markdown is only returned to the caller (in
    ///     <see cref="JobResult.Markdown"/>) and no file is written.
    /// </summary>
    public string? OutputFile { get; }

    /// <summary>
    ///     Gets the folder that relative input patterns and the relative output path are taken from (for example a root
    ///     folder, the configuration file's folder, or a folder the caller chose), as given: normally a full path; a
    ///     relative one is taken from the current directory when the job runs.
    /// </summary>
    public string BaseDirectory { get; }

    /// <summary>
    ///     Gets the base directory as text before normalization: <c>${VAR}</c> references expanded and rooted, but
    ///     <c>.</c>, <c>..</c> and repeated separators kept. Equal to <see cref="BaseDirectory"/> unless the base
    ///     is a configuration file's <c>root</c> key.
    /// </summary>
    /// <remarks>
    ///     Normalization can change what a path names (on Linux and macOS a leading <c>//</c> collapses to
    ///     <c>/</c>), so the never-list rules of the file-access checks are applied to a job's paths rooted at this
    ///     text, and the normalized <see cref="BaseDirectory"/> is used only afterwards.
    /// </remarks>
    public string BaseDirectoryText { get; }

    /// <summary>
    ///     Gets the full path of the trusted folder that the file-access checks of this job start from (normally the
    ///     folder of the configuration file the job came from), or null when the job was not tied to a configuration
    ///     file; the generator then uses <see cref="BaseDirectory"/>.
    /// </summary>
    /// <remarks>
    ///     This folder never comes from the content of a configuration file (unlike its <c>root</c> key), so policies
    ///     such as <see cref="Files.FileAccessPolicy.NoSymlinks"/> can trust it and everything above it.
    /// </remarks>
    public string? ConfigDirectory { get; }

    /// <summary>
    ///     Gets the label that prefixes the error messages of this job (<c>table job {n} ('{output}')</c>), or null for
    ///     a job without an <see cref="Index"/>, whose messages have no prefix.
    /// </summary>
    public string? Label { get; }

    /// <summary>
    ///     Gets the effective Markdown formatting options of this job: the merged layers with the built-in defaults
    ///     filled in.
    /// </summary>
    public MarkdownOptions Options { get; }

    /// <summary>
    ///     Gets a value indicating whether the base directory is a configuration file's <c>root</c> key, so a relative
    ///     path this job names is moved by that key and is therefore judged by the file-access policy.
    /// </summary>
    /// <remarks>
    ///     Set by the <c>baseIsConfigRoot</c> argument of <see cref="Create"/>. It matters only for a job without an
    ///     <see cref="Index"/>; a configuration-table job is always judged through its index.
    /// </remarks>
    public bool RelativePathsJudged { get; }

    /// <summary>
    ///     Gets a value indicating whether the file-access policy judges at least one path of this job.
    /// </summary>
    /// <remarks>
    ///     True for a configuration-table job and for a job whose relative paths a configuration <c>root</c> key moves
    ///     (<see cref="RelativePathsJudged"/>); false for every other job, whose paths are all trusted and read or
    ///     written directly.
    /// </remarks>
    public bool HasJudgedPaths => Index != null || RelativePathsJudged;

    /// <summary>
    ///     Private constructor - use <see cref="Create"/> instead.
    /// </summary>
    /// <param name="index">The 1-based job index, or null for a job without one.</param>
    /// <param name="inputPatterns">The input patterns.</param>
    /// <param name="outputFile">The output path, or null for none.</param>
    /// <param name="baseDirectory">The base directory for relative paths.</param>
    /// <param name="baseDirectoryText">The base directory as text before normalization.</param>
    /// <param name="configDirectory">The trusted folder of the configuration file, or null.</param>
    /// <param name="label">The error-message label, or null.</param>
    /// <param name="options">The effective formatting options.</param>
    /// <param name="relativePathsJudged">Whether relative paths are untrusted because the base is the config root key.</param>
    private TableJob(
        int? index,
        IReadOnlyList<string> inputPatterns,
        string? outputFile,
        string baseDirectory,
        string baseDirectoryText,
        string? configDirectory,
        string? label,
        MarkdownOptions options,
        bool relativePathsJudged)
    {
        Index = index;
        InputPatterns = inputPatterns;
        OutputFile = outputFile;
        BaseDirectory = baseDirectory;
        BaseDirectoryText = baseDirectoryText;
        ConfigDirectory = configDirectory;
        Label = label;
        Options = options;
        RelativePathsJudged = relativePathsJudged;
    }

    /// <summary>
    ///     Tells whether the file-access policy judges a path this job names.
    /// </summary>
    /// <remarks>
    ///     A configuration-table job judges every path. A job whose base directory is a configuration file's
    ///     <c>root</c> key judges only a path that key moves: a rooted path ignores the base directory, so only a path
    ///     that is not rooted after expansion is relocated and untrusted. Every other job judges nothing. Pure and
    ///     thread-safe.
    /// </remarks>
    /// <param name="expandedPath">
    ///     An input pattern or output path after <c>${VAR}</c> expansion and before it is rooted at the base
    ///     directory. Must not be null.
    /// </param>
    /// <returns>True when the path is judged by the file-access policy; false when it is trusted.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="expandedPath"/> is null.</exception>
    public bool IsJudged(string expandedPath)
    {
        ArgumentNullException.ThrowIfNull(expandedPath);
        return Index != null || (RelativePathsJudged && !Path.IsPathRooted(expandedPath));
    }

    /// <summary>
    ///     Creates a trusted job that reads the given dictionary files and formats them with the given settings.
    /// </summary>
    /// <remarks>
    ///     The simplest way to build a job from paths your own code chose: the job has no index and no label, and the
    ///     file-access policy never judges its paths. Equivalent to
    ///     <c>Create(null, inputPatterns, outputFile, baseDirectory, [settings])</c>. Pure; touches no file.
    /// </remarks>
    /// <param name="inputPatterns">
    ///     The dictionary files to read: paths or glob patterns (wildcards <c>*</c> and <c>**</c>; a pattern that
    ///     contains <c>?</c> is handled as a pattern, but <c>?</c> matches only a literal <c>?</c>), absolute or
    ///     relative to <paramref name="baseDirectory"/>, optionally with <c>${NAME}</c> environment-variable
    ///     references. Must not be null or empty, and must not contain null. The list is copied. Every pattern must
    ///     match at least one file when the job runs.
    /// </param>
    /// <param name="baseDirectory">
    ///     The folder relative paths are taken from, normally a full path (a relative one is taken from the current
    ///     directory when the job runs). Must not be null.
    /// </param>
    /// <param name="settings">The formatting settings, or null for the built-in defaults (a bullet list).</param>
    /// <param name="outputFile">
    ///     The Markdown file to write, or null to only return the Markdown in <see cref="JobResult.Markdown"/>.
    /// </param>
    /// <returns>The validated job.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="inputPatterns"/> or <paramref name="baseDirectory"/> is null.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="inputPatterns"/> is empty or contains null, or the table column widths do not
    ///     match the effective table shape (2 for approved terms, 3 for deprecated terms) or hold a value of zero or
    ///     less.
    /// </exception>
    public static TableJob ForInputs(
        IReadOnlyList<string> inputPatterns,
        string baseDirectory,
        FormattingSettings? settings = null,
        string? outputFile = null) =>
        Create(null, inputPatterns, outputFile, baseDirectory, [settings]);

    /// <summary>
    ///     Creates one job per table of a configuration file.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Each table becomes a job with its <see cref="ConfigTable.Index"/>, so every path of the job is judged by
    ///         the file-access policy. Its formatting layers are, in precedence order, <paramref name="overrides"/>,
    ///         the table's own keys and the file's defaults. Its base directory is <paramref name="rootDirectory"/>
    ///         when given, else the file's <c>root</c> key, else the file's folder; its
    ///         <see cref="ConfigDirectory"/> is the file's folder.
    ///     </para>
    ///     <para>
    ///         A file without tables gives an empty list: its defaults and <c>root</c> key can still be applied to
    ///         jobs you build with <see cref="Create"/>. Pure; touches no file.
    ///     </para>
    /// </remarks>
    /// <param name="config">The loaded configuration file. Must not be null.</param>
    /// <param name="overrides">
    ///     Formatting settings that win over the file's keys (for example from a command line), or null for none.
    /// </param>
    /// <param name="rootDirectory">
    ///     A trusted folder that replaces the file's <c>root</c> key and folder as the base of relative table paths,
    ///     used literally (no expansion, no normalization), or null to use the file's own base.
    /// </param>
    /// <returns>The jobs in table order; empty when the file defines no tables.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="config"/> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when a table's column widths do not match its effective table shape or hold a value of zero or less;
    ///     the message starts with <c>Config file '{path}': table job {n} ('{output}'): </c>.
    /// </exception>
    public static IReadOnlyList<TableJob> FromConfigFile(
        ConfigFile config,
        FormattingSettings? overrides = null,
        string? rootDirectory = null)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(config);

        // A trusted root replaces the file's root key; otherwise the root key (as resolved and as text) or the file's
        // folder is the base of every relative table path
        var baseDirectory = rootDirectory ?? config.RootDirectory ?? config.BaseDirectory;
        var baseDirectoryText = rootDirectory ?? config.RootText ?? config.BaseDirectory;

        // One judged job per table, naming the file in any validation error
        var jobs = new List<TableJob>();
        foreach (var table in config.Tables)
        {
            try
            {
                jobs.Add(Create(
                    table.Index,
                    table.Inputs,
                    table.Output,
                    baseDirectory,
                    [overrides, table.Settings, config.Defaults],
                    baseDirectoryText,
                    configDirectory: config.BaseDirectory));
            }
            catch (ArgumentException ex)
            {
                throw new ArgumentException($"Config file '{config.FilePath}': {ex.Message}", ex);
            }
        }

        return jobs;
    }

    /// <summary>
    ///     Creates a job by merging formatting layers and validating the result.
    /// </summary>
    /// <remarks>
    ///     The layers are merged in the order given, so the first non-null layer value wins. Built-in
    ///     defaults fill any member that no layer specifies: bullets, no section heading, depth 1,
    ///     file order, terms, <c>Term</c> (or <c>Not used</c> when the effective kind is deprecated),
    ///     <c>Definition</c>, <c>Use instead</c>, <c>Where it was used</c> and no column widths. When
    ///     the effective format is table, the column-width count must match the table shape (2 for
    ///     terms, 3 for deprecated) and every width must be positive. When the effective format is
    ///     bullets, the widths are ignored.
    ///     Pure; touches no file.
    /// </remarks>
    /// <param name="index">
    ///     The 1-based position of the job in a configuration file (1 or greater), or null for a job that did not come
    ///     from one. A non-null index gives the job the label <c>table job {index} ('{output}')</c> and makes every
    ///     path of the job judged by the file-access policy.
    /// </param>
    /// <param name="inputPatterns">
    ///     The dictionary files to read: paths or glob patterns, as for <see cref="ForInputs"/>. Must not be null or
    ///     empty, and must not contain null. The list is copied.
    /// </param>
    /// <param name="outputFile">The output path as written, or null to only return the Markdown.</param>
    /// <param name="baseDirectory">The base directory for relative inputs and output. Must not be null.</param>
    /// <param name="layers">
    ///     The formatting layers, highest precedence first. Must not be null; null elements are
    ///     skipped.
    /// </param>
    /// <param name="baseDirectoryText">
    ///     The base directory as text before normalization (see <see cref="ConfigFile.RootText"/>), or null when it is
    ///     <paramref name="baseDirectory"/> itself.
    /// </param>
    /// <param name="baseIsConfigRoot">
    ///     True when <paramref name="baseDirectory"/> is a configuration file's <c>root</c> key that the caller did not
    ///     override with a trusted folder: the relative paths of a job without an index then become judged by the
    ///     file-access policy; see <see cref="RelativePathsJudged"/>.
    /// </param>
    /// <param name="configDirectory">
    ///     The trusted folder of the configuration file the job is tied to (see <see cref="ConfigDirectory"/>), or
    ///     null when there is none.
    /// </param>
    /// <returns>The validated job.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="inputPatterns"/>, <paramref name="baseDirectory"/> or <paramref name="layers"/>
    ///     is null.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="index"/> is less than 1.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="inputPatterns"/> is empty or contains null, or the table column widths do not
    ///     match the effective table shape or hold a value of zero or less; the message names the job when it has a
    ///     label.
    /// </exception>
    public static TableJob Create(
        int? index,
        IReadOnlyList<string> inputPatterns,
        string? outputFile,
        string baseDirectory,
        IReadOnlyList<FormattingSettings?> layers,
        string? baseDirectoryText = null,
        bool baseIsConfigRoot = false,
        string? configDirectory = null)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(inputPatterns);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        ArgumentNullException.ThrowIfNull(layers);
        if (index < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, "A table job index must be 1 or greater.");
        }

        if (inputPatterns.Count == 0)
        {
            throw new ArgumentException("A table job requires at least one input pattern.", nameof(inputPatterns));
        }

        if (inputPatterns.Any(pattern => pattern == null))
        {
            throw new ArgumentException("A table job input pattern must not be null.", nameof(inputPatterns));
        }

        // Merge the layers so the highest-precedence non-null value wins
        var merged = FormattingSettings.Empty;
        for (var i = layers.Count - 1; i >= 0; i--)
        {
            var layer = layers[i];
            if (layer != null)
            {
                merged = layer.Over(merged);
            }
        }

        // Fill unspecified members with the built-in defaults
        var label = index.HasValue ? $"table job {index.Value} ('{outputFile}')" : null;
        var format = merged.Format ?? OutputFormat.Bullets;
        var kind = merged.Kind ?? InputKind.Terms;
        var termHeader = merged.TermHeader ?? (kind == InputKind.Deprecated ? DeprecatedTermHeader : "Term");

        // Check the column widths against the table shape (count and positive values); bullets ignore the widths
        var widths = format == OutputFormat.Table ? merged.ColumnWidths : null;
        ValidateColumnWidths(widths, kind, label);

        var options = new MarkdownOptions
        {
            Format = format,
            SectionHeading = merged.SectionHeading,
            HeadingDepth = merged.HeadingDepth ?? 1,
            TermHeader = termHeader,
            DefinitionHeader = merged.DefinitionHeader ?? "Definition",
            SortOrder = merged.SortBy ?? SortOrder.FileOrder,
            Kind = kind,
            UseHeader = merged.UseHeader ?? "Use instead",
            WhereHeader = merged.WhereHeader ?? "Where it was used",
            ColumnWidths = widths
        };

        return new TableJob(
            index,
            Array.AsReadOnly(inputPatterns.ToArray()),
            outputFile,
            baseDirectory,
            baseDirectoryText ?? baseDirectory,
            configDirectory,
            label,
            options,
            baseIsConfigRoot);
    }

    /// <summary>
    ///     Requires the column widths to have one positive weight per table column for the kind.
    /// </summary>
    /// <remarks>
    ///     Checked when the job is created so that a job never carries widths the formatter would reject: the count must
    ///     equal the number of table columns, and every weight must be greater than zero, because the widths are
    ///     relative shares of the table and weights that total zero cannot be scaled.
    /// </remarks>
    /// <param name="widths">The widths to check, or null when none apply.</param>
    /// <param name="kind">The effective input kind.</param>
    /// <param name="label">The job label for the error message, or null.</param>
    /// <exception cref="ArgumentException">
    ///     Thrown when the count does not match or a width is zero or less; the message starts with the label when the
    ///     job has one.
    /// </exception>
    private static void ValidateColumnWidths(IReadOnlyList<int>? widths, InputKind kind, string? label)
    {
        if (widths == null)
        {
            return;
        }

        // Terms tables have 2 columns; deprecated tables have 3 (the Where column may be dropped later)
        var prefix = label != null ? $"{label}: " : string.Empty;
        var expected = kind == InputKind.Deprecated ? 3 : 2;
        if (widths.Count != expected)
        {
            var kindName = kind == InputKind.Deprecated ? "deprecated" : "terms";
            throw new ArgumentException(
                $"{prefix}Column widths for {kindName} tables require exactly {expected} values, but {widths.Count} were given.");
        }

        // Every width is a relative weight and must be positive
        if (widths.Any(w => w <= 0))
        {
            var width = widths.First(w => w <= 0);
            throw new ArgumentException($"{prefix}Column widths must be positive integers, but {width} was given.");
        }
    }
}
