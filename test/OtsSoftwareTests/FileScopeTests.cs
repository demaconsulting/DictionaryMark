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

using DemaConsulting.FileScope;

namespace OtsSoftwareTests;

/// <summary>
///     Integration tests of the DemaConsulting.FileScope OTS package: they pin the features that the DictionaryMarkCore
///     library relies on for every file access of its table jobs (the three link modes, the hard-link refusal, the
///     regular-file rule, the root checks, glob listing, atomic writes, and the path helpers), by calling the package
///     directly against real folder trees, so that an update that changes them is noticed.
/// </summary>
/// <remarks>
///     Each test works in its own <see cref="ScratchDirectory"/>, which removes the tree, links included, when it is
///     disposed. A link the machine cannot create (a symbolic link on Windows without Developer Mode) is skipped with
///     the reason; a folder link falls back to a junction on Windows, which needs no privilege.
/// </remarks>
public sealed class FileScopeTests : IDisposable
{
    /// <summary>The scratch folder of the test.</summary>
    private readonly ScratchDirectory _scratch = ScratchDirectory.Create("ots-filescope-");

    /// <summary>
    ///     Deletes the scratch folder of the test.
    /// </summary>
    public void Dispose() => _scratch.Dispose();

    /// <summary>
    ///     Test that a trusted scope follows a folder link and reads the file behind it.
    /// </summary>
    [Fact]
    public void FileScope_Scope_TrustedThroughFolderLink_ReadsTheFile()
    {
        // Arrange: alias links to real, which holds the file
        _scratch.WriteText("real/terms.yaml", "Alpha: First\n");
        CreateFolderLinkOrSkip("alias", "real");
        using var scope = Scope.Trusted(_scratch.Path);

        // Act
        var opened = scope.TryOpenRead("alias/terms.yaml", out var file, out _);
        using (file)
        {
            // Assert
            Assert.True(opened);
            Assert.Equal("Alpha: First\n".Length, file!.Length);
        }
    }

    /// <summary>
    ///     Test that the within mode follows a folder link whose target lies under a root.
    /// </summary>
    [Fact]
    public void FileScope_Scope_WithinLinkInsideRoot_Followed()
    {
        // Arrange
        _scratch.WriteText("real/terms.yaml", "Alpha: First\n");
        CreateFolderLinkOrSkip("alias", "real");
        using var scope = Scope.Contained(_scratch.Path, ["."], LinkMode.Within);

        // Act
        var opened = scope.TryOpenRead("alias/terms.yaml", out var file, out var decision);
        file?.Dispose();

        // Assert
        Assert.True(opened, decision.Message);
    }

    /// <summary>
    ///     Test that the within mode refuses a folder link whose target leaves every root.
    /// </summary>
    [Fact]
    public void FileScope_Scope_WithinLinkLeavingRoot_Refused()
    {
        // Arrange: root/leaving links to outside, which is not under the root
        _scratch.WriteText("outside/terms.yaml", "Secret: Hidden\n");
        _scratch.CreateFolder("root");
        CreateFolderLinkOrSkip("root/leaving", "outside");
        using var scope = Scope.Contained(_scratch.PathOf("root"), ["."], LinkMode.Within);

        // Act
        var opened = scope.TryOpenRead("leaving/terms.yaml", out var file, out var decision);
        file?.Dispose();

        // Assert
        Assert.False(opened);
        Assert.Contains(decision.Fault, new[] { PathFault.OutsideRoots, PathFault.LinkRefused });
    }

    /// <summary>
    ///     Test that the block mode refuses a folder link below a root, even one that leads to a folder inside it.
    /// </summary>
    [Fact]
    public void FileScope_Scope_BlockLinkBelowRoot_RefusedAsLink()
    {
        // Arrange
        _scratch.WriteText("real/terms.yaml", "Alpha: First\n");
        CreateFolderLinkOrSkip("alias", "real");
        using var scope = Scope.Contained(_scratch.Path, ["."], LinkMode.Block);

        // Act
        var opened = scope.TryOpenRead("alias/terms.yaml", out var file, out var decision);
        file?.Dispose();

        // Assert
        Assert.False(opened);
        Assert.Equal(PathFault.LinkRefused, decision.Fault);
    }

