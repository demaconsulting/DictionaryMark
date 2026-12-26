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

namespace DemaConsulting.DictionaryMark.Cli;

/// <summary>
///     The file-access options of <see cref="Context"/>: <c>--file-access</c>, <c>--allow-root</c> and
///     <c>--accept-reduced-guarantees</c>, mapped onto DemaConsulting.FileScope <see cref="ScopeOptions"/>.
/// </summary>
/// <remarks>
///     <para>
///         The options decide which local files the tables of a configuration file may read as inputs and write as
///         outputs, and the relative <c>--input</c> and <c>--output</c> paths that a configuration file's <c>root</c>
///         key relocates (when no <c>--root</c> is given); every other path named on the command line is never judged.
///         The values map onto FileScope's link modes as FileScope's command-line contract defines them:
///         <c>any</c> (the default) is <see cref="LinkMode.Follow"/>, which reads every regular local file the
///         never-list rules allow, as Pandoc does; <c>roots</c> is <see cref="LinkMode.Within"/>, which keeps the
///         table inputs and outputs inside the allowed folders and follows a link only when it stays inside them;
///         and <c>no-symlinks</c> and <c>roots,no-symlinks</c> are both <see cref="LinkMode.Block"/>, which keeps them
///         inside the allowed folders and follows no link below them. The allowed folders are those of
///         <c>--allow-root</c>, or, without it, the working directory and the folder of the configuration file when it
///         is outside it. <c>--allow-root</c> alone implies <c>roots</c>.
///     </para>
///     <para>
///         The contained modes (every mode but <c>any</c>) also refuse a file with more than one hard link and a file
///         or allowed folder on a file system that is not known to be local (a network share, overlayfs, FAT, exFAT,
///         HFS+, FUSE or a WSL <c>/mnt</c> drive), and they need race-safe platform support. They also stop a
///         configuration file from using <c>${VAR}</c> references in its paths, because the file's content is
///         untrusted; see <see cref="Create"/>. Command-line paths still expand them in every mode.
///     </para>
///     <para>
///         <c>--accept-reduced-guarantees</c> sets <see cref="ScopeOptions.AcceptReducedGuarantees"/>: a contained
///         mode then uses allowed folders and files on those file systems (and a platform without race-safe support)
///         with reduced guarantees, which each table job reports and the tool turns into a warning. It relaxes only
///         the contained scope of the judged paths; the command-line paths are trusted and need no opt-in. Another
///         mounted file system inside an allowed folder stays refused; the mounted folder itself must be allowed.
///     </para>
///     <para>
///         Every mistake (an unknown mode, <c>--allow-root</c> with <c>any</c>, <c>--accept-reduced-guarantees</c>
///         without a contained mode, a folder that does not exist, a network folder, an allowed folder whose file
///         system is not local, a platform without race-safe support) is a usage error raised while the options are
///         read, before any input is opened: a contained scope is created once from the options to check them, and
///         then released. One set of options is built per run and used by every table job.
///     </para>
/// </remarks>
internal sealed partial class Context
{
    /// <summary>
    ///     The name of the option that chooses the file-access mode.
    /// </summary>
    internal const string FileAccessOption = "--file-access";

    /// <summary>
    ///     The name of the option that names an allowed folder.
    /// </summary>
    internal const string AllowRootOption = "--allow-root";

    /// <summary>
    ///     The name of the option that lets the contained modes run with reduced guarantees.
    /// </summary>
    internal const string AcceptReducedGuaranteesOption = "--accept-reduced-guarantees";

    /// <summary>
    ///     The token of the mode that confines references to folders.
    /// </summary>
    private const string RootsToken = "roots";

    /// <summary>
    ///     The token of the mode that refuses symbolic links and junctions.
    /// </summary>
    private const string NoSymlinksToken = "no-symlinks";

