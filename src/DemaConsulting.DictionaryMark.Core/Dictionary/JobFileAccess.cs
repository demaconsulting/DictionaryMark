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

using DemaConsulting.DictionaryMark.Configuration;
using DemaConsulting.DictionaryMark.Paths;
using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     The file access of one table job through DemaConsulting.FileScope: resolving its input patterns, reading its
///     input files and writing its output file, with every refusal reported as a job error.
/// </summary>
/// <remarks>
///     <para>
///         <b>Why it exists.</b> <see cref="DictionaryGenerator"/> must read and write exactly what the caller's
///         <see cref="ScopeOptions"/> allow, decided on the opened file and not on the path text, and must report
///         every problem as a <see cref="GenerationError"/> that names the path as the author wrote it and never a
///         host path. This unit keeps those rules in one place, so the generator only orchestrates.
///     </para>
///     <para>
///         <b>Two scopes per job.</b> A trusted scope serves the paths the job does not judge (see
///         <see cref="TableJob.IsJudged"/>): it is FileScope's trusted mode (what
///         <see cref="Scope.Trusted(string)"/> creates: <see cref="LinkMode.Follow"/>, no roots) with the caller's
///         <see cref="ScopeOptions.ReadOnly"/> and <see cref="ScopeOptions.Durability"/> copied in. It makes no
///         locality, race-safety or root checks, so it reads on any file system, including a container's overlay
///         file system and a WSL <c>/mnt</c> drive. A scope built from the caller's options serves the judged paths.
///         Both have the job's <see cref="TableJob.BaseDirectory"/> as their base folder, and every path is handed to
///         them as written (after <c>${NAME}</c> expansion), so FileScope judges the written text and the opened
///         handle. The caller's roots are first resolved against the caller's base folder. The link mode, the roots,
///         <see cref="ScopeOptions.AllowHardLinks"/> and <see cref="ScopeOptions.AcceptReducedGuarantees"/> apply to
///         the judged paths only.
///     </para>
///     <para>
///         <b>The never list.</b> In every link mode, each judged pattern and output is first checked as text (rooted
///         at <see cref="TableJob.BaseDirectoryText"/>, before and after normalization): an empty path, a control
///         character, a device path, a network path (UNC or <c>//host</c>), a colon other than a Windows drive, and
///         on Windows a reserved device name in any segment are refused before any folder is listed, so no host or
///         device is contacted. FileScope's trusted mode allows network paths, so this rule stays DictionaryMark's.
///         In the follow mode a judged file whose opened path, or a judged output whose existing folder, lies on a
///         network share (a local link to a share) is refused too; the contained modes refuse it themselves.
///     </para>
///     <para>
///         <b>Reduced guarantees.</b> Every judged operation uses a FileScope <c>Try</c> form or a result-object form
///         (<see cref="Scope.TryOpenRead"/>, <see cref="Scope.Glob"/>, <see cref="Scope.TryWriteAllText"/>), so a
///         contained scope created with <see cref="ScopeOptions.AcceptReducedGuarantees"/> runs on a file system
///         that is not known to be local instead of refusing it. Each report of reduced guarantees (a judged scope
///         without race safety, or an operation whose decision or result is marked) is recorded in
///         <see cref="ReducedGuarantees"/>, so the caller can warn about it.
///     </para>
///     <para>
///         <b>Limits.</b> A judged input larger than <see cref="MaxInputBytes"/> is refused. A refusal of a judged
///         path by the scope's rules is a <see cref="GenerationErrorKind.FileAccessDenied"/> error whose text starts
///         with <c>file-access-denied:</c>. Not thread-safe; one instance serves one job and is then disposed, which
///         releases the root handles of a contained scope.
///     </para>
/// </remarks>
internal sealed class JobFileAccess : IDisposable
{
    /// <summary>
    ///     The largest judged input that is read (16 MiB); a constant, so the bounded read of one byte more cannot
    ///     overflow.
    /// </summary>
    internal const long MaxInputBytes = 16L * 1024 * 1024;

    /// <summary>The description of an input pattern in path-expansion error messages.</summary>
    internal const string GlossaryPathDescription = "glossary path";

    /// <summary>The description of the output path in path-expansion error messages.</summary>
    private const string OutputPathDescription = "output path";

    /// <summary>The hint added to every <c>file-access-denied</c> error.</summary>
    private const string FileAccessDeniedHint = "Allow the file in the file-access settings, or reference a file they allow.";

    /// <summary>The reason given for a judged path that reaches a network share.</summary>
    private const string NetworkReason = "network paths are not permitted";

    /// <summary>
    ///     The glob options: links to folders met while walking are entered, as the link mode allows (followed in the
    ///     follow mode, under a root in the within mode, refused in the block mode), so a refused link fails the job
    ///     instead of being skipped silently.
    /// </summary>
    private static readonly GlobOptions WalkOptions = new() { FollowLinks = true };

    /// <summary>The job whose files are accessed.</summary>
    private readonly TableJob _job;

