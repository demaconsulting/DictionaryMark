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
using SharpYaml;
using SharpYaml.Events;
using SharpYaml.Model;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     The part of <see cref="YamlDictionaryLoader"/> that loads YAML text into SharpYaml's node tree.
/// </summary>
/// <remarks>
///     <para>
///         Kept in its own file so that everything that depends on how SharpYaml loads text is in one place: the
///         fixed limits, the checks that the node tree does not make for itself, and the conversion of a failure
///         into the reason that is reported. The loaders of the dictionary files and the reader of the
///         configuration file, which are the only code that reads YAML, load text through
///         <see cref="LoadDocument(string)"/> and then only read the tree.
///     </para>
///     <para>
///         The tree is built only with <c>YamlSerializer.Deserialize&lt;YamlElement&gt;</c> and explicit options: a
///         nesting limit of <see cref="MaxNestingDepth"/> levels (a deeper document would overflow the stack, which
///         ends the process and cannot be caught) and an alias expansion limit of <see cref="MaxAliasExpansion"/>
///         nodes (an alias bomb). The unbounded model loader of SharpYaml (<c>YamlStream.Load</c>) has no alias
///         expansion limit and is never used. The text is always parsed as a string, never as a stream, because the
///         file is decoded before it gets here.
///     </para>
///     <para>
///         The deserializer reads only the first document and accepts a repeated key, so the whole text is first
///         read as parsing events (no tree is built): that finds a syntax error anywhere, an alias of an anchor that
///         its document did not define, and a repeated key in any mapping, which are reported as
///         <see cref="YamlException"/> with the reason that the loader has always given for them. Only the first
///         document is used; later documents are checked but otherwise ignored. The class holds no state and is
///         thread-safe.
///     </para>
/// </remarks>
public static partial class YamlDictionaryLoader
{
    /// <summary>
    ///     The fixed nesting limit, in levels of mappings and sequences.
    /// </summary>
    private const int MaxNestingDepth = 64;

    /// <summary>
    ///     The fixed limit on the number of nodes that the aliases of a document may expand to.
    /// </summary>
    private const int MaxAliasExpansion = 100_000;

    /// <summary>
    ///     Loads the first document of the text.
    /// </summary>
    /// <remarks>
    ///     A syntax error anywhere in the text takes precedence over the other failures, because the whole text is
    ///     read before the first document is used. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <returns>
    ///     The root node of the first document, or null for an empty or comment-only text. A document that holds
    ///     only a marker (<c>---</c>) is an empty scalar.
    /// </returns>
    /// <exception cref="YamlException">
    ///     Thrown, with the reason alone as its message and the SharpYaml failure as its inner exception, when the text
    ///     is not valid YAML, is nested beyond <see cref="MaxNestingDepth"/> levels, expands
    ///     aliases beyond <see cref="MaxAliasExpansion"/> nodes, names an anchor that is not defined, or repeats a key
    ///     within one mapping.
    /// </exception>
    internal static YamlElement? LoadDocument(string yaml)
    {
        try
        {
            // Read the whole text as events first: this finds what the tree does not check
            CheckEvents(yaml);

            // Build the tree of the first document with the bounded deserializer
            var options = new YamlSerializerOptions
            {
                MaxDepth = MaxNestingDepth,
                MaxAliasExpansion = MaxAliasExpansion,
                Schema = YamlSchemaKind.Core,
            };

            return YamlSerializer.Deserialize<YamlElement>(yaml, options);
        }
        catch (YamlException ex) when (!string.IsNullOrEmpty(ex.Reason))
        {
            // The message of a SharpYaml failure starts with its own zero-based position, which the messages of this
            // tool have never shown: the failure that leaves is the reason alone, and keeps the original, with its
            // position, as the inner exception
            throw new YamlException(ex.Reason, ex);
        }
    }

    /// <summary>
    ///     Gets the name of the kind of a node, as it is named in messages.
    /// </summary>
    /// <param name="node">The node. Must not be null.</param>
    /// <returns><c>Mapping</c>, <c>Sequence</c> or <c>Scalar</c>.</returns>
    internal static string NodeType(YamlElement node) =>
        node switch
        {
            YamlMapping => "Mapping",
            YamlSequence => "Sequence",
            _ => "Scalar",
        };

