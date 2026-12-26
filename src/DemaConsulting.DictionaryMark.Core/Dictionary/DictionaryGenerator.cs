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
using DemaConsulting.DictionaryMark.Files;
using DemaConsulting.DictionaryMark.Paths;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Runs table jobs: reads each job's dictionary files, checks them for conflicts, formats the Markdown and writes
///     it to the job's output file.
/// </summary>
/// <remarks>
///     <para>
///         This is the main entry point of the library. It combines <see cref="YamlDictionaryLoader"/>,
///         <see cref="ConflictDetector"/> and <see cref="MarkdownFormatter"/> for every <see cref="TableJob"/>, and
///         applies the <see cref="FileAccessPolicy"/> to the judged paths of each job (see
///         <see cref="TableJob.IsJudged"/>).
///     </para>
///     <para>
///         <b>Errors are data.</b> Every expected failure (an input that is missing, unreadable, invalid or denied, a
///         conflict, an output that cannot be written) is returned as a <see cref="GenerationError"/> in the result;
///         nothing is thrown for it, and a failing job never stops the jobs that follow it. Only a programming error
///         (a null argument) throws.
///     </para>
///     <para>
///         <b>Side effects.</b> Reads the input files, lists the folders of glob patterns, reads environment variables
///         referenced by <c>${NAME}</c> in job paths, creates missing parent folders of output files and writes the
///         output files. It never writes to the console and never changes the current directory or the environment.
///     </para>
///     <para>
///         <b>Thread safety.</b> All members are static and keep no state between calls, so they may be called
///         concurrently. Concurrent jobs that write the same output file race with each other; avoiding that is the
///         caller's responsibility.
///     </para>
/// </remarks>
public static class DictionaryGenerator
{
    /// <summary>The message of a run without jobs.</summary>
    private const string NoJobsMessage = "No input files found matching the specified patterns.";

    /// <summary>The hint added to every <c>file-access-denied</c> error.</summary>
    private const string FileAccessDeniedHint = "Allow the file in the file-access policy, or reference a file it allows.";

    /// <summary>
    ///     Runs every job and returns the outcome of each.
    /// </summary>
    /// <remarks>
    ///     Every job runs, in order, even after an earlier job fails, so a single run reports every problem. When at
    ///     least one job that came from a configuration table (has a <see cref="TableJob.Index"/>) failed, a run-level
    ///     <see cref="GenerationErrorKind.JobsFailed"/> summary (<c>{failed} of {total} table jobs failed.</c>) follows
    ///     the job errors; both numbers count table jobs only, so a failing job without an index neither triggers the
    ///     summary nor is counted in it. An empty job list gives a run-level <see cref="GenerationErrorKind.NoJobs"/>
    ///     error.
    ///     See <see cref="GenerateJob(TableJob, FileAccessPolicy)"/> for what each job does.
    /// </remarks>
    /// <param name="jobs">The jobs to run, for example from <see cref="TableJob.FromConfigFile"/>. Must not be null or contain null.</param>
    /// <param name="fileAccess">
    ///     The policy that judges the judged paths of the jobs; <see cref="FileAccessPolicy.AllowAll"/> to only apply the
    ///     never-list refusals. Must not be null.
    /// </param>
    /// <returns>The result of every job in job order, plus the run-level errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="jobs"/> or <paramref name="fileAccess"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="jobs"/> contains a null job.</exception>
    public static GenerationResult Generate(IReadOnlyList<TableJob> jobs, FileAccessPolicy fileAccess)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(jobs);
        ArgumentNullException.ThrowIfNull(fileAccess);
        if (jobs.Any(job => job is null))
        {
            throw new ArgumentException("The job list must not contain null.", nameof(jobs));
        }

        // Nothing to generate is an error
        if (jobs.Count == 0)
        {
            return new GenerationResult([], [new GenerationError(GenerationErrorKind.NoJobs, NoJobsMessage, null)]);
        }

        // Run every job, collecting failures rather than stopping at the first one
        var results = jobs.Select(job => GenerateJob(job, fileAccess)).ToList();

