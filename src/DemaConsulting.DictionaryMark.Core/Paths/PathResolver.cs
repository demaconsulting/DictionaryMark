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

using System.Text.RegularExpressions;
using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Paths;

/// <summary>
///     Resolves paths that a user wrote (in a configuration file, on a command line) against a base directory,
///     expanding <c>${NAME}</c> environment-variable references.
/// </summary>
/// <remarks>
///     <para>
///         This is what DemaConsulting.FileScope does not provide: FileScope decides which files may be read and
///         written, while this class turns the text a person wrote into a path, with <c>${NAME}</c> expansion and
///         errors that quote the path as written. The lexical resolution itself is FileScope's
///         <see cref="FsPath.Resolve"/>.
///     </para>
///     <para>
///         This is the one place where DictionaryMark turns a path a person wrote into a path the file system can use,
///         so every caller expands and roots paths exactly as the table jobs do when they run. The rules are:
///     </para>
///     <list type="bullet">
///         <item>
///             <description>
///                 <c>${NAME}</c>, where NAME matches <c>[A-Za-z_][A-Za-z0-9_]*</c>, is replaced by the value of that
///                 process environment variable, read at call time. Any other <c>$</c> text is left as written.
///                 Expansion runs exactly once: a value that itself contains <c>${...}</c> is not expanded again. An
///                 undefined or empty variable is an error. This is not
///                 <see cref="Environment.ExpandEnvironmentVariables(string)"/> (which expands <c>%NAME%</c>).
///             </description>
///         </item>
///         <item>
///             <description>
///                 Only the path is expanded; the base directory is used literally. A path that is absolute after
///                 expansion ignores the base directory.
///             </description>
///         </item>
///         <item>
///             <description>
///                 <c>..</c> segments are allowed on purpose, because users reference shared files outside the folder
///                 that holds their configuration. This is therefore <b>not</b> a path-traversal guard: confine the
///                 files that untrusted content may read or write with a contained FileScope link mode
///                 (<see cref="LinkMode.Within"/> or <see cref="LinkMode.Block"/>) instead.
///             </description>
///         </item>
///         <item>
///             <description>
///                 A Windows drive-relative path (<c>C:docs</c>), a root-relative path (<c>\docs</c>) and a device
///                 path (<c>\\.\COM1</c>, <c>\\?\GLOBALROOT\...</c>) are refused, because they would be resolved
///                 against a hidden per-drive folder or reach a device.
///             </description>
///         </item>
///     </list>
///     <para>
///         Every problem with a path the user wrote (an undefined variable, a wildcard where none is allowed, a
///         malformed or too long path, a missing directory) is reported as an <see cref="InvalidOperationException"/>
///         whose message quotes the path as written and the caller's <c>description</c>, so a caller can show it to the
///         user as is. The message formats are:
///         <c>Environment variable '{name}' referenced by {description} '{path}' is not defined.</c>,
///         <c>Invalid {description} '{path}': {reason}</c>,
///         <c>{Description} '{path}' must not contain wildcard characters.</c> and
///         <c>Directory '{full path}' specified by {description} '{path}' does not exist.</c>
///     </para>
///     <para>
///         Thread safety: all members are static and stateless and safe to call concurrently. They read environment
///         variables but never modify them, and only <see cref="ResolveExistingDirectory"/> touches the file system.
///     </para>
/// </remarks>
public static partial class PathResolver
{
    /// <summary>
    ///     Sorts full paths into the stable order every file list uses: case-insensitive ordinal order, with exact
    ///     ordinal order breaking ties between paths that differ only in letter case.
    /// </summary>
    /// <remarks>
    ///     The case-insensitive primary key keeps the order the same on every platform; the exact tie-break makes the
    ///     order of two case-distinct files (possible only on a case-sensitive file system) deterministic. Pure and
    ///     thread-safe.
    /// </remarks>
    /// <param name="paths">The paths to sort. Must not be null.</param>
    /// <returns>A new list holding the paths in sorted order.</returns>
    internal static IReadOnlyList<string> SortPaths(IEnumerable<string> paths) =>
        [.. paths.OrderBy(p => p, StringComparer.OrdinalIgnoreCase).ThenBy(p => p, StringComparer.Ordinal)];