    /// <summary>
    ///     Gets the keys and values of a mapping, in document order.
    /// </summary>
    /// <remarks>
    ///     SharpYaml's annotations allow a mapping to hold a null value, but loading text never produces one: a key
    ///     with no value has an empty scalar as its value. The annotation is resolved here, once, so that the readers
    ///     can rely on every value being a node. Stateless and thread-safe.
    /// </remarks>
    /// <param name="mapping">The mapping. Must not be null.</param>
    /// <returns>The key and value of each entry, in document order.</returns>
    internal static IEnumerable<(YamlElement Key, YamlElement Value)> EntriesOf(YamlMapping mapping) =>
        mapping.Select(entry => (entry.Key, entry.Value!));

    /// <summary>
    ///     Gets the text of a scalar exactly as it was written, whatever its style or type.
    /// </summary>
    /// <remarks>
    ///     <c>123</c>, <c>true</c>, <c>~</c>, and an empty value are all kept as their written text (an empty value
    ///     is the empty string). Stateless and thread-safe.
    /// </remarks>
    /// <param name="scalar">The scalar node. Must not be null.</param>
    /// <returns>The written text of the scalar.</returns>
    internal static string TextOf(YamlValue scalar) => scalar.Scalar.Value ?? string.Empty;

    /// <summary>
    ///     Determines whether a scalar is a plain scalar with no text (for example <c>key:</c>).
    /// </summary>
    /// <param name="scalar">The scalar node. Must not be null.</param>
    /// <returns>True when the scalar is unquoted and empty.</returns>
    internal static bool IsPlainEmpty(YamlValue scalar) =>
        scalar.Scalar.Style == ScalarStyle.Plain && TextOf(scalar).Length == 0;

    /// <summary>
    ///     Reads the whole text as parsing events and checks everything that the tree would not.
    /// </summary>
    /// <remarks>
    ///     The checks are made document by document in the order of the text, so the first problem found is the one
    ///     reported. Anchors belong to one document, so an alias is checked against the anchors of its own document
    ///     only; an anchor is known from the start of the node it marks, so a collection can name itself. An alias is
    ///     not a <see cref="NodeEvent"/> in SharpYaml, so it is checked explicitly, and an alias used as a mapping key
    ///     takes part in the repeated-key check as the node it stands for. Stateless and thread-safe.
    /// </remarks>
    /// <param name="yaml">The YAML text. Must not be null.</param>
    /// <exception cref="YamlException">Thrown for the first problem found.</exception>
    private static void CheckEvents(string yaml)
    {
        using var reader = new StringReader(yaml);
        var parser = Parser.CreateParser(reader, MaxNestingDepth);
        var anchors = new Dictionary<string, KeyForm>(StringComparer.Ordinal);
        var open = new Stack<OpenCollection>();
        var identities = new Identities();
        var nextId = 0;

        while (parser.MoveNext())
        {
            var current = parser.Current;
            switch (current)
            {
                // A document starts afresh: anchors do not carry from one document to the next
                case DocumentStart:
                    anchors.Clear();
                    break;

                // An alias must name an anchor that the document defined earlier, and stands for that node
                case AnchorAlias alias:
                    if (!anchors.TryGetValue(alias.Value, out var aliased))
                    {
                        throw new YamlException(alias.Start, alias.End, $"The anchor '{alias.Value}' does not exists");
                    }

                    Deliver(open, aliased, alias.Start, alias.End);
                    break;

                case Scalar scalar:
                    // A scalar is compared only as a key, or as a part of one, or through an anchor
                    var anchored = scalar.Anchor is { Length: > 0 };
                    var form = anchored || (open.Count > 0 && open.Peek().Captures())
                        ? FormOf(scalar, identities)
                        : KeyForm.None;
                    if (anchored)
                    {
                        anchors[scalar.Anchor!] = form;
                    }

                    Deliver(open, form, scalar.Start, scalar.End);
                    break;

                case MappingStart mappingStart:
                    open.Push(Begin(mappingStart, true, ++nextId, open, anchors, identities));
                    break;

                case SequenceStart sequenceStart:
                    open.Push(Begin(sequenceStart, false, ++nextId, open, anchors, identities));
                    break;

                case MappingEnd or SequenceEnd:
                    var closed = open.Pop();
                    var closedForm = closed.Close(identities);
                    if (closed.Anchor is not null)
                    {
                        anchors[closed.Anchor] = closedForm;
                    }

                    Deliver(open, closedForm, closed.Start, closed.End);
                    break;

                default:
                    break;
            }
        }
    }