    /// <summary>
    ///     Reads the file-access options and builds the scope options of one run.
    /// </summary>
    /// <param name="modeText">The value of the last <c>--file-access</c>, or <see langword="null"/> when it was not given.</param>
    /// <param name="allowRoots">The values of every <c>--allow-root</c>, in order.</param>
    /// <param name="inputs">The inputs whose folders the default roots include: the configuration file, when given.</param>
    /// <param name="workingDirectory">The folder a relative input or <c>--allow-root</c> folder is taken from.</param>
    /// <param name="acceptReducedGuarantees">
    ///     True when <c>--accept-reduced-guarantees</c> was given: a contained mode then sets
    ///     <see cref="ScopeOptions.AcceptReducedGuarantees"/>, before its folders are checked.
    /// </param>
    /// <returns>
    ///     The scope options, with the full path of <paramref name="workingDirectory"/> as base folder: the
    ///     <see cref="LinkMode.Follow"/> mode without roots when neither option is given or the mode is <c>any</c>;
    ///     otherwise <see cref="LinkMode.Within"/> (<c>roots</c>) or <see cref="LinkMode.Block"/> (<c>no-symlinks</c>,
    ///     <c>roots,no-symlinks</c>) with the full paths of the allowed folders as roots, and
    ///     <see cref="ScopeOptions.AcceptReducedGuarantees"/> from <paramref name="acceptReducedGuarantees"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown (a usage error) for a mode that is not one of the four, for <c>--allow-root</c> with
    ///     <c>--file-access any</c>, for <c>--accept-reduced-guarantees</c> without a contained mode, for an
    ///     <c>--allow-root</c> folder that does not exist or is a network location, and, without
    ///     <paramref name="acceptReducedGuarantees"/>, for an allowed folder that is not on a file system known to be
    ///     local and for a contained mode on a platform without race-safe file operations.
    /// </exception>
    internal static ScopeOptions ReadFileAccess(
        string? modeText,
        IReadOnlyList<string> allowRoots,
        IReadOnlyList<string> inputs,
        string workingDirectory,
        bool acceptReducedGuarantees = false)
    {
        ArgumentNullException.ThrowIfNull(allowRoots);
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(workingDirectory);

        // --allow-root alone implies roots; an explicit mode is parsed first so that a bad value is reported as such
        var working = Path.GetFullPath(workingDirectory);
        var (roots, noSymlinks) = modeText == null ? (allowRoots.Count > 0, false) : ParseFileAccessMode(modeText);
        var contained = roots || noSymlinks;
        if (allowRoots.Count > 0 && !contained)
        {
            throw new ArgumentException(
                $"The options {FileAccessOption} any and {AllowRootOption} cannot be used together. "
                + $"{AllowRootOption} confines references to the folders it names: drop {FileAccessOption} any, or write {FileAccessOption} {RootsToken}.");
        }

        // Accepting reduced guarantees relaxes only a contained scope, so without one the option is a mistake
        if (acceptReducedGuarantees && !contained)
        {
            throw new ArgumentException(
                $"The option {AcceptReducedGuaranteesOption} applies only to the contained file-access modes. "
                + $"Name the allowed folders with {AllowRootOption}, or choose {FileAccessOption} {RootsToken} or {NoSymlinksToken}, "
                + $"or drop {AcceptReducedGuaranteesOption}.");
        }

        if (!contained)
        {
            return new ScopeOptions { BaseDirectory = working };
        }

        // The folders named replace the default ones; every folder is checked now, before any input is opened, with
        // the opt-in already set so that a folder it relaxes is accepted
        var folders = allowRoots.Count > 0
            ? allowRoots.Select(text => ResolveRoot(text, working)).ToList()
            : DefaultRoots(inputs, working);
        var options = new ScopeOptions
        {
            BaseDirectory = working,
            LinkMode = noSymlinks ? LinkMode.Block : LinkMode.Within,
            Roots = folders,
            AcceptReducedGuarantees = acceptReducedGuarantees
        };
        CheckScope(options, noSymlinks ? NoSymlinksToken : RootsToken, allowRoots.Count > 0);
        return options;
    }

    /// <summary>
    ///     Parses the value of <c>--file-access</c>.
    /// </summary>
    /// <param name="text">
    ///     The value: <c>any</c>, <c>roots</c>, <c>no-symlinks</c>, or <c>roots,no-symlinks</c> (in either order), in any
    ///     letter case, each token trimmed.
    /// </param>
    /// <returns>Whether the mode names roots, and whether it refuses links; <c>any</c> is neither.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="text"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">Thrown (a usage error) when the value is none of these.</exception>
    internal static (bool Roots, bool NoSymlinks) ParseFileAccessMode(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var tokens = text.Split(',').Select(token => token.Trim().ToLowerInvariant()).ToList();
        if (tokens.Count == 1 && tokens[0] == "any")
        {
            return (false, false);
        }

        // Every token must be one of the two rules, each at most once; "any" does not combine, and an empty or
        // repeated token is a typo
        if (tokens.TrueForAll(token => token is RootsToken or NoSymlinksToken) && tokens.Distinct().Count() == tokens.Count)
        {
            return (tokens.Contains(RootsToken), tokens.Contains(NoSymlinksToken));
        }

        throw new ArgumentException(
            $"'{text}' is not a value of {FileAccessOption}. "
            + $"Use any (the default), {RootsToken}, {NoSymlinksToken}, or {RootsToken},{NoSymlinksToken}.");
    }

    /// <summary>
    ///     Gets the default allowed folders of the contained modes: the working directory, and the folder of each input
    ///     that is not the working directory or inside it.
    /// </summary>
    /// <param name="inputs">The inputs as written on the command line.</param>
    /// <param name="workingDirectory">The working directory, which a relative input is taken from.</param>
    /// <returns>The full paths of the folders, without duplicates, the working directory first.</returns>
    /// <exception cref="ArgumentNullException">Thrown when an argument is <see langword="null"/>.</exception>
    /// <remarks>
    ///     The comparison is lexical, by FileScope's <see cref="FsPath.IsUnder"/> (case-insensitive on Windows and
    ///     macOS). An input whose path cannot be read is skipped here: its own loading reports the mistake.
    /// </remarks>
    internal static IReadOnlyList<string> DefaultRoots(IEnumerable<string> inputs, string workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        ArgumentNullException.ThrowIfNull(workingDirectory);

        var working = Path.GetFullPath(workingDirectory);
        var roots = new List<string> { working };
        foreach (var input in inputs)
        {
            var folder = InputFolder(input, working);
            if (folder != null && !roots.Exists(root => FsPath.IsUnder(root, folder)))
            {
                roots.Add(folder);
            }
        }

        return roots;
    }

