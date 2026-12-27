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

namespace DemaConsulting.DictionaryMark.Files;

/// <summary>
///     The file access of a generation run: which local files the judged paths of the table jobs may read and write.
/// </summary>
/// <remarks>
///     <para>
///         The options mirror the <c>--file-access</c> modes of the <c>dictionarymark</c> tool: <see cref="Any"/>
///         (<c>any</c>, the default) reads every regular local file; <see cref="NoSymlinks"/> (<c>no-symlinks</c>)
///         refuses a file reached through a symbolic link or junction; <see cref="Roots"/> (<c>roots</c>, or
///         <c>roots,no-symlinks</c>) keeps the files inside the allowed folders. They judge the inputs and outputs of
///         configuration-file table jobs and the relative command-line paths that a configuration file's <c>root</c>
///         key relocates; every other path is never judged.
///     </para>
///     <para>
///         Network paths, device paths and anything that is not a regular file are refused whatever the options.
///         Instances are immutable and thread-safe, so one instance can be shared by every job of a run.
///     </para>
/// </remarks>
public sealed class FileAccessOptions
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="FileAccessOptions"/> class.
    /// </summary>
    /// <param name="policy">The policy that judges the files.</param>
    /// <param name="allowedRoots">The full paths of the allowed folders; empty unless the files are confined.</param>
    /// <param name="refusesSymlinks">Whether a file reached through a link is refused.</param>
    private FileAccessOptions(FileAccessPolicy policy, IReadOnlyList<string> allowedRoots, bool refusesSymlinks)
    {
        Policy = policy;
        AllowedRoots = allowedRoots;
        RefusesSymlinks = refusesSymlinks;
    }

    /// <summary>
    ///     Gets the options that allow every regular local file (<c>--file-access any</c>, the default).
    /// </summary>
    public static FileAccessOptions Any { get; } = new(FileAccessPolicy.AllowAll, [], false);

    /// <summary>
    ///     Gets the options that refuse a file reached through a symbolic link or junction
    ///     (<c>--file-access no-symlinks</c>).
    /// </summary>
    public static FileAccessOptions NoSymlinks { get; } = new(FileAccessPolicy.NoSymlinks, [], true);

    /// <summary>
    ///     Gets the full paths of the allowed folders; empty unless <see cref="ConfinesToRoots"/> is true.
    /// </summary>
    public IReadOnlyList<string> AllowedRoots { get; }

    /// <summary>
    ///     Gets a value indicating whether the files are confined to <see cref="AllowedRoots"/>.
    /// </summary>
    public bool ConfinesToRoots => AllowedRoots.Count > 0;

    /// <summary>
    ///     Gets a value indicating whether a file reached through a symbolic link or junction is refused.
    /// </summary>
    public bool RefusesSymlinks { get; }

    /// <summary>
    ///     Gets the policy that judges the files.
    /// </summary>
    internal FileAccessPolicy Policy { get; }

    /// <summary>
    ///     Creates the options that keep the files inside the allowed folders (<c>--file-access roots</c>, or
    ///     <c>roots,no-symlinks</c>).
    /// </summary>
    /// <remarks>
    ///     A file is allowed only when both the path as written and its real path lie inside one of the folders, so a
    ///     link is followed only when it stays inside them. Relative folders are made full against the current
    ///     directory, and the real location of each folder is captured <b>now</b>: create the folders before the
    ///     options, because a folder that does not exist yet allows no file, even once it exists.
    /// </remarks>
    /// <param name="allowedRoots">The allowed folders; at least one, none null, empty or invalid.</param>
    /// <param name="noSymlinks">True to also refuse a file reached through a symbolic link or junction.</param>
    /// <returns>The options.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="allowedRoots"/> or one of its entries is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when there is no folder, or a folder is empty, white space, not a valid path, or in a device namespace.
    /// </exception>
    public static FileAccessOptions Roots(IEnumerable<string> allowedRoots, bool noSymlinks = false)
    {
        ArgumentNullException.ThrowIfNull(allowedRoots);

        // The policy validates the folders and captures their real locations now
        var folders = allowedRoots.ToList();
        var underRoots = FileAccessPolicy.UnderRoots(folders);
        var policy = noSymlinks ? FileAccessPolicy.Combine(underRoots, FileAccessPolicy.NoSymlinks) : underRoots;
        return new FileAccessOptions(policy, Array.AsReadOnly([.. folders.Select(Path.GetFullPath)]), noSymlinks);
    }
}
