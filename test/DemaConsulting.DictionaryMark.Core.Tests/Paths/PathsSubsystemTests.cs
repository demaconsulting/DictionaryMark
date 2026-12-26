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
using DemaConsulting.DictionaryMark.Paths;

namespace DemaConsulting.DictionaryMark.Core.Tests.Paths;

/// <summary>
///     Subsystem tests for the Paths subsystem: PathResolver and GlobMatcher working together to turn the paths and
///     glob patterns a user wrote into files, relative to a base directory and with environment-variable references.
/// </summary>
[Collection("Sequential")]
public class PathsSubsystemTests
{
    /// <summary>
    ///     Test that GlobMatcher resolves files matching a wildcard pattern at the subsystem level.
    /// </summary>
    [Fact]
    public void PathsSubsystem_GlobMatcher_ResolvesFiles()
    {
        // Arrange: create a temporary directory with a known file
        using var tmpDir = new TestDirectory();
        var testFile = tmpDir.GetFilePath("test.yaml");
        File.WriteAllText(testFile, "key: value\n");

        // Act: resolve files matching an absolute wildcard pattern
        var files = GlobMatcher.GetFiles([Path.Combine(tmpDir.DirectoryPath, "*.yaml")]);

        // Assert: the test file is found in the resolved list
        Assert.Contains(testFile, files);
    }