    /// <summary>Reports one error of the job.</summary>
    private readonly Action<GenerationErrorKind, string> _report;

    /// <summary>The full path of the job's base directory, the base folder of both scopes.</summary>
    private readonly string _baseDirectory;

    /// <summary>The trusted scope for the paths the job does not judge.</summary>
    private readonly Scope _trusted;

    /// <summary>The scope from the caller's options for the judged paths, or null when the job judges none.</summary>
    private readonly Scope? _judged;

    /// <summary>The map from the full path of each judged file to the text shown for it.</summary>
    private readonly Dictionary<string, string> _shown = new(PathIdentity.Comparer);

    /// <summary>True once the judged scope or a judged operation reported reduced guarantees.</summary>
    private bool _reducedGuarantees;

    /// <summary>
    ///     Initializes a new instance of the <see cref="JobFileAccess"/> class.
    /// </summary>
    /// <param name="job">The job.</param>
    /// <param name="report">Reports one error of the job.</param>
    /// <param name="baseDirectory">The full path of the job's base directory.</param>
    /// <param name="trusted">The trusted scope, owned by the new instance.</param>
    /// <param name="judged">The judged scope, owned by the new instance, or null.</param>
    private JobFileAccess(
        TableJob job, Action<GenerationErrorKind, string> report, string baseDirectory, Scope trusted, Scope? judged)
    {
        _job = job;
        _report = report;
        _baseDirectory = baseDirectory;
        _trusted = trusted;
        _judged = judged;

        // A judged scope without race safety reports reduced guarantees for every operation it serves
        _reducedGuarantees = judged is { HasRaceSafety: false };
    }

    /// <summary>
    ///     Gets the map (by the host letter-case rule) from the full path of each judged input and output file to the
    ///     text shown for it in messages: never a host path the author did not write.
    /// </summary>
    public IReadOnlyDictionary<string, string> Shown => _shown;

    /// <summary>
    ///     Gets a value indicating whether the job's file access ran with reduced guarantees: true when the judged
    ///     scope has no race safety (<see cref="Scope.HasRaceSafety"/>), or when a judged read, glob or write reported
    ///     <see cref="PathDecision.ReducedGuarantees"/>. Only possible when the caller set
    ///     <see cref="ScopeOptions.AcceptReducedGuarantees"/> in a contained mode; the trusted scope never reports it.
    /// </summary>
    public bool ReducedGuarantees => _reducedGuarantees;

    /// <summary>
    ///     Opens the file access of one job: its trusted scope and, when the job judges paths, the scope from the
    ///     caller's options.
    /// </summary>
    /// <remarks>
    ///     A contained scope opens and holds its roots here. Options that cannot be applied (a root that does not
    ///     exist, or, without <see cref="ScopeOptions.AcceptReducedGuarantees"/>, a root not on a known local file
    ///     system or a platform without race-safe operations, roots in the follow mode) fail the job with a
    ///     <see cref="GenerationErrorKind.FileAccessDenied"/> error that names no root. With the opt-in, a judged
    ///     scope without race safety starts <see cref="ReducedGuarantees"/> as true.
    /// </remarks>
    /// <param name="job">The job. Must not be null.</param>
    /// <param name="fileAccess">The caller's scope options. Must not be null.</param>
    /// <param name="report">Reports one error of the job. Must not be null.</param>
    /// <returns>The file access, which the caller disposes; null after reporting an error.</returns>
    public static JobFileAccess? Open(TableJob job, ScopeOptions fileAccess, Action<GenerationErrorKind, string> report)
    {
        // The base folder of both scopes must be fully qualified; a relative job base is taken from the current folder
        string baseDirectory;
        try
        {
            baseDirectory = Path.GetFullPath(job.BaseDirectory);
        }
        catch (Exception ex) when (PathResolver.IsInvalidPathException(ex))
        {
            report(GenerationErrorKind.InvalidPattern, $"Invalid input pattern: the base directory is not a valid path ({ex.Message}).");
            return null;
        }

        // Create the trusted scope, then the judged one; a failure closes what was opened
        Scope? trusted = null;
        try
        {
            trusted = Scope.Create(new ScopeOptions
            {
                BaseDirectory = baseDirectory,
                ReadOnly = fileAccess.ReadOnly,
                Durability = fileAccess.Durability
            });
            var judged = job.HasJudgedPaths ? Scope.Create(JudgedOptions(fileAccess, baseDirectory)) : null;
            return new JobFileAccess(job, report, baseDirectory, trusted, judged);
        }
        catch (Exception ex) when (ex is PathException or PathAccessException or IOException or UnauthorizedAccessException)
        {
            trusted?.Dispose();
            report(
                GenerationErrorKind.FileAccessDenied,
                $"file-access-denied: The file-access settings cannot be applied: {ScopeFailureReason(ex)}. {FileAccessDeniedHint}");
            return null;
        }
    }

