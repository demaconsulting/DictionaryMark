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
///     Subsystem tests for the Paths subsystem: PathResolver turning the paths a user wrote into full paths, relative to
///     a base directory and with environment-variable references. Matching glob patterns against files is FileScope's
///     job and is tested with the Dictionary subsystem.
/// </summary>
[Collection("Sequential")]
public class PathsSubsystemTests
{
    /// <summary>
    ///     Test that a path containing '..' segments resolves against a base directory into a normalized full path that
    ///     may lie outside the base, which is how users reference shared files.
    /// </summary>
    [Fact]
    public void PathsSubsystem_PathResolution_ParentSegments_ResolvedOutsideBase()
    {
        // Arrange: a config directory beside an output directory
        using var tmpDir = new TestDirectory();
        var configDirectory = Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "config")).FullName;

        // Act: resolve an output path relative to the config directory
        var output = PathResolver.ResolvePath("sub/../../out/terms.md", configDirectory, "output path");

        // Assert: normalized, outside the config directory
        Assert.Equal(Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "out", "terms.md"), output);
    }

    /// <summary>
    ///     Test that a root directory containing '..' resolves to an existing folder that then serves as the base of a
    ///     path that also contains '..'.
    /// </summary>
    [Fact]
    public void PathsSubsystem_PathResolution_RootDirectoryWithParentSegments_ServesAsBase()
    {
        // Arrange: directories a, b and c under a temporary directory, with a dictionary in c
        using var tmpDir = new TestDirectory();
        Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "a"));
        Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "b"));
        var file = tmpDir.GetFilePath(Path.Combine("c", "terms.yaml"));
        File.WriteAllText(file, "key: value\n");

        // Act: resolve the root "a/../b", then a path climbing from it into c
        var root = PathResolver.ResolveExistingDirectory("a/../b", tmpDir.DirectoryPath, "--root option");
        var input = PathResolver.ResolvePath("../c/terms.yaml", root, "glossary path");

        // Assert: the root is normalized and the path names the dictionary
        Assert.Equal(Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "b"), root);
        Assert.Equal(Path.GetFullPath(file), input);
    }

    /// <summary>
    ///     Test that a path with an environment-variable reference is detected while the variable is not defined, so
    ///     untrusted text can be refused without reading the environment, and that the same text, once trusted and the
    ///     variable defined, is expanded and resolved.
    /// </summary>
    [Fact]
    public void PathsSubsystem_EnvironmentVariables_DetectedWhileUnsetThenExpanded()
    {
        // Arrange: a dictionary in a folder that the variable will name; the variable is not defined yet
        using var tmpDir = new TestDirectory();
        var file = tmpDir.GetFilePath(Path.Combine("glossary", "terms.yaml"));
        File.WriteAllText(file, "key: value\n");
        const string Name = "DICTIONARYMARK_PATHS_SUBSYSTEM_TEST";
        var path = "${" + Name + "}/terms.yaml";
        var saved = Environment.GetEnvironmentVariable(Name);
        Environment.SetEnvironmentVariable(Name, null);
        try
        {
            // Act: detect the reference with the variable unset, then define it and resolve the trusted path
            var detected = PathResolver.ContainsEnvironmentReference(path);
            Environment.SetEnvironmentVariable(Name, Path.Combine(tmpDir.DirectoryPath, "glossary"));
            var resolved = PathResolver.ResolvePath(path, tmpDir.DirectoryPath, "glossary path");

            // Assert: the reference was seen without the variable, and the expanded path names the dictionary
            Assert.True(detected);
            Assert.Equal(Path.GetFullPath(file), resolved);
        }
        finally
        {
            Environment.SetEnvironmentVariable(Name, saved);
        }
    }

    /// <summary>
    ///     Test that a directory taken from untrusted text is resolved without being probed, while a trusted directory
    ///     option is required to exist.
    /// </summary>
    [Fact]
    public void PathsSubsystem_DirectoryResolution_UntrustedNotProbedTrustedMustExist()
    {
        // Arrange: a folder that does not exist
        using var tmpDir = new TestDirectory();

        // Act
        var untrusted = PathResolver.ResolveDirectory("missing/../shared", tmpDir.DirectoryPath, "root key");
        var trusted = Assert.Throws<InvalidOperationException>(
            () => PathResolver.ResolveExistingDirectory("shared", tmpDir.DirectoryPath, "--root option"));

        // Assert: the untrusted folder resolves as text; the trusted one is reported as missing
        Assert.Equal(Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "shared"), untrusted);
        Assert.Contains("specified by --root option 'shared' does not exist.", trusted.Message);
    }

    /// <summary>
    ///     Test that Windows drive-relative and root-relative paths, which would be resolved against a hidden per-drive
    ///     folder or the current drive, are refused with the path as written. Windows only.
    /// </summary>
    [Fact]
    public void PathsSubsystem_PathResolution_DriveAndRootRelativeOnWindows_Refused()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip(FileTestSupport.WindowsOnly);
        }

        // Arrange
        using var tmpDir = new TestDirectory();

        // Act
        var driveRelative = Assert.Throws<InvalidOperationException>(
            () => PathResolver.ResolvePath("C:docs", tmpDir.DirectoryPath, "output path"));
        var rootRelative = Assert.Throws<InvalidOperationException>(
            () => PathResolver.ResolvePath(@"\docs", tmpDir.DirectoryPath, "output path"));

        // Assert
        Assert.StartsWith("Invalid output path 'C:docs': ", driveRelative.Message);
        Assert.StartsWith(@"Invalid output path '\docs': ", rootRelative.Message);
    }
}