    /// <summary>
    ///     Gets the full path of the folder an input is in.
    /// </summary>
    /// <param name="input">The input as written.</param>
    /// <param name="workingDirectory">The full path of the working directory.</param>
    /// <returns>The folder, or <see langword="null"/> when the path cannot be read or has no folder.</returns>
    private static string? InputFolder(string input, string workingDirectory)
    {
        ArgumentNullException.ThrowIfNull(input);

        try
        {
            var path = Path.GetFullPath(input, workingDirectory);
            return Path.GetDirectoryName(path);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>
    ///     Resolves the value of one <c>--allow-root</c> to the full path of an existing local folder.
    /// </summary>
    /// <remarks>
    ///     A network location (a UNC path, or <c>//host</c>) is refused from its text, before anything is looked up, so
    ///     no host is contacted: the contained modes allow only folders on a local file system.
    /// </remarks>
    /// <param name="text">The value as written.</param>
    /// <param name="workingDirectory">The full path of the folder a relative value is taken from.</param>
    /// <returns>The full path.</returns>
    /// <exception cref="ArgumentException">
    ///     Thrown (a usage error) when the value is a network location or not an existing folder.
    /// </exception>
    private static string ResolveRoot(string text, string workingDirectory)
    {
        string? full = null;
        try
        {
            full = string.IsNullOrWhiteSpace(text) ? null : Path.GetFullPath(text, workingDirectory);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            // Reported below as a folder that does not exist
        }

        // A network location is refused before it is looked up
        if (IsNetworkLocation(text) || (full != null && IsNetworkLocation(full)))
        {
            throw new ArgumentException(
                $"The folder '{text}' of {AllowRootOption} is a network location, and the contained file-access modes "
                + $"allow only folders on a local file system. Name a local folder, or use {FileAccessOption} any.");
        }

        return full != null && Directory.Exists(full)
            ? full
            : throw new ArgumentException(
                $"The folder '{text}' of {AllowRootOption} does not exist. "
                + "Name an existing folder; a relative folder is taken from the current folder.");
    }

    /// <summary>
    ///     Determines whether a path names a network location: a UNC path, or a path that starts with two slashes.
    /// </summary>
    /// <param name="path">The path as written or resolved.</param>
    /// <returns><see langword="true"/> for a network location.</returns>
    private static bool IsNetworkLocation(string path)
    {
        var text = path.Replace('\\', '/');
        if (text.StartsWith("//", StringComparison.Ordinal) && !text.StartsWith("//?/", StringComparison.Ordinal)
            && !text.StartsWith("//./", StringComparison.Ordinal))
        {
            return true;
        }

        try
        {
            return FsPath.Classify(path) == PathForm.Network;
        }
        catch (PathException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Creates the contained scope of the options once, and releases it, so that every reason it cannot be used is
    ///     a usage error before any input is opened.
    /// </summary>
    /// <param name="options">The contained scope options.</param>
    /// <param name="mode">The mode as the user would write it, for the messages.</param>
    /// <param name="named">True when the folders came from <c>--allow-root</c>; false for the default folders.</param>
    /// <exception cref="ArgumentException">
    ///     Thrown (a usage error) when an allowed folder does not exist, or, unless the options accept reduced
    ///     guarantees, when an allowed folder is not on a file system known to be local or the platform lacks
    ///     race-safe file operations.
    /// </exception>
    private static void CheckScope(ScopeOptions options, string mode, bool named)
    {
        var source = named ? $"of {AllowRootOption}" : "(a default allowed folder: the working directory or the configuration file's folder)";
        try
        {
            using var scope = Scope.Create(options);
        }
        catch (PathAccessException ex) when (ex.Fault == PathFault.NetworkRefused)
        {
            throw new ArgumentException(
                $"The folder '{ex.Input}' {source} is not on a file system known to be local (for example a network share, "
                + $"a container's overlay file system, FAT or exFAT, HFS+, FUSE or a WSL /mnt drive), so {FileAccessOption} {mode} "
                + $"cannot confine references to it. Place the files on a local folder, a bind-mounted volume or a tmpfs, "
                + $"accept reduced guarantees with {AcceptReducedGuaranteesOption}, or use {FileAccessOption} any.",
                ex);
        }
        catch (PathException ex) when (ex.Fault == PathFault.Unsupported)
        {
            throw new ArgumentException(
                $"This platform lacks the race-safe file operations that {FileAccessOption} {mode} needs. "
                + $"Accept reduced guarantees with {AcceptReducedGuaranteesOption}, or use {FileAccessOption} any.",
                ex);
        }
        catch (PathException ex) when (ex.Fault == PathFault.NotFound)
        {
            throw new ArgumentException(
                $"The folder '{ex.Input}' {source} does not exist. Name an existing folder.",
                ex);
        }
    }
}
