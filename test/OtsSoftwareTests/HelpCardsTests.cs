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

using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Composition;
using DemaConsulting.HelpCards.Integration;
using DemaConsulting.HelpCards.Loading;
using DemaConsulting.HelpCards.Testing;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the DemaConsulting.HelpCards OTS package: they pin the features that the built-in help
///     of the DictionaryMark tool relies on (cards embedded by the package build targets, the command-line helper,
///     and the catalog checks and test helpers), using the cards of the <c>Help</c> folder of this project, which
///     the package embeds in this assembly as it embeds the cards of the tool, so that a library update that
///     changes them is noticed.
/// </summary>
public class HelpCardsTests
{
    /// <summary>
    ///     The tool name used by the stand-in tool, which the <c>{{tool}}</c> token expands to.
    /// </summary>
    private const string ToolName = "sample";

    /// <summary>
    ///     The ids of the root cards of the <c>Help</c> folder of this project.
    /// </summary>
    private static readonly string[] RootCardIds = ["getting-started", "options"];

    /// <summary>
    ///     The closed tag vocabulary of the stand-in tool, every tag of which is also a required purpose tag.
    /// </summary>
    private static readonly string[] PurposeTags = ["tutorial", "reference"];

    /// <summary>
    ///     The cards embedded in this assembly by the package build targets.
    /// </summary>
    private static readonly HelpSource EmbeddedCards = HelpSource.FromAssembly(typeof(HelpCardsTests).Assembly);

    /// <summary>
    ///     Configures a catalog the way the tool does: the embedded cards, a closed tag vocabulary with a required
    ///     purpose tag, and the expected root topics.
    /// </summary>
    /// <param name="builder">The catalog builder.</param>
    /// <param name="source">The source of the cards.</param>
    /// <param name="expectedRoots">The expected root topics.</param>
    private static void Configure(HelpCatalogBuilder builder, HelpSource source, IEnumerable<string> expectedRoots) =>
        builder
            .AddSource(source)
            .TagVocabulary(PurposeTags, PurposeTags)
            .ExpectedRoots(expectedRoots);

    /// <summary>
    ///     Creates a command-line helper over the embedded cards that writes to the given writers, configured the way
    ///     the tool configures its helper.
    /// </summary>
    /// <param name="output">The writer for output.</param>
    /// <param name="error">The writer for errors.</param>
    /// <returns>The command-line helper.</returns>
    private static HelpCli CreateCli(TextWriter output, TextWriter error) =>
        HelpCli.Create(new HelpCliOptions
        {
            ToolName = ToolName,
            Version = "1.2.3",
            ConfigureCatalog = (builder, _) => Configure(builder, EmbeddedCards, RootCardIds),
            UsageLines = [$"{ToolName} help [topic]", $"{ToolName} help --search <words>"],
            IndexPreamble = $"Start with '{ToolName} help getting-started'.",
            Output = output,
            Error = error
        });

    /// <summary>
    ///     Runs the command-line helper over the embedded cards with the given arguments.
    /// </summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>Whether the arguments were answered, the exit code, the output, and the error output.</returns>
    private static (bool Answered, int ExitCode, string Output, string Error) Run(params string[] args)
    {
        using var output = new StringWriter();
        using var error = new StringWriter();
        var answered = CreateCli(output, error).TryRun(args, out var exitCode);
        return (answered, exitCode, output.ToString(), error.ToString());
    }

    /// <summary>
    ///     Reads the card ids listed by the text output of a search: the first word of each result line, skipping the
    ///     heading lines (which end with a colon, such as the heading of the weaker "Possibly related" results) and
    ///     the indented continuation lines of a wrapped summary.
    /// </summary>
    /// <param name="output">The text output of the search.</param>
    /// <returns>The listed card ids, in the order of the output.</returns>
    private static List<string> SearchResultIds(string output) =>
        output.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n')
            .Where(line => line.Length > 0 && !char.IsWhiteSpace(line[0]) && !line.EndsWith(':'))
            .Select(line => line.Split(' ')[0])
            .ToList();