    /// <summary>
    ///     Test that path resolution and file matching together resolve output paths and input
    ///     globs containing '..' segments against a base directory.
    /// </summary>
    [Fact]
    public void PathsSubsystem_PathResolution_ParentSegments_ResolvesFiles()
    {
        // Arrange: a shared dictionary beside a config directory
        using var tmpDir = new TestDirectory();
        var shared = tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml"));
        File.WriteAllText(shared, "key: value\n");
        var configDirectory = Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "config")).FullName;

        // Act: resolve an input glob and an output path relative to the config directory
        var inputs = GlobMatcher.Resolve(["sub/../../shared/*.yaml"], configDirectory);
        var output = PathResolver.ResolvePath("../out/terms.md", configDirectory, "output path");

        // Assert: both resolve to normalized paths outside the config directory
        Assert.Equal([Path.GetFullPath(shared)], inputs);
        Assert.Equal(Path.Combine(tmpDir.DirectoryPath, "out", "terms.md"), output);
    }

    /// <summary>
    ///     Test that a root directory containing '..' resolves and serves as the base for input globs
    ///     that also contain '..'.
    /// </summary>
    [Fact]
    public void PathsSubsystem_PathResolution_RootDirectoryWithParentSegments_ResolvesFiles()
    {
        // Arrange: directories a, b and c under a temporary directory, with a dictionary in c
        using var tmpDir = new TestDirectory();
        Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "a"));
        Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "b"));
        var file = tmpDir.GetFilePath(Path.Combine("c", "terms.yaml"));
        File.WriteAllText(file, "key: value\n");

        // Act: resolve the root "a/../b", then a glob climbing from it into c
        var root = PathResolver.ResolveExistingDirectory("a/../b", tmpDir.DirectoryPath, "--root option");
        var inputs = GlobMatcher.Resolve(["../c/*.yaml"], root);

        // Assert: the root is normalized and the glob finds the dictionary
        Assert.Equal(Path.Combine(tmpDir.DirectoryPath, "b"), root);
        Assert.Equal([Path.GetFullPath(file)], inputs);
    }


    /// <summary>
    ///     Test that a path with an environment-variable reference is detected without reading the environment, and
    ///     that the same text, once trusted, is expanded and then matched by the glob matcher.
    /// </summary>
    [Fact]
    public void PathsSubsystem_EnvironmentVariables_DetectedThenExpandedForMatching()
    {
        // Arrange: a dictionary in a folder named by an environment variable
        using var tmpDir = new TestDirectory();
        var file = tmpDir.GetFilePath(Path.Combine("glossary", "terms.yaml"));
        File.WriteAllText(file, "key: value\n");
        const string Name = "DICTIONARYMARK_PATHS_SUBSYSTEM_TEST";
        var pattern = "${" + Name + "}/*.yaml";
        Environment.SetEnvironmentVariable(Name, Path.Combine(tmpDir.DirectoryPath, "glossary"));
        try
        {
            // Act: detect the reference, then resolve the trusted pattern
            var detected = PathResolver.ContainsEnvironmentReference(pattern);
            var inputs = GlobMatcher.Resolve([pattern], tmpDir.DirectoryPath);

            // Assert: the reference was seen, and the expanded pattern found the dictionary
            Assert.True(detected);
            Assert.Equal([Path.GetFullPath(file)], inputs);
        }
        finally
        {
            Environment.SetEnvironmentVariable(Name, null);
        }
    }

    /// <summary>
    ///     Test that strict resolution resolves a relative literal path and a relative glob against the base directory
    ///     into the full paths of the files they name.
    /// </summary>
    [Fact]
    public void PathsSubsystem_FileMatching_LiteralAndGlob_ResolvedAgainstBaseDirectory()
    {
        // Arrange: a base folder holding one literal file and two files matched by a glob
        using var tmpDir = new TestDirectory();
        var literal = tmpDir.GetFilePath(Path.Combine("base", "main.yaml"));
        var first = tmpDir.GetFilePath(Path.Combine("base", "glossary", "a.yaml"));
        var second = tmpDir.GetFilePath(Path.Combine("base", "glossary", "b.yaml"));
        File.WriteAllText(literal, "Main: m\n");
        File.WriteAllText(first, "A: a\n");
        File.WriteAllText(second, "B: b\n");
        var baseDirectory = Path.Combine(tmpDir.DirectoryPath, "base");

        // Act
        var files = GlobMatcher.Resolve(["main.yaml", "glossary/*.yaml"], baseDirectory);

        // Assert: the full path of every named file, rooted at the base folder
        Assert.Equal([Path.GetFullPath(first), Path.GetFullPath(second), Path.GetFullPath(literal)], files);
    }

    /// <summary>
    ///     Test that strict resolution returns each file once, in sorted order, however many patterns name it and in
    ///     whatever order the patterns are written.
    /// </summary>
    [Fact]
    public void PathsSubsystem_FileMatching_DuplicatesAndOrder_SortedAndDeduplicated()
    {
        // Arrange: three files; the patterns name them out of order and name two of them twice
        using var tmpDir = new TestDirectory();
        var alpha = tmpDir.GetFilePath("alpha.yaml");
        var beta = tmpDir.GetFilePath("Beta.yaml");
        var gamma = tmpDir.GetFilePath("gamma.yaml");
        File.WriteAllText(alpha, "A: a\n");
        File.WriteAllText(beta, "B: b\n");
        File.WriteAllText(gamma, "G: g\n");

        // Act
        var files = GlobMatcher.Resolve(["gamma.yaml", "*.yaml", "alpha.yaml", "./gamma.yaml"], tmpDir.DirectoryPath);

        // Assert: each file once, in case-insensitive order
        Assert.Equal([Path.GetFullPath(alpha), Path.GetFullPath(beta), Path.GetFullPath(gamma)], files);
    }

    /// <summary>
    ///     Test that strict resolution fails for a glob that matches nothing and for a literal file that does not
    ///     exist, naming the pattern as written or the full path of the missing file.
    /// </summary>
    [Fact]
    public void PathsSubsystem_FileMatching_UnmatchedPattern_FailsNamingThePattern()
    {
        // Arrange: a folder with one file that neither failing pattern names
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "T: t\n");

        // Act
        var glob = Assert.Throws<InvalidOperationException>(
            () => GlobMatcher.Resolve(["terms.yaml", "glossary/*.json"], tmpDir.DirectoryPath));
        var literal = Assert.Throws<InvalidOperationException>(
            () => GlobMatcher.Resolve(["absent.yaml"], tmpDir.DirectoryPath));

        // Assert: the glob is named as written, the missing literal by its full path
        Assert.Equal("Input pattern 'glossary/*.json' matched no files.", glob.Message);
        Assert.Equal($"Input file '{Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "absent.yaml")}' was not found.", literal.Message);
    }
}
