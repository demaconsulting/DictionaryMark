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

using DemaConsulting.DictionaryMark.Core.Tests.TestSupport;
using DemaConsulting.HelpCards.Catalog;
using DemaConsulting.HelpCards.Loading;
using DemaConsulting.HelpCards.Testing;

namespace DemaConsulting.DictionaryMark.Core.Tests;

/// <summary>
///     Unit tests for the DictionaryMarkHelp class: the library source and catalog, the validity of the embedded
///     cards, the rule that they contain no command-line text, and the composition of a host catalog.
/// </summary>
public class DictionaryMarkHelpTests
{
    /// <summary>
    ///     Test that the library catalog lists exactly the documented root cards, in order, and that every card comes
    ///     from the library source.
    /// </summary>
    [Fact]
    public void DictionaryMarkHelp_Catalog_RootsAreRootIds()
    {
        // Arrange / Act: the catalog of the library cards
        var catalog = DictionaryMarkHelp.Catalog;

        // Assert: the roots are the documented ids in order, and every card names the library source
        Assert.Equal(DictionaryMarkHelp.RootIds, catalog.Roots.Select(card => card.Id));
        Assert.All(catalog.Cards, card => Assert.Equal(DictionaryMarkHelp.SourceName, card.SourceName));
    }

    /// <summary>
    ///     Test that the library catalog passes validation with warnings treated as errors and the no-command-line
    ///     rule applied.
    /// </summary>
    [Fact]
    public void DictionaryMarkHelp_Catalog_PassesValidation()
    {
        // Arrange: strict validation with the DictionaryMark rule
        var options = new HelpValidationOptions { WarningsAreErrors = true, Rules = [new NoCommandLineTextRule()] };

        // Act: validate; the validator throws an exception that lists every defect
        var exception = Record.Exception(() => HelpCardValidator.AssertValid(DictionaryMarkHelp.Catalog, options));

        // Assert: no defect was found
        Assert.Null(exception);
    }

    /// <summary>
    ///     Test that no library card names the tool or a command-line option or has a command example, and that the
    ///     rule finds such text where it is present.
    /// </summary>
    [Fact]
    public void DictionaryMarkHelp_Cards_ContainNoCommandLineText()
    {
        // Act: the command-line text the rule finds in every library card
        var found = NoCommandLineTextRule.CheckLibrary().Select(p => $"{p.File}: {p.Message}").ToList();

        // Assert: none, and the patterns find command-line text but not the product name or a table rule
        Assert.True(found.Count == 0, "Command-line text in library cards: " + string.Join(", ", found));
        Assert.Matches(NoCommandLineTextRule.ToolName, "dictionarymark --input terms.yaml");
        Assert.Matches(NoCommandLineTextRule.CommandLineOption, "use --kind deprecated");
        Assert.DoesNotMatch(NoCommandLineTextRule.ToolName, "DictionaryMark writes the terms");
        Assert.DoesNotMatch(NoCommandLineTextRule.CommandLineOption, "| :--- | :--- |");
    }

    /// <summary>
    ///     Test that the closed tag vocabulary that Configure declares also applies to a host card added to the same
    ///     catalog.
    /// </summary>
    [Fact]
    public void DictionaryMarkHelp_Configure_HostCardWithUnknownTag_FailsCatalog()
    {
        // Arrange: a host source whose only card has a tag outside the vocabulary
        var host = HelpSource.FromFiles(
            new Dictionary<string, string>
            {
                ["host-topic.md"] = "---\ntitle: Host topic\nsummary: A host topic.\ntags:\n  - nonsense\n---\nText.\n"
            },
            name: "host");

        // Act: compose the library and the host source
        var exception = Assert.Throws<HelpCatalogException>(
            () => HelpCatalog.Create(builder => DictionaryMarkHelp.Configure(builder).AddSource(host)));

        // Assert: the unknown tag is reported
        Assert.Contains(exception.Problems, problem => problem.RuleId == "tag-unknown");
    }

    /// <summary>
    ///     Test that Configure rejects a null builder.
    /// </summary>
    [Fact]
    public void DictionaryMarkHelp_Configure_NullBuilder_ThrowsArgumentNullException()
    {
        // Act / Assert
        Assert.Throws<ArgumentNullException>(() => DictionaryMarkHelp.Configure(null!));
    }
}
