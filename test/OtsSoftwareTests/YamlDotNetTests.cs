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

using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the YamlDotNet OTS package: they pin the parsing features that both YAML readers of the
///     DictionaryMarkCore library (the dictionary loader and the configuration file reader) rely on, by calling the
///     YamlDotNet representation model directly, so that a library update that changes them is noticed.
/// </summary>
public class YamlDotNetTests
{
    /// <summary>
    ///     Parses YAML text the way both readers of the library do: a <see cref="YamlStream"/> loaded from a
    ///     <see cref="StringReader"/>.
    /// </summary>
    /// <param name="text">The YAML text.</param>
    /// <returns>The loaded stream.</returns>
    private static YamlStream Load(string text)
    {
        var yaml = new YamlStream();
        using var reader = new StringReader(text);
        yaml.Load(reader);
        return yaml;
    }

    /// <summary>
    ///     Parses YAML text and returns the root node of its first document as a mapping.
    /// </summary>
    /// <param name="text">The YAML text of a document whose root is a mapping.</param>
    /// <returns>The root mapping.</returns>
    private static YamlMappingNode LoadRootMapping(string text) =>
        Assert.IsType<YamlMappingNode>(Assert.Single(Load(text).Documents).RootNode);

    /// <summary>
    ///     Validates that a block mapping of scalar keys to scalar values loads as a mapping node whose children keep
    ///     the keys and values of the document in document order.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_BlockMapping_LoadsScalarKeysAndValuesInOrder()
    {
        // Arrange: a block mapping of three terms whose order is not alphabetical
        const string text = "zebra: A striped animal.\napple: A fruit.\nmango: Another fruit.\n";

        // Act: load the text and read the scalar keys and values of the root mapping
        var root = LoadRootMapping(text);
        var pairs = root.Children
            .Select(pair => (Key: Assert.IsType<YamlScalarNode>(pair.Key).Value, Value: Assert.IsType<YamlScalarNode>(pair.Value).Value))
            .ToList();

        // Assert: every key and value is a scalar, in the order of the document
        Assert.Equal(
            [("zebra", "A striped animal."), ("apple", "A fruit."), ("mango", "Another fruit.")],
            pairs);
    }

    /// <summary>
    ///     Validates that a block mapping nested as the value of a key loads as a mapping node with its own scalar
    ///     keys and values.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_NestedBlockMapping_LoadsMappingNode()
    {
        // Arrange: a term whose value is a block mapping of fields
        const string text = "API:\n  definition: Application Programming Interface\n  visible: false\n";

        // Act: load the text and read the value of the term
        var entry = Assert.IsType<YamlMappingNode>(LoadRootMapping(text).Children[new YamlScalarNode("API")]);

        // Assert: the nested value is a mapping whose fields are scalars in document order
        Assert.Equal(
            [("definition", "Application Programming Interface"), ("visible", "false")],
            entry.Children.Select(pair => (((YamlScalarNode)pair.Key).Value, ((YamlScalarNode)pair.Value).Value)));
    }

    /// <summary>
    ///     Validates that a flow mapping nested as the value of a key loads as a mapping node, as a block mapping
    ///     does.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_NestedFlowMapping_LoadsMappingNode()
    {
        // Arrange: a deprecated term whose value is a flow mapping
        const string text = "utilize: { use: use, where: in general prose }\n";

        // Act: load the text and read the value of the term
        var entry = Assert.IsType<YamlMappingNode>(LoadRootMapping(text).Children[new YamlScalarNode("utilize")]);

        // Assert: the flow mapping is a mapping node with both fields
        Assert.Equal(
            [("use", "use"), ("where", "in general prose")],
            entry.Children.Select(pair => (((YamlScalarNode)pair.Key).Value, ((YamlScalarNode)pair.Value).Value)));
    }

