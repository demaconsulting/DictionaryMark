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
using DemaConsulting.HelpCards.Loading;

namespace DemaConsulting.DictionaryMark;

/// <summary>
///     The help cards of the DictionaryMark file formats, output, configuration file, and file access, as a
///     DemaConsulting.HelpCards source and catalog, so a host can show them to a person or an agent, or layer its own
///     cards on them.
/// </summary>
/// <remarks>
///     <para>
///         The cards are Markdown files with YAML front matter embedded in this assembly; DemaConsulting.HelpCards
///         reads, validates, links, searches, and renders them. The cards describe the library and contain no
///         command-line text: they name configuration keys and library types, never a tool command or option. A host
///         that has a command line adds that text itself.
///     </para>
///     <para>
///         <see cref="Source"/> is the source of the library cards, <see cref="Configure"/> adds it with the closed
///         tag vocabulary of <see cref="PurposeTags"/> to a catalog builder, and <see cref="Catalog"/> is the catalog
///         of the library cards alone.
///     </para>
///     <para>
///         A host that adds its own cards creates its own source that imports <see cref="Source"/>
///         (<c>HelpSource.Imports</c>), so its links can name library cards and its overlays can extend them with
///         <c>extends:</c>, and builds one catalog:
///         <c>HelpCatalog.Create(b =&gt; DictionaryMarkHelp.Configure(b).AddSource(hostSource))</c>. The library
///         source must be added first, so the library topics are listed before the host topics.
///     </para>
///     <para>
///         Every member is immutable and safe to use from several threads; <see cref="Catalog"/> is built once, on
///         first use.
///     </para>
/// </remarks>
/// <example>
///     Add a host card and an overlay that extends the library card <c>configuration</c>:
///     <code language="csharp">
///     using DemaConsulting.DictionaryMark;
///     using DemaConsulting.HelpCards.Catalog;
///     using DemaConsulting.HelpCards.Loading;
///
///     var host = HelpSource.FromFiles(new Dictionary&lt;string, string&gt;
///     {
///         ["my-terms.md"] = "---\ntitle: My terms\nsummary: Keep the terms of My App.\ntags:\n  - tutorial\n---\n"
///             + "See [[configuration]].",
///         ["configuration.md"] = "---\nextends: configuration\n---\n\n## In My App\n\nPick the file in Settings.",
///     }, name: "my-app").Imports(DictionaryMarkHelp.Source);
///
///     var catalog = HelpCatalog.Create(b =&gt; DictionaryMarkHelp.Configure(b).AddSource(host));
///     Console.WriteLine(catalog.Render(catalog.Find("configuration")!));
///     </code>
/// </example>
public static class DictionaryMarkHelp
{
    /// <summary>
    ///     The name of the library source: the <c>name</c> of its <c>_source.md</c>, which the <c>source</c> of every
    ///     library card carries.
    /// </summary>
    public const string SourceName = "dictionarymark-core";

    /// <summary>
    ///     Gets the identifiers of the root cards of the library, in the order they are listed.
    /// </summary>
    /// <remarks>
    ///     <see cref="Catalog"/> is built with exactly these roots expected, so a root card cannot be added or removed
    ///     without this list being updated. A host that expects its roots lists these first, followed by its own.
    /// </remarks>
    public static IReadOnlyList<string> RootIds { get; } = Array.AsReadOnly(
    [
        "dictionary-files", "deprecated-terms", "output-formats", "configuration", "file-access", "troubleshooting"
    ]);

    /// <summary>
    ///     Gets the closed tag vocabulary of the cards: every card carries one of these purpose tags, and no other tag.
    /// </summary>
    /// <remarks>
    ///     <see cref="Configure"/> declares these tags as both the allowed and the required tags, so a host card added
    ///     to the same catalog must carry one of them too.
    /// </remarks>
    public static IReadOnlyList<string> PurposeTags { get; } = Array.AsReadOnly(["tutorial", "reference", "troubleshooting"]);

    /// <summary>
    ///     Gets the source of the library cards: the cards embedded in this assembly.
    /// </summary>
    /// <remarks>
    ///     The cards are read when a catalog is created from it. A host imports this source into its own
    ///     (<c>HelpSource.Imports</c>) to extend or link to the library cards.
    /// </remarks>
    public static HelpSource Source { get; } = HelpSource.FromAssembly(typeof(DictionaryMarkHelp).Assembly);

    /// <summary>
    ///     The catalog of the library cards, built on first use (declared after the members it reads, so they are
    ///     initialized first).
    /// </summary>
    private static readonly Lazy<HelpCatalog> LibraryCatalog = new(
        () => HelpCatalog.Create(builder => Configure(builder).ExpectedRoots(RootIds)),
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    ///     Gets the catalog of the library cards, built on first use and shared afterwards.
    /// </summary>
    /// <remarks>
    ///     Use <c>Find</c> on it to resolve a topic such as <c>configuration</c>, <c>Search</c> to find topics by
    ///     words, and <c>Render</c> or <c>RenderIndex</c> to write cards as text, Markdown, or JSON. Without a tool
    ///     name, the <c>{{tool}}</c> token of a card would render as <see cref="SourceName"/>; the library cards do
    ///     not use it.
    /// </remarks>
    /// <exception cref="HelpCatalogException">
    ///     Thrown when an embedded card is defective; the unit tests build the catalog, so a defect fails the build
    ///     rather than a user.
    /// </exception>
    public static HelpCatalog Catalog => LibraryCatalog.Value;

    /// <summary>
    ///     Adds the library cards to a catalog builder, with the closed tag vocabulary of <see cref="PurposeTags"/>.
    /// </summary>
    /// <remarks>
    ///     This is the one place that says how the library cards are composed, so the library catalog, a host's
    ///     combined catalog, and the validation tests all compose them the same way. Call it before adding a host
    ///     source that imports <see cref="Source"/>, because an imported source must be added first. It sets no
    ///     expected roots, so a host can expect its own list (<see cref="RootIds"/> followed by its roots). It only
    ///     configures the builder; the cards are read when the catalog is created.
    /// </remarks>
    /// <param name="builder">The builder to configure. Must not be null.</param>
    /// <returns>The same builder, for chaining.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="builder"/> is null.</exception>
    public static HelpCatalogBuilder Configure(HelpCatalogBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddSource(Source).TagVocabulary(PurposeTags, PurposeTags);
    }
}