    /// <summary>
    ///     Checks the judged input patterns of a job against the never list before any folder is listed.
    /// </summary>
    /// <remarks>
    ///     Each judged pattern is checked rooted at <see cref="TableJob.BaseDirectoryText"/> as text (normalization
    ///     can hide a never-list path: on Linux and macOS a leading <c>//</c> collapses to <c>/</c>) and again with
    ///     <c>.</c> and <c>..</c> collapsed. A pattern whose expansion fails is skipped here: the resolution that
    ///     follows reports it. Touches no file.
    /// </remarks>
    /// <param name="job">The job. Must not be null.</param>
    /// <param name="report">Reports one error of the job. Must not be null.</param>
    /// <returns>True when every judged pattern passes; false after reporting the first refusal.</returns>
    public static bool CheckPatterns(TableJob job, Action<GenerationErrorKind, string> report)
    {
        foreach (var pattern in job.InputPatterns)
        {
            // A pattern that cannot be expanded, or that the job trusts, is not checked here
            if (!TryExpand(pattern, GlossaryPathDescription, out var expanded) || !job.IsJudged(expanded))
            {
                continue;
            }

            if (NeverListReason(job.BaseDirectoryText, expanded) is { } reason)
            {
                var shown = Printable(pattern);
                report(GenerationErrorKind.InvalidPattern, $"Failed to resolve input pattern '{shown}': The path '{shown}' is not allowed: {reason}.");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Resolves the input patterns of the job to the files to read.
    /// </summary>
    /// <remarks>
    ///     A pattern without a wildcard (see <see cref="GlobPattern.HasWildcard"/>: <c>*</c>, <c>**</c>, <c>?</c> or
    ///     <c>[...]</c>) names one file, which is only resolved as text here and opened by <see cref="Read"/>, so a
    ///     judged file's existence is decided by the scope. A wildcard pattern is listed through the scope: every
    ///     pattern must match at least one file, and a refused match fails the job, so a denied file is never skipped
    ///     silently. A file reached by a trusted and a judged pattern is judged, and the first judged pattern's text
    ///     is shown for it.
    /// </remarks>
    /// <returns>
    ///     The files in the stable order of <see cref="PathResolver.SortPaths"/>, each once by the host letter-case
    ///     rule; null after reporting an error.
    /// </returns>
    public IReadOnlyList<Input>? ResolveInputs()
    {
        // Resolve every pattern in order, stopping at the first one that fails
        var files = new Dictionary<string, Input>(PathIdentity.Comparer);
        if (_job.InputPatterns.Any(pattern => !ResolvePattern(pattern, files)))
        {
            return null;
        }

        return [.. PathResolver.SortPaths(files.Keys).Select(path => files[path])];
    }

    /// <summary>
    ///     Reads the content of one input file through the scope that serves it.
    /// </summary>
    /// <remarks>
    ///     A judged file is limited to <see cref="MaxInputBytes"/> (by its length and by a bounded read) and, in the
    ///     follow mode, refused when it was opened on a network share. The bytes returned are the bytes of the opened
    ///     file that the scope approved.
    /// </remarks>
    /// <param name="input">The file, from <see cref="ResolveInputs"/>. Must not be null.</param>
    /// <returns>The content; null after reporting an error.</returns>
    public byte[]? Read(Input input)
    {
        var prefix = $"Failed to read file '{input.Shown}'";
        try
        {
            // A read that ran with reduced guarantees is recorded, whether or not the scope allowed it
            if (!ScopeFor(input.Judged).TryOpenRead(input.OpenPath, out var file, out var decision))
            {
                _reducedGuarantees |= decision.ReducedGuarantees;
                if (decision.Fault == PathFault.NotFound)
                {
                    _report(GenerationErrorKind.InputNotFound, $"Input file '{input.Shown}' was not found.");
                }
                else
                {
                    ReportRefusal(decision.Fault, input, prefix, GenerationErrorKind.ReadFailed);
                }

                return null;
            }

            _reducedGuarantees |= decision.ReducedGuarantees || file.ReducedGuarantees;
            using (file)
            {
                return ReadContent(file, input, prefix);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // An operating-system failure; a judged file's message never carries the host path the system named
            _report(GenerationErrorKind.ReadFailed, $"{prefix}: {(input.Judged ? $"The file '{input.Shown}' cannot be read." : ex.Message)}");
            return null;
        }
    }

    /// <summary>
    ///     Writes the job's Markdown to its output file atomically, creating missing folders.
    /// </summary>
    /// <remarks>
    ///     The content is written to a temporary file next to the output and renamed over it, so readers never see a
    ///     partial file and a link or hard link at the output path is replaced, never written through. A judged output
    ///     is checked against the never list first, so a refused output writes nothing.
    /// </remarks>
    /// <param name="markdown">The Markdown to write. Must not be null.</param>
    /// <returns>True when the file was written; false after reporting an error.</returns>
    public bool Write(string markdown)
    {
        var outputFile = _job.OutputFile!;
        var shown = Printable(outputFile);
        var prefix = $"Failed to write output file '{shown}'";

        // Expand and validate the output path; malformed or overlong paths are reported by the path resolver
        string expanded;
        string fullPath;
        try
        {
            expanded = PathResolver.ExpandEnvironmentVariables(outputFile, OutputPathDescription);
            fullPath = PathResolver.ResolvePath(outputFile, _job.BaseDirectoryText, OutputPathDescription);
        }
        catch (InvalidOperationException ex)
        {
            _report(GenerationErrorKind.OutputFailed, ex.Message);
            return false;
        }

        // A judged output passes the never list before anything is created
        var judged = _job.IsJudged(expanded);
        if (judged && NeverListReason(_job.BaseDirectoryText, expanded) is { } reason)
        {
            _report(GenerationErrorKind.OutputFailed, $"{prefix}: The path '{shown}' is not allowed: {reason}.");
            return false;
        }

        if (judged)
        {
            _shown.TryAdd(fullPath, shown);
        }

        // Write atomically through the scope that serves the output
        var scope = ScopeFor(judged);
        var input = new Input(fullPath, shown, judged, expanded);
        try
        {
            if (judged && scope.LinkMode == LinkMode.Follow && ReachesNetworkFolder(scope, expanded))
            {
                _report(GenerationErrorKind.OutputFailed, $"{prefix}: The path '{shown}' is not allowed: {NetworkReason}.");
                return false;
            }

            // A write that ran with reduced guarantees is recorded, whether or not the scope allowed it
            var allowed = scope.TryWriteAllText(expanded, markdown, out var decision);
            _reducedGuarantees |= decision.ReducedGuarantees;
            if (allowed)
            {
                return true;
            }

            ReportRefusal(decision.Fault, input, prefix, GenerationErrorKind.OutputFailed);
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The operating system's text of a judged output names the path as written, never the full path
            var text = judged ? ex.Message.Replace(fullPath, shown, PathIdentity.Comparison) : ex.Message;
            _report(GenerationErrorKind.OutputFailed, $"{prefix}: {text}");
            return false;
        }
    }

    /// <summary>
    ///     Gets a text as it may be shown in a message: control characters replaced by <c>?</c>.
    /// </summary>
    /// <param name="text">The text. Must not be null.</param>
    /// <returns>The printable text.</returns>
    internal static string Printable(string text) =>
        text.Any(char.IsControl) ? new string([.. text.Select(c => char.IsControl(c) ? '?' : c)]) : text;

    /// <summary>
    ///     Gives the never-list rule that a path breaks, checked as written and again normalized.
    /// </summary>
    /// <param name="baseText">The base directory as text before normalization.</param>
    /// <param name="expanded">The path after <c>${NAME}</c> expansion.</param>
    /// <returns>The reason of the first broken rule, or null when the path passes.</returns>
    internal static string? NeverListReason(string baseText, string expanded)
    {
        // The path rooted at the base text as written, then with its relative segments collapsed; a path that cannot
        // be normalized is left to the access that follows, which reports it
        var rooted = Path.Combine(baseText, expanded);
        if (NeverListReason(rooted) is { } reason)
        {
            return reason;
        }

        try
        {
            return NeverListReason(Path.GetFullPath(rooted));
        }
        catch (Exception ex) when (PathResolver.IsInvalidPathException(ex))
        {
            return null;
        }
    }

    /// <summary>
    ///     Gives the never-list rule that a path text breaks.
    /// </summary>
    /// <remarks>
    ///     The rules run from the most basic to the most specific, so the reason names the first rule that is broken.
    ///     Backslashes count as separators on every platform, so a reference means the same everywhere. Pure.
    /// </remarks>
    /// <param name="raw">The path text.</param>
    /// <returns>The reason, or null when the text passes.</returns>
    internal static string? NeverListReason(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "the path is empty";
        }

        if (raw.Any(char.IsControl))
        {
            return "the path contains a control character";
        }

        var text = raw.Replace('\\', '/');
        if (text.StartsWith("//?/", StringComparison.Ordinal) || text.StartsWith("//./", StringComparison.Ordinal)
            || (OperatingSystem.IsWindows() && IsWindowsDeviceNamespace(text)))
        {
            return "device paths are not permitted";
        }

        if (text.StartsWith("//", StringComparison.Ordinal))
        {
            return NetworkReason;
        }

        // The only colon a local path may carry is the drive of an absolute Windows path; any other is an alternate data
        // stream, a drive-relative path, or a drive on a system that has none
        var allowedColon = OperatingSystem.IsWindows() && HasDrive(text) ? 1 : -1;
        if (text.IndexOf(':', allowedColon + 1) >= 0)
        {
            return "the path contains a colon";
        }

        return OperatingSystem.IsWindows() && HasWindowsDeviceName(text) ? "the path names a device" : null;
    }

    /// <summary>
    ///     Determines whether any segment of a path is a name Windows reserves for a device.
    /// </summary>
    /// <remarks>
    ///     A pure text check (the root of the path is not a segment), applied on Windows only, because opening or
    ///     listing such a path could reach the device instead of a file.
    /// </remarks>
    /// <param name="path">The path, with forward or backward slashes.</param>
    /// <returns>True when a segment is a reserved device name.</returns>
    internal static bool HasWindowsDeviceName(string path)
    {
        var root = Path.IsPathRooted(path) ? Path.GetPathRoot(path) ?? string.Empty : string.Empty;
        return path[root.Length..]
            .Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries)
            .Any(IsWindowsDeviceName);
    }

    /// <summary>
    ///     Determines whether one path segment is a name Windows reserves for a device: <c>CON</c>, <c>PRN</c>,
    ///     <c>AUX</c>, <c>NUL</c>, <c>COM0</c>-<c>COM9</c>, <c>LPT0</c>-<c>LPT9</c>, <c>COM</c> or <c>LPT</c> with a
    ///     superscript 1, 2 or 3, <c>CONIN$</c> and <c>CONOUT$</c>, in any letter case, with any extension, trailing
    ///     spaces or stream suffix.
    /// </summary>
    /// <param name="segment">The path segment.</param>
    /// <returns>True when it is a reserved device name.</returns>
    internal static bool IsWindowsDeviceName(string segment)
    {
        // The name is what precedes a stream suffix and an extension, without trailing spaces
        var name = segment;
        var colon = name.IndexOf(':', StringComparison.Ordinal);
        name = colon >= 0 ? name[..colon] : name;
        var dot = name.IndexOf('.', StringComparison.Ordinal);
        name = (dot >= 0 ? name[..dot] : name).TrimEnd(' ');
        return name.Length switch
        {
            3 => name.Equals("CON", StringComparison.OrdinalIgnoreCase)
                || name.Equals("PRN", StringComparison.OrdinalIgnoreCase)
                || name.Equals("AUX", StringComparison.OrdinalIgnoreCase)
                || name.Equals("NUL", StringComparison.OrdinalIgnoreCase),
            4 => IsNumberedDevice(name),
            _ => name.Equals("CONIN$", StringComparison.OrdinalIgnoreCase)
                || name.Equals("CONOUT$", StringComparison.OrdinalIgnoreCase),
        };
    }

    /// <summary>
    ///     Releases the scopes, which closes the root handles of a contained scope.
    /// </summary>
    public void Dispose()
    {
        _trusted.Dispose();
        _judged?.Dispose();
    }

    /// <summary>
    ///     Determines whether a four-character name is <c>COM</c> or <c>LPT</c> followed by a digit or a superscript
    ///     1, 2 or 3.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>True when it is.</returns>
    private static bool IsNumberedDevice(string name) =>
        (name.StartsWith("COM", StringComparison.OrdinalIgnoreCase) || name.StartsWith("LPT", StringComparison.OrdinalIgnoreCase))
        && (char.IsAsciiDigit(name[3]) || name[3] is '\u00B9' or '\u00B2' or '\u00B3');

    /// <summary>
    ///     Determines whether a text starts with a drive and a separator (<c>C:/</c>).
    /// </summary>
    /// <param name="text">The text, with forward slashes.</param>
    /// <returns>True when it does.</returns>
    private static bool HasDrive(string text) =>
        text.Length >= 3 && char.IsAsciiLetter(text[0]) && text[1] == ':' && text[2] == '/';

    /// <summary>
    ///     Determines whether a path is in a Windows device namespace: <c>\\.\</c>, <c>\\?\</c> or <c>\??\</c>, with
    ///     either slash.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>True when it is.</returns>
    private static bool IsWindowsDeviceNamespace(string path) =>
        path.Length >= 4
        && path[0] is '\\' or '/'
        && path[1] is '\\' or '/' or '?'
        && path[2] is '.' or '?'
        && path[3] is '\\' or '/';

    /// <summary>
    ///     Builds the options of the judged scope: the caller's options with the job's base folder and the caller's
    ///     roots resolved against the caller's base folder.
    /// </summary>
    /// <param name="fileAccess">The caller's options.</param>
    /// <param name="baseDirectory">The full path of the job's base directory.</param>
    /// <returns>The options of the judged scope.</returns>
    /// <exception cref="PathException">Thrown when a relative root cannot be resolved against the caller's base folder.</exception>
    private static ScopeOptions JudgedOptions(ScopeOptions fileAccess, string baseDirectory) =>
        fileAccess with
        {
            BaseDirectory = baseDirectory,
            Roots = [.. fileAccess.Roots.Select(root => FsPath.Resolve(fileAccess.BaseDirectory, root))]
        };

    /// <summary>
    ///     Gives the reason why scope options cannot be applied, without naming any folder.
    /// </summary>
    /// <param name="ex">The failure of the scope creation.</param>
    /// <returns>The reason.</returns>
    private static string ScopeFailureReason(Exception ex)
    {
        var fault = ex switch
        {
            PathException path => path.Fault,
            PathAccessException access => access.Fault,
            _ => PathFault.None
        };
        return fault switch
        {
            PathFault.NotFound => "an allowed folder does not exist or is not a folder",
            PathFault.NetworkRefused => "an allowed folder is not on a file system known to be local",
            PathFault.Unsupported => "this platform cannot enforce the contained link modes",
            PathFault.InvalidOption => "the options are not valid",
            _ => "an allowed folder cannot be opened"
        };
    }

    /// <summary>
    ///     Expands the <c>${NAME}</c> references of a path, without reporting a failure.
    /// </summary>
    /// <param name="path">The path as written.</param>
    /// <param name="description">The description of the path.</param>
    /// <param name="expanded">The expanded path, or the empty text on failure.</param>
    /// <returns>True when the path was expanded.</returns>
    private static bool TryExpand(string path, string description, out string expanded)
    {
        try
        {
            expanded = PathResolver.ExpandEnvironmentVariables(path, description);
            return true;
        }
        catch (InvalidOperationException)
        {
            expanded = string.Empty;
            return false;
        }
    }

    /// <summary>
    ///     Determines whether a fault is a decision of the scope's rules (a denial) rather than a problem of the path
    ///     itself or of the file.
    /// </summary>
    /// <param name="fault">The fault.</param>
    /// <returns>True for a denial.</returns>
    private static bool IsDenial(PathFault fault) => DenialReason(fault) != null;

    /// <summary>
    ///     Gives the reason of a denial by the scope's rules, or null for a fault that is not a denial.
    /// </summary>
    /// <param name="fault">The fault.</param>
    /// <returns>The reason, or null.</returns>
    private static string? DenialReason(PathFault fault) => fault switch
    {
        PathFault.OutsideRoots => "it is outside the allowed folders",
        PathFault.LinkRefused => "it is reached through a symbolic link or junction",
        PathFault.HardLinkRefused => "it has more than one hard link",
        PathFault.NetworkRefused => "it is not on a file system known to be local",
        PathFault.MountCrossing => "it is on another mounted file system",
        PathFault.ShortName => "the path uses a short (8.3) name",
        PathFault.Changed => "it changed while it was being checked",
        PathFault.Denied => "the access is not allowed",
        _ => null
    };

    /// <summary>
    ///     Gives the reason of a path that is not allowed as written, or null for a fault that is not a path problem.
    /// </summary>
    /// <param name="fault">The fault.</param>
    /// <returns>The reason, or null.</returns>
    private static string? PathFormReason(PathFault fault) => fault switch
    {
        PathFault.DriveRelative => "drive-relative paths are not permitted",
        PathFault.RootRelative => "root-relative paths are not permitted",
        PathFault.DeviceNamespace => "device paths are not permitted",
        PathFault.ReservedName => "the path names a device",
        PathFault.AlternateStream => "the path contains a colon",
        PathFault.InvalidName => "the path contains a name that is not valid",
        PathFault.TooLong => "a name in the path is too long",
        PathFault.Escapes or PathFault.Rooted or PathFault.Unsupported => "the path is not valid",
        _ => null
    };

    /// <summary>
    ///     Determines whether a real path lies on a network share.
    /// </summary>
    /// <param name="realPath">The real path.</param>
    /// <returns>True for a network path, including an extended-length UNC path.</returns>
    private static bool IsNetworkPath(string realPath)
    {
        try
        {
            var form = FsPath.Classify(realPath);
            return form == PathForm.Network
                   || (form == PathForm.ExtendedLength && realPath.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase));
        }
        catch (PathException)
        {
            return false;
        }
    }

    /// <summary>
    ///     Reads the bytes of an opened file, applying the size limit and the network rule to a judged file.
    /// </summary>
    /// <param name="file">The opened file.</param>
    /// <param name="input">The file as resolved.</param>
    /// <param name="prefix">The text that introduces a read error.</param>
    /// <returns>The content; null after reporting an error.</returns>
    private byte[]? ReadContent(ScopedFile file, Input input, string prefix)
    {
        // A trusted file is read whole
        if (!input.Judged)
        {
            using var all = new MemoryStream();
            file.Stream.CopyTo(all);
            return all.ToArray();
        }

        // A local path that a link leads to a network share is refused in the follow mode
        if (_judged!.LinkMode == LinkMode.Follow && IsNetworkPath(file.FinalPath))
        {
            _report(GenerationErrorKind.ReadFailed, $"{prefix}: The path '{input.Shown}' is not allowed: {NetworkReason}.");
            return null;
        }

        // The length is checked first, and the read is bounded in case the file grew after it was opened
        var content = file.Length > MaxInputBytes ? null : ReadBounded(file.Stream);
        if (content == null)
        {
            _report(GenerationErrorKind.ReadFailed, $"{prefix}: The file '{input.Shown}' is larger than the allowed size.");
        }

        return content;
    }

    /// <summary>
    ///     Reads a stream up to <see cref="MaxInputBytes"/> bytes.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <returns>The content, or null when the stream holds more than the limit.</returns>
    private static byte[]? ReadBounded(Stream stream)
    {
        using var content = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            content.Write(buffer, 0, read);
            if (content.Length > MaxInputBytes)
            {
                return null;
            }
        }

        return content.ToArray();
    }