    /// <summary>
    ///     Expands <c>${NAME}</c> environment-variable references in a path.
    /// </summary>
    /// <remarks>
    ///     Only the <c>${NAME}</c> form is recognized, where NAME starts with a letter or underscore
    ///     followed by letters, digits or underscores. Any other text, including a bare <c>$</c>, is
    ///     left unchanged. Expansion happens exactly once; a variable value that itself contains
    ///     <c>${...}</c> is not expanded again. Reads the process environment; touches no file. Thread-safe.
    /// </remarks>
    /// <param name="path">The path to expand. Must not be null.</param>
    /// <param name="description">
    ///     Short description of where the path came from (for example <c>glossary path</c>), used in
    ///     the error message. Must not be null.
    /// </param>
    /// <returns>The path with every reference replaced by the variable value; the path itself when it has none.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a referenced variable is undefined or empty; the message names the variable,
    ///     the description and the original path.
    /// </exception>
    public static string ExpandEnvironmentVariables(string path, string description)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(description);

        // Replace each ${NAME} reference with the variable value, failing on undefined variables
        return EnvironmentVariableRegex().Replace(path, match =>
        {
            var name = match.Groups[1].Value;
            var value = Environment.GetEnvironmentVariable(name);
            if (string.IsNullOrEmpty(value))
            {
                throw new InvalidOperationException(
                    $"Environment variable '{name}' referenced by {description} '{path}' is not defined.");
            }

            return value;
        });
    }

    /// <summary>
    ///     Reports whether a path contains a <c>${NAME}</c> reference that
    ///     <see cref="ExpandEnvironmentVariables"/> would expand.
    /// </summary>
    /// <remarks>
    ///     Exists so that a caller which must not let untrusted text read the process environment can refuse the path
    ///     without expanding it (as <see cref="Configuration.ConfigFile.Load(string, bool)"/> does when environment variables are
    ///     disallowed). It uses the same pattern as <see cref="ExpandEnvironmentVariables"/>, so what counts as a
    ///     reference can never diverge from what would be expanded, and it never reads the environment: the answer is
    ///     the same whether or not the variable is defined, which keeps it from becoming a way to probe the
    ///     environment. Pure and thread-safe.
    /// </remarks>
    /// <param name="path">The path text to inspect. Must not be null.</param>
    /// <returns>True when the text contains at least one <c>${NAME}</c> reference; otherwise false.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="path"/> is null.</exception>
    public static bool ContainsEnvironmentReference(string path)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);

        // Match with the same pattern the expansion uses, without looking at the environment
        return EnvironmentVariableRegex().IsMatch(path);
    }

    /// <summary>
    ///     Expands variables in a path and roots it against a base directory without normalizing it.
    /// </summary>
    /// <remarks>
    ///     Used for glob patterns: normalizing a glob with <see cref="Path.GetFullPath(string)"/> would
    ///     collapse sequences such as <c>**/..</c> and change the pattern's meaning. Only
    ///     <paramref name="path"/> is expanded; <paramref name="baseDirectory"/> is used literally so
    ///     that an already-resolved directory is never expanded a second time. An absolute path
    ///     (after expansion) is returned unchanged, so absolute paths ignore the base directory.
    /// </remarks>
    /// <param name="path">The path or glob pattern to root. Must not be null.</param>
    /// <param name="baseDirectory">The directory that relative paths are rooted at. Must not be null.</param>
    /// <param name="description">Description of the path used in error messages. Must not be null.</param>
    /// <returns>The expanded path, rooted at <paramref name="baseDirectory"/> when it was relative.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="InvalidOperationException">Thrown when a referenced variable is undefined or empty.</exception>
    internal static string Combine(string path, string baseDirectory, string description)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        ArgumentNullException.ThrowIfNull(description);

        // Expand the path only, then root it (Path.Combine keeps a rooted second argument as-is)
        var expanded = ExpandEnvironmentVariables(path, description);
        return Path.Combine(baseDirectory, expanded);
    }

    /// <summary>
    ///     Expands variables in a literal file path, roots it against a base directory and normalizes it.
    /// </summary>
    /// <remarks>
    ///     Use it for literal (non-glob) paths such as output files and configuration files. The path is expanded
    ///     (see <see cref="ExpandEnvironmentVariables"/>), combined with <paramref name="baseDirectory"/> unless it is
    ///     absolute, and normalized with <see cref="FsPath.Resolve"/>: the result is a full path with <c>.</c> and
    ///     <c>..</c> segments collapsed. No file-system access is performed, so the file may or may not exist. A path
    ///     that is malformed (for example one containing a null character), too long, drive-relative, root-relative or
    ///     a device path is reported as an <see cref="InvalidOperationException"/>, so callers handle every user-path
    ///     problem through a single exception type. Thread-safe.
    /// </remarks>
    /// <param name="path">The literal path to resolve. Must not be null.</param>
    /// <param name="baseDirectory">
    ///     The directory that a relative path is rooted at, used literally (normally a full path; a relative one is
    ///     taken from the current directory). Must not be null.
    /// </param>
    /// <param name="description">
    ///     Description of where the path came from (for example <c>config file path</c>), used in error messages.
    ///     Must not be null.
    /// </param>
    /// <returns>The normalized full path.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a referenced variable is undefined or empty, or the path is malformed, too long,
    ///     drive-relative, root-relative or a device path; the message names the description and the original path.
    /// </exception>
    public static string ResolvePath(string path, string baseDirectory, string description)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        ArgumentNullException.ThrowIfNull(description);

        // Expand the path only, then resolve it against the base lexically
        return GetFullPath(baseDirectory, ExpandEnvironmentVariables(path, description), path, description);
    }

    /// <summary>
    ///     Determines whether an exception reports a malformed, unsupported or overlong path.
    /// </summary>
    /// <remarks>
    ///     Gives every caller the same definition of "invalid path" for use in exception filters, so
    ///     the list of path-validation exceptions raised by <see cref="Path"/>, <see cref="File"/> and
    ///     <see cref="Directory"/> members is kept in one place. <see cref="ArgumentNullException"/> is
    ///     excluded because a null argument is a programming error, not a user-supplied path problem.
    /// </remarks>
    /// <param name="exception">The exception to classify. Must not be null.</param>
    /// <returns>
    ///     True for <see cref="ArgumentException"/> (other than <see cref="ArgumentNullException"/>),
    ///     <see cref="NotSupportedException"/> and <see cref="PathTooLongException"/>; otherwise false.
    /// </returns>
    internal static bool IsInvalidPathException(Exception exception) =>
        exception is (ArgumentException and not ArgumentNullException) or NotSupportedException or PathTooLongException;

    /// <summary>
    ///     Resolves a directory path against a base directory as text only, without accessing the file system.
    /// </summary>
    /// <remarks>
    ///     Use it for a directory taken from untrusted content (such as the <c>root</c> key of a configuration file):
    ///     its only role is the base that relative paths are combined with, so it is never probed, and whether the
    ///     files reached through it exist, and may be read or written, is decided later by the file-access checks. A
    ///     <c>*</c> or <c>?</c> in a folder that serves as a base is almost always a mistake (both are glob wildcards
    ///     in the input patterns), so both characters are rejected after expansion. The result is normalized like
    ///     <see cref="ResolvePath"/>. Reads environment variables only; thread-safe.
    /// </remarks>
    /// <param name="path">The directory path to resolve. Must not be null.</param>
    /// <param name="baseDirectory">
    ///     The directory that a relative path is rooted at, used literally. Must not be null.
    /// </param>
    /// <param name="description">
    ///     Description of where the path came from (for example <c>root key</c>), used in error messages.
    ///     Must not be null.
    /// </param>
    /// <returns>The normalized full path; the directory may or may not exist.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a referenced variable is undefined, the expanded path contains <c>*</c> or <c>?</c>,
    ///     or the path is malformed, too long, drive-relative, root-relative or a device path; the message names the
    ///     description and path.
    /// </exception>
    public static string ResolveDirectory(string path, string baseDirectory, string description)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(baseDirectory);
        ArgumentNullException.ThrowIfNull(description);

        // Expand and root the path, rejecting wildcards before any normalization
        var expanded = ExpandEnvironmentVariables(path, description);
        var combined = Path.Combine(baseDirectory, expanded);
        if (combined.Contains('*') || combined.Contains('?'))
        {
            throw new InvalidOperationException(
                $"{Capitalize(description)} '{path}' must not contain wildcard characters.");
        }

        // Collapse "." and ".." segments; this is text arithmetic and touches nothing on disk
        return GetFullPath(baseDirectory, expanded, path, description);
    }

    /// <summary>
    ///     Resolves a directory path against a base directory and requires the directory to exist.
    /// </summary>
    /// <remarks>
    ///     Use it for a trusted directory option (for example a command-line root folder) where a typing mistake should
    ///     be reported at once. The path is first resolved as text by <see cref="ResolveDirectory"/> (which rejects
    ///     wildcards); the check for existence then accesses the file system. An existing file is not accepted as a
    ///     directory. The check is a snapshot, not a security decision: the directory can change afterwards.
    ///     Thread-safe.
    /// </remarks>
    /// <param name="path">The directory path to resolve. Must not be null.</param>
    /// <param name="baseDirectory">
    ///     The directory that a relative path is rooted at, used literally. Must not be null.
    /// </param>
    /// <param name="description">
    ///     Description of where the path came from (for example <c>--root option</c>), used in error
    ///     messages. Must not be null.
    /// </param>
    /// <returns>The normalized full path of the existing directory.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a referenced variable is undefined, the expanded path contains <c>*</c> or
    ///     <c>?</c>, the path is malformed, too long, drive-relative, root-relative or a device path, or the
    ///     directory does not exist; the message names the description and path.
    /// </exception>
    public static string ResolveExistingDirectory(string path, string baseDirectory, string description)
    {
        // Resolve the path as text (validating the arguments and rejecting wildcards), then require the
        // directory to exist
        var full = ResolveDirectory(path, baseDirectory, description);
        if (!Directory.Exists(full))
        {
            throw new InvalidOperationException(
                $"Directory '{full}' specified by {description} '{path}' does not exist.");
        }

        return full;
    }

    /// <summary>
    ///     Resolves an expanded path against a base directory lexically, reporting a path that cannot be resolved with
    ///     the user's context.
    /// </summary>
    /// <remarks>
    ///     The base directory is first made a full path (a relative one is taken from the current directory), because
    ///     <see cref="FsPath.Resolve"/> never reads the working directory itself. <see cref="FsPath.Resolve"/> decides
    ///     which path forms are refused; <see cref="Path.GetFullPath(string)"/> gives the normalized spelling. FileScope's
    ///     <see cref="PathException"/> is an <see cref="ArgumentException"/>, so every refusal is caught by
    ///     <see cref="IsInvalidPathException"/>.
    /// </remarks>
    /// <param name="baseDirectory">The directory that a relative path is rooted at.</param>
    /// <param name="expanded">The path after <c>${NAME}</c> expansion.</param>
    /// <param name="path">The path as written by the user, quoted in the error message.</param>
    /// <param name="description">Description of the path used in the error message.</param>
    /// <returns>The normalized full path.</returns>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when the path or the base is malformed, unsupported, too long, drive-relative, root-relative or a
    ///     device path.
    /// </exception>
    private static string GetFullPath(string baseDirectory, string expanded, string path, string description)
    {
        try
        {
            // FileScope refuses the forms that have no safe meaning; the text is then normalized as .NET does, so a
            // share root keeps the spelling it always had (no trailing separator)
            var fullBase = Path.GetFullPath(baseDirectory);
            _ = FsPath.Resolve(fullBase, expanded);
            return Path.GetFullPath(Path.Combine(fullBase, expanded));
        }
        catch (Exception ex) when (IsInvalidPathException(ex))
        {
            throw new InvalidOperationException($"Invalid {description} '{path}': {ex.Message}", ex);
        }
    }

    /// <summary>
    ///     Capitalizes the first character of a description so it can start a sentence.
    /// </summary>
    /// <param name="text">The text to capitalize.</param>
    /// <returns>The text with its first character in upper case.</returns>
    private static string Capitalize(string text) =>
        text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>Matches <c>${VAR}</c> references.</summary>
    [GeneratedRegex(@"\$\{([A-Za-z_][A-Za-z0-9_]*)\}")]
    private static partial Regex EnvironmentVariableRegex();
}