    /// <summary>
    ///     Creates an in-memory source with the source file and the given cards, for a defective card that must not
    ///     be embedded in the assembly.
    /// </summary>
    /// <param name="cards">The cards, by file name.</param>
    /// <returns>The source.</returns>
    private static HelpSource InMemory(params (string File, string Text)[] cards)
    {
        var files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["_source.md"] = "---\nname: sample\nschema: 2\ntitle: OTS Tool\nsummary: In-memory cards.\n---\nCards.\n"
        };
        foreach (var (file, text) in cards)
        {
            files[file] = text;
        }

        return HelpSource.FromFiles(files);
    }

    /// <summary>
    ///     Builds the text of a simple card with the given tag.
    /// </summary>
    /// <param name="title">The title of the card.</param>
    /// <param name="tag">The single tag of the card.</param>
    /// <returns>The card text.</returns>
    private static string Card(string title, string tag) =>
        $"---\ntitle: {title}\nsummary: A card about {title}.\ntags:\n  - {tag}\n---\nThe body of the card.\n";

    /// <summary>
    ///     Validates that the cards that the package build targets embed from the <c>Help</c> folder of the project are
    ///     read from the assembly, as the root cards of a catalog.
    /// </summary>
    [Fact]
    public void HelpCards_HelpSource_FromAssembly_ReadsEmbeddedCards()
    {
        // Arrange: (the cards are embedded in this assembly by the build)

        // Act: create the catalog of the embedded cards
        var catalog = HelpCatalog.Create(builder => Configure(builder, EmbeddedCards, RootCardIds));

        // Assert: the catalog holds the cards of the Help folder, as roots
        Assert.Equal(RootCardIds, catalog.Roots.Select(card => card.Id).Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Validates that the help verb alone is answered with the topic index of the root cards and exit code 0.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_HelpVerb_PrintsTopicIndexAndReturnsZero()
    {
        // Arrange: (the helper is configured by the run helper)

        // Act: run the help verb with no topic
        var (answered, exitCode, output, _) = Run("help");

        // Assert: answered with exit code 0, listing both topics and the preamble
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains("getting-started", output, StringComparison.Ordinal);
        Assert.Contains("options", output, StringComparison.Ordinal);
        Assert.Contains($"Start with '{ToolName} help getting-started'.", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a topic is answered with the text of its card, with the tool token expanded to the tool
    ///     name, and exit code 0.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_Topic_PrintsCardWithToolTokenExpanded()
    {
        // Arrange: (the helper is configured by the run helper)

        // Act: run the help verb for a topic whose card uses the tool token
        var (answered, exitCode, output, _) = Run("help", "getting-started");

        // Assert: answered with exit code 0, printing the card with the token replaced by the tool name
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains($"{ToolName} --version", output, StringComparison.Ordinal);
        Assert.DoesNotContain("{{tool}}", output, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that an unknown topic is answered with exit code 2 and a message that names the topic.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_UnknownTopic_ReturnsTwoAndNamesTopic()
    {
        // Arrange: (the helper is configured by the run helper)

        // Act: run the help verb for a topic that does not exist
        var (answered, exitCode, output, error) = Run("help", "no-such-topic");

        // Assert: answered with the usage-error exit code, naming the topic
        Assert.True(answered);
        Assert.Equal(2, exitCode);
        Assert.Contains("no-such-topic", output + error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a search lists the card whose text holds the search word and no card whose text does not.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_Search_ListsOnlyMatchingCard()
    {
        // Arrange: (the word 'glossary' appears only in the options card)

        // Act: search the cards for the word
        var (answered, exitCode, output, _) = Run("help", "--search", "glossary");

        // Assert: answered with exit code 0, listing the options card alone and not the getting-started card
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Equal(["options"], SearchResultIds(output));
    }

    /// <summary>
    ///     Validates that a search for several words lists each card whose text holds one of the words.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_SearchSeveralWords_ListsCardOfEachWord()
    {
        // Arrange: (the word 'glossary' appears only in the options card, and 'walkthrough' only in the
        // getting-started card)

        // Act: search the cards for both words
        var (answered, exitCode, output, _) = Run("help", "--search", "glossary walkthrough");

        // Assert: answered with exit code 0, listing both cards
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Equal(["getting-started", "options"], SearchResultIds(output).Order(StringComparer.Ordinal));
    }

    /// <summary>
    ///     Validates that a help command with an option that the helper does not know is answered with exit code 2
    ///     and an error message.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_WrongArgument_ReturnsTwo()
    {
        // Arrange: (the helper is configured by the run helper)

        // Act: run the help verb with an option that does not exist
        var (answered, exitCode, _, error) = Run("help", "--no-such-option");

        // Assert: answered with the usage-error exit code and an error on the error writer
        Assert.True(answered);
        Assert.Equal(2, exitCode);
        Assert.StartsWith("Error:", error, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that a help command over a defective catalog is answered with exit code 70 and an error message,
    ///     without throwing.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_DefectiveCatalog_ReturnsSeventy()
    {
        // Arrange: a helper whose in-memory source holds a card without the required summary
        var defective = InMemory(
            ("getting-started.md", Card("Getting started", "tutorial")),
            ("options.md", "---\ntitle: Options\ntags:\n  - reference\n---\nThe body of the card.\n"));
        using var output = new StringWriter();
        using var error = new StringWriter();
        var cli = HelpCli.Create(new HelpCliOptions
        {
            ToolName = ToolName,
            Version = "1.2.3",
            ConfigureCatalog = (builder, _) => Configure(builder, defective, RootCardIds),
            Output = output,
            Error = error
        });

        // Act: run the help verb, which builds the catalog
        var answered = cli.TryRun(["help"], out var exitCode);

        // Assert: answered with the defective-catalog exit code and an error on the error writer
        Assert.True(answered);
        Assert.Equal(70, exitCode);
        Assert.StartsWith("Error:", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that arguments whose first argument is not the help verb are not answered, so that the tool
    ///     continues with its own option parser.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_OtherArguments_AreNotAnswered()
    {
        // Arrange: (the helper is configured by the run helper)

        // Act: run the helper with ordinary options
        var (answered, _, output, error) = Run("--input", "terms.yaml");

        // Assert: not answered, and nothing written
        Assert.False(answered);
        Assert.Empty(output);
        Assert.Empty(error);
    }

    /// <summary>
    ///     Validates that the helper supplies a footer sentence that points to the help command of the tool.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCli_Footer_PointsToHelpCommand()
    {
        // Arrange: a helper over the embedded cards
        using var output = new StringWriter();
        using var error = new StringWriter();
        var cli = CreateCli(output, error);

        // Act: read the footer
        var footer = cli.Footer;

        // Assert: the footer names the help command of the tool
        Assert.Contains($"{ToolName} help", footer, StringComparison.Ordinal);
    }

    /// <summary>
    ///     Validates that the validator accepts valid cards and reports a defective card, with warnings treated as
    ///     errors as the tests of the tool do.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCardValidator_DefectiveCard_ReportsProblem()
    {
        // Arrange: the embedded cards, which are valid, and a source whose card has no summary
        var options = new HelpValidationOptions { WarningsAreErrors = true };
        var defective = InMemory(
            ("getting-started.md", Card("Getting started", "tutorial")),
            ("options.md", "---\ntitle: Options\ntags:\n  - reference\n---\nThe body of the card.\n"));

        // Act: validate both catalogs
        var validProblems = HelpCardValidator.Validate(builder => Configure(builder, EmbeddedCards, RootCardIds), options);
        var defectProblems = HelpCardValidator.Validate(builder => Configure(builder, defective, RootCardIds), options);

        // Assert: the valid cards give no problem, and the defective card is reported by its file
        Assert.Empty(validProblems);
        Assert.Contains(defectProblems, problem => problem.File.Contains("options", StringComparison.Ordinal));
    }

    /// <summary>
    ///     Validates that a catalog whose root topics differ from the expected roots is reported as defective.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCatalogBuilder_ExpectedRootMissing_ReportsRootsMismatch()
    {
        // Arrange: the embedded cards and an expected root topic that no card provides
        string[] expected = [.. RootCardIds, "troubleshooting"];

        // Act: validate the catalog
        var problems = HelpCardValidator.Validate(builder => Configure(builder, EmbeddedCards, expected));

        // Assert: the difference between the roots and the expected roots is reported
        Assert.Contains(problems, problem => problem.RuleId == "roots-mismatch");
    }

    /// <summary>
    ///     Validates that a catalog with a root topic that is not among the expected roots is reported as defective.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCatalogBuilder_ExtraRoot_ReportsRootsMismatch()
    {
        // Arrange: the embedded cards, whose options root topic is left out of the expected roots
        string[] expected = ["getting-started"];

        // Act: validate the catalog
        var problems = HelpCardValidator.Validate(builder => Configure(builder, EmbeddedCards, expected));

        // Assert: the difference between the roots and the expected roots is reported
        Assert.Contains(problems, problem => problem.RuleId == "roots-mismatch");
    }

    /// <summary>
    ///     Validates that a card with a tag outside the closed tag vocabulary is reported as defective.
    /// </summary>
    [Fact]
    public void HelpCards_HelpCatalogBuilder_TagOutsideVocabulary_ReportsUnknownTag()
    {
        // Arrange: a source whose second card carries a tag that is not in the vocabulary
        var source = InMemory(
            ("getting-started.md", Card("Getting started", "tutorial")),
            ("options.md", Card("Options", "gossip")));

        // Act: validate the catalog
        var problems = HelpCardValidator.Validate(builder => Configure(builder, source, RootCardIds));

        // Assert: the unknown tag is reported
        Assert.Contains(problems, problem => problem.RuleId == "tag-unknown");
    }

    /// <summary>
    ///     Validates that the example runner runs every command example of the cards, two of them on one card, once
    ///     each with its arguments, and succeeds when each gives the exit code and output that its card states.
    /// </summary>
    [Fact]
    public void HelpCards_HelpExampleRunner_StatedResults_Succeeds()
    {
        // Arrange: the catalog of the embedded cards, whose three command examples are spread over both cards, and a
        // stand-in for the tool that gives the result each example states
        var catalog = HelpCatalog.Create(builder => Configure(builder, EmbeddedCards, RootCardIds));
        var invocations = new List<(string Card, string Example, string Arguments, int ExitCode, string Output)>();

        // Act: run every command example against the stand-in, recording each invocation and the result given
        var report = HelpExampleRunner.Run(
            catalog,
            invocation =>
            {
                var arguments = string.Join(' ', invocation.Arguments);
                var (exitCode, output) = arguments switch
                {
                    "--version" => (0, "sample 1.2.3"),
                    "--bogus" => (1, "Unknown option '--bogus'"),
                    "--version extra" => (1, "Unexpected argument 'extra'"),
                    _ => (99, string.Empty)
                };
                invocations.Add((invocation.Card.Id, invocation.Example.Name, arguments, exitCode, output));
                return new HelpExampleOutcome(exitCode, output);
            },
            ToolName);

        // Assert: each example ran once with its arguments after the tool name and gave its stated result, and the
        // run succeeded
        Assert.Equal(3, report.CommandsRun);
        Assert.Equal(
            [
                ("getting-started", "version", "--version", 0, "sample 1.2.3"),
                ("options", "extra-argument", "--version extra", 1, "Unexpected argument 'extra'"),
                ("options", "unknown-option", "--bogus", 1, "Unknown option '--bogus'")
            ],
            invocations.OrderBy(entry => entry.Card, StringComparer.Ordinal)
                .ThenBy(entry => entry.Example, StringComparer.Ordinal));
        Assert.True(report.Succeeded);
        Assert.Empty(report.Problems);
    }

    /// <summary>
    ///     Validates that the example runner reports an example whose exit code or output differs from what its card
    ///     states.
    /// </summary>
    /// <param name="exitCode">The exit code of the stand-in tool.</param>
    /// <param name="output">The output of the stand-in tool.</param>
    [Theory]
    [InlineData(1, "sample 1.2.3")]
    [InlineData(0, "sample 9.9.9")]
    public void HelpCards_HelpExampleRunner_DifferentResult_ReportsProblem(int exitCode, string output)
    {
        // Arrange: the catalog of the embedded cards
        var catalog = HelpCatalog.Create(builder => Configure(builder, EmbeddedCards, RootCardIds));

        // Act: run every command example against a stand-in that gives a different result
        var report = HelpExampleRunner.Run(catalog, _ => new HelpExampleOutcome(exitCode, output), ToolName);

        // Assert: the run failed with a problem naming the card of the example
        Assert.False(report.Succeeded);
        Assert.Contains(report.Problems, problem => problem.File.Contains("getting-started", StringComparison.Ordinal));
    }
}