    /// <summary>
    ///     Opens a mapping or a sequence.
    /// </summary>
    /// <remarks>
    ///     An anchor is known from the start of its node, as a node that nothing compares equal to yet, so a collection
    ///     can name itself. Stateless and thread-safe.
    /// </remarks>
    /// <param name="start">The event that starts the collection.</param>
    /// <param name="isMapping">Whether the collection is a mapping.</param>
    /// <param name="id">A number that identifies the collection within one read.</param>
    /// <param name="open">The collections that are open; the innermost is on top.</param>
    /// <param name="anchors">The anchors of the document so far.</param>
    /// <param name="identities">The identities of the nodes compared so far.</param>
    /// <returns>The open collection.</returns>
    private static OpenCollection Begin(
        NodeEvent start,
        bool isMapping,
        int id,
        Stack<OpenCollection> open,
        Dictionary<string, KeyForm> anchors,
        Identities identities)
    {
        var capture = start.Anchor is { Length: > 0 } || (open.Count > 0 && open.Peek().Captures());
        var collection = new OpenCollection(isMapping, start.Tag, id, capture, start.Start, start.End);
        if (start.Anchor is { Length: > 0 } anchor)
        {
            anchors[anchor] = new KeyForm(identities.Of("P" + id), "[ ... ]");
            collection.Anchor = anchor;
        }

        return collection;
    }

    /// <summary>
    ///     Gives the comparable form of a scalar.
    /// </summary>
    /// <param name="scalar">The scalar event.</param>
    /// <param name="identities">The identities of the nodes compared so far.</param>
    /// <returns>The form of the scalar: its identity is that of its tag and text.</returns>
    private static KeyForm FormOf(Scalar scalar, Identities identities)
    {
        var text = scalar.Value ?? string.Empty;
        return new KeyForm(identities.Of("S" + (scalar.Tag ?? string.Empty) + "\u0000" + text), text);
    }

    /// <summary>
    ///     Hands a completed node to the collection that holds it.
    /// </summary>
    /// <remarks>
    ///     A node of a mapping is alternately a key and a value; a key is compared with the keys that the mapping
    ///     holds already. Stateless and thread-safe.
    /// </remarks>
    /// <param name="open">The collections that are open; the innermost is on top.</param>
    /// <param name="form">The comparable form of the node.</param>
    /// <param name="start">The position where the node starts.</param>
    /// <param name="end">The position where the node ends.</param>
    /// <exception cref="YamlException">Thrown when the node is a key that its mapping holds already.</exception>
    private static void Deliver(Stack<OpenCollection> open, KeyForm form, Mark start, Mark end)
    {
        if (open.Count == 0)
        {
            return;
        }

        var parent = open.Peek();
        if (!parent.Add(form))
        {
            throw new YamlException(start, end, "Duplicate key " + form.Text);
        }
    }

    /// <summary>
    ///     How a node compares as a mapping key, and how it is named in a message.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         Two scalars are the same key when their text and their tag are the same, whether they are plain or
    ///         quoted, so <c>a</c> and <c>'a'</c> repeat each other; two sequences are the same key when their elements
    ///         are, in order; a mapping is the same key only as itself, through an alias. A sequence that names itself,
    ///         through an alias inside it, compares as itself.
    ///     </para>
    ///     <para>
    ///         The identity of a node is a number that is the same for nodes that compare equal. The identity of a
    ///         sequence is made of the identities of its elements, not of their text, so the size of what is kept for a
    ///         node does not grow with the aliases inside it: a chain of aliases that expands to millions of nodes costs
    ///         no more than the text that spells it. The text of a collection that a message names is cut short.
    ///     </para>
    /// </remarks>
    /// <param name="Identity">The number that is equal for equal keys.</param>
    /// <param name="Text">The text of the node as a message names it.</param>
    private sealed record KeyForm(int Identity, string Text)
    {
        /// <summary>The form of a node that is never compared.</summary>
        public static readonly KeyForm None = new(-1, string.Empty);
    }

    /// <summary>
    ///     The numbers that stand for the identities of the nodes of one read.
    /// </summary>
    /// <remarks>
    ///     Not thread-safe; one instance serves one read.
    /// </remarks>
    private sealed class Identities
    {
        /// <summary>The number of each identity seen so far.</summary>
        private readonly Dictionary<string, int> _numbers = new(StringComparer.Ordinal);

        /// <summary>
        ///     Gives the number of an identity, assigning the next one when it has not been seen.
        /// </summary>
        /// <param name="identity">The identity text.</param>
        /// <returns>The number, which is equal for equal identity texts.</returns>
        public int Of(string identity)
        {
            if (!_numbers.TryGetValue(identity, out var number))
            {
                number = _numbers.Count;
                _numbers.Add(identity, number);
            }

            return number;
        }
    }