    /// <summary>
    ///     Determines whether the existing folder an output would be written in lies on a network share.
    /// </summary>
    /// <remarks>
    ///     Missing folders are skipped until an existing one is found, because the write creates them below it. A
    ///     folder that cannot be checked for another reason is left to the write, which reports it.
    /// </remarks>
    /// <param name="scope">The scope that serves the output.</param>
    /// <param name="expanded">The output path as written, after expansion.</param>
    /// <returns>True when the nearest existing folder is on a network share.</returns>
    private static bool ReachesNetworkFolder(Scope scope, string expanded)
    {
        var folder = Path.GetDirectoryName(expanded);
        while (folder != null)
        {
            if (scope.TryGetRealPath(folder.Length == 0 ? "." : folder, out var realPath, out var decision))
            {
                return IsNetworkPath(realPath);
            }

            if (decision.Fault != PathFault.NotFound)
            {
                return false;
            }

            folder = folder.Length == 0 ? null : Path.GetDirectoryName(folder);
        }

        return false;
    }

    /// <summary>
    ///     Gets the scope that serves a path.
    /// </summary>
    /// <param name="judged">True for a judged path.</param>
    /// <returns>The judged scope for a judged path; otherwise the trusted scope.</returns>
    private Scope ScopeFor(bool judged) => judged ? _judged! : _trusted;

