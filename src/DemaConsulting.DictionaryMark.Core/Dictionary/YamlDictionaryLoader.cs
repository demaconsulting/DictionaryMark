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

using System.Text;
using System.Text.RegularExpressions;
using DemaConsulting.FileScope;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Loads and validates dictionary entries from YAML files.
/// </summary>
/// <remarks>
///     <para>
///         Two file kinds exist. An <b>approved-terms</b> file (<see cref="Load(string)"/>) is a YAML mapping from each
///         term to either a definition string (the plain form) or an object (the object form) with these keys:
///     </para>
///     <list type="table">
///         <listheader>
///             <term>Key</term>
///             <description>Value, default and rules</description>
///         </listheader>
///         <item>
///             <term><c>definition</c></term>
///             <description>
///                 Required, also for a hidden term: a non-empty scalar, read as its text.
///             </description>
///         </item>
///         <item>
///             <term><c>pos</c></term>
///             <description>
///                 Optional part of speech: one string or a list of <c>noun</c>, <c>verb</c>, <c>adjective</c>,
///                 <c>adverb</c> and <c>proper-noun</c>, matched without regard to letter case and kept in lower case
///                 with duplicates removed; an empty list is an error. Default <c>noun</c>
///                 (<see cref="DictionaryEntry.Pos"/>).
///             </description>
///         </item>
///         <item>
///             <term><c>variants</c></term>
///             <description>
///                 Optional other spellings: one string or a list of strings, each with its whitespace normalized,
///                 duplicates removed without regard to letter case, empty items dropped. Default none
///                 (<see cref="DictionaryEntry.Variants"/>).
///             </description>
///         </item>
///         <item>
///             <term><c>visible</c></term>
///             <description>
///                 Optional <c>true</c> or <c>false</c> (a YAML boolean or that text in any letter case). Default
///                 <c>true</c>; <c>false</c> keeps the term out of the Markdown, while
///                 <see cref="ConflictDetector"/> still checks it (<see cref="DictionaryEntry.Visible"/>).
///             </description>
///         </item>
///     </list>
///     <para>
///         Any other key in an object, and a key given twice, is an error. Both forms may be mixed in one file:
///     </para>
///     <code>
///     API: Application Programming Interface
///     prime:
///       definition: To prepare a pump for operation
///       pos: verb
///       variants: [priming]
///     internal-codename:
///       definition: The project name used before release
///       pos: [noun, proper-noun]
///       visible: false
///     </code>
///     <para>
///         A <b>deprecated-terms</b> file (<see cref="LoadDeprecated(string)"/>) maps each term that should no longer
///         be used to an object with a required <c>use</c> (the replacement) and an optional <c>where</c>:
///     </para>
///     <code>
///     bench mode: { use: Test Mode, where: Product A }
///     </code>
///     <para>
///         <b>Scalar text.</b> Every text value (a definition, a variant, <c>use</c> and <c>where</c>) accepts any YAML
///         scalar and reads it as its text exactly as written, so an unquoted number or boolean is not rejected:
///         <c>Answer: 42</c> gives the definition <c>42</c>, <c>variants: [3.14, false]</c> the variants <c>3.14</c>
///         and <c>false</c>, and <c>use: 2024</c> the replacement <c>2024</c>. This keeps existing glossaries working
///         (configuration files follow the same rule); quote a value only when YAML syntax requires it. Only
///         <c>visible</c> is read as a boolean.
///     </para>
///     <para>
///         Validation happens at load time, so consumers always receive validated, unambiguous data: terms are
///         whitespace-normalized, a duplicate term in one file (compared case-insensitively) is an error, and an empty
///         file gives no entries. Every content problem is a <see cref="DictionaryFormatException"/>. The returned
///         entries keep document order and carry the file's full path in their <c>Source</c>, which
///         <see cref="ConflictDetector"/> names in its messages. All members are static, stateless and thread-safe.
///     </para>
/// </remarks>
public static partial class YamlDictionaryLoader
{
    /// <summary>Parts of speech accepted in the <c>pos</c> field.</summary>
    private static readonly string[] AllowedPos = ["noun", "verb", "adjective", "adverb", "proper-noun"];

