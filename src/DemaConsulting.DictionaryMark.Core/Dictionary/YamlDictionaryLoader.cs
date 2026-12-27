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
using SharpYaml;
using SharpYaml.Model;
using Path = System.IO.Path;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Loads dictionary entries from YAML files.
/// </summary>
/// <remarks>
///     Static utility class with no instance state. <see cref="Load(string)"/> reads approved-term files
///     (a term maps to a definition string or to an object with <c>definition</c>, <c>pos</c>,
///     <c>variants</c> and <c>visible</c>); <see cref="LoadDeprecated(string)"/> reads deprecated-term files
///     (a term maps to an object with <c>use</c> and optional <c>where</c>). Validation happens at
///     load time so downstream consumers always receive validated, unambiguous data.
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
    ///     Reads the entire file into memory before parsing so that I/O errors are reported
    ///     immediately. The root must be a mapping of scalar term to either a non-empty definition
    ///     string or an object. A definition is required for every entry, regardless of
    ///     <c>visible</c>; null and empty values are errors. Terms are whitespace-normalized and
    ///     duplicate detection is case-insensitive. Stateless and thread-safe.
    /// </remarks>
    /// <param name="filePath">Absolute or relative path to the YAML file. Must not be null.</param>
    /// <returns>
    ///     Ordered list of <see cref="DictionaryEntry"/> objects in document order, with
    ///     <see cref="DictionaryEntry.Source"/> set to the full path; empty when the file has no entries.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="IOException">Thrown when the file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when access to the file is denied.</exception>
    /// <exception cref="YamlException">Thrown when the file is not valid YAML: a syntax error, an unknown anchor, a repeated key, nesting beyond 64 levels, or aliases that expand to more than 100,000 nodes.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the YAML structure or any entry is invalid; the message names the term and file.
    /// </exception>
    public static IReadOnlyList<DictionaryEntry> Load(string filePath)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(filePath);

        // Read file content (let IOException propagate)
        var source = Path.GetFullPath(filePath);
        return ParseApproved(File.ReadAllText(filePath), source);
    }

    /// <summary>
    ///     Loads approved-term entries from the bytes of a YAML file that were already read.
    /// </summary>
    /// <remarks>
    ///     Exists so that a caller which read and approved the bytes of a file (through the file-access
    ///     resolver) parses exactly those bytes, rather than reading the file again by name. The bytes are
    ///     decoded as <see cref="File.ReadAllText(string)"/> decodes a file: UTF-8 unless a byte order mark
    ///     names another encoding. Parsing and validation are those of <see cref="Load(string)"/>. Stateless
    ///     and thread-safe.
    /// </remarks>
    /// <param name="filePath">The path of the file the bytes came from, used as the entry source. Must not be null.</param>
    /// <param name="content">The bytes of the file.</param>
    /// <returns>The entries, as for <see cref="Load(string)"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="YamlException">Thrown when the content is not valid YAML, as for <see cref="Load(string)"/>.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the YAML structure or any entry is invalid; the message names the term and file.
    /// </exception>
    internal static IReadOnlyList<DictionaryEntry> Load(string filePath, ReadOnlyMemory<byte> content)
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

        foreach (var child in EntriesOf(mapping))
        {
            var term = ReadTerm(child.Key, source, "Glossary");
            if (!seenTerms.Add(term))
            {
                throw new InvalidOperationException($"File '{source}' contains duplicate key '{term}'.");
            }

            entries.Add(ParseEntry(term, child.Value, source));
        }

        return entries;
    }

    /// <summary>
    ///     Loads deprecated-term entries from a YAML file.
    /// </summary>
    /// <remarks>
    ///     The root must be a mapping of scalar term to an object with a required non-empty
    ///     <c>use</c> string and an optional <c>where</c> string. Deprecated entries never carry a
    ///     definition. Stateless and thread-safe.
    /// </remarks>
    /// <param name="filePath">Absolute or relative path to the YAML file. Must not be null.</param>
    /// <returns>Ordered list of <see cref="DeprecatedEntry"/> objects in document order.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="IOException">Thrown when the file cannot be read.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when access to the file is denied.</exception>
    /// <exception cref="YamlException">Thrown when the file is not valid YAML: a syntax error, an unknown anchor, a repeated key, nesting beyond 64 levels, or aliases that expand to more than 100,000 nodes.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the YAML structure or any entry is invalid; the message names the term and file.
    /// </exception>
    public static IReadOnlyList<DeprecatedEntry> LoadDeprecated(string filePath)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(filePath);

        // Read file content (let IOException propagate)
        var source = Path.GetFullPath(filePath);
        return ParseDeprecatedFile(File.ReadAllText(filePath), source);
    }

    /// <summary>
    ///     Loads deprecated-term entries from the bytes of a YAML file that were already read.
    /// </summary>
    /// <remarks>
    ///     Exists so that a caller which read and approved the bytes of a file (through the file-access
    ///     resolver) parses exactly those bytes. The bytes are decoded as <see cref="File.ReadAllText(string)"/>
    ///     decodes a file. Parsing and validation are those of <see cref="LoadDeprecated(string)"/>. Stateless
    ///     and thread-safe.
    /// </remarks>
    /// <param name="filePath">The path of the file the bytes came from, used as the entry source. Must not be null.</param>
    /// <param name="content">The bytes of the file.</param>
    /// <returns>The entries, as for <see cref="LoadDeprecated(string)"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="filePath"/> is null.</exception>
    /// <exception cref="YamlException">Thrown when the content is not valid YAML, as for <see cref="Load(string)"/>.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the YAML structure or any entry is invalid; the message names the term and file.
    /// </exception>
    internal static IReadOnlyList<DeprecatedEntry> LoadDeprecated(string filePath, ReadOnlyMemory<byte> content)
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

        foreach (var child in EntriesOf(mapping))
        {
            var term = ReadTerm(child.Key, source, "Deprecated-terms file");
            if (!seenTerms.Add(term))
            {
                throw new InvalidOperationException($"File '{source}' contains duplicate key '{term}'.");
            }

            entries.Add(ParseDeprecated(term, child.Value, source));
        }

        return entries;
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
    private static YamlMapping? ReadRootMapping(string content, string source)
    {
        var root = LoadDocument(content);

        // No document at all (an empty or comment-only file): no entries
        if (root is null)
        {
            return null;
        }

        if (root is YamlMapping mappingNode)
        {
            return mappingNode;
        }

        // An empty document parses as a null scalar; treat as no entries
        if (root is YamlValue scalar && IsPlainEmpty(scalar))
        {
            return null;
        }

        throw new InvalidOperationException($"File '{source}' must contain a YAML mapping of terms, but found {NodeType(root)}.");
    }

    /// <summary>
    ///     Reads and whitespace-normalizes a term key.
    /// </summary>
    private static string ReadTerm(YamlElement key, string source, string fileDescription)
    {
        if (key is not YamlValue keyNode)
        {
            throw new InvalidOperationException($"File '{source}' contains a non-scalar key.");
        }

        var term = Normalize(TextOf(keyNode));
        if (term.Length == 0)
        {
            throw new InvalidOperationException($"{fileDescription} in '{source}' contains an empty term.");
        }

        return term;
    }

    /// <summary>
    ///     Parses an approved-term value (definition string or object).
    /// </summary>
    private static DictionaryEntry ParseEntry(string term, YamlElement value, string source)
    {
        switch (value)
        {
            case YamlValue scalar:
                {
                    var definition = RequireDefinition(term, source, IsNull(scalar) ? null : TextOf(scalar));
                    return new DictionaryEntry(term, definition, null, null, true, source);
                }

            case YamlMapping map:
                return ParseObjectEntry(term, map, source);

            default:
                throw Invalid(term, source, "an entry must be a definition string or an object");
        }
    }

    /// <summary>
    ///     Parses the object form of an approved-term entry.
    /// </summary>
    private static DictionaryEntry ParseObjectEntry(string term, YamlMapping map, string source)
    {
        string? definition = null;
        var pos = new List<string>();
        var variants = new List<string>();
        var visible = true;
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var field in EntriesOf(map))
        {
            var key = field.Key is YamlValue keyScalar ? TextOf(keyScalar) : string.Empty;
            if (!TermKeys.Contains(key) || !seenKeys.Add(key))
            {
                throw new InvalidOperationException(
                    $"Term '{term}' in '{source}' has unknown key '{key}'; allowed keys are {string.Join(", ", TermKeys)}.");
            }

            switch (key)
            {
                case "definition":
                    if (field.Value is not YamlValue defNode || IsNull(defNode))
                    {
                        throw Invalid(term, source, "'definition' must be a string");
                    }

                    definition = TextOf(defNode);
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
    private static List<string> ParsePos(string term, string source, YamlElement node)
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
    ///     Parses the <c>variants</c> field: whitespace-normalized, de-duplicated case-insensitively.
    /// </summary>
    private static List<string> ParseVariants(string term, string source, YamlElement node)
    {
        var raw = ReadStringOrList(term, source, "variants", node, "a list of strings");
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
    private static bool ParseVisible(string term, string source, YamlElement node)
    {
        if (node is YamlValue scalar && !IsNull(scalar))
        {
            var text = TextOf(scalar).Trim();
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
    private static List<string> ReadStringOrList(string term, string source, string field, YamlElement node, string expected)
    {
        switch (node)
        {
            case YamlValue scalar when !IsNull(scalar):
                return [TextOf(scalar)];

            case YamlSequence sequence:
                var items = new List<string>();
                foreach (var child in sequence)
                {
                    if (child is not YamlValue item || IsNull(item))
                    {
                        throw Invalid(term, source, $"'{field}' must be {expected}");
                    }

                    items.Add(TextOf(item));
                }

                return items;

            default:
                throw Invalid(term, source, $"'{field}' must be {expected}");
        }
    }

    /// <summary>
    ///     Parses a deprecated-term value.
    /// </summary>
    private static DeprecatedEntry ParseDeprecated(string term, YamlElement value, string source)
    {
        if (value is not YamlMapping map)
        {
            throw new InvalidOperationException(
                $"Deprecated term '{term}' in '{source}' is invalid: a deprecated entry must be an object with 'use' and optional 'where'.");
        }

        string? use = null;
        string? where = null;
        var seenKeys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var field in EntriesOf(map))
        {
            var key = field.Key is YamlValue keyScalar ? TextOf(keyScalar) : string.Empty;
            if (!DeprecatedKeys.Contains(key) || !seenKeys.Add(key))
            {
                throw new InvalidOperationException(
                    $"Deprecated term '{term}' in '{source}' has unknown key '{key}'; allowed keys are {string.Join(", ", DeprecatedKeys)}.");
            }

            if (field.Value is not YamlValue scalar || IsNull(scalar))
            {
                if (key == "where")
                {
                    continue;
                }

                throw new InvalidOperationException($"Deprecated term '{term}' in '{source}' must have a non-empty 'use' value.");
            }

            if (key == "use")
            {
                use = TextOf(scalar).Trim();
            }
            else
            {
                where = TextOf(scalar).Trim();
            }
        }

        if (string.IsNullOrWhiteSpace(use))
        {
            throw new InvalidOperationException($"Deprecated term '{term}' in '{source}' must have a non-empty 'use' value.");
        }

        return new DeprecatedEntry(term, use, string.IsNullOrWhiteSpace(where) ? null : where, source);
    }

    /// <summary>
    ///     Determines whether a scalar is a YAML null (empty or an unquoted null token).
    /// </summary>
    private static bool IsNull(YamlValue scalar)
    {
        if (scalar.Scalar.Style != ScalarStyle.Plain)
        {
            return false;
        }

        var text = TextOf(scalar);
        return text is "" or "~" || string.Equals(text, "null", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Trims a string and collapses internal whitespace runs to a single space.
    /// </summary>
    private static string Normalize(string? value) =>
        string.IsNullOrEmpty(value) ? string.Empty : WhitespaceRegex().Replace(value.Trim(), " ");

    /// <summary>
    ///     Creates the standard field-error exception.
    /// </summary>
    private static InvalidOperationException Invalid(string term, string source, string problem) =>
        new($"Term '{term}' in '{source}' is invalid: {problem}.");

    /// <summary>Matches runs of whitespace.</summary>
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
