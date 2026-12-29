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

namespace DemaConsulting.DictionaryMark.Tests.Files;

/// <summary>
///     Helpers for the tool tests that need real directory links: creating a symbolic link or, on Windows, a junction.
/// </summary>
/// <remarks>
///     A reduced copy of the helpers of the library tests, which also use the internals of the library.
/// </remarks>
internal static class FileTestSupport
{
    /// <summary>The reason given when a test needs a Windows-only capability on another system.</summary>
    public const string WindowsOnly = "This scenario exists only on Windows.";

    /// <summary>The reason given when a test needs a case-sensitive file system on a case-insensitive one.</summary>
    public const string CaseSensitiveOnly = "This scenario needs a case-sensitive file system, and this one ignores letter case.";

    /// <summary>The reason given when a test needs a case-insensitive file system on a case-sensitive one.</summary>
    public const string CaseInsensitiveOnly = "This scenario needs a case-insensitive file system, and this one keeps letter case.";

    /// <summary>
    ///     Determines whether the file system of a folder tells names that differ only in letter case apart, by asking it:
    ///     a probe file is created and looked up under another letter case. The operating system's name does not decide,
    ///     because a Linux mount can ignore case, and a Windows folder or macOS volume can keep it.
    /// </summary>
    /// <param name="directory">The full path of an existing, writable folder.</param>
    /// <returns><see langword="true"/> when the folder is case-sensitive.</returns>
    public static bool IsCaseSensitive(string directory)
    {
        var probe = Path.Combine(directory, "case-probe.tmp");
        File.WriteAllText(probe, string.Empty);
        try
        {
            return !File.Exists(Path.Combine(directory, "CASE-PROBE.TMP"));
        }
        finally
        {
            File.Delete(probe);
        }
    }

    /// <summary>
    ///     Skips the test, with a reason, unless the file system of a folder is case-sensitive.
    /// </summary>
    /// <param name="directory">The full path of an existing, writable folder.</param>
    public static void SkipUnlessCaseSensitive(string directory)
    {
        if (!IsCaseSensitive(directory))
        {
            Assert.Skip(CaseSensitiveOnly);
        }
    }

    /// <summary>
    ///     Skips the test, with a reason, unless the file system of a folder is case-insensitive.
    /// </summary>
    /// <param name="directory">The full path of an existing, writable folder.</param>
    public static void SkipUnlessCaseInsensitive(string directory)
    {
        if (IsCaseSensitive(directory))
        {
            Assert.Skip(CaseInsensitiveOnly);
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
        if (!TryCreateDirectoryLink(link, target, out var reason))
        {
            Assert.Skip("Directory links cannot be created in this environment: " + reason);
        }
    }

    /// <summary>
    ///     Tries to create a directory link (a symbolic link, or on Windows a junction when links need a privilege).
    /// </summary>
    /// <param name="link">The full path of the link to create.</param>
    /// <param name="target">The full path of the existing target directory.</param>
    /// <param name="reason">The reason the link could not be created, or an empty string.</param>
    /// <returns><see langword="true"/> when the link exists afterwards.</returns>
    private static bool TryCreateDirectoryLink(string link, string target, out string reason)
    {
        try
        {
            Directory.CreateSymbolicLink(link, target);
            reason = string.Empty;
            return true;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            reason = ex.Message;
        }

        // Without the privilege for symbolic links a junction can still be made on Windows
        return OperatingSystem.IsWindows() && TryCreateJunction(link, target, out reason);
    }

    /// <summary>
    ///     Creates a Windows junction through the command interpreter (no privilege needed).
    /// </summary>
    /// <param name="link">The full path of the junction.</param>
    /// <param name="target">The full path of the target directory.</param>
    /// <param name="reason">The reason the junction could not be created, or an empty string.</param>
    /// <returns><see langword="true"/> when the junction exists afterwards.</returns>
    private static bool TryCreateJunction(string link, string target, out string reason)
    {
        var info = new System.Diagnostics.ProcessStartInfo("cmd.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        info.ArgumentList.Add("/c");
        info.ArgumentList.Add("mklink");
        info.ArgumentList.Add("/J");
        info.ArgumentList.Add(Path.GetFullPath(link));
        info.ArgumentList.Add(Path.GetFullPath(target));
        try
        {
            using var process = System.Diagnostics.Process.Start(info);
            if (process is null)
            {
                reason = "cmd.exe could not be started";
                return false;
            }

            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit();
            reason = process.ExitCode == 0 ? string.Empty : "mklink /J failed";
            return process.ExitCode == 0 && Directory.Exists(link);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            reason = ex.Message;
            return false;
        }
    }
}
