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

using DemaConsulting.DictionaryMark.Files;
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Core.Tests.Files;

/// <summary>
///     Unit tests for the FileAccessOptions class.
/// </summary>
[Collection("Sequential")]
public class FileAccessOptionsTests
{
    /// <summary>
    ///     Test that the options without folders use the built-in policies and report their rules.
    /// </summary>
    [Fact]
    public void FileAccessOptions_AnyAndNoSymlinks_UseBuiltInPolicies()
    {
        // Act / Assert: any allows every file and confines nothing
        Assert.Same(FileAccessPolicy.AllowAll, FileAccessOptions.Any.Policy);
        Assert.False(FileAccessOptions.Any.ConfinesToRoots);
        Assert.False(FileAccessOptions.Any.RefusesSymlinks);
        Assert.Empty(FileAccessOptions.Any.AllowedRoots);

        // Act / Assert: no-symlinks refuses links and confines nothing
        Assert.Same(FileAccessPolicy.NoSymlinks, FileAccessOptions.NoSymlinks.Policy);
        Assert.False(FileAccessOptions.NoSymlinks.ConfinesToRoots);
        Assert.True(FileAccessOptions.NoSymlinks.RefusesSymlinks);
        Assert.Empty(FileAccessOptions.NoSymlinks.AllowedRoots);
    }

    /// <summary>
    ///     Test that the roots options keep the full paths of the folders, build the policy of their mode, and refuse
    ///     a list without folders.
    /// </summary>
    [Fact]
    public void FileAccessOptions_Roots_Folders_BuildsConfiningPolicy()
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();

        // Act
        var roots = FileAccessOptions.Roots([tmpDir.DirectoryPath]);
        var both = FileAccessOptions.Roots([tmpDir.DirectoryPath], noSymlinks: true);

        // Assert: the folders, the rules and the policy names
        Assert.Equal([Path.GetFullPath(tmpDir.DirectoryPath)], roots.AllowedRoots);
        Assert.True(roots.ConfinesToRoots);
        Assert.False(roots.RefusesSymlinks);
        Assert.Equal("roots", roots.Policy.Name);
        Assert.True(both.ConfinesToRoots);
        Assert.True(both.RefusesSymlinks);
        Assert.Equal("roots+no-symlinks", both.Policy.Name);
        Assert.Throws<ArgumentException>(() => FileAccessOptions.Roots([]));
    }
}