    /// <summary>
    ///     A mapping or sequence whose end has not been read yet.
    /// </summary>
    /// <remarks>
    ///     Not thread-safe; one instance serves one collection of one read.
    /// </remarks>
    private sealed class OpenCollection
    {
        /// <summary>The keys seen so far, when this is a mapping.</summary>
        private readonly HashSet<int> _keys = [];

        /// <summary>The nodes held so far, kept only when the collection is compared as a key or an anchor.</summary>
        private readonly List<KeyForm> _items = [];

        /// <summary>Whether this is a mapping.</summary>
        private readonly bool _isMapping;

        /// <summary>The tag of the collection, or null.</summary>
        private readonly string? _tag;

        /// <summary>The length after which the text that names a collection stops growing.</summary>
        private const int MaxNameLength = 200;

        /// <summary>Whether the next node of a mapping is a key.</summary>
        private bool _nextIsKey = true;

        /// <summary>
        ///     Initializes a new instance of the <see cref="OpenCollection"/> class.
        /// </summary>
        /// <param name="isMapping">Whether the collection is a mapping.</param>
        /// <param name="tag">The tag of the collection, or null.</param>
        /// <param name="id">A number that identifies the collection within one read.</param>
        /// <param name="capture">Whether the nodes held are kept, so that the collection can be compared.</param>
        /// <param name="start">The position where the collection starts.</param>
        /// <param name="end">The position where its first event ends.</param>
        public OpenCollection(bool isMapping, string? tag, int id, bool capture, Mark start, Mark end)
        {
            _isMapping = isMapping;
            _tag = tag;
            Id = id;
            Capture = capture;
            Start = start;
            End = end;
        }

        /// <summary>Gets a number that identifies the collection within one read.</summary>
        public int Id { get; }

        /// <summary>Gets or sets the anchor of the collection, or null.</summary>
        public string? Anchor { get; set; }

        /// <summary>Gets the position where the collection starts.</summary>
        public Mark Start { get; }

        /// <summary>Gets the position where the first event of the collection ends.</summary>
        public Mark End { get; }

        /// <summary>Gets a value indicating whether the nodes held are kept.</summary>
        private bool Capture { get; }

        /// <summary>
        ///     Tells whether a node that starts now is compared as a key, or is part of one.
        /// </summary>
        /// <returns>True when the nodes of this collection are kept for comparison.</returns>
        public bool Captures() => Capture || (_isMapping && _nextIsKey);

        /// <summary>
        ///     Takes the next node of the collection.
        /// </summary>
        /// <param name="form">The comparable form of the node.</param>
        /// <returns>
        ///     False when the node is a key that the mapping holds already; true otherwise.
        /// </returns>
        public bool Add(KeyForm form)
        {
            var isKey = _isMapping && _nextIsKey;
            if (_isMapping)
            {
                _nextIsKey = !_nextIsKey;
            }

            if (Capture)
            {
                _items.Add(form);
            }

            return !isKey || _keys.Add(form.Identity);
        }

        /// <summary>
        ///     Closes the collection and gives its comparable form.
        /// </summary>
        /// <param name="identities">The identities of the nodes compared so far.</param>
        /// <returns>The comparable form of the whole collection.</returns>
        public KeyForm Close(Identities identities)
        {
            // A mapping is only ever the same key as itself
            if (_isMapping)
            {
                return new KeyForm(identities.Of("M" + Id), Name(_items, pairs: true));
            }

            var identity = new StringBuilder("Q").Append(_tag ?? string.Empty).Append('\u0000');
            foreach (var item in _items)
            {
                identity.Append(item.Identity).Append(',');
            }

            return new KeyForm(identities.Of(identity.ToString()), Name(_items, pairs: false));
        }

        /// <summary>
        ///     Names the nodes of a collection the way a message does.
        /// </summary>
        /// <param name="items">The nodes held.</param>
        /// <param name="pairs">True for a mapping, whose nodes are keys and values in turn.</param>
        /// <returns>The nodes in flow style.</returns>
        private static string Name(List<KeyForm> items, bool pairs)
        {
            // The text is cut short, so that naming a collection of collections stays small
            var text = new StringBuilder(pairs ? "{ " : "[ ");
            for (var i = 0; i < items.Count; i++)
            {
                if (text.Length > MaxNameLength)
                {
                    text.Append("...");
                    break;
                }

                // A mapping names a key and its value as one entry
                if (i > 0)
                {
                    text.Append(pairs && i % 2 == 1 ? ": " : ", ");
                }

                text.Append(items[i].Text);
            }

            return text.Append(pairs ? " }" : " ]").ToString();
        }
    }
}
