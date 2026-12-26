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

using System.Text.RegularExpressions;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Testing;

namespace DemaConsulting.DictionaryMark.Core.Tests.TestSupport;

/// <summary>
///     The DictionaryMark rule that a library card has no command-line text: its title, summary, body, example
///     descriptions, and example contents never name the <c>dictionarymark</c> tool or a <c>--option</c>, and no
///     example is a command line.
/// </summary>
/// <remarks>
///     The library cards are for every host, not only the command-line tool, which adds its options and command
///     examples with overlays. The validator of DemaConsulting.HelpCards applies the rule to every card. A Core-only
///     catalog renders the <c>{{tool}}</c> token as the source name <c>dictionarymark-core</c>, which the tool-name
///     pattern also matches. The rule is stateless and safe to use from several threads.
/// </remarks>
internal sealed class NoCommandLineTextRule : IHelpCardRule
{
    /// <summary>
    ///     The identifier of the rule in the problems it reports.
    /// </summary>
    public const string RuleId = "dictionarymark-no-command-line-text";

    /// <summary>
    ///     Matches the name of the command-line tool, as a word, case-sensitively (the product name DictionaryMark
    ///     does not match).
    /// </summary>
    public static readonly Regex ToolName = new(@"\bdictionarymark\b", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>
    ///     Matches a command-line option: two dashes, a letter, and at least one more letter, digit, or dash, not
    ///     preceded by a word character or a dash (so the Markdown table rule <c>:---</c> does not match).
    /// </summary>
    public static readonly Regex CommandLineOption = new(@"(?<![\w-])--[a-z][a-z0-9-]+", RegexOptions.CultureInvariant, TimeSpan.FromSeconds(5));

    /// <summary>
    ///     Checks one card for command-line text.
    /// </summary>
    /// <param name="card">The card. Must not be null.</param>
    /// <returns>One error for each distinct tool name or option found, and one for each command example.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="card"/> is null.</exception>
    public IEnumerable<HelpProblem> Check(HelpCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        // Every string of the card that a reader sees
        var texts = new[] { card.Title, card.Summary, card.Body }
            .Concat(card.Examples.SelectMany(e => new[] { e.Description, e.Content }));

        // The tool names and options found, each once
        var found = texts
            .SelectMany(t => ToolName.Matches(t).Concat(CommandLineOption.Matches(t)).Select(m => m.Value))
            .Distinct(StringComparer.Ordinal)
            .Select(value => Problem(card, $"The library card names the command line: '{value}'."));

        // A command example belongs to the tool's overlay, not to the library card
        var commands = card.Examples
            .Where(e => e.Kind == HelpExample.CommandKind)
            .Select(e => Problem(card, $"The library example '{e.Name}' is a command line."));
        return found.Concat(commands).ToList();
    }

    /// <summary>
    ///     Checks every card of the library catalog with this rule, for a test that applies it alone.
    /// </summary>
    /// <returns>The problems of every library card; empty when the cards have no command-line text.</returns>
    public static IReadOnlyList<HelpProblem> CheckLibrary()
    {
        var rule = new NoCommandLineTextRule();
        return DictionaryMarkHelp.Catalog.Cards.SelectMany(rule.Check).ToList();
    }

    /// <summary>
    ///     Creates an error of the rule for a card.
    /// </summary>
    /// <param name="card">The card.</param>
    /// <param name="message">The message.</param>
    /// <returns>The problem.</returns>
    private static HelpProblem Problem(HelpCard card, string message) =>
        new(HelpSeverity.Error, RuleId, card.SourceName, card.LocalId + ".md", 0, message);
}
