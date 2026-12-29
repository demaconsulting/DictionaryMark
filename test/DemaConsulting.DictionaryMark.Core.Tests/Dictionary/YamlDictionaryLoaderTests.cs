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
using SharpYaml;

namespace DemaConsulting.DictionaryMark.Core.Tests.Dictionary;

/// <summary>
///     Unit tests for the YamlDictionaryLoader class.
/// </summary>
public class YamlDictionaryLoaderTests
{
    /// <summary>
    ///     Test that a valid flat YAML file is loaded correctly.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_ValidFlatYaml_ReturnsEntries()
    {
        // Arrange: create a temporary YAML file with two entries
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, "Term1: Definition1\nTerm2: Definition2\n");

            // Act: load the YAML file
            var entries = YamlDictionaryLoader.Load(tmpFile);

            // Assert: two entries returned in file order with correct values
            Assert.Equal(2, entries.Count);
            Assert.Equal("Term1", entries[0].Term);
            Assert.Equal("Definition1", entries[0].Definition);
            Assert.Equal("Term2", entries[1].Term);
            Assert.Equal("Definition2", entries[1].Definition);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>
    ///     Test that an empty file returns an empty list.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_EmptyFile_ReturnsEmptyList()
    {
        // Arrange: create an empty temporary file
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, "");

            // Act: load the empty YAML file
            var entries = YamlDictionaryLoader.Load(tmpFile);

            // Assert: empty list returned
            Assert.Empty(entries);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>
    ///     Test that a non-existent file throws FileNotFoundException.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_NonExistentFile_ThrowsFileNotFoundException()
    {
        // Arrange: a path that does not exist on disk
        var path = Path.Combine(Path.GetTempPath(), "nonexistent_dictionarymark_test_file.yaml");

        // Act / Assert: loading a non-existent file throws FileNotFoundException
        Assert.Throws<FileNotFoundException>(() => YamlDictionaryLoader.Load(path));
    }

    /// <summary>
    ///     Test that nested YAML throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_NestedYaml_ThrowsInvalidOperationException()
    {
        // Arrange: create a temporary YAML file with a nested structure
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, "Term1:\n  nested: value\n");

            // Act / Assert: loading nested YAML throws InvalidOperationException
            Assert.Throws<InvalidEntryException>(() => YamlDictionaryLoader.Load(tmpFile));
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>
    ///     Test that a YAML list (sequence) throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_ListYaml_ThrowsInvalidOperationException()
    {
        // Arrange: create a temporary YAML file with a sequence (list) root node
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, "- item1\n- item2\n");

            // Act / Assert: loading a YAML list throws InvalidOperationException, which names no term
            var ex = Assert.Throws<InvalidOperationException>(() => YamlDictionaryLoader.Load(tmpFile));
            Assert.IsNotType<InvalidEntryException>(ex);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>
    ///     Test that a single entry YAML file is loaded correctly.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_SingleEntry_ReturnsOneEntry()
    {
        // Arrange: create a temporary YAML file with a single entry
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, "API: Application Programming Interface\n");

            // Act: load the YAML file
            var entries = YamlDictionaryLoader.Load(tmpFile);

            // Assert: single entry with correct term and definition
            Assert.Single(entries);
            Assert.Equal("API", entries[0].Term);
            Assert.Equal("Application Programming Interface", entries[0].Definition);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>
    ///     Test that null filePath throws ArgumentNullException.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_NullFilePath_ThrowsArgumentNullException()
    {
        // Arrange: null is the file path argument

        // Act / Assert: passing null throws ArgumentNullException
        Assert.Throws<ArgumentNullException>(() => YamlDictionaryLoader.Load(null!));
    }

    /// <summary>
    ///     Test that a YAML file with a duplicate key throws InvalidOperationException.
    /// </summary>
    [Fact]
    public void YamlDictionaryLoader_Load_DuplicateKey_ThrowsInvalidOperationException()
    {
        // Arrange: create a temporary YAML file with a duplicate key (case-insensitive)
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, "Term1: Definition1\nterm1: AnotherDefinition\n");