    /// <summary>
    ///     Test that a contained mode refuses a file with a second hard link, while a trusted scope reads it.
    /// </summary>
    [Fact]
    public void FileScope_Scope_HardLinkedFile_RefusedContainedReadTrusted()
    {
        // Arrange
        _scratch.WriteText("terms.yaml", "Alpha: First\n");
        CreateLinkOrSkip(LinkKind.HardLink, "alias.yaml", "terms.yaml");
        using var contained = Scope.Contained(_scratch.Path, ["."], LinkMode.Within);
        using var trusted = Scope.Trusted(_scratch.Path);

        // Act
        var containedOpened = contained.TryOpenRead("terms.yaml", out var refused, out var decision);
        var trustedOpened = trusted.TryOpenRead("terms.yaml", out var read, out _);
        refused?.Dispose();
        read?.Dispose();

        // Assert
        Assert.False(containedOpened);
        Assert.Equal(PathFault.HardLinkRefused, decision.Fault);
        Assert.True(trustedOpened);
    }

    /// <summary>
    ///     Test that opening a folder is refused as not a regular file, and a missing file is reported as not found.
    /// </summary>
    [Fact]
    public void FileScope_Scope_TryOpenRead_FolderAndMissing_RefusedWithTheirFaults()
    {
        // Arrange
        _scratch.CreateFolder("glossary");
        using var scope = Scope.Trusted(_scratch.Path);

        // Act
        var folder = scope.TryOpenRead("glossary", out _, out var folderDecision);
        var missing = scope.TryOpenRead("missing.yaml", out _, out var missingDecision);

        // Assert
        Assert.False(folder);
        Assert.Equal(PathFault.NotRegularFile, folderDecision.Fault);
        Assert.False(missing);
        Assert.Equal(PathFault.NotFound, missingDecision.Fault);
    }

    /// <summary>
    ///     Test that creating a contained scope over a root that does not exist throws with the not-found fault.
    /// </summary>
    [Fact]
    public void FileScope_Scope_CreateWithMissingRoot_ThrowsNotFound()
    {
        // Act
        var failure = Assert.Throws<PathException>(
            () => Scope.Create(new ScopeOptions { BaseDirectory = _scratch.Path, LinkMode = LinkMode.Within, Roots = ["missing"] }));

        // Assert
        Assert.Equal(PathFault.NotFound, failure.Fault);
    }

    /// <summary>
    ///     Test that a glob supports <c>*</c>, <c>**</c>, <c>?</c> and <c>[...]</c>, ignores letter case by default, and
    ///     returns the matches in ordinal order of their relative paths.
    /// </summary>
    [Fact]
    public void FileScope_Scope_Glob_WildcardsIgnoreCaseInOrdinalOrder()
    {
        // Arrange
        foreach (var name in new[] { "a1.yaml", "A2.YAML", "b1.yaml", "notes.txt", "sub/c.yaml" })
        {
            _scratch.WriteText(name, "x: y\n");
        }

        using var scope = Scope.Trusted(_scratch.Path);

        // Act / Assert
        Assert.Equal(["A2.YAML", "a1.yaml", "b1.yaml"], Matches(scope, "*.yaml"));
        Assert.Equal(["A2.YAML", "a1.yaml", "b1.yaml", "sub/c.yaml"], Matches(scope, "**/*.yaml"));
        Assert.Equal(["A2.YAML", "a1.yaml"], Matches(scope, "a?.yaml"));
        Assert.Equal(["a1.yaml", "b1.yaml"], Matches(scope, "[ab]1.yaml"));
    }

