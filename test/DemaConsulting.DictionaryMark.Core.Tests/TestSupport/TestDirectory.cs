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

namespace DemaConsulting.DictionaryMark.Core.Tests.TestSupport;

/// <summary>
///     A uniquely named test folder that is deleted, with everything in it, when disposed.
/// </summary>
/// <remarks>
///     The library's tests work only in folders like this one, so they read no repository file and leave nothing
///     behind. It mirrors the tool's temporary-directory unit, which stays in the tool: the library tests do not
///     depend on the tool.
/// </remarks>
internal sealed class TestDirectory : IDisposable
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="TestDirectory"/> class, creating a uniquely named folder under
    ///     the supplied base folder.
    /// </summary>
    /// <param name="baseDirectory">
    ///     The folder to create the test folder in; <see langword="null"/> for the current directory.
    /// </param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="baseDirectory"/> is empty or white space.</exception>
    public TestDirectory(string? baseDirectory = null)
    {
        if (baseDirectory != null && string.IsNullOrWhiteSpace(baseDirectory))
        {
            throw new ArgumentException("Base directory must not be empty or whitespace.", nameof(baseDirectory));
        }

        DirectoryPath = Path.Combine(baseDirectory ?? Environment.CurrentDirectory, $"tmp-{Guid.NewGuid():N}");
        Directory.CreateDirectory(DirectoryPath);
    }

    /// <summary>
    ///     Gets the path of the test folder.
    /// </summary>
    public string DirectoryPath { get; }

    /// <summary>
    ///     Gets the path of a file inside the test folder, creating its parent folders.
    /// </summary>
    /// <param name="relativePath">The path of the file relative to the test folder. Must not be null.</param>
    /// <returns>The test folder combined with <paramref name="relativePath"/> (not normalized).</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="relativePath"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when the path would leave the test folder.</exception>
    public string GetFilePath(string relativePath)
    {
        ArgumentNullException.ThrowIfNull(relativePath);

        // Keep every file inside the test folder, so a test can never write elsewhere by mistake
        var path = Path.Combine(DirectoryPath, relativePath);
        var relative = Path.GetRelativePath(Path.GetFullPath(DirectoryPath), Path.GetFullPath(path));
        if (relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(relative))
        {
            throw new ArgumentException($"Invalid path component: {relativePath}", nameof(relativePath));
        }

        // Create the folders the file will be written into
        var directory = Path.GetDirectoryName(path);
        if (directory != null)
        {
            Directory.CreateDirectory(directory);
        }

        return path;
    }

    /// <summary>
    ///     Writes two files into the test folder whose names differ only in letter case, or skips the test where the
    ///     host cannot hold them as two distinct files.
    /// </summary>
    /// <remarks>
    ///     Skips on Windows and macOS, whose path rule treats names differing only in letter case as one file, and
    ///     wherever the folder is observed to be case-insensitive (the second write replaced the first). The test runs on
    ///     a case-sensitive Linux folder, the default there. No file-system setting is changed.
    /// </remarks>
    /// <param name="lowerName">The first file name, for example <c>terms.yaml</c>.</param>
    /// <param name="lowerText">The text of the first file.</param>
    /// <param name="upperName">The second file name, differing from the first only in letter case.</param>
    /// <param name="upperText">The text of the second file.</param>
    /// <returns>The full paths of the two files.</returns>
    public (string Lower, string Upper) WriteCaseDistinctFilesOrSkip(
        string lowerName, string lowerText, string upperName, string upperText)
    {
        // The host rule merges the two names on Windows and macOS, so there is nothing to observe
        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS())
        {
            Assert.Skip("The host compares paths case-insensitively, so names differing only in letter case are one file.");
        }

        // Write both files; a case-insensitive folder keeps only one of them
        var lower = Path.GetFullPath(GetFilePath(lowerName));
        var upper = Path.GetFullPath(GetFilePath(upperName));
        File.WriteAllText(lower, lowerText);
        File.WriteAllText(upper, upperText);
        if (Directory.GetFiles(Path.GetDirectoryName(lower)!).Length != 2)
        {
            Assert.Skip("The temporary folder is observed to be case-insensitive.");
        }

        return (lower, upper);
    }

    /// <summary>
    ///     Deletes the test folder and everything in it; a failure to delete is ignored.
    /// </summary>
    public void Dispose()
    {
        try
        {
            if (Directory.Exists(DirectoryPath))
            {
                Directory.Delete(DirectoryPath, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Best effort: a leftover test folder must not fail a test
        }
    }
}
