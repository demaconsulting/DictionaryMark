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

using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Tests.Utilities;

/// <summary>
///     Subsystem tests for the Utilities subsystem covering
///     PathHelpers path-combination and traversal-prevention workflows, and the TemporaryDirectory
///     creation, file-path resolution, traversal rejection and disposal workflows.
/// </summary>
[Collection("Sequential")]
public class UtilitiesSubsystemTests
{
    /// <summary>
    ///     Test that utilities subsystem can handle path combination workflows.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_PathResolutionWorkflow_ValidPaths_ResolvesCorrectly()
    {
        // Arrange: setup base path and test paths for path combination testing
        var basePath = Path.GetTempPath();
        var testPaths = new[]
        {
            "test.txt",
            "subdirectory/test.txt",
            "nested/dir/test.txt"
        };

        // Act & Assert: combine each test path with base path and verify results are valid absolute paths
        foreach (var testPath in testPaths)
        {
            var combinedPath = PathHelpers.SafePathCombine(basePath, testPath);
            var fullBasePath = Path.GetFullPath(basePath);
            var fullCombinedPath = Path.GetFullPath(combinedPath);
            var relativePath = Path.GetRelativePath(fullBasePath, fullCombinedPath);

            Assert.True(Path.IsPathFullyQualified(combinedPath),
                $"SafePathCombine should return absolute path for {testPath}");
            Assert.False(
                Path.IsPathRooted(relativePath) ||
                relativePath.Equals("..", StringComparison.Ordinal) ||
                relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                relativePath.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal),
                $"Combined path should be within base directory for {testPath}");
        }
    }

    /// <summary>
    ///     Test that utilities subsystem rejects dangerous path traversal attempts.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_PathTraversalValidation_DangerousPaths_ThrowsException()
    {
        // Arrange: setup base path and dangerous path traversal attempts
        var basePath = Path.GetTempPath();
        var dangerousPaths = new[]
        {
            "../escape.txt",
            "../../escape.txt",
            "subdir/../../../escape.txt"
        };

        // Act & Assert: attempt path traversal and verify exceptions are thrown
        foreach (var dangerousPath in dangerousPaths)
        {
            Assert.Throws<ArgumentException>(() =>
                PathHelpers.SafePathCombine(basePath, dangerousPath));
        }
    }

    /// <summary>
    ///     Test that utilities subsystem rejects absolute path injection at the subsystem level.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_AbsolutePathRejection_ThrowsException()
    {
        // Arrange: setup base path and absolute path injection attempts
        var basePath = Path.GetTempPath();
        var absolutePaths = new List<string> { "/etc/passwd" };
        if (OperatingSystem.IsWindows())
        {
            absolutePaths.Add(@"C:\Windows\System32\file.txt");
        }

        // Act & Assert: attempt absolute path injection and verify exceptions are thrown
        foreach (var absolutePath in absolutePaths)
        {
            Assert.Throws<ArgumentException>(() =>
                PathHelpers.SafePathCombine(basePath, absolutePath));
        }
    }

    /// <summary>
    ///     Test that utilities subsystem can handle directory creation workflows.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_DirectoryCreationWorkflow_ValidPaths_CreatesDirectories()
    {
        // Arrange: setup two temporary root directories for the test
        using var tmpDir1 = new TemporaryDirectory();
        using var tmpDir2 = new TemporaryDirectory();
        var testDirs = new[]
        {
            tmpDir1.DirectoryPath,
            PathHelpers.SafePathCombine(tmpDir2.DirectoryPath, "subdirectory")
        };

        // Act & Assert: create directories and verify they exist
        foreach (var testDir in testDirs)
        {
            Directory.CreateDirectory(testDir);

            Assert.True(Directory.Exists(testDir),
                $"Directory should be created successfully: {testDir}");
        }
    }

    /// <summary>
    ///     Test that utilities subsystem prepares an output file path in a folder that does not exist yet.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_OutputFileWorkflow_MissingFolder_CreatesFolderForFile()
    {
        // Arrange: a safe output path below a folder that does not exist
        var rootDir = PathHelpers.SafePathCombine(Path.GetTempPath(), $"output_{Guid.NewGuid()}");
        var outputFile = PathHelpers.SafePathCombine(rootDir, "reports/result.txt");
        try
        {
            // Act: create the folder of the output file, then write the file
            PathHelpers.CreateParentDirectory(outputFile);
            File.WriteAllText(outputFile, "result");

            // Assert: the file was written into the new folder
            Assert.Equal("result", File.ReadAllText(outputFile));
        }
        finally
        {
            if (Directory.Exists(rootDir))
            {
                Directory.Delete(rootDir, true);
            }
        }
    }

    /// <summary>
    ///     Test that a temporary directory resolves a nested relative path inside itself and creates the intermediate
    ///     folders, so a file can be written there at once.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_TemporaryDirectory_GetFilePath_ResolvesInsideAndCreatesFolders()
    {
        // Arrange: a temporary directory
        using var tmpDir = new TemporaryDirectory();

        // Act: resolve a nested path and write a file to it
        var filePath = tmpDir.GetFilePath(Path.Combine("reports", "daily", "result.txt"));
        File.WriteAllText(filePath, "result");

        // Assert: the path lies inside the temporary directory and the file was written
        var relative = Path.GetRelativePath(tmpDir.DirectoryPath, filePath);
        Assert.Equal(Path.Combine("reports", "daily", "result.txt"), relative);
        Assert.True(Directory.Exists(Path.Combine(tmpDir.DirectoryPath, "reports", "daily")));
        Assert.Equal("result", File.ReadAllText(filePath));
    }

    /// <summary>
    ///     Test that a temporary directory rejects a relative path that escapes it, and a rooted path, with an
    ///     ArgumentException, and creates nothing outside itself.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_TemporaryDirectory_TraversalPath_ThrowsArgumentException()
    {
        // Arrange: a temporary directory inside an outer temporary directory, so an escape would be visible
        using var outer = new TemporaryDirectory();
        using var tmpDir = new TemporaryDirectory(outer.DirectoryPath);
        var rooted = Path.Combine(outer.DirectoryPath, "rooted.txt");

        // Act / Assert: escaping and rooted paths are rejected
        Assert.Throws<ArgumentException>(() => tmpDir.GetFilePath(Path.Combine("..", "escape", "file.txt")));
        Assert.Throws<ArgumentException>(() => tmpDir.GetFilePath(rooted));

        // Assert: nothing was created beside the temporary directory
        Assert.Equal([tmpDir.DirectoryPath], Directory.GetFileSystemEntries(outer.DirectoryPath));
    }

    /// <summary>
    ///     Test that disposing a temporary directory deletes the folder together with its files and sub-folders.
    /// </summary>
    [Fact]
    public void UtilitiesSubsystem_TemporaryDirectory_Dispose_DeletesFolderAndContents()
    {
        // Arrange: a temporary directory holding a file and a nested file
        var tmpDir = new TemporaryDirectory();
        var directory = tmpDir.DirectoryPath;
        File.WriteAllText(tmpDir.GetFilePath("top.txt"), "top");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("nested", "inner.txt")), "inner");

        // Act
        tmpDir.Dispose();

        // Assert: the folder and its contents are gone
        Assert.False(Directory.Exists(directory));
    }
}