    /// <summary>
    ///     Test that a pattern that matches nothing has a count of zero, so a caller can require a match.
    /// </summary>
    [Fact]
    public void FileScope_Scope_GlobWithoutMatch_CountIsZero()
    {
        // Arrange
        using var scope = Scope.Trusted(_scratch.Path);

        // Act
        var result = scope.Glob(PatternList.Of("none*.yaml"));

        // Assert
        Assert.Empty(result.Matches);
        Assert.Equal(0, result.MatchCounts["none*.yaml"]);
    }

    /// <summary>
    ///     Test that a glob enters a folder link it meets when asked to follow links, entering each folder once (the link
    ///     and its target are one folder, so the second visit is reported as a skipped cycle), and that the block mode
    ///     refuses the link with a diagnostic instead of skipping it silently.
    /// </summary>
    [Fact]
    public void FileScope_Scope_GlobFollowLinks_EntersLinkOrReportsRefusal()
    {
        // Arrange
        _scratch.WriteText("real/terms.yaml", "x: y\n");
        CreateFolderLinkOrSkip("alias", "real");
        var options = new GlobOptions { FollowLinks = true };
        using var trusted = Scope.Trusted(_scratch.Path);
        using var block = Scope.Contained(_scratch.Path, ["."], LinkMode.Block);

        // Act
        var followed = trusted.Glob(PatternList.Of("**/terms.yaml"), options);
        var blocked = block.Glob(PatternList.Of("**/terms.yaml"), options);

        // Assert
        Assert.Equal("alias/terms.yaml", Assert.Single(followed.Matches).RelativePath);
        Assert.Contains(followed.Diagnostics, diagnostic => diagnostic.Kind == PathDiagnosticKind.CycleSkipped);
        Assert.Contains(blocked.Diagnostics, diagnostic => diagnostic.Kind == PathDiagnosticKind.Refused && diagnostic.Fault == PathFault.LinkRefused);
    }

    /// <summary>
    ///     Test that a pattern is told apart from a literal path, and that <c>**</c> that is not a whole segment is an
    ///     invalid pattern.
    /// </summary>
    [Fact]
    public void FileScope_GlobPattern_Parse_WildcardsAndInvalidPattern()
    {
        // Act
        var literal = GlobPattern.Parse("glossary/terms.yaml");
        var wildcard = GlobPattern.Parse("glossary/t?rms.yaml");
        var invalid = Assert.Throws<PathException>(() => GlobPattern.Parse("a**b.yaml"));

        // Assert
        Assert.False(literal.HasWildcard);
        Assert.True(wildcard.HasWildcard);
        Assert.Equal(PathFault.InvalidPattern, invalid.Fault);
    }

    /// <summary>
    ///     Test that an atomic write creates missing folders and replaces an existing file.
    /// </summary>
    [Fact]
    public void FileScope_Scope_TryWriteAllText_CreatesFoldersAndReplaces()
    {
        // Arrange
        using var scope = Scope.Trusted(_scratch.Path);

        // Act
        var first = scope.TryWriteAllText("docs/out/terms.md", "first\n", out _);
        var second = scope.TryWriteAllText("docs/out/terms.md", "second\n", out _);

        // Assert
        Assert.True(first);
        Assert.True(second);
        Assert.Equal("second\n", File.ReadAllText(_scratch.PathOf("docs/out/terms.md")));
    }

    /// <summary>
    ///     Test that an atomic write to a name that is a second hard link of another file replaces the name and leaves
    ///     the other file unchanged: nothing is written through a link.
    /// </summary>
    [Fact]
    public void FileScope_Scope_TryWriteAllText_HardLinkAtDestination_Replaced()
    {
        // Arrange
        _scratch.WriteText("keep.md", "kept\n");
        CreateLinkOrSkip(LinkKind.HardLink, "out.md", "keep.md");
        using var scope = Scope.Trusted(_scratch.Path);

        // Act
        var written = scope.TryWriteAllText("out.md", "new\n", out _);

        // Assert
        Assert.True(written);
        Assert.Equal("new\n", File.ReadAllText(_scratch.PathOf("out.md")));
        Assert.Equal("kept\n", File.ReadAllText(_scratch.PathOf("keep.md")));
    }