    /// <summary>
    ///     Resolves one input pattern and adds its files.
    /// </summary>
    /// <param name="pattern">The pattern as written.</param>
    /// <param name="files">The files found so far, by full path.</param>
    /// <returns>True when the pattern resolved; false after reporting an error.</returns>
    private bool ResolvePattern(string pattern, Dictionary<string, Input> files)
    {
        // An undefined variable is a problem of the pattern itself, so it is reported as an invalid pattern
        string expanded;
        try
        {
            expanded = PathResolver.ExpandEnvironmentVariables(pattern, GlossaryPathDescription);
        }
        catch (InvalidOperationException ex)
        {
            _report(GenerationErrorKind.InvalidPattern, ex.Message);
            return false;
        }

        // Parse the pattern: its syntax decides whether it names one file or is listed
        var judged = _job.IsJudged(expanded);
        try
        {
            return GlobPattern.Parse(expanded).HasWildcard
                ? ResolveGlob(pattern, expanded, judged, files)
                : ResolveLiteral(pattern, expanded, judged, files);
        }
        catch (PathException ex)
        {
            _report(GenerationErrorKind.InvalidPattern, $"Invalid input pattern: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    ///     Resolves a pattern without wildcards as text; the file is opened later by <see cref="Read"/>.
    /// </summary>
    /// <param name="pattern">The pattern as written.</param>
    /// <param name="expanded">The pattern after expansion.</param>
    /// <param name="judged">True when the job judges the pattern.</param>
    /// <param name="files">The files found so far.</param>
    /// <returns>True (a literal always resolves as text).</returns>
    /// <exception cref="PathException">Thrown for a path form that cannot be resolved.</exception>
    private bool ResolveLiteral(string pattern, string expanded, bool judged, Dictionary<string, Input> files)
    {
        // A judged literal is shown as written; a trusted one by its full path
        var full = ScopeFor(judged).Resolve(expanded);
        Add(files, new Input(full, judged ? Printable(pattern) : full, judged, expanded));
        return true;
    }

    /// <summary>
    ///     Lists the files of a wildcard pattern through the scope that serves it.
    /// </summary>
    /// <param name="pattern">The pattern as written.</param>
    /// <param name="expanded">The pattern after expansion.</param>
    /// <param name="judged">True when the job judges the pattern.</param>
    /// <param name="files">The files found so far.</param>
    /// <returns>True when the pattern matched files; false after reporting an error.</returns>
    /// <exception cref="PathException">Thrown for a pattern that is not valid.</exception>
    private bool ResolveGlob(string pattern, string expanded, bool judged, Dictionary<string, Input> files)
    {
        // A leading '!' would make the pattern an exclusion; "./" keeps it an ordinary name
        var listed = expanded.StartsWith('!') ? "./" + expanded : expanded;
        var absolute = Path.IsPathRooted(expanded);
        GlobResult result;
        try
        {
            result = ScopeFor(judged).Glob(PatternList.Of(listed), WalkOptions);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _report(GenerationErrorKind.ReadFailed, $"Failed to resolve input pattern '{Printable(pattern)}': {(judged ? "a folder cannot be read" : ex.Message)}.");
            return false;
        }

        // Record a listing that ran with reduced guarantees, whether or not it succeeds
        _reducedGuarantees |= result.ReducedGuarantees;

        // A refused match or an unreadable folder fails the job, so no file is skipped silently
        var problem = result.Diagnostics.FirstOrDefault(d => d.Kind is PathDiagnosticKind.Refused or PathDiagnosticKind.Unreadable);
        if (problem != null)
        {
            ReportDiagnostic(problem, pattern, judged, absolute);
            return false;
        }

        if (result.Matches.Count == 0)
        {
            _report(GenerationErrorKind.InputNotFound, $"Input pattern '{Printable(pattern)}' matched no files.");
            return false;
        }

        // A judged match is opened by its path relative to the base folder (as the author's pattern reaches it) and
        // shown that way, or in full when the author wrote an absolute pattern
        foreach (var full in result.Matches.Select(match => match.FullPath))
        {
            var relative = absolute ? full : Relative(full);
            Add(files, judged ? new Input(full, Printable(relative), true, relative) : new Input(full, full, false, full));
        }

        return true;
    }

    /// <summary>
    ///     Reports a glob diagnostic that fails the job: a refused entry or an unreadable folder.
    /// </summary>
    /// <param name="diagnostic">The diagnostic.</param>
    /// <param name="pattern">The pattern as written.</param>
    /// <param name="judged">True when the job judges the pattern.</param>
    /// <param name="absolute">True when the pattern was absolute after expansion.</param>
    private void ReportDiagnostic(PathDiagnostic diagnostic, string pattern, bool judged, bool absolute)
    {
        // The diagnostic names the entry relative to the base folder, or in full outside it; a judged entry is shown
        // relative to the base folder unless the author wrote an absolute pattern
        var full = Path.GetFullPath(diagnostic.Path, _baseDirectory);
        var written = absolute ? full : Relative(full);
        var shown = judged ? Printable(written) : full;
        if (diagnostic.Kind == PathDiagnosticKind.Unreadable)
        {
            _report(GenerationErrorKind.ReadFailed, $"Failed to resolve input pattern '{Printable(pattern)}': the folder '{shown}' cannot be read.");
            return;
        }

        ReportRefusal(diagnostic.Fault, new Input(full, shown, judged, shown), $"Failed to resolve input pattern '{Printable(pattern)}'", GenerationErrorKind.ReadFailed, "path");
    }

    /// <summary>
    ///     Reports a refusal of the scope: a denial of a judged path is a <c>file-access-denied</c> error with its
    ///     hint; anything else is an ordinary error of the given kind.
    /// </summary>
    /// <param name="fault">The fault of the refusal.</param>
    /// <param name="file">The file the refusal concerns.</param>
    /// <param name="prefix">The text that introduces an ordinary error.</param>
    /// <param name="otherKind">The kind of a refusal that is not a denial of a judged path.</param>
    /// <param name="noun">
    ///     What the refused entry is called in the message: <c>file</c> for an input or output, <c>path</c> for an
    ///     entry a glob met (a folder or a file).
    /// </param>
    private void ReportRefusal(PathFault fault, Input file, string prefix, GenerationErrorKind otherKind, string noun = "file")
    {
        if (file.Judged && IsDenial(fault))
        {
            _report(
                GenerationErrorKind.FileAccessDenied,
                $"file-access-denied: The {noun} '{file.Shown}' was denied by the file-access settings: {DenialReason(fault)}. {FileAccessDeniedHint}");
            return;
        }

        var sentence = fault switch
        {
            PathFault.NotRegularFile => $"The {noun} '{file.Shown}' is not a regular file.",
            PathFault.NotFound => $"The {noun} '{file.Shown}' was not found.",
            _ when DenialReason(fault) is { } denial => $"The {noun} '{file.Shown}' cannot be used: {denial}.",
            _ when PathFormReason(fault) is { } form => $"The path '{file.Shown}' is not allowed: {form}.",
            _ => $"The {noun} '{file.Shown}' cannot be accessed."
        };
        _report(otherKind, $"{prefix}: {sentence}");
    }

    /// <summary>
    ///     Gets a full path relative to the job's base folder, with <c>/</c> separators.
    /// </summary>
    /// <param name="full">The full path.</param>
    /// <returns>The relative path, or the full path on another drive.</returns>
    private string Relative(string full)
    {
        var relative = Path.GetRelativePath(_baseDirectory, full);
        return Path.DirectorySeparatorChar == '/' ? relative : relative.Replace(Path.DirectorySeparatorChar, '/');
    }

    /// <summary>
    ///     Adds a resolved file, keeping a judged file judged and the first text shown for it.
    /// </summary>
    /// <param name="files">The files found so far.</param>
    /// <param name="file">The file to add.</param>
    private void Add(Dictionary<string, Input> files, Input file)
    {
        if (!files.TryGetValue(file.FullPath, out var existing) || (file.Judged && !existing.Judged))
        {
            files[file.FullPath] = file;
        }

        if (file.Judged)
        {
            _shown.TryAdd(file.FullPath, file.Shown);
        }
    }

    /// <summary>
    ///     One input file of a job, as resolved.
    /// </summary>
    /// <param name="FullPath">The full path of the file: the source of its entries.</param>
    /// <param name="Shown">The text shown for the file in messages.</param>
    /// <param name="Judged">True when the job judges the file.</param>
    /// <param name="OpenPath">The path handed to the scope to open the file.</param>
    internal sealed record Input(string FullPath, string Shown, bool Judged, string OpenPath);
}
