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

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Represents a single dictionary entry with a term and its definition.
/// </summary>
/// <remarks>
///     Immutable; once constructed, no property can change. Term and Definition are guaranteed
///     non-null because the constructor rejects null arguments. The optional metadata (part of
///     speech, variants, visibility, source) has defaults so a flat term/definition entry stays
///     valid. Thread-safe for concurrent reads; no shared mutable state. The YAML object form that sets this
///     metadata (<c>definition</c>, <c>pos</c>, <c>variants</c>, <c>visible</c>) is described, with an example, on
///     <see cref="YamlDictionaryLoader"/>.
/// </remarks>
public sealed class DictionaryEntry
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryEntry"/> class with default metadata
    ///     (part of speech <c>noun</c>, no variants, visible).
    /// </summary>
    /// <param name="term">The dictionary term. Must not be null.</param>
    /// <param name="definition">The term definition. Must not be null.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="term"/> or <paramref name="definition"/> is null.
    /// </exception>
    public DictionaryEntry(string term, string definition)
        : this(term, definition, null, null, true, string.Empty)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryEntry"/> class with full metadata.
    /// </summary>
    /// <param name="term">The dictionary term. Must not be null.</param>
    /// <param name="definition">The term definition. Must not be null.</param>
    /// <param name="pos">Canonical parts of speech; null or empty means <c>noun</c>.</param>
    /// <param name="variants">Extra spellings; null means none.</param>
    /// <param name="visible">Whether the entry is rendered in the generated Markdown.</param>
    /// <param name="source">Resolved path of the source file; empty when unknown.</param>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="term"/> or <paramref name="definition"/> is null.
    /// </exception>
    public DictionaryEntry(
        string term,
        string definition,
        IEnumerable<string>? pos,
        IEnumerable<string>? variants,
        bool visible,
        string source)
    {
        ArgumentNullException.ThrowIfNull(term);
        ArgumentNullException.ThrowIfNull(definition);
        Term = term;
        Definition = definition;
        var posList = pos?.ToArray() ?? [];
        Pos = Array.AsReadOnly(posList.Length > 0 ? posList : ["noun"]);
        Variants = Array.AsReadOnly(variants?.ToArray() ?? []);
        Visible = visible;
        Source = source ?? string.Empty;
    }

    /// <summary>Gets the term; never null.</summary>
    public string Term { get; }

    /// <summary>Gets the definition; never null.</summary>
    public string Definition { get; }

    /// <summary>Gets the canonical parts of speech; never empty (defaults to <c>noun</c>).</summary>
    public IReadOnlyList<string> Pos { get; }

    /// <summary>Gets the extra spellings of the term; empty when none.</summary>
    public IReadOnlyList<string> Variants { get; }

    /// <summary>Gets a value indicating whether the entry is rendered in the generated Markdown.</summary>
    public bool Visible { get; }

    /// <summary>Gets the resolved path of the source file; empty when unknown.</summary>
    public string Source { get; }
}