    /// <summary>
    ///     Test the path forms the library's never list depends on: a Windows UNC path classifies as a network path,
    ///     while on Linux and macOS a path starting with <c>//</c> is an ordinary fully qualified path (so the library
    ///     keeps its own <c>//host</c> rule).
    /// </summary>
    [Fact]
    public void FileScope_FsPath_Classify_NetworkForms()
    {
        // Act / Assert
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(PathForm.Network, FsPath.Classify(@"\\server\share\terms.yaml"));
        }
        else
        {
            Assert.Equal(PathForm.FullyQualified, FsPath.Classify("//server/share/terms.yaml"));
        }

        Assert.Equal(PathForm.Relative, FsPath.Classify("glossary/terms.yaml"));
    }

    /// <summary>
    ///     Test that a relative path resolves against the base folder given, with <c>..</c> collapsed, and that on
    ///     Windows a drive-relative path is refused.
    /// </summary>
    [Fact]
    public void FileScope_FsPath_Resolve_RelativeAgainstBaseAndDriveRelativeRefused()
    {
        // Act
        var resolved = FsPath.Resolve(_scratch.Path, "sub/../terms.yaml");

        // Assert
        Assert.Equal(Path.Combine(_scratch.Path, "terms.yaml"), resolved);
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(PathFault.DriveRelative, Assert.Throws<PathException>(() => FsPath.Resolve(_scratch.Path, "C:terms.yaml")).Fault);
        }
    }

    /// <summary>
    ///     Test that the path identity comparer follows the host rule: case-insensitive on Windows and macOS, exact on
    ///     Linux.
    /// </summary>
    [Fact]
    public void FileScope_PathIdentity_Comparer_FollowsTheHostRule()
    {
        // Act
        var same = PathIdentity.Comparer.Equals("/work/Terms.yaml", "/work/terms.yaml");

        // Assert
        Assert.Equal(OperatingSystem.IsWindows() || OperatingSystem.IsMacOS(), same);
    }

    /// <summary>
    ///     Lists the relative paths a pattern selects, in the order of the result.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The relative paths.</returns>
    private static List<string> Matches(Scope scope, string pattern) =>
        [.. scope.Glob(PatternList.Of(pattern)).Matches.Select(match => match.RelativePath)];

    /// <summary>
    ///     Creates a folder link in the scratch folder (a symbolic link, or a junction on Windows when symbolic links
    ///     need a privilege), or skips the test.
    /// </summary>
    /// <param name="link">The link, relative to the scratch folder.</param>
    /// <param name="target">The existing target folder, relative to the scratch folder.</param>
    private void CreateFolderLinkOrSkip(string link, string target)
    {
        if (_scratch.TryCreateLink(LinkKind.SymbolicLinkFolder, link, target, out _, out var reason))
        {
            return;
        }

        if (OperatingSystem.IsWindows() && _scratch.TryCreateLink(LinkKind.Junction, link, target, out _, out reason))
        {
            return;
        }

        Assert.Skip("Folder links cannot be created in this environment: " + reason);
    }

    /// <summary>
    ///     Creates a link of a kind in the scratch folder, or skips the test.
    /// </summary>
    /// <param name="kind">The kind of link.</param>
    /// <param name="link">The link, relative to the scratch folder.</param>
    /// <param name="target">The existing target, relative to the scratch folder.</param>
    private void CreateLinkOrSkip(LinkKind kind, string link, string target)
    {
        if (!_scratch.TryCreateLink(kind, link, target, out _, out var reason))
        {
            Assert.Skip($"Links of the kind {kind} cannot be created in this environment: {reason}");
        }
    }
}