    /// <summary>Keys allowed in an approved-term object.</summary>
    private static readonly string[] TermKeys = ["definition", "pos", "variants", "visible"];

    /// <summary>Keys allowed in a deprecated-term object.</summary>
    private static readonly string[] DeprecatedKeys = ["use", "where"];

    /// <summary>
    ///     Loads approved-term entries from a YAML file.
    /// </summary>
    /// <remarks>
    ///     Reads the entire file (decoded as UTF-8 unless a byte order mark names another encoding) before parsing, so
    ///     I/O errors are reported before any parsing. Only the first YAML document is read. The root must be a mapping
    ///     of scalar term to either a non-empty definition string or an object. A definition is required for every
    ///     entry, regardless of <c>visible</c>; null and empty values are errors (the object form is described on
    ///     <see cref="YamlDictionaryLoader"/>). Side effects: reads the named file through a trusted FileScope scope
    ///     and returns its entries; every failure is one of the exceptions below. Stateless and thread-safe.
    /// </remarks>
    /// <param name="filePath">
    ///     Absolute or relative path to the YAML file (a relative path is taken from the current directory). Must not
    ///     be null.
    /// </param>
    /// <returns>
    ///     The entries in document order, with <see cref="DictionaryEntry.Source"/> set to the full path; empty when
    ///     the file has no entries.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="filePath"/> is empty or not a valid path (including FileScope's
    ///     <see cref="PathException"/>, for example for a drive-relative or device path).
    /// </exception>
    /// <exception cref="IOException">
    ///     Thrown when the file cannot be read (including <see cref="FileNotFoundException"/> when it or its folder
    ///     does not exist).
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">
    ///     Thrown when access to the file is denied, or the path names something other than a regular file (a folder,
    ///     a device or a named pipe), reported as FileScope's <see cref="PathAccessException"/>.
    /// </exception>
    /// <exception cref="DictionaryFormatException">
    ///     Thrown when the file is not syntactically valid YAML, or its structure or an entry is invalid; the message
    ///     names the file (<see cref="DictionaryFormatException.FilePath"/> holds its full path), for a syntax error
    ///     also the line and column with the parser's exception as the inner exception, and for an entry problem the
    ///     term.
    /// </exception>
    public static IReadOnlyList<DictionaryEntry> Load(string filePath)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(filePath);