            // Act / Assert: loading YAML with duplicate keys throws InvalidOperationException
            Assert.Throws<InvalidEntryException>(() => YamlDictionaryLoader.Load(tmpFile));
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>Loads YAML text through a temporary file.</summary>
    private static IReadOnlyList<DictionaryEntry> LoadText(string yaml)
    {
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, yaml);
            return YamlDictionaryLoader.Load(tmpFile);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>Loads deprecated-term YAML text through a temporary file.</summary>
    private static IReadOnlyList<DeprecatedEntry> LoadDeprecatedText(string yaml)
    {
        var tmpFile = Path.GetTempFileName();
        try
        {
            File.WriteAllText(tmpFile, yaml);
            return YamlDictionaryLoader.LoadDeprecated(tmpFile);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>Test that a plain string value loads with default metadata.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_PlainString_HasDefaultMetadata()
    {
        // Act: load a plain-string entry
        var entry = Assert.Single(LoadText("EMI: Electromagnetic Interference.\n"));

        // Assert: noun, no variants, visible, source is the full path
        Assert.Equal(["noun"], entry.Pos);
        Assert.Empty(entry.Variants);
        Assert.True(entry.Visible);
        Assert.True(Path.IsPathRooted(entry.Source));
    }

    /// <summary>Test that an object entry with every field loads.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_ObjectEntry_ReadsAllFields()
    {
        // Act: load an object entry using a list of pos values and variants
        var entry = Assert.Single(LoadText(
            "bleed valve:\n  definition: A valve that releases trapped air.\n  pos: [Noun, verb]\n  variants: [bleed-valve, Bleed-Valve, ' bleed  valve ']\n  visible: false\n"));

        // Assert: all fields are read, normalized and de-duplicated
        Assert.Equal("A valve that releases trapped air.", entry.Definition);
        Assert.Equal(["noun", "verb"], entry.Pos);
        Assert.Equal(["bleed-valve", "bleed valve"], entry.Variants);
        Assert.False(entry.Visible);
    }

    /// <summary>Test that pos may be a single string.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_PosString_Accepted()
    {
        // Act: load an entry with a single pos string, a single variants string and a plain boolean
        var entry = Assert.Single(LoadText("Acme:\n  definition: A company.\n  pos: Proper-Noun\n  variants: Acme Corp\n  visible: false\n"));

        // Assert: values are normalized
        Assert.Equal(["proper-noun"], entry.Pos);
        Assert.Equal(["Acme Corp"], entry.Variants);
        Assert.False(entry.Visible);
    }

    /// <summary>Test that terms are whitespace-normalized.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_Term_IsWhitespaceNormalized()
    {
        // Act: load a term with extra internal whitespace
        var entry = Assert.Single(LoadText("\"  Test   Mode \": A mode.\n"));

        // Assert: collapsed and trimmed
        Assert.Equal("Test Mode", entry.Term);
    }

    /// <summary>Test that an empty definition string is an error.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_EmptyDefinitionString_ThrowsNamingTermAndFile()
    {
        // Act / Assert: an empty plain-string definition is rejected naming the term
        var ex = Assert.Throws<InvalidEntryException>(() => LoadText("Zorbix: \"\"\n"));
        Assert.Contains("Term 'Zorbix'", ex.Message);
        Assert.Contains("'definition' is required", ex.Message);
    }

    /// <summary>Test that a null value is an error.</summary>
    [Theory]
    [InlineData("Zorbix:\n")]
    [InlineData("Zorbix: ~\n")]
    [InlineData("Zorbix: null\n")]
    public void YamlDictionaryLoader_Load_NullValue_Throws(string yaml)
    {
        // Act / Assert: a null entry value is an error
        var ex = Assert.Throws<InvalidEntryException>(() => LoadText(yaml));
        Assert.Contains("Term 'Zorbix'", ex.Message);
    }

    /// <summary>Test that an object entry without a definition is an error even when hidden.</summary>
    [Theory]
    [InlineData("prime:\n  pos: verb\n")]
    [InlineData("prime:\n  pos: verb\n  visible: false\n")]
    [InlineData("prime:\n  definition: \"\"\n  visible: false\n")]
    [InlineData("prime:\n  definition:\n  visible: false\n")]
    public void YamlDictionaryLoader_Load_ObjectWithoutDefinition_Throws(string yaml)
    {
        // Act / Assert: definition is required regardless of visibility
        var ex = Assert.Throws<InvalidEntryException>(() => LoadText(yaml));
        Assert.Contains("Term 'prime'", ex.Message);
        Assert.Contains("definition", ex.Message);
    }

    /// <summary>Test that the failure of an invalid entry carries the term of the entry.</summary>
    [Theory]
    [InlineData(false, "Zorbix: \"\"\n", "Zorbix")]
    [InlineData(false, "Term1: a\nterm1: b\n", "term1")]
    [InlineData(false, "prime:\n  definition: x\n  visibility: false\n", "prime")]
    [InlineData(false, "prime:\n  pos: verb\n", "prime")]
    [InlineData(false, "a: [x, y]\n", "a")]
    [InlineData(false, "a:\n  definition: x\n  visible: maybe\n", "a")]
    [InlineData(true, "a: b\n", "a")]
    [InlineData(true, "a: { use: b, definition: c }\n", "a")]
    [InlineData(true, "a: { where: Product A }\n", "a")]
    [InlineData(true, "a: { use: \"\" }\n", "a")]
    [InlineData(true, "a: { use: b }\nA: { use: c }\n", "A")]
    public void YamlDictionaryLoader_Load_InvalidEntry_ExceptionCarriesTerm(bool deprecated, string yaml, string term)
    {
        // Act: load a file with an entry that is invalid in one of the ways the loader names a term for
        var ex = Assert.Throws<InvalidEntryException>(() => deprecated ? LoadDeprecatedText(yaml) : LoadText(yaml));

        // Assert: the exception carries the term, and the message names it too
        Assert.Equal(term, ex.Term);
        Assert.Contains($"'{term}'", ex.Message);
    }

    /// <summary>Test that an unknown key is an error naming the key.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_UnknownKey_Throws()
    {
        // Act / Assert: a typo'd key is rejected
        var ex = Assert.Throws<InvalidEntryException>(() => LoadText("prime:\n  definition: x\n  visibility: false\n"));
        Assert.Contains("unknown key 'visibility'", ex.Message);
        Assert.Contains("allowed keys are definition, pos, variants, visible", ex.Message);
    }

    /// <summary>Test that invalid pos, visible and variants values are errors.</summary>
    [Theory]
    [InlineData("a:\n  definition: x\n  pos: gerund\n", "'pos' has unsupported value 'gerund'")]
    [InlineData("a:\n  definition: x\n  pos: []\n", "'pos' must not be empty")]
    [InlineData("a:\n  definition: x\n  pos:\n", "'pos' must be")]
    [InlineData("a:\n  definition: x\n  visible: maybe\n", "'visible' must be true or false")]
    [InlineData("a:\n  definition: x\n  variants: {a: b}\n", "'variants' must be")]
    [InlineData("a:\n  definition: [x]\n", "'definition' must be a string")]
    public void YamlDictionaryLoader_Load_InvalidFieldValue_Throws(string yaml, string expected)
    {
        // Act / Assert: the error names the field problem
        var ex = Assert.Throws<InvalidEntryException>(() => LoadText(yaml));
        Assert.Contains(expected, ex.Message);
    }

    /// <summary>Test that an empty term is an error.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_EmptyTerm_Throws()
    {
        // Act / Assert: an empty term is no single term, so the failure carries none
        var ex = Assert.Throws<InvalidOperationException>(() => LoadText("\" \": x\n"));
        Assert.IsNotType<InvalidEntryException>(ex);
        Assert.Contains("contains an empty term", ex.Message);
    }

    /// <summary>Test that a sequence value is an error.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_SequenceValue_Throws()
    {
        // Act / Assert
        var ex = Assert.Throws<InvalidEntryException>(() => LoadText("a: [x, y]\n"));
        Assert.Contains("must be a definition string or an object", ex.Message);
    }

    /// <summary>Test that deprecated entries load with use and optional where.</summary>
    [Fact]
    public void YamlDictionaryLoader_LoadDeprecated_ValidEntries_ReturnsEntries()
    {
        // Act
        var entries = LoadDeprecatedText("bench mode: { use: Test Mode, where: Product A }\nE-stop: { use: emergency stop }\n");

        // Assert
        Assert.Equal(2, entries.Count);
        Assert.Equal("Test Mode", entries[0].Use);
        Assert.Equal("Product A", entries[0].Where);
        Assert.Null(entries[1].Where);
    }

    /// <summary>Test that deprecated entries without use, with unknown keys or non-objects are errors.</summary>
    [Theory]
    [InlineData("a: { where: Product A }\n", "must have a non-empty 'use' value")]
    [InlineData("a: { use: \"\" }\n", "must have a non-empty 'use' value")]
    [InlineData("a: { use: b, definition: c }\n", "unknown key 'definition'; allowed keys are use, where")]
    [InlineData("a: b\n", "must be an object with 'use' and optional 'where'")]
    public void YamlDictionaryLoader_LoadDeprecated_Invalid_Throws(string yaml, string expected)
    {
        // Act / Assert
        var ex = Assert.Throws<InvalidEntryException>(() => LoadDeprecatedText(yaml));
        Assert.Contains("Deprecated term 'a'", ex.Message);
        Assert.Contains(expected, ex.Message);
    }

    /// <summary>
    ///     Gets the encodings the content overloads must decode as the path overloads do: UTF-8 without and with a
    ///     byte order mark, and UTF-16 little-endian with a byte order mark.
    /// </summary>
    /// <returns>The encoding names.</returns>
    public static TheoryData<string> ContentEncodings() => ["utf-8", "utf-8-bom", "utf-16le-bom"];

    /// <summary>
    ///     Writes text to a file in an encoding and returns the bytes written.
    /// </summary>
    /// <param name="path">The file path.</param>
    /// <param name="text">The text.</param>
    /// <param name="encoding">The encoding name from <see cref="ContentEncodings"/>.</param>
    /// <returns>The bytes of the file.</returns>
    private static byte[] WriteEncoded(string path, string text, string encoding)
    {
        System.Text.Encoding chosen = encoding switch
        {
            "utf-8-bom" => new System.Text.UTF8Encoding(true),
            "utf-16le-bom" => new System.Text.UnicodeEncoding(false, true),
            _ => new System.Text.UTF8Encoding(false),
        };
        var bytes = chosen.GetPreamble().Concat(chosen.GetBytes(text)).ToArray();
        File.WriteAllBytes(path, bytes);
        return bytes;
    }

    /// <summary>
    ///     Test that loading approved terms from the bytes of a file gives the same entries as loading the file by
    ///     path, for each supported encoding.
    /// </summary>
    /// <param name="encoding">The encoding name.</param>
    [Theory]
    [MemberData(nameof(ContentEncodings))]
    public void YamlDictionaryLoader_Load_Content_EqualsPathOverload(string encoding)
    {
        // Arrange: a file with a non-ASCII definition
        var tmpFile = Path.GetTempFileName();
        try
        {
            var bytes = WriteEncoded(tmpFile, "Café: A small restaurant\nAPI:\n  definition: Interface\n  pos: noun\n", encoding);

            // Act
            var fromPath = YamlDictionaryLoader.Load(tmpFile);
            var fromContent = YamlDictionaryLoader.Load(tmpFile, bytes);

            // Assert: the same entries, with the same source
            Assert.Equal(
                fromPath.Select(e => (e.Term, e.Definition, string.Join(",", e.Pos), string.Join(",", e.Variants), e.Visible, e.Source)),
                fromContent.Select(e => (e.Term, e.Definition, string.Join(",", e.Pos), string.Join(",", e.Variants), e.Visible, e.Source)));
            Assert.Equal("Café", fromContent[0].Term);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>
    ///     Test that loading deprecated terms from the bytes of a file gives the same entries as loading the file by
    ///     path, for each supported encoding.
    /// </summary>
    /// <param name="encoding">The encoding name.</param>
    [Theory]
    [MemberData(nameof(ContentEncodings))]
    public void YamlDictionaryLoader_LoadDeprecated_Content_EqualsPathOverload(string encoding)
    {
        // Arrange
        var tmpFile = Path.GetTempFileName();
        try
        {
            var bytes = WriteEncoded(tmpFile, "bench mode: { use: Test Mode, where: Café menu }\n", encoding);

            // Act
            var fromPath = YamlDictionaryLoader.LoadDeprecated(tmpFile);
            var fromContent = YamlDictionaryLoader.LoadDeprecated(tmpFile, bytes);

            // Assert
            Assert.Equal(
                fromPath.Select(e => (e.Term, e.Use, e.Where, e.Source)),
                fromContent.Select(e => (e.Term, e.Use, e.Where, e.Source)));
            Assert.Equal("Café menu", fromContent[0].Where);
        }
        finally
        {
            File.Delete(tmpFile);
        }
    }

    /// <summary>Test that a syntax error is a YamlException whose message is the reason alone, with the position inside.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_SyntaxError_ThrowsYamlExceptionWithReasonOnly()
    {
        // Act: load text that is not valid YAML
        var ex = Assert.Throws<YamlException>(() => LoadText("Alpha: [unclosed\n"));

        // Assert: the message is the reason, without the parser's own zero-based position, which the inner exception keeps
        Assert.False(string.IsNullOrWhiteSpace(ex.Message));
        Assert.DoesNotContain("Lin:", ex.Message);
        var inner = Assert.IsAssignableFrom<YamlException>(ex.InnerException);
        Assert.Equal(ex.Message, inner.Reason);
    }

    /// <summary>Test that a key repeated in a mapping, at any level and in any spelling, is a YamlException.</summary>
    /// <param name="yaml">The YAML text.</param>
    [Theory]
    [InlineData("a: one\na: two\n")]
    [InlineData("a: one\n'a': two\n")]
    [InlineData("1: one\n\"1\": two\n")]
    [InlineData("&k a: one\n*k : two\n")]
    [InlineData("t:\n  definition: D\n  definition: E\n")]
    [InlineData("t: {definition: D, definition: E}\n")]
    [InlineData("? [a, b]\n: one\n? [a, b]\n: two\n")]
    [InlineData("? &s [a]\n: one\n? *s\n: two\n")]
    public void YamlDictionaryLoader_Load_RepeatedKey_ThrowsYamlException(string yaml)
    {
        // Act / Assert: the repeated key is a YAML error, whatever its spelling or depth
        var ex = Assert.Throws<YamlException>(() => LoadText(yaml));
        Assert.StartsWith("Duplicate key", ex.Message);
    }

    /// <summary>Test that keys that differ by tag or by shape are not repeated keys.</summary>
    /// <param name="yaml">The YAML text.</param>
    [Theory]
    [InlineData("!!str a: one\na: two\n")]
    [InlineData("? [a, b]\n: one\n? [b, a]\n: two\n")]
    [InlineData("? {a: 1}\n: one\n? {a: 1}\n: two\n")]
    [InlineData("? [a]\n: one\na: two\n")]
    public void YamlDictionaryLoader_Load_KeysThatDiffer_AreNotRepeatedKeys(string yaml)
    {
        // Act / Assert: no YAML error; the entries are rejected later, as before, by the checks of the loader; a key that
        // is not a scalar names no term, so only the repeated scalar key carries one
        var ex = Assert.ThrowsAny<InvalidOperationException>(() => LoadText(yaml));
        Assert.Equal(yaml.StartsWith("!!str", StringComparison.Ordinal), ex is InvalidEntryException);
    }

    /// <summary>Test that an alias of an anchor that the document did not define is a YamlException.</summary>
    /// <param name="yaml">The YAML text.</param>
    [Theory]
    [InlineData("a: *nope\n")]
    [InlineData("*nope : x\n")]
    public void YamlDictionaryLoader_Load_UnknownAnchor_ThrowsYamlException(string yaml)
    {
        // Act / Assert: the alias names no anchor of its document
        var ex = Assert.Throws<YamlException>(() => LoadText(yaml));
        Assert.Contains("anchor", ex.Message);
    }

    /// <summary>Test that an alias of a scalar and of a mapping stands for the node it names.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_Aliases_ShareTheNamedNode()
    {
        // Act: load a scalar anchor and a mapping anchor, each used twice
        var entries = LoadText("base: &x Shared definition\nother: *x\ntmpl: &m\n  definition: D\n  pos: verb\ncopy: *m\n");

        // Assert: each alias reads as the node it names
        Assert.Equal(["Shared definition", "Shared definition", "D", "D"], entries.Select(e => e.Definition));
        Assert.Equal(["verb"], entries[3].Pos);
    }

    /// <summary>Test that a merge key is an ordinary key, not a merge.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_MergeKey_IsNotExpanded()
    {
        // Act / Assert: the merge key is an unknown field of the entry, so the entry is invalid
        var ex = Assert.Throws<InvalidEntryException>(() =>
            LoadText("base: &b\n  definition: D\nderived:\n  <<: *b\n  visible: false\n"));
        Assert.Contains("unknown key '<<'", ex.Message);
    }

    /// <summary>Test that a second document is a YamlException at the place where it starts, whatever it holds.</summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="line">The zero-based line where the second document starts.</param>
    [Theory]
    [InlineData("a: one\n---\nb: two\n", 1)]
    [InlineData("a: one\n...\n---\nb: two\n", 2)]
    [InlineData("a: one\n---\n", 1)]
    [InlineData("a: one\n---\nb: [\n", 1)]
    [InlineData("a: one\n---\nb: 1\nb: 2\n", 1)]
    [InlineData("a: &x 1\n---\nb: *x\n", 1)]
    public void YamlDictionaryLoader_Load_SecondDocument_ThrowsYamlExceptionAtItsStart(string yaml, int line)
    {
        // Act: load text that holds a second document, valid, empty, malformed, repeating a key or aliasing the first
        var ex = Assert.Throws<YamlException>(() => LoadText(yaml));

        // Assert: the reason is the parser's own words, and the failure is where the second document starts
        Assert.Equal("Expected 'StreamEnd', got 'DocumentStart'", ex.Message);
        var inner = Assert.IsAssignableFrom<YamlException>(ex.InnerException);
        Assert.Equal(line, inner.Start.Line);
        Assert.Throws<YamlException>(() => LoadDeprecatedText(yaml));
    }

    /// <summary>Test that a document end marker alone does not make a second document.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_DocumentMarkers_AreOneDocument()
    {
        // Act: one document with an explicit start and end marker
        var entries = LoadText("---\na: one\n...\n");

        // Assert: the document is read
        Assert.Equal("a", Assert.Single(entries).Term);
    }

    /// <summary>Test that a tag outside the Core schema is a YamlException that names the tag.</summary>
    /// <param name="yaml">The YAML text.</param>
    /// <param name="tag">The resolved tag that the message names.</param>
    [Theory]
    [InlineData("a: !foo x\n", "!foo")]
    [InlineData("a: !!timestamp 2001-01-01\n", "tag:yaml.org,2002:timestamp")]
    [InlineData("a: !!binary aGk=\n", "tag:yaml.org,2002:binary")]
    [InlineData("a: !!set {x}\n", "tag:yaml.org,2002:set")]
    [InlineData("!!pairs\na: x\n", "tag:yaml.org,2002:pairs")]
    [InlineData("!custom a: x\n", "!custom")]
    [InlineData("a:\n  definition: x\n  pos: !local noun\n", "!local")]
    public void YamlDictionaryLoader_Load_TagOutsideCoreSchema_ThrowsYamlException(string yaml, string tag)
    {
        // Act / Assert: the tag is refused, and so is it by the deprecated-terms reader
        var ex = Assert.Throws<YamlException>(() => LoadText(yaml));
        Assert.Equal($"Encountered an unresolved tag '{tag}'", ex.Message);
        Assert.Throws<YamlException>(() => LoadDeprecatedText(yaml));
    }

    /// <summary>Test that a Core tag that does not match its value is a YamlException, so a tag never converts a value.</summary>
    /// <param name="value">The tagged value.</param>
    [Theory]
    [InlineData("!!int abc")]
    [InlineData("!!int 1_000")]
    [InlineData("!!int 0b11")]
    [InlineData("!!int 1:30")]
    [InlineData("!!int ''")]
    [InlineData("!!int 1.5")]
    [InlineData("!!bool yes")]
    [InlineData("!!bool on")]
    [InlineData("!!bool 'tRuE'")]
    [InlineData("!!float 1_0.5")]
    [InlineData("!!float abc")]
    [InlineData("!!null x")]
    [InlineData("!!seq x")]
    [InlineData("!!map x")]
    [InlineData("!!seq {a: b}")]
    [InlineData("!!map [a]")]
    public void YamlDictionaryLoader_Load_CoreTagNotMatchingValue_ThrowsYamlException(string value)
    {
        // Act / Assert: the tag does not match the value
        var ex = Assert.Throws<YamlException>(() => LoadText($"a: {value}\n"));
        Assert.Contains("does not match the value", ex.Message);
        Assert.StartsWith("The tag 'tag:yaml.org,2002:", ex.Message);
    }

    /// <summary>Test that a Core tag on a value that fits it is accepted and the written text is kept.</summary>
    /// <param name="value">The tagged value.</param>
    /// <param name="expected">The definition that is read.</param>
    [Theory]
    [InlineData("!!str 123", "123")]
    [InlineData("!!str true", "true")]
    [InlineData("!!str null", "null")]
    [InlineData("!!str ~", "~")]
    [InlineData("!!int 123", "123")]
    [InlineData("!!int 0x1F", "0x1F")]
    [InlineData("!!bool true", "true")]
    [InlineData("!!float 1.5e3", "1.5e3")]
    [InlineData("!!float 12", "12")]
    [InlineData("!!float .inf", ".inf")]
    public void YamlDictionaryLoader_Load_CoreTagMatchingValue_KeepsWrittenText(string value, string expected)
    {
        // Act: load a definition with a tag that its text fits
        var entry = Assert.Single(LoadText($"a: {value}\n"));

        // Assert: the tag raised no error and did not convert the text
        Assert.Equal(expected, entry.Definition);
    }

    /// <summary>Test that Core tags on a collection and on a key are accepted.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_CoreTagsOnCollectionsAndKeys_AreAccepted()
    {
        // Act: tags that fit a mapping, a key, a nested mapping and a sequence
        var entry = Assert.Single(LoadText("!!map\n!!str a: !!map\n  definition: x\n  pos: !!seq [noun]\n"));

        // Assert: the entry is read
        Assert.Equal("a", entry.Term);
        Assert.Equal(["noun"], entry.Pos);
    }

    /// <summary>Test that a tag turns a null into text, and an untagged null spelling is read as the Core schema says.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_NullSpellings_FollowTheCoreSchema()
    {
        // Act / Assert: Null and NULL are nulls (and so are refused as a definition); nULL is text
        Assert.Throws<InvalidEntryException>(() => LoadText("a: Null\n"));
        Assert.Throws<InvalidEntryException>(() => LoadText("a: NULL\n"));
        Assert.Equal("nULL", Assert.Single(LoadText("a: nULL\n")).Definition);
    }

    /// <summary>Test that visible is read only as a plain Core boolean, and that a tag does not change that.</summary>
    /// <param name="value">The value of visible, as written.</param>
    /// <param name="expected">The visibility that is read.</param>
    [Theory]
    [InlineData("true", true)]
    [InlineData("True", true)]
    [InlineData("TRUE", true)]
    [InlineData("false", false)]
    [InlineData("False", false)]
    [InlineData("FALSE", false)]
    [InlineData("!!bool false", false)]
    public void YamlDictionaryLoader_Load_VisibleCoreBoolean_IsRead(string value, bool expected)
    {
        // Act
        var entry = Assert.Single(LoadText($"a:\n  definition: x\n  visible: {value}\n"));

        // Assert
        Assert.Equal(expected, entry.Visible);
    }

    /// <summary>Test that visible written any other way is an error.</summary>
    /// <param name="value">The value of visible, as written.</param>
    [Theory]
    [InlineData("tRuE")]
    [InlineData("FaLsE")]
    [InlineData("yes")]
    [InlineData("no")]
    [InlineData("on")]
    [InlineData("off")]
    [InlineData("y")]
    [InlineData("1")]
    [InlineData("\"false\"")]
    [InlineData("'true'")]
    [InlineData("\" false\"")]
    [InlineData("!!str false")]
    [InlineData("!!bool \"false\"")]
    [InlineData("~")]
    [InlineData("")]
    public void YamlDictionaryLoader_Load_VisibleNotCoreBoolean_Throws(string value)
    {
        // Act / Assert: only the six Core spellings, written plain, are a boolean
        var ex = Assert.Throws<InvalidEntryException>(() => LoadText($"a:\n  definition: x\n  visible: {value}\n"));
        Assert.Contains("'visible' must be true or false", ex.Message);
    }

    /// <summary>Test that scalars keep the text that was written, whatever their type.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_ScalarValues_KeepWrittenText()
    {
        // Act: keys and definitions that other schemas would turn into numbers and booleans
        var entries = LoadText("123: 0x1F\ntrue: yes\n'null': 1_000\nx: 1e3\n");

        // Assert: the written text is kept
        Assert.Equal(["123", "true", "null", "x"], entries.Select(e => e.Term));
        Assert.Equal(["0x1F", "yes", "1_000", "1e3"], entries.Select(e => e.Definition));
    }

    /// <summary>Test that a control character outside the YAML character set is a YamlException.</summary>
    /// <param name="character">The character.</param>
    [Theory]
    [InlineData('\u0001')]
    [InlineData('\u007F')]
    public void YamlDictionaryLoader_Load_ControlCharacter_ThrowsYamlException(char character)
    {
        // Act / Assert: the character is refused, in plain text and in a quoted scalar
        Assert.Throws<YamlException>(() => LoadText($"a: x{character}y\n"));
        Assert.Throws<YamlException>(() => LoadText($"a: \"x{character}y\"\n"));
    }

    /// <summary>Test that the nesting limit of 64 levels is a YamlException, and that 64 levels still load.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_NestingBeyondLimit_ThrowsYamlException()
    {
        // Arrange: the root mapping is the first level, so 63 nested sequences are 64 levels, and 64 are 65
        static string Nested(int levels) => $"a: {new string('[', levels)}{new string(']', levels)}\n";

        // Act / Assert: 64 levels are read (the entry is then invalid on its own terms); 65 levels are a YAML error
        Assert.Throws<InvalidEntryException>(() => LoadText(Nested(63)));
        var ex = Assert.Throws<YamlException>(() => LoadText(Nested(64)));
        Assert.Contains("64", ex.Message);
    }

    /// <summary>Test that aliases that expand to more than 100,000 nodes are a YamlException.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_AliasBomb_ThrowsYamlException()
    {
        // Arrange: forty levels of ten aliases each, which would expand to 10^40 nodes, and must not be spelled out while checking
        var yaml = new System.Text.StringBuilder("l0: &l0 [x, x, x, x, x, x, x, x, x, x]\n");
        for (var level = 1; level <= 40; level++)
        {
            yaml.Append($"l{level}: &l{level} [{string.Join(", ", Enumerable.Repeat($"*l{level - 1}", 10))}]\n");
        }

        // Act / Assert: the expansion is refused instead of exhausting memory
        var ex = Assert.Throws<YamlException>(() => LoadText(yaml.ToString()));
        Assert.Contains("100000", ex.Message);
    }

    /// <summary>Test that a collection that contains itself through an alias is a YamlException.</summary>
    [Fact]
    public void YamlDictionaryLoader_Load_RecursiveAlias_ThrowsYamlException()
    {
        // Act / Assert: the recursive reference is refused
        Assert.Throws<YamlException>(() => LoadText("a: &x [*x]\n"));
    }

    /// <summary>
    ///     Test that the position of a YamlException is available as a one-based line and column, whether the parser or
    ///     one of the loader's own checks found the problem.
    /// </summary>
    [Theory]
    [InlineData("a: b\n  c: d\n", 2, 4)]
    [InlineData("a: b\nc: [1, 2\n", 3, 1)]
    [InlineData("a: 1\nb: 2\nb: 3\n", 3, 1)]
    [InlineData("a: x\n---\nb: y\n", 2, 1)]
    public void YamlDictionaryLoader_LocationOf_YamlException_ReturnsOneBasedLineAndColumn(string yaml, int line, int column)
    {
        // Arrange: a file with a syntax error, a repeated key and a second document
        var ex = Assert.Throws<YamlException>(() => LoadText(yaml));

        // Act: read the position of the failure
        var location = YamlDictionaryLoader.LocationOf(ex);

        // Assert: the position is one-based
        Assert.Equal((line, column), location);
    }
}