        // Summarize failures of configuration-table jobs, counting table jobs only (jobs with an index)
        var tableJobs = jobs.Count(job => job.Index != null);
        var failedTableJobs = results.Count(result => !result.Succeeded && result.Job.Index != null);
        var errors = new List<GenerationError>();
        if (failedTableJobs > 0)
        {
            errors.Add(new GenerationError(GenerationErrorKind.JobsFailed, $"{failedTableJobs} of {tableJobs} table jobs failed.", null));
        }

        return new GenerationResult(results, errors);
    }

    /// <summary>
    ///     Runs one job: resolves its inputs, loads them, checks them for conflicts, formats the Markdown and writes the
    ///     output file when the job has one.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         The job stops at its first problem and produces nothing (no output file is created or changed); the
    ///         problem is returned in <see cref="JobResult.Errors"/>, with the job's <see cref="TableJob.Label"/> as
    ///         <see cref="GenerationError.JobLabel"/>. Relative inputs and the relative output are taken from
    ///         <see cref="TableJob.BaseDirectory"/>; <c>${NAME}</c> references are expanded first. Every input pattern
    ///         must match at least one file. Only the entries of the job's own inputs are checked for conflicts with
    ///         each other. Missing parent folders of the output file are created.
    ///     </para>
    ///     <para>
    ///         <b>Judged paths.</b> Each judged input file is read through one secure resolver per job whose trusted
    ///         folder is <see cref="TableJob.ConfigDirectory"/> (or <see cref="TableJob.BaseDirectory"/> when that is
    ///         null), so the policy approves exactly the bytes that are parsed; a judged output is checked before
    ///         anything is created. Before any folder is listed, each judged pattern is checked against the never list,
    ///         so a network or device pattern is refused without contacting a host. A judged literal input is handed
    ///         straight to the policy, which answers before the file is looked up, so a denied file's existence is never
    ///         revealed. Every message about a judged path names the path as written (a glob match relative to the base
    ///         directory), never the absolute host path. Paths that are not judged are read and written directly.
    ///     </para>
    ///     <para>Side effects and thread safety are those described on <see cref="DictionaryGenerator"/>.</para>
    /// </remarks>
    /// <param name="job">The job to run. Must not be null.</param>
    /// <param name="fileAccess">The policy that judges the judged paths of the job. Must not be null.</param>
    /// <returns>The outcome of the job: its Markdown, or its errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="job"/> or <paramref name="fileAccess"/> is null.</exception>
    public static JobResult GenerateJob(TableJob job, FileAccessPolicy fileAccess) =>
        GenerateJob(job, fileAccess, null);

    /// <summary>
    ///     Runs one job with test seams around the open of each judged input, so tests can prove that the bytes the
    ///     policy approved are the bytes that are parsed, deterministically and without timing.
    /// </summary>
    /// <remarks>
    ///     Behaves exactly as <see cref="GenerateJob(TableJob, FileAccessPolicy)"/>, which calls it with
    ///     <see langword="null"/> hooks; production code never supplies hooks. The hooks are handed to the job's
    ///     <see cref="FileReferenceResolver"/>, so they apply only to judged inputs; a fully trusted job ignores them.
    /// </remarks>
    /// <param name="job">The job to run. Must not be null.</param>
    /// <param name="fileAccess">The policy that judges the judged paths of the job. Must not be null.</param>
    /// <param name="hooks">The seams around each judged open, or <see langword="null"/> for none.</param>
    /// <returns>The outcome of the job: its Markdown, or its errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="job"/> or <paramref name="fileAccess"/> is null.</exception>
    internal static JobResult GenerateJob(TableJob job, FileAccessPolicy fileAccess, FileOpenHooks? hooks)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(fileAccess);

        // Run the job, collecting its errors; a failed job keeps no Markdown
        var run = new JobRun(job);
        var markdown = RunJob(run, fileAccess, hooks, out var written);
        return new JobResult(job, run.Errors.Count == 0 ? markdown : null, written, run.Errors);
    }

    /// <summary>
    ///     Runs the steps of one job, stopping at the first problem.
    /// </summary>
    /// <remarks>
    ///     Applies an early-return-on-error strategy within the job: each error condition is reported to
    ///     <paramref name="run"/> and the job stops with no output. Every expected exception is caught here so that a
    ///     failing job never stops the jobs that follow it.
    /// </remarks>
    /// <param name="run">The job and its error list.</param>
    /// <param name="fileAccess">The policy that judges the judged paths.</param>
    /// <param name="hooks">The test seams handed to the job's resolver, or <see langword="null"/>.</param>
    /// <param name="written">Set to true when the output file was written.</param>
    /// <returns>The Markdown, or null after reporting an error.</returns>
    private static string? RunJob(JobRun run, FileAccessPolicy fileAccess, FileOpenHooks? hooks, out bool written)
    {
        written = false;
        var job = run.Job;

        // The judged patterns of the job are checked against the never list before any folder is listed
        if (job.HasJudgedPaths && !CheckPatterns(run))
        {
            return null;
        }

        // Resolve input files (strict: every pattern must match)
        IReadOnlyList<string> files;
        IReadOnlyDictionary<string, string> judged;
        try
        {
            (files, judged) = ResolveInputs(job);
        }
        catch (Exception ex) when (PathResolver.IsInvalidPathException(ex))
        {
            // Literal patterns are normalized, which rejects malformed (for example a null character)
            // or overlong paths; the globbing library rejects unsupported glob syntax
            run.Report(GenerationErrorKind.InvalidPattern, $"Invalid input pattern: {ex.Message}");
            return null;
        }
        catch (InvalidPatternException ex)
        {
            // An undefined or empty environment variable in a pattern
            run.Report(GenerationErrorKind.InvalidPattern, ex.Message);
            return null;
        }
        catch (InvalidOperationException ex)
        {
            // A glob that matched nothing, or a trusted literal file or folder that does not exist
            run.Report(GenerationErrorKind.InputNotFound, ex.Message);
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Glob matching enumerates directories, which can fail on unreadable or vanished directories
            run.Report(GenerationErrorKind.ReadFailed, $"Failed to resolve input patterns: {ex.Message}");
            return null;
        }

        if (files.Count == 0)
        {
            run.Report(GenerationErrorKind.NoInputs, "No input files found matching the specified patterns.");
            return null;
        }

        var options = job.Options;
        var deprecatedKind = options.Kind == InputKind.Deprecated;
        var approved = new List<DictionaryEntry>();
        var deprecated = new List<DeprecatedEntry>();

        // A job with judged paths (a configuration-table job, or a job whose relative paths a configuration root key
        // relocates) is judged by the file-access policy through one resolver per job, whose trusted base directory is
        // the configuration file's folder (never the root key); a fully trusted job reads by name
        var resolver = job.HasJudgedPaths
            ? new FileReferenceResolver(
                new FileReferenceOptions
                {
                    BaseDirectory = job.ConfigDirectory ?? job.BaseDirectory,
                    FileAccess = fileAccess
                },
                hooks)
            : null;

        // Load the input files as the selected kind
        if (!LoadFiles(run, resolver, judged, files, deprecatedKind, approved, deprecated))
        {
            return null;
        }

        // Check for conflicts between this job's files
        var conflicts = ConflictDetector.Detect(approved, deprecated);
        if (conflicts.Count > 0)
        {
            foreach (var conflict in conflicts)
            {
                // A conflict names the two files by full path; a judged file is named as it was written
                run.Report(GenerationErrorKind.Conflict, Redact(conflict, judged));
            }

            return null;
        }

        // Format output
        var output = deprecatedKind
            ? MarkdownFormatter.FormatDeprecated(DeprecatedForOutput(deprecated, files), options)
            : MarkdownFormatter.Format(approved.Where(e => files.Contains(e.Source, PathResolver.PathComparer)).ToList(), options);

        // Without an output file the Markdown is only returned
        if (job.OutputFile == null)
        {
            return output;
        }

        // Write the output file
        written = WriteOutputFile(run, resolver, output);
        return written ? output : null;
    }

    /// <summary>
    ///     Writes a job's output to its output file, creating missing parent directories.
    /// </summary>
    /// <remarks>
    ///     The output path is expanded and rooted at <see cref="TableJob.BaseDirectoryText"/> as text; a judged output
    ///     is checked by the resolver on that text, before normalization, and the normalized path is used only for the
    ///     write.
    /// </remarks>
    /// <param name="run">The job and its error list.</param>
    /// <param name="resolver">The resolver that judges the judged paths of the job, or null for a trusted job.</param>
    /// <param name="output">The formatted Markdown.</param>
    /// <returns>True when the file was written; false after reporting an error.</returns>
    private static bool WriteOutputFile(JobRun run, FileReferenceResolver? resolver, string output)
    {
        var job = run.Job;
        var outputFile = job.OutputFile!;

        // Expand ${VAR} in the output path and root it at the job's base directory as text, then normalize it;
        // malformed or overlong paths are reported by the path resolver as InvalidOperationException
        string pathText;
        string fullPath;
        bool judged;
        try
        {
            pathText = PathResolver.Combine(outputFile, job.BaseDirectoryText, "output path");
            fullPath = PathResolver.ResolvePath(outputFile, job.BaseDirectoryText, "output path");

            // Only a path the job judges (every table output; a relative output a configuration root key relocates)
            // is checked; a rooted output of such a job ignores the root and stays trusted
            judged = resolver != null && job.IsJudged(PathResolver.ExpandEnvironmentVariables(outputFile, "output path"));
        }
        catch (InvalidOperationException ex)
        {
            run.Report(GenerationErrorKind.OutputFailed, ex.Message);
            return false;
        }

        // A judged output is checked before anything is created, so a refused output writes nothing; the resolver gets
        // the text before normalization, because normalization can hide a never-list path (on Linux and macOS a
        // leading "//" collapses to "/"), and the normalized path is used only for the write
        if (judged)
        {
            try
            {
                resolver!.CheckOutputPath(pathText);
            }
            catch (FileReferenceException ex)
            {
                // The refusal is shown with the output as written, never the absolute path it was checked as
                run.Report(DescribeRefusal(ex, outputFile, $"Failed to write output file '{outputFile}'", GenerationErrorKind.OutputFailed));
                return false;
            }
        }

        // Create missing parent directories and write the file; a folder that cannot be created (IOException,
        // UnauthorizedAccessException, or a malformed path's ArgumentException or NotSupportedException) fails the job
        try
        {
            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(fullPath, output);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException || PathResolver.IsInvalidPathException(ex))
        {
            // The platform can still reject a normalized path when writing (for example a wildcard
            // character in a Windows file name), so path-validation exceptions fail only this job; the text of a
            // judged output names the path as written, not the absolute path
            var text = judged
                ? Redact(ex.Message, new Dictionary<string, string> { [fullPath] = FileReferenceException.Printable(outputFile) })
                : ex.Message;
            run.Report(GenerationErrorKind.OutputFailed, $"Failed to write output file '{outputFile}': {text}");
            return false;
        }
    }

    /// <summary>
    ///     Resolves the input patterns of a job to the files to read.
    /// </summary>
    /// <remarks>
    ///     A pattern the job does not judge (every pattern of a fully trusted command-line job, and an absolute
    ///     pattern of a command-line job whose relative paths the config <c>root</c> key relocates) goes through the
    ///     strict <see cref="GlobMatcher.Resolve(IEnumerable{string}, string)"/>, which checks that each literal file
    ///     exists. A judged pattern (see <see cref="TableJob.IsJudged"/>) is untrusted content: a pattern without
    ///     <c>*</c> and without <c>?</c> (after <c>${VAR}</c> expansion) is only expanded, rooted at the job's base
    ///     directory and normalized as text, never probed, because its file is read through the resolver, which
    ///     applies the policy before it looks for the file and reports a missing file as not found. Only a glob
    ///     pattern (one that contains <c>*</c> or <c>?</c>; the glob matcher treats only <c>*</c> and <c>**</c> as
    ///     wildcards and matches <c>?</c> literally), which has already
    ///     passed the never-list check, is listed by the glob matcher; listing is the one access made for judged
    ///     content outside the resolver. Every file a judged pattern names is also returned in the judged map, which
    ///     tells the loader to read it through the resolver and gives the text to show for it in messages; a file
    ///     reached by both a trusted and a judged pattern is judged. The text shown for a judged file is never its
    ///     absolute path: a literal input is shown as written, a glob match relative to the job's base directory
    ///     (with <c>/</c> separators), or in full when the pattern itself is absolute. When two judged patterns reach
    ///     the same file, the first one's text is kept. Each judged glob is resolved on its own, with the same strict
    ///     semantics as the batch, so that its matches can be attributed to it.
    /// </remarks>
    /// <param name="job">The job whose patterns are resolved.</param>
    /// <returns>
    ///     The sorted (ordinal, case-insensitive, with exact ordinal order breaking ties) list of absolute file paths,
    ///     deduplicated by the host letter-case rule (<see cref="PathResolver.PathComparer"/>: paths differing only in
    ///     letter case are one file on Windows and macOS and two distinct files elsewhere), and the map (keyed by the
    ///     same rule) from each file that a judged pattern named to the text to show for it.
    /// </returns>
    /// <exception cref="ArgumentException">
    ///     Thrown when a pattern is empty or malformed, or a glob is rejected by the globbing library.
    /// </exception>
    /// <exception cref="PathTooLongException">Thrown when a literal path exceeds the platform's maximum length.</exception>
    /// <exception cref="InvalidPatternException">Thrown when an environment variable is undefined or empty.</exception>
    /// <exception cref="InvalidOperationException">
    ///     Thrown when a glob matches no files, or (trusted pattern only) a literal directory or file does not exist.
    /// </exception>
    private static (IReadOnlyList<string> Files, IReadOnlyDictionary<string, string> Judged) ResolveInputs(TableJob job)
    {
        // Split the patterns: trusted ones go to the strict glob matcher; judged literal paths are resolved as text
        // and judged wildcard patterns are listed
        var files = new HashSet<string>(PathResolver.PathComparer);
        var judged = new Dictionary<string, string>(PathResolver.PathComparer);
        var trusted = new List<string>();
        var globs = new List<(string Pattern, bool Absolute)>();
        foreach (var pattern in job.InputPatterns)
        {
            // An undefined variable is a problem of the pattern itself, so it is reported as an invalid pattern
            string expandedPattern;
            try
            {
                expandedPattern = PathResolver.ExpandEnvironmentVariables(pattern, "glossary path");
            }
            catch (InvalidOperationException ex)
            {
                throw new InvalidPatternException(ex.Message, ex);
            }

            if (!job.IsJudged(expandedPattern))
            {
                trusted.Add(pattern);
                continue;
            }

            var expanded = PathResolver.Combine(pattern, job.BaseDirectory, "glossary path");
            if (expanded.Contains('*') || expanded.Contains('?'))
            {
                globs.Add((pattern, Path.IsPathRooted(expandedPattern)));
            }
            else
            {
                // A literal is shown as written
                var full = Path.GetFullPath(expanded);
                files.Add(full);
                judged.TryAdd(full, FileReferenceException.Printable(pattern));
            }
        }

        // The trusted patterns are resolved strictly, exactly as a fully trusted command-line job always was
        if (trusted.Count > 0)
        {
            files.UnionWith(GlobMatcher.Resolve(trusted, job.BaseDirectory));
        }

        // List the judged wildcard patterns (they passed the never-list check before this call), one at a time so
        // that each match is shown relative to the base directory, or in full when the pattern was absolute
        foreach (var (pattern, absolute) in globs)
        {
            foreach (var match in GlobMatcher.Resolve([pattern], job.BaseDirectory))
            {
                files.Add(match);
                judged.TryAdd(match, ShownMatch(match, job.BaseDirectory, absolute));
            }
        }

        return (PathResolver.SortPaths(files), judged);
    }

    /// <summary>
    ///     Gets the text to show for a file that a judged glob pattern matched.
    /// </summary>
    /// <remarks>
    ///     Showing the match relative to the job's base directory keeps the pattern's own prefix and the matched part
    ///     visible while revealing nothing about where the base directory sits on the host. When the author wrote an
    ///     absolute pattern, the full path starts with text the author already wrote, so it is shown as is.
    /// </remarks>
    /// <param name="match">The full path of the matched file.</param>
    /// <param name="baseDirectory">The job's base directory.</param>
    /// <param name="absolute">True when the pattern was absolute after expansion.</param>
    /// <returns>The printable text to show.</returns>
    private static string ShownMatch(string match, string baseDirectory, bool absolute)
    {
        // An absolute pattern already revealed its own prefix
        if (absolute)
        {
            return FileReferenceException.Printable(match);
        }

        // Otherwise show the match relative to the base directory, with portable separators
        var relative = Path.GetRelativePath(baseDirectory, match);
        return FileReferenceException.Printable(
            Path.DirectorySeparatorChar == '/' ? relative : relative.Replace(Path.DirectorySeparatorChar, '/'));
    }

    /// <summary>
    ///     Replaces the full path of each judged file in a text with the text shown for it.
    /// </summary>
    /// <remarks>
    ///     Messages written by the YAML loader, the conflict detector and the operating system quote the full path of
    ///     the file they concern; this keeps that text from reaching the user for a judged file. Longer paths are
    ///     replaced first so that a path that is a prefix of another cannot garble it. Text that names other paths
    ///     (for example a missing parent directory in an operating system message) is left as is.
    /// </remarks>
    /// <param name="text">The message text.</param>
    /// <param name="shown">The map from full path to the text to show; may be empty.</param>
    /// <returns>The text with each judged full path replaced.</returns>
    private static string Redact(string text, IReadOnlyDictionary<string, string> shown) =>
        shown.OrderByDescending(pair => pair.Key.Length)
            .Aggregate(text, (current, pair) => current.Replace(pair.Key, pair.Value, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    ///     Checks the judged input patterns of a job against the resolver's never list before any folder is
    ///     listed.
    /// </summary>
    /// <remarks>
    ///     Each judged pattern (see <see cref="TableJob.IsJudged"/>) is checked as it would be listed: with
    ///     <c>${VAR}</c> references expanded and rooted at the
    ///     job's base directory as text (<see cref="TableJob.BaseDirectoryText"/>, before normalization, so a root key
    ///     such as <c>//host/share</c> is not collapsed to a local path on Linux and macOS), and again with <c>.</c> and
    ///     <c>..</c> segments collapsed. A pattern that names a network share, a device path, a reserved Windows device
    ///     name or a path with a colon therefore fails the job without contacting any host or device.
    ///     Problems other than a never-list rule (an undefined variable, a malformed path) are left to the pattern
    ///     resolution that follows, which reports them as before. A trusted pattern is not checked.
    /// </remarks>
    /// <param name="run">The job with judged paths and its error list.</param>
    /// <returns><see langword="true"/> when every judged pattern passes; <see langword="false"/> when one is refused.</returns>
    private static bool CheckPatterns(JobRun run)
    {
        var job = run.Job;
        foreach (var pattern in job.InputPatterns)
        {
            try
            {
                // A trusted pattern (an absolute pattern of a job whose relative paths a root key relocates) is not judged
                if (!job.IsJudged(PathResolver.ExpandEnvironmentVariables(pattern, "glossary path")))
                {
                    continue;
                }

                // The pattern rooted at the base directory's text as written (never-list paths survive, as a leading
                // "//" collapses on Linux and macOS when normalized), then with its relative segments collapsed
                var expanded = PathResolver.Combine(pattern, job.BaseDirectoryText, "glossary path");
                FileReferenceResolver.CheckPatternText(expanded);
                FileReferenceResolver.CheckPatternText(Path.GetFullPath(expanded));
            }
            catch (FileReferenceException ex)
            {
                // The refusal is shown with the pattern as written, not the expanded, rooted text it was checked as
                var shown = FileReferenceException.Printable(pattern);
                run.Report(DescribeRefusal(ex, shown, $"Failed to resolve input pattern '{shown}'", GenerationErrorKind.InvalidPattern));
                return false;
            }
            catch (Exception ex) when (ex is InvalidOperationException || PathResolver.IsInvalidPathException(ex))
            {
                // Not a never-list problem: the pattern resolution that follows reports it
            }
        }

        return true;
    }

    /// <summary>
    ///     Describes a refusal of the file-access resolver: a policy denial (or a policy that cannot be
    ///     applied) is a <c>file-access-denied</c> error with its hint; any other refusal is an ordinary
    ///     error of the given kind.
    /// </summary>
    /// <remarks>
    ///     The resolver reports the path it was given, which for a judged path is an absolute host path. The refusal
    ///     is therefore rebuilt around the path as the user wrote it, so a message never reveals where the base
    ///     directory or the root sits on the host; the policy name and the rule text are kept (a policy's own reason is
    ///     never part of the message).
    /// </remarks>
    /// <param name="ex">The refusal.</param>
    /// <param name="written">The path as the user wrote it (or the text to show for it).</param>
    /// <param name="prefix">The text that introduces an ordinary read, pattern or write error.</param>
    /// <param name="otherKind">The kind of a refusal that is not a policy denial.</param>
    /// <returns>The error kind and the error text without any prefix.</returns>
    private static (GenerationErrorKind Kind, string Text) DescribeRefusal(
        FileReferenceException ex, string written, string prefix, GenerationErrorKind otherKind)
    {
        // Same failure, but naming the path as written
        var message = new FileReferenceException(ex.Kind, written, ex.Reason) { PolicyName = ex.PolicyName }.Message;
        return ex.Kind is FileReferenceFailureKind.AccessDenied or FileReferenceFailureKind.RealPathUnavailable
            ? (GenerationErrorKind.FileAccessDenied, $"file-access-denied: {message} {FileAccessDeniedHint}")
            : (otherKind, $"{prefix}: {message}");
    }

    /// <summary>
    ///     Loads files of one kind into the matching list, reporting the first error.
    /// </summary>
    /// <remarks>
    ///     With a resolver, every judged literal input and every judged file a glob matched is read
    ///     through it, so the file-access policy judges each one and the loader parses exactly the bytes that were
    ///     approved; the first refused file fails the job, so a denied match is never skipped. A file that is not
    ///     judged (or every file when there is no resolver) is read by name.
    /// </remarks>
    /// <param name="run">The job and its error list.</param>
    /// <param name="resolver">The resolver that reads the judged files, or null for a trusted job.</param>
    /// <param name="judged">The map from each judged file to the text to show for it.</param>
    /// <param name="files">The files to load, as full paths.</param>
    /// <param name="asDeprecated">True to load deprecated-terms files; false for approved-terms files.</param>
    /// <param name="approved">The list the approved entries are added to.</param>
    /// <param name="deprecated">The list the deprecated entries are added to.</param>
    /// <returns>True when every file loaded; false after reporting an error.</returns>
    private static bool LoadFiles(
        JobRun run,
        FileReferenceResolver? resolver,
        IReadOnlyDictionary<string, string> judged,
        IReadOnlyList<string> files,
        bool asDeprecated,
        List<DictionaryEntry> approved,
        List<DeprecatedEntry> deprecated)
    {
        foreach (var file in files)
        {
            // A judged file is named in messages as it was written; any other file by its full path
            var isJudged = resolver != null && judged.ContainsKey(file);
            var shown = isJudged ? judged[file] : file;
            try
            {
                if (isJudged)
                {
                    // Read the file through the resolver; a literal input that does not exist, or a match that vanished
                    // since the glob ran, is not found
                    var read = resolver!.Resolve(file);
                    if (read == null)
                    {
                        run.Report(GenerationErrorKind.InputNotFound, $"Input file '{shown}' was not found.");
                        return false;
                    }

                    if (asDeprecated)
                    {
                        deprecated.AddRange(YamlDictionaryLoader.LoadDeprecated(file, read.Content));
                    }
                    else
                    {
                        approved.AddRange(YamlDictionaryLoader.Load(file, read.Content));
                    }
                }
                else if (asDeprecated)
                {
                    deprecated.AddRange(YamlDictionaryLoader.LoadDeprecated(file));
                }
                else
                {
                    approved.AddRange(YamlDictionaryLoader.Load(file));
                }
            }
            catch (FileReferenceException ex)
            {
                run.Report(DescribeRefusal(ex, shown, $"Failed to read file '{shown}'", GenerationErrorKind.ReadFailed));
                return false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException || PathResolver.IsInvalidPathException(ex))
            {
                run.Report(GenerationErrorKind.ReadFailed, $"Failed to read file '{shown}': {Redact(ex.Message, judged)}");
                return false;
            }
            catch (DictionaryFormatException ex)
            {
                // Malformed YAML, or a structure or entry the dictionary rules reject
                run.Report(GenerationErrorKind.InvalidDictionary, $"Invalid YAML in file '{shown}': {Redact(ex.Message, judged)}");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    ///     Selects the deprecated entries that came from the primary input files.
    /// </summary>
    /// <remarks>
    ///     Sources are compared by the host letter-case rule (<see cref="PathResolver.PathComparer"/>), the rule the
    ///     input list was deduplicated with, so entries of two case-distinct files on a case-sensitive file system are
    ///     both kept.
    /// </remarks>
    /// <param name="deprecated">The loaded deprecated entries.</param>
    /// <param name="files">The input files of the job.</param>
    /// <returns>The entries whose source is one of the input files.</returns>
    private static List<DeprecatedEntry> DeprecatedForOutput(List<DeprecatedEntry> deprecated, IReadOnlyList<string> files) =>
        [.. deprecated.Where(e => files.Contains(e.Source, PathResolver.PathComparer))];

    /// <summary>
    ///     One job being run and the errors it reported, so every step adds its errors with the job's label.
    /// </summary>
    /// <param name="job">The job being run.</param>
    private sealed class JobRun(TableJob job)
    {
        /// <summary>The errors reported so far.</summary>
        private readonly List<GenerationError> _errors = [];

        /// <summary>Gets the job being run.</summary>
        public TableJob Job { get; } = job;

        /// <summary>Gets the errors reported so far, in order.</summary>
        public IReadOnlyList<GenerationError> Errors => _errors;

        /// <summary>
        ///     Reports one error of the job, labeled with the job's label.
        /// </summary>
        /// <param name="kind">What went wrong.</param>
        /// <param name="text">The error text without any prefix.</param>
        public void Report(GenerationErrorKind kind, string text) =>
            _errors.Add(new GenerationError(kind, text, Job.Label));

        /// <summary>
        ///     Reports one error described as a kind and a text.
        /// </summary>
        /// <param name="error">The kind and text of the error.</param>
        public void Report((GenerationErrorKind Kind, string Text) error) => Report(error.Kind, error.Text);
    }

    /// <summary>
    ///     Signals that an input pattern refers to an undefined or empty environment variable, so the job reports
    ///     <see cref="GenerationErrorKind.InvalidPattern"/> rather than a missing input. Never leaves the generator.
    /// </summary>
    private sealed class InvalidPatternException : InvalidOperationException
    {
        /// <summary>
        ///     Initializes a new instance of the <see cref="InvalidPatternException"/> class.
        /// </summary>
        /// <param name="message">The message of the expansion failure.</param>
        /// <param name="innerException">The expansion failure.</param>
        public InvalidPatternException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