        // Read the file through a trusted FileScope scope (let its exceptions propagate), then parse it
        var source = Path.GetFullPath(filePath);
        return ParseApproved(Decode(ReadFile(source)), source);
    }

    /// <summary>
    ///     Loads approved-term entries from the bytes of a YAML file that were already read.
    /// </summary>
    /// <remarks>
    ///     Exists so that a caller which read and approved the bytes of a file (for example after a security check)
    ///     parses exactly those bytes, rather than reading the file again by name. The bytes are decoded as
    ///     <see cref="Load(string)"/> decodes a file: UTF-8 unless a byte order mark names another encoding. Parsing
    ///     and validation are those of <see cref="Load(string)"/>. Side effects: parses the given bytes in memory and
    ///     returns their entries; every failure is one of the exceptions below. Stateless and thread-safe.
    /// </remarks>
    /// <param name="filePath">
    ///     The path of the file the bytes came from, made full and used as the entry source and in messages; the file
    ///     itself is not read. Must not be null.
    /// </param>
    /// <param name="content">The bytes of the file.</param>
    /// <returns>The entries, as for <see cref="Load(string)"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="filePath"/> is empty or not a valid path.</exception>
    /// <exception cref="DictionaryFormatException">
    ///     Thrown when the content is not syntactically valid YAML, or its structure or an entry is invalid; the
    ///     message names the full path of <paramref name="filePath"/> (also in
    ///     <see cref="DictionaryFormatException.FilePath"/>), for a syntax error also the line and column with the
    ///     parser's exception as the inner exception, and for an entry problem the term.
    /// </exception>
    public static IReadOnlyList<DictionaryEntry> Load(string filePath, ReadOnlyMemory<byte> content)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(filePath);

        return ParseApproved(Decode(content), Path.GetFullPath(filePath));
    }

    /// <summary>
    ///     Parses the text of an approved-terms file into entries.
    /// </summary>
    private static List<DictionaryEntry> ParseApproved(string content, string source)
    {
        var mapping = ReadRootMapping(content, source);
        if (mapping == null)
        {
            return [];
        }

        var seenTerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var entries = new List<DictionaryEntry>();

        foreach (var child in mapping.Children)
        {
            var term = ReadTerm(child.Key, source, "Glossary");
            if (!seenTerms.Add(term))
            {
                throw new DictionaryFormatException($"File '{source}' contains duplicate key '{term}'.", source);
            }

            entries.Add(ParseEntry(term, child.Value, source));
        }

        return entries;
    }

    /// <summary>
    ///     Loads deprecated-term entries from a YAML file.
    /// </summary>
    /// <remarks>
    ///     The root must be a mapping of scalar term to an object with a required non-empty <c>use</c> string (the
    ///     replacement) and an optional <c>where</c> string. Deprecated entries never carry a definition. Reading,
    ///     decoding and the first-document rule are those of <see cref="Load(string)"/>. Side effects: reads the named
    ///     file through a trusted FileScope scope and returns its entries; every failure is one of the exceptions below.
    ///     Stateless and thread-safe.
    /// </remarks>
    /// <param name="filePath">
    ///     Absolute or relative path to the YAML file (a relative path is taken from the current directory). Must not
    ///     be null.
    /// </param>
    /// <returns>
    ///     The entries in document order, with <see cref="DeprecatedEntry.Source"/> set to the full path; empty when
    ///     the file has no entries.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="filePath"/> is empty or not a valid path (including FileScope's
    ///     <see cref="PathException"/>, for example for a drive-relative or device path).
    /// </exception>
    /// <exception cref="IOException">
    ///     Thrown when the file cannot be read (including <see cref="FileNotFoundException"/> when it or its folder
    ///     does not exist).
    /// </exception>
    /// <exception cref="UnauthorizedAccessException">
    ///     Thrown when access to the file is denied, or the path names something other than a regular file (a folder,
    ///     a device or a named pipe), reported as FileScope's <see cref="PathAccessException"/>.
    /// </exception>
    /// <exception cref="DictionaryFormatException">
    ///     Thrown when the file is not syntactically valid YAML, or its structure or an entry is invalid; the message
    ///     names the file (<see cref="DictionaryFormatException.FilePath"/> holds its full path), for a syntax error
    ///     also the line and column with the parser's exception as the inner exception, and for an entry problem the
    ///     term.
    /// </exception>
    public static IReadOnlyList<DeprecatedEntry> LoadDeprecated(string filePath)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(filePath);

        // Read the file through a trusted FileScope scope (let its exceptions propagate), then parse it
        var source = Path.GetFullPath(filePath);
        return ParseDeprecatedFile(Decode(ReadFile(source)), source);
    }

    /// <summary>
    ///     Loads deprecated-term entries from the bytes of a YAML file that were already read.
    /// </summary>
    /// <remarks>
    ///     Exists so that a caller which read and approved the bytes of a file parses exactly those bytes. The bytes
    ///     are decoded as <see cref="LoadDeprecated(string)"/> decodes a file. Parsing and validation are those of
    ///     <see cref="LoadDeprecated(string)"/>. Side effects: parses the given bytes in memory and returns their
    ///     entries; every failure is one of the exceptions below. Stateless and thread-safe.
    /// </remarks>
    /// <param name="filePath">
    ///     The path of the file the bytes came from, made full and used as the entry source and in messages; the file
    ///     itself is not read. Must not be null.
    /// </param>
    /// <param name="content">The bytes of the file.</param>
    /// <returns>The entries, as for <see cref="LoadDeprecated(string)"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="filePath"/> is empty or not a valid path.</exception>
    /// <exception cref="DictionaryFormatException">
    ///     Thrown when the content is not syntactically valid YAML, or its structure or an entry is invalid; the
    ///     message names the full path of <paramref name="filePath"/> (also in
    ///     <see cref="DictionaryFormatException.FilePath"/>), for a syntax error also the line and column with the
    ///     parser's exception as the inner exception, and for an entry problem the term.
    /// </exception>
    public static IReadOnlyList<DeprecatedEntry> LoadDeprecated(string filePath, ReadOnlyMemory<byte> content)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(filePath);

        return ParseDeprecatedFile(Decode(content), Path.GetFullPath(filePath));
    }

    /// <summary>
    ///     Parses the text of a deprecated-terms file into entries.
    /// </summary>
    private static List<DeprecatedEntry> ParseDeprecatedFile(string content, string source)
    {
        var mapping = ReadRootMapping(content, source);
        if (mapping == null)
        {
            return [];
        }

        var seenTerms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var entries = new List<DeprecatedEntry>();

        foreach (var child in mapping.Children)
        {
            var term = ReadTerm(child.Key, source, "Deprecated-terms file");
            if (!seenTerms.Add(term))
            {
                throw new DictionaryFormatException($"File '{source}' contains duplicate key '{term}'.", source);
            }

            entries.Add(ParseDeprecated(term, child.Value, source));
        }

        return entries;
    }

    /// <summary>
    ///     Reads a whole file through a trusted FileScope scope, which follows links, enforces no roots and refuses
    ///     anything that is not a regular file.
    /// </summary>
    /// <remarks>
    ///     A trusted scope holds no handles, so creating one per read costs nothing; the path is already full, so the
    ///     scope's base folder (the current directory) is not used.
    /// </remarks>
    /// <param name="fullPath">The full path of the file.</param>
    /// <returns>The bytes of the file.</returns>
    private static byte[] ReadFile(string fullPath)
    {
        using var scope = Scope.Trusted();
        return scope.ReadAllBytes(fullPath);
    }

    /// <summary>
    ///     Decodes the bytes of a file the way <see cref="File.ReadAllText(string)"/> does: UTF-8 unless a
    ///     byte order mark names another encoding.
    /// </summary>
    private static string Decode(ReadOnlyMemory<byte> content)
    {
        using var reader = new StreamReader(new MemoryStream(content.ToArray()), Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    /// <summary>
    ///     Parses the text of a file and returns its root mapping node, or null for an empty file.
    /// </summary>
    private static YamlMappingNode? ReadRootMapping(string content, string source)
    {
        // Parse the text; a syntax error is reported as a dictionary format problem of the file, with the file, the
        // line and the column added to the parser's message (which carries no position) and the parser's exception
        // as the inner exception
        var yaml = new YamlStream();
        try
        {
            using var reader = new StringReader(content);
            yaml.Load(reader);
        }
        catch (YamlException ex)
        {
            var position = ex.Start.Line > 0 ? $" at line {ex.Start.Line}, column {ex.Start.Column}" : string.Empty;
            throw new DictionaryFormatException($"File '{source}' is not valid YAML{position}: {ex.Message}", source, ex);
        }

        if (yaml.Documents.Count == 0)
        {
            return null;
        }

        var root = yaml.Documents[0].RootNode;
        if (root is YamlMappingNode mappingNode)
        {
            return mappingNode;
        }

        // An empty document parses as a null scalar; treat as no entries
        if (root is YamlScalarNode { Value: null or "" } scalar && scalar.Style == ScalarStyle.Plain)
        {
            return null;
        }

        throw new DictionaryFormatException($"File '{source}' must contain a YAML mapping of terms, but found {root.NodeType}.", source);
    }

    /// <summary>
    ///     Reads and whitespace-normalizes a term key.
    /// </summary>
    private static string ReadTerm(YamlNode key, string source, string fileDescription)
    {
        if (key is not YamlScalarNode keyNode)
        {
            throw new DictionaryFormatException($"File '{source}' contains a non-scalar key.", source);
        }

        var term = Normalize(keyNode.Value);
        if (term.Length == 0)
        {
            throw new DictionaryFormatException($"{fileDescription} in '{source}' contains an empty term.", source);
        }

        return term;
    }

    /// <summary>
    ///     Parses an approved-term value (definition string or object).
    /// </summary>
    private static DictionaryEntry ParseEntry(string term, YamlNode value, string source)
    {
        switch (value)
        {
            case YamlScalarNode scalar:
                {
                    var definition = RequireDefinition(term, source, IsNull(scalar) ? null : scalar.Value);
                    return new DictionaryEntry(term, definition, null, null, true, source);
                }

            case YamlMappingNode map:
                return ParseObjectEntry(term, map, source);

            default:
                throw Invalid(term, source, "an entry must be a definition string or an object");
        }
    }

    /// <summary>
    ///     Parses the object form of an approved-term entry.
    /// </summary>
    private static DictionaryEntry ParseObjectEntry(string term, YamlMappingNode map, string source)
    {
        string? definition = null;
        var pos = new List<string>();
        var variants = new List<string>();
        var visible = true;
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var field in map.Children)
        {
            var key = (field.Key as YamlScalarNode)?.Value ?? string.Empty;
            if (!TermKeys.Contains(key) || !seenKeys.Add(key))
            {
                throw new DictionaryFormatException(
                    $"Term '{term}' in '{source}' has unknown key '{key}'; allowed keys are {string.Join(", ", TermKeys)}.", source);
            }

            switch (key)
            {
                case "definition":
                    if (field.Value is not YamlScalarNode defNode || IsNull(defNode))
                    {
                        throw Invalid(term, source, "'definition' must be a string");
                    }

                    definition = defNode.Value;
                    break;

                case "pos":
                    pos = ParsePos(term, source, field.Value);
                    break;

                case "variants":
                    variants = ParseVariants(term, source, field.Value);
                    break;

                default:
                    visible = ParseVisible(term, source, field.Value);
                    break;
            }
        }

        // A definition is required for every approved term, regardless of visibility
        definition = RequireDefinition(term, source, definition);
        return new DictionaryEntry(term, definition, pos, variants, visible, source);
    }

    /// <summary>
    ///     Validates that a definition is present and non-empty.
    /// </summary>
    private static string RequireDefinition(string term, string source, string? definition)
    {
        if (string.IsNullOrWhiteSpace(definition))
        {
            throw Invalid(term, source, "'definition' is required and must be a non-empty string");
        }

        return definition;
    }

    /// <summary>
    ///     Parses the <c>pos</c> field: one string or a list of strings.
    /// </summary>
    private static List<string> ParsePos(string term, string source, YamlNode node)
    {
        var raw = ReadStringOrList(term, source, "pos", node, "a string or a list of strings");
        var result = new List<string>();
        foreach (var item in raw)
        {
            var canonical = item.Trim().ToLowerInvariant();
            if (!AllowedPos.Contains(canonical))
            {
                throw Invalid(term, source, $"'pos' has unsupported value '{item}'; use noun, verb, adjective, adverb, or proper-noun");
            }

            if (!result.Contains(canonical))
            {
                result.Add(canonical);
            }
        }

        if (result.Count == 0)
        {
            throw Invalid(term, source, "'pos' must not be empty");
        }

        return result;
    }

    /// <summary>
    ///     Parses the <c>variants</c> field: one string or a list of strings, whitespace-normalized, de-duplicated
    ///     case-insensitively.
    /// </summary>
    /// <remarks>
    ///     A single string is accepted as one variant, as for <c>pos</c>, so the error text names both accepted shapes.
    /// </remarks>
    private static List<string> ParseVariants(string term, string source, YamlNode node)
    {
        var raw = ReadStringOrList(term, source, "variants", node, "a string or a list of strings");
        var result = new List<string>();
        foreach (var item in raw)
        {
            var normalized = Normalize(item);
            if (normalized.Length > 0 && !result.Contains(normalized, StringComparer.OrdinalIgnoreCase))
            {
                result.Add(normalized);
            }
        }

        return result;
    }

    /// <summary>
    ///     Parses the <c>visible</c> field: a boolean or the strings true/false.
    /// </summary>
    private static bool ParseVisible(string term, string source, YamlNode node)
    {
        if (node is YamlScalarNode scalar && !IsNull(scalar))
        {
            var text = (scalar.Value ?? string.Empty).Trim();
            if (text.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (text.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        throw Invalid(term, source, "'visible' must be true or false");
    }

    /// <summary>
    ///     Reads a node that must be a single string or a list of strings.
    /// </summary>
    private static List<string> ReadStringOrList(string term, string source, string field, YamlNode node, string expected)
    {
        switch (node)
        {
            case YamlScalarNode scalar when !IsNull(scalar):
                return [scalar.Value ?? string.Empty];

            case YamlSequenceNode sequence:
                var items = new List<string>();
                foreach (var child in sequence.Children)
                {
                    if (child is not YamlScalarNode item || IsNull(item))
                    {
                        throw Invalid(term, source, $"'{field}' must be {expected}");
                    }

                    items.Add(item.Value ?? string.Empty);
                }

                return items;

            default:
                throw Invalid(term, source, $"'{field}' must be {expected}");
        }
    }

    /// <summary>
    ///     Parses a deprecated-term value.
    /// </summary>
    private static DeprecatedEntry ParseDeprecated(string term, YamlNode value, string source)
    {
        if (value is not YamlMappingNode map)
        {
            throw new DictionaryFormatException(
                $"Deprecated term '{term}' in '{source}' is invalid: a deprecated entry must be an object with 'use' and optional 'where'.", source);
        }

        string? use = null;
        string? where = null;
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var field in map.Children)
        {
            var key = (field.Key as YamlScalarNode)?.Value ?? string.Empty;
            if (!DeprecatedKeys.Contains(key) || !seenKeys.Add(key))
            {
                throw new DictionaryFormatException(
                    $"Deprecated term '{term}' in '{source}' has unknown key '{key}'; allowed keys are {string.Join(", ", DeprecatedKeys)}.", source);
            }

            if (field.Value is not YamlScalarNode scalar || IsNull(scalar))
            {
                if (key == "where")
                {
                    continue;
                }

                throw new DictionaryFormatException($"Deprecated term '{term}' in '{source}' must have a non-empty 'use' value.", source);
            }

            if (key == "use")
            {
                use = scalar.Value?.Trim();
            }
            else
            {
                where = scalar.Value?.Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(use))
        {
            throw new DictionaryFormatException($"Deprecated term '{term}' in '{source}' must have a non-empty 'use' value.", source);
        }

        return new DeprecatedEntry(term, use, string.IsNullOrWhiteSpace(where) ? null : where, source);
    }

    /// <summary>
    ///     Determines whether a scalar is a YAML null (empty or an unquoted null token).
    /// </summary>
    private static bool IsNull(YamlScalarNode scalar)
    {
        if (scalar.Style != ScalarStyle.Plain)
        {
            return false;
        }

        return scalar.Value is null or "" or "~"
            || string.Equals(scalar.Value, "null", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Trims a string and collapses internal whitespace runs to a single space.
    /// </summary>
    private static string Normalize(string? value) =>
        string.IsNullOrEmpty(value) ? string.Empty : WhitespaceRegex().Replace(value.Trim(), " ");

    /// <summary>
    ///     Creates the standard field-error exception.
    /// </summary>
    private static DictionaryFormatException Invalid(string term, string source, string problem) =>
        new($"Term '{term}' in '{source}' is invalid: {problem}.", source);

    /// <summary>Matches runs of whitespace.</summary>
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
