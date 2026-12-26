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

using System.Diagnostics;

namespace DemaConsulting.DictionaryMark.Core.Tests.TestSupport;

/// <summary>
///     Helpers for the tests of the library's file access: an unreadable folder, links and a named pipe as fixtures.
/// </summary>
/// <remarks>
///     A scenario the host cannot create (a link without the privilege, a named pipe on Windows) is skipped with its
///     reason, never passed silently. Hard links are created with FileScope's <c>ScratchDirectory.TryCreateLink</c> in
///     the tests that need them.
/// </remarks>
internal static class FileTestSupport
{
    /// <summary>The reason given when a test needs a Windows-only capability on another system.</summary>
    public const string WindowsOnly = "This scenario exists only on Windows.";

    /// <summary>The reason given when a test needs a Linux or macOS capability on another system.</summary>
    public const string UnixOnly = "This scenario exists only on Linux and macOS.";

    /// <summary>The reason given when a permission test runs where permissions are not enforced (as root).</summary>
    public const string PermissionsNotEnforced = "Folder permissions are not enforced for this user (running as root).";

    /// <summary>
    ///     Makes a folder execute-only for its owner (mode 0100: it may be searched but not listed) on Linux and macOS.
    /// </summary>
    /// <param name="path">The full path of the folder.</param>
    /// <returns>
    ///     <see langword="true"/> when listing the folder is now refused; <see langword="false"/> on Windows or where
    ///     permissions are not enforced (a process running as root).
    /// </returns>
    public static bool TryMakeExecuteOnly(string path)
    {
        if (OperatingSystem.IsWindows())
        {
            return false;
        }

        File.SetUnixFileMode(path, UnixFileMode.UserExecute);
        try
        {
            _ = Directory.EnumerateFileSystemEntries(path).Any();
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>
    ///     Gives the owner full access to a folder again (mode 0700) on Linux and macOS, so it can be deleted.
    /// </summary>
    /// <param name="path">The full path of the folder.</param>
    public static void RestoreOwnerAccess(string path)
    {
        if (!OperatingSystem.IsWindows() && Directory.Exists(path))
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>
    ///     Removes a directory link (a symbolic link or a junction) without touching its target.
    /// </summary>
    /// <param name="link">The full path of the link.</param>
    public static void RemoveDirectoryLink(string link)
    {
        // On Windows a junction or directory link is removed like an empty directory; on Unix a symbolic link is a file
        if (OperatingSystem.IsWindows())
        {
            Directory.Delete(link);
        }
        else
        {
            File.Delete(link);
        }
    }

    /// <summary>
    ///     Creates a directory link, or skips the test when the host cannot create one (not expected on CI: Windows falls
    ///     back to a junction, which needs no privilege).
    /// </summary>
    /// <param name="link">The full path of the link to create.</param>
    /// <param name="target">The full path of the existing target directory.</param>
    public static void CreateDirectoryLinkOrSkip(string link, string target)
    {
        if (!FileLinkSupport.TryCreateDirectoryLink(link, target, out var reason))
        {
            Assert.Skip("Directory links cannot be created in this environment: " + reason);
        }
    }

    /// <summary>
    ///     Creates a symbolic link to a file, or skips the test when the host cannot create one (Windows without
    ///     Developer Mode or administrator rights).
    /// </summary>
    /// <param name="link">The full path of the link to create.</param>
    /// <param name="target">The full path of the target file.</param>
    public static void CreateFileLinkOrSkip(string link, string target)
    {
        if (!FileLinkSupport.TryCreateFileLink(link, target, out var reason))
        {
            Assert.Skip("File symbolic links cannot be created in this environment: " + reason);
        }
    }

    /// <summary>
    ///     Creates a named pipe (FIFO) with <c>mkfifo</c> (Linux and macOS).
    /// </summary>
    /// <param name="path">The full path of the pipe.</param>
    /// <returns>An empty string on success, otherwise the reason it failed.</returns>
    public static string CreateFifo(string path)
    {
        var info = new ProcessStartInfo("mkfifo")
        {
            UseShellExecute = false,
            RedirectStandardError = true,
        };
        info.ArgumentList.Add(path);
        using var process = Process.Start(info);
        if (process is null)
        {
            return "mkfifo could not be started";
        }

        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode == 0 ? string.Empty : "mkfifo failed: " + error;
    }
}
