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

using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the Microsoft.Extensions.FileSystemGlobbing OTS package: they pin the matching features
///     that the glob matcher of the DictionaryMarkCore library relies on, by calling <see cref="Matcher"/> directly
///     against a real folder tree, so that a library update that changes them is noticed.
/// </summary>
public sealed class FileSystemGlobbingTests : IDisposable
{
    /// <summary>
    ///     The temporary base folder of the test, holding the folder tree that the patterns are matched against.
    /// </summary>
    private readonly DirectoryInfo _base;

    /// <summary>
    ///     Initializes a new instance of the <see cref="FileSystemGlobbingTests"/> class, creating a unique folder
    ///     tree for each test:
    ///     <c>a.yaml</c>, <c>b.yaml</c>, <c>ab.yaml</c>, <c>notes.txt</c>, <c>sub/c.yaml</c>, and
    ///     <c>sub/deep/d.yaml</c>.
    /// </summary>
    public FileSystemGlobbingTests()
    {
        _base = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"ots-glob-{Guid.NewGuid():N}"));
        foreach (var file in new[] { "a.yaml", "b.yaml", "ab.yaml", "notes.txt", "sub/c.yaml", "sub/deep/d.yaml" })
        {
            var path = Path.Combine(_base.FullName, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "x: y\n");
        }
    }

    /// <summary>
    ///     Deletes the folder tree of the test.
    /// </summary>
    public void Dispose()
    {
        _base.Delete(recursive: true);
    }

    /// <summary>
    ///     Matches one include pattern against the base folder the way the glob matcher of the library does: a new
    ///     default <see cref="Matcher"/>, one <see cref="Matcher.AddInclude"/>, and an execution against a
    ///     <see cref="DirectoryInfoWrapper"/> of the base folder.
    /// </summary>
    /// <param name="pattern">The include pattern, relative to the base folder.</param>
    /// <returns>The result of the match.</returns>
    private PatternMatchingResult Match(string pattern)
    {
        var matcher = new Matcher();
        matcher.AddInclude(pattern);
        return matcher.Execute(new DirectoryInfoWrapper(_base));
    }

    /// <summary>
    ///     Matches one include pattern and returns the matched relative paths in ordinal order.
    /// </summary>
    /// <param name="pattern">The include pattern, relative to the base folder.</param>
    /// <returns>The sorted relative paths of the matched files.</returns>
    private List<string> MatchPaths(string pattern) =>
        [.. Match(pattern).Files.Select(match => match.Path).Order(StringComparer.Ordinal)];

    /// <summary>
    ///     Validates that <c>*</c> matches any run of characters within one name, only in the base folder.
    /// </summary>
    [Fact]
    public void FileSystemGlobbing_Matcher_StarWildcard_MatchesNamesInBaseFolderOnly()
    {
        // Arrange: (the folder tree is created by the constructor)

        // Act: match every YAML file name in the base folder
        var paths = MatchPaths("*.yaml");

        // Assert: the three YAML files of the base folder, and neither the text file nor the files of subfolders
        Assert.Equal(["a.yaml", "ab.yaml", "b.yaml"], paths);
    }

    /// <summary>
    ///     Pins that <c>?</c> is not a wildcard for the matcher: it is compared as a literal character, so it does not
    ///     stand for one character of a name. Only <c>*</c> and <c>**</c> are wildcards, so that a library update that
    ///     adds <c>?</c> as a wildcard is noticed.
    /// </summary>
    [Fact]
    public void FileSystemGlobbing_Matcher_QuestionMark_IsNotAWildcard()
    {
        // Arrange: (the folder tree holds the one-character names a.yaml and b.yaml)

        // Act: match a pattern with '?' where a one-character name would stand
        var paths = MatchPaths("?.yaml");

        // Assert: neither one-character name is matched
        Assert.Empty(paths);
    }

    /// <summary>
    ///     Validates that <c>**</c> matches the base folder and every folder below it.
    /// </summary>
    [Fact]
    public void FileSystemGlobbing_Matcher_RecursiveWildcard_MatchesBaseFolderAndAllSubfolders()
    {
        // Arrange: (the folder tree is created by the constructor)

        // Act: match every YAML file in the tree
        var paths = MatchPaths("**/*.yaml");

        // Assert: the YAML files of the base folder and of both levels of subfolders
        Assert.Equal(["a.yaml", "ab.yaml", "b.yaml", "sub/c.yaml", "sub/deep/d.yaml"], paths);
    }

    /// <summary>
    ///     Validates that a match reports the path of the file relative to the base folder with <c>/</c>
    ///     separators, so that combining it with the base folder gives the full path of the file.
    /// </summary>
    [Fact]
    public void FileSystemGlobbing_Matcher_MatchInSubfolder_ReportsPathRelativeToBaseWithSlashes()
    {
        // Arrange: (the folder tree is created by the constructor)

        // Act: match the file two levels down
        var match = Assert.Single(Match("sub/deep/*.yaml").Files);

        // Assert: the path is relative, uses '/' on every platform, and names the file under the base folder
        Assert.Equal("sub/deep/d.yaml", match.Path);
        Assert.True(File.Exists(Path.GetFullPath(Path.Combine(_base.FullName, match.Path))));
    }

    /// <summary>
    ///     Validates that a pattern that matches no file gives an empty result without an error.
    /// </summary>
    [Fact]
    public void FileSystemGlobbing_Matcher_NoMatch_ReturnsEmptyResult()
    {
        // Arrange: (the folder tree is created by the constructor)

        // Act: match a file name that does not exist
        var result = Match("*.json");

        // Assert: no file and no match reported
        Assert.Empty(result.Files);
        Assert.False(result.HasMatches);
    }

    /// <summary>
    ///     Pins that the default <see cref="Matcher"/> compares names ignoring letter case on every platform, so that
    ///     a change of this default in a library update is noticed. The glob matcher of the library uses the default
    ///     matcher.
    /// </summary>
    [Fact]
    public void FileSystemGlobbing_Matcher_DefaultMatcher_IgnoresLetterCase()
    {
        // Arrange: a file whose extension is in upper case
        File.WriteAllText(Path.Combine(_base.FullName, "UPPER.YAML"), "x: y\n");

        // Act: match the lower-case extension
        var paths = MatchPaths("*.yaml");

        // Assert: the upper-case file is matched too
        Assert.Contains("UPPER.YAML", paths);
    }

    /// <summary>
    ///     Pins that a <c>..</c> segment after a wildcard is rejected when the pattern is added, with an
    ///     <see cref="ArgumentException"/>, so that such a pattern fails instead of matching outside the base folder.
    ///     The glob matcher of the library roots the literal part of a pattern before matching, so only a <c>..</c>
    ///     after the first wildcard reaches the matcher.
    /// </summary>
    [Fact]
    public void FileSystemGlobbing_Matcher_ParentSegmentAfterWildcard_ThrowsArgumentException()
    {
        // Arrange: a matcher
        var matcher = new Matcher();

        // Act / Assert: a pattern with '..' after a wildcard is rejected when it is added
        Assert.Throws<ArgumentException>(() => matcher.AddInclude("sub/*/../*.yaml"));
    }
}