    /// <summary>
    ///     Validates that block and flow sequences load as sequence nodes whose scalar items keep the order of the
    ///     document.
    /// </summary>
    /// <param name="text">The YAML text of a mapping whose <c>items</c> key holds a sequence.</param>
    [Theory]
    [InlineData("items:\n  - noun\n  - verb\n  - adjective\n")]
    [InlineData("items: [noun, verb, adjective]\n")]
    public void YamlDotNet_YamlStream_Sequence_LoadsScalarItemsInOrder(string text)
    {
        // Arrange: (the sequence is given by the theory data)

        // Act: load the text and read the value of the items key
        var items = Assert.IsType<YamlSequenceNode>(LoadRootMapping(text).Children[new YamlScalarNode("items")]);

        // Assert: the sequence holds the scalar items in document order
        Assert.Equal(
            ["noun", "verb", "adjective"],
            items.Children.Select(item => Assert.IsType<YamlScalarNode>(item).Value));
    }

    /// <summary>
    ///     Validates that a sequence of block mappings, as the table jobs of a configuration file are written, loads
    ///     as a sequence node whose items are mapping nodes.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_SequenceOfMappings_LoadsMappingItems()
    {
        // Arrange: a tables key holding two mappings, the second with a nested sequence value
        const string text =
            "tables:\n" +
            "  - input: one.yaml\n" +
            "    output: one.md\n" +
            "  - input: [a.yaml, b.yaml]\n" +
            "    output: two.md\n";

        // Act: load the text and read the items of the tables sequence
        var tables = Assert.IsType<YamlSequenceNode>(LoadRootMapping(text).Children[new YamlScalarNode("tables")]);
        var jobs = tables.Children.Select(item => Assert.IsType<YamlMappingNode>(item)).ToList();

        // Assert: two mapping items, the first with a scalar input and the second with a sequence input
        Assert.Equal(2, jobs.Count);
        Assert.Equal("one.yaml", Assert.IsType<YamlScalarNode>(jobs[0].Children[new YamlScalarNode("input")]).Value);
        Assert.Equal(
            ["a.yaml", "b.yaml"],
            Assert.IsType<YamlSequenceNode>(jobs[1].Children[new YamlScalarNode("input")]).Children
                .Select(item => ((YamlScalarNode)item).Value));
    }

    /// <summary>
    ///     Validates that numbers and booleans load as scalar nodes that keep their text as written, without
    ///     conversion, so that the readers apply their own rules to it.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlScalarNode_NumbersAndBooleans_KeepsTextAsWritten()
    {
        // Arrange: values that a typed reader would convert
        const string text = "depth: 02\nwidth: 1.50\nvisible: False\nflag: yes\n";

        // Act: load the text and read the text of each value
        var values = LoadRootMapping(text).Children
            .Select(pair => Assert.IsType<YamlScalarNode>(pair.Value).Value)
            .ToList();

        // Assert: each value keeps its exact text
        Assert.Equal(["02", "1.50", "False", "yes"], values);
    }

    /// <summary>
    ///     Validates that an empty value, <c>~</c>, and an unquoted <c>null</c> load as plain scalars, so that the
    ///     readers can recognize them as null.
    /// </summary>
    /// <param name="text">The YAML text of a mapping whose <c>key</c> holds an unquoted null form.</param>
    /// <param name="expected">The text of the scalar.</param>
    [Theory]
    [InlineData("key:\n", "")]
    [InlineData("key: ~\n", "~")]
    [InlineData("key: null\n", "null")]
    public void YamlDotNet_YamlScalarNode_UnquotedNullForms_HavePlainStyle(string text, string expected)
    {
        // Arrange: (the null form is given by the theory data)

        // Act: load the text and read the value of the key
        var value = Assert.IsType<YamlScalarNode>(LoadRootMapping(text).Children[new YamlScalarNode("key")]);

        // Assert: the scalar is plain and keeps the written text (an empty value has empty text)
        Assert.Equal(ScalarStyle.Plain, value.Style);
        Assert.Equal(expected, value.Value ?? string.Empty);
    }

    /// <summary>
    ///     Validates that a quoted <c>null</c> loads as a quoted scalar, so that the readers keep it as the text
    ///     "null" instead of treating it as null.
    /// </summary>
    /// <param name="text">The YAML text of a mapping whose <c>key</c> holds a quoted null.</param>
    /// <param name="style">The expected style of the scalar.</param>
    [Theory]
    [InlineData("key: 'null'\n", ScalarStyle.SingleQuoted)]
    [InlineData("key: \"null\"\n", ScalarStyle.DoubleQuoted)]
    public void YamlDotNet_YamlScalarNode_QuotedNull_HasQuotedStyle(string text, ScalarStyle style)
    {
        // Arrange: (the quoted null is given by the theory data)

        // Act: load the text and read the value of the key
        var value = Assert.IsType<YamlScalarNode>(LoadRootMapping(text).Children[new YamlScalarNode("key")]);

        // Assert: the scalar has the quoted style and the text "null"
        Assert.Equal(style, value.Style);
        Assert.Equal("null", value.Value);
    }

    /// <summary>
    ///     Validates that a syntax error throws a <see cref="YamlException"/> whose start mark gives the 1-based line
    ///     and column of the error, and whose message the readers can pass on.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_SyntaxError_ThrowsYamlExceptionWithLineAndColumn()
    {
        // Arrange: a flow sequence on the second line closed by a stray brace instead of a bracket
        const string text = "first: ok\nsecond: [a, b}\n";

        // Act: load the text and capture the exception
        var exception = Assert.ThrowsAny<YamlException>(() => Load(text));

        // Assert: the error is placed on the 1-based line and column of the stray brace, and has a message
        Assert.Equal((2L, 14L), (exception.Start.Line, exception.Start.Column));
        Assert.False(string.IsNullOrWhiteSpace(exception.Message));
    }

    /// <summary>
    ///     Validates that a document whose first lines are correct and whose error is on a known line reports the line
    ///     and column of the error exactly.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_BadIndentation_ReportsLineAndColumnOfError()
    {
        // Arrange: a mapping whose third line has a key indented deeper than its siblings after a scalar value
        const string text = "first: one\nsecond: two\n   third: three\n";

        // Act: load the text and capture the exception
        var exception = Assert.ThrowsAny<YamlException>(() => Load(text));

        // Assert: the error is reported on the third line, at the colon after the over-indented key, where a mapping
        // value is not allowed
        Assert.Equal((3L, 9L), (exception.Start.Line, exception.Start.Column));
    }

    /// <summary>
    ///     Validates that empty text and text with only a comment load with no document, so that the readers can
    ///     report an empty file.
    /// </summary>
    /// <param name="text">The YAML text without content.</param>
    [Theory]
    [InlineData("")]
    [InlineData("# only a comment\n")]
    public void YamlDotNet_YamlStream_NoContent_LoadsNoDocument(string text)
    {
        // Arrange: (the text is given by the theory data)

        // Act: load the text
        var yaml = Load(text);

        // Assert: there is no document
        Assert.Empty(yaml.Documents);
    }

    /// <summary>
    ///     Validates that a mapping that repeats a key throws a <see cref="YamlException"/> placed on the repeated
    ///     key, so that neither reader silently keeps one of the values.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_DuplicateKey_ThrowsYamlException()
    {
        // Arrange: the key 'tables' written twice
        const string text = "depth: 2\ntables: []\ntables: []\n";

        // Act: load the text and capture the exception
        var exception = Assert.ThrowsAny<YamlException>(() => Load(text));

        // Assert: the error is reported on the line of the repeated key
        Assert.Equal(3, exception.Start.Line);
    }

    /// <summary>
    ///     Validates that keys differing only in letter case are distinct keys for the parser, so that the
    ///     case-insensitive duplicate check of the dictionary loader is its own rule and not the parser's.
    /// </summary>
    [Fact]
    public void YamlDotNet_YamlStream_KeysDifferingInCase_LoadsBothKeys()
    {
        // Arrange: two keys that differ only in letter case
        const string text = "API: one\napi: two\n";

        // Act: load the text
        var root = LoadRootMapping(text);

        // Assert: both keys are kept
        Assert.Equal(2, root.Children.Count);
    }
}
