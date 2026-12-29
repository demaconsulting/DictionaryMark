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
using SharpYaml;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Generates Markdown dictionary output from YAML input files.
/// </summary>
/// <remarks>
///     Runs <see cref="TableJob"/> instances: each job reads its input files, checks them for conflicts, formats them,
///     and writes the Markdown to its output file. Nothing is written to the console; the outcome of every job is
///     returned. Stateless and thread-safe; the jobs read and write files.
/// </remarks>
public static class DictionaryGenerator
{
    /// <summary>
    ///     Generates the Markdown output of every job.
    /// </summary>
    /// <param name="jobs">The jobs to run, in order. Must not be null.</param>
    /// <param name="fileAccess">The file access that judges the judged paths of the jobs. Must not be null.</param>
    /// <param name="configFilePath">
    ///     The full path of the configuration file the jobs came from (<see cref="ConfigFile.FilePath"/>), whose folder
    ///     is the trusted base directory of the judged paths, or null when no job has judged paths
    ///     (<see cref="TableJob.HasJudgedPaths"/>).
    /// </param>
    /// <param name="jobCompleted">
    ///     Called with the result of each job as it finishes, in job order and before the next job starts, or null.
    /// </param>
    /// <returns>The result of every job and the errors of the run.</returns>
    /// <remarks>
    ///     Every job runs, even after an earlier job fails, so a single run reports every problem. A job either
    ///     produces its Markdown or reports errors, never both: a job with an <see cref="TableJob.OutputFile"/> writes
    ///     the file (creating missing parent folders), and a job without one only returns the Markdown. The messages of
    ///     configuration-file jobs start with the job label, which names the job index and output. When any
    ///     configuration-file table job (one with an <see cref="TableJob.Index"/>) failed, the run reports
    ///     <c>{failed} of {total} table jobs failed.</c>, where both counts include only the jobs with an index; a job
    ///     without an index is never counted, and its failure alone adds no run error. When there are no jobs, the run
    ///     reports an error. Expected failures (missing or unreadable files, invalid YAML, conflicts, refused files) are
    ///     reported in the result, not thrown. Every error and warning is a <see cref="GenerationProblem"/> with a code
    ///     from <see cref="GenerationProblemCodes"/> in <see cref="JobResult.Problems"/> or
    ///     <see cref="GenerationResult.Problems"/>, and the strings of <c>Errors</c> are derived from them. Input files
    ///     that differ only in letter case are all read when the file system holds them as different files; when it
    ///     holds them as one file, the file is read once and a <see cref="GenerationProblemCodes.DuplicateInput"/>
    ///     warning is reported.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="jobs"/> or <paramref name="fileAccess"/> is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when <paramref name="configFilePath"/> is null but a job has judged paths
    ///     (<see cref="TableJob.HasJudgedPaths"/>), because those paths have no trusted base directory.
    /// </exception>
    public static GenerationResult Generate(
        IReadOnlyList<TableJob> jobs,
        FileAccessOptions fileAccess,
        string? configFilePath = null,
        Action<JobResult>? jobCompleted = null)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(jobs);
        ArgumentNullException.ThrowIfNull(fileAccess);
        if (configFilePath == null && jobs.Any(job => job.HasJudgedPaths))
        {
            throw new ArgumentException(
                "A configuration file path is required when a job has judged paths.", nameof(configFilePath));
        }

        // Nothing to generate is an error
        if (jobs.Count == 0)
        {
            return new GenerationResult([], [GenerationProblems.NoInputFiles()]);
        }

        // Run every job, rather than stopping at the first failure, reporting each one as it finishes
        var results = new List<JobResult>();
        foreach (var job in jobs)
        {
            var result = GenerateJob(job, fileAccess.Policy, configFilePath);
            results.Add(result);
            jobCompleted?.Invoke(result);
        }

        // Summarize failures of config-file table jobs, counting only those jobs so a command-line job in the same
        // list never inflates the count or the total
        var tableResults = results.Where(result => result.Job.Index != null).ToList();
        var failed = tableResults.Count(result => !result.Succeeded);
        return failed > 0
            ? new GenerationResult(results, [GenerationProblems.TableJobsFailed(failed, tableResults.Count)])
            : new GenerationResult(results, []);
    }

    /// <summary>
    ///     Generates the Markdown output of one job.
    /// </summary>
    /// <param name="job">The job to run. Must not be null.</param>
    /// <param name="fileAccess">The policy that judges the judged paths of the job. Must not be null.</param>
    /// <param name="configFilePath">The full path of the configuration file, or null.</param>
    /// <returns>The result: the Markdown when the job produced its output; the errors otherwise.</returns>
    /// <remarks>
    ///     Applies an early-return-on-error strategy within the job: each error condition is
    ///     reported (prefixed with the job label when the job has one) and the job stops with no
    ///     output. Error cases include invalid input patterns, undefined environment variables,
    ///     I/O or access errors resolving input patterns or reading YAML files, malformed or
    ///     structurally invalid YAML, conflicts between the job's input files, invalid output paths,
    ///     and I/O or access errors writing the output file. Every expected exception is caught here
    ///     so that a failing job never stops the jobs that follow it. Relative inputs and the
    ///     relative output resolve against <see cref="TableJob.BaseDirectory"/>. Missing parent
    ///     directories of the output file are created. A config-file table job (one with an
    ///     <see cref="TableJob.Index"/>) is judged by the file-access policy, and so is every relative
    ///     path of a command-line job that the config file's <c>root</c> key relocates (see
    ///     <see cref="TableJob.IsJudged"/>): every
    ///     judged input file is read through one <see cref="FileReferenceResolver"/> per job, whose base
    ///     directory is the config file's folder, and a judged output path is checked by the same
    ///     resolver before anything is created. Before any folder is listed, each of its judged input patterns is checked
    ///     against the resolver's never list, so a network or device pattern is refused without contacting a host.
    ///     A judged literal input (one without wildcard characters) is not looked up first: its path is handed
    ///     straight to the resolver, which applies the policy before it checks that the file exists.
    ///     A denial fails the job with <c>file-access-denied</c>. Every message about a judged path (denied, not
    ///     found, unreadable, invalid YAML, conflicting, or an output write failure) names the path as written - a
    ///     glob match relative to the base directory - and never the absolute host path, because the path comes from
    ///     untrusted content and its message may be shown to the author of that content.
    ///     The other paths of a command-line job (absolute paths, and every path when no config root key relocates
    ///     them) are never judged.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="job"/> or <paramref name="fileAccess"/> is null.</exception>
    internal static JobResult GenerateJob(TableJob job, FileAccessPolicy fileAccess, string? configFilePath)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(fileAccess);

        // Run the job, collecting its problems; its error strings are derived from them
        var problems = new List<GenerationProblem>();
        var markdown = RunJob(problems, job, fileAccess, configFilePath);
        return new JobResult(job, markdown, problems);
    }

    /// <summary>
    ///     Runs one job (see <see cref="GenerateJob"/>).
    /// </summary>
    /// <param name="problems">The problem list of the job.</param>
    /// <param name="job">The job to run.</param>
    /// <param name="fileAccess">The policy that judges the judged paths of the job.</param>
    /// <param name="configFilePath">The full path of the configuration file, or null.</param>
    /// <returns>The Markdown when the job produced its output; null after reporting an error.</returns>
    private static string? RunJob(List<GenerationProblem> problems, TableJob job, FileAccessPolicy fileAccess, string? configFilePath)
    {
        // The judged patterns of the job are checked against the never list before any folder is listed
        if (job.HasJudgedPaths && !CheckPatterns(problems, job))
        {
            return null;
        }

        // Resolve input files (strict: every pattern must match). The set and the map are filled as the patterns are
        // resolved, so what was found before a failing pattern, including merged spellings, is still reported
        var inputs = new InputFileSet();
        var judged = new Dictionary<string, string>(StringComparer.Ordinal);
        var failure = TryResolveInputs(job, inputs, judged);

        // Two spellings that are one file here were read once: say so, so no input is dropped silently, and keep the
        // warning when a later pattern fails
        foreach (var merge in inputs.Merged)
        {
            Report(problems, job, Shown(GenerationProblems.DuplicateInput(merge.Kept, merge.Spelling), judged));
        }

        if (failure != null)
        {
            Report(problems, job, failure);
            return null;
        }

        var files = inputs.Paths;
        if (files.Count == 0)
        {
            Report(problems, job, GenerationProblems.NoInputFiles());
            return null;
        }

        var options = job.Options;
        var deprecatedKind = options.Kind == InputKind.Deprecated;
        var approved = new List<DictionaryEntry>();
        var deprecated = new List<DeprecatedEntry>();

        // A job with judged paths (a config-file table job, or a command-line job whose relative paths the config
        // root key relocates) is judged by the file-access policy through one resolver per job, whose trusted base
        // directory is the config file's folder (never --root or the config root key); a fully trusted
        // command-line job reads by name
        var resolver = job.HasJudgedPaths
            ? new FileReferenceResolver(new FileReferenceOptions
            {
                BaseDirectory = Path.GetDirectoryName(configFilePath)!,
                FileAccess = fileAccess
            })
            : null;

        // Load the input files as the selected kind
        if (!LoadFiles(problems, job, resolver, judged, files, deprecatedKind, approved, deprecated))
        {
            return null;
        }

        // Check for conflicts between this job's files
        var conflicts = ConflictDetector.FindConflicts(approved, deprecated);
        if (conflicts.Count > 0)
        {
            foreach (var conflict in conflicts)
            {
                // A conflict names the two files by full path; a judged file is named as it was written
                Report(problems, job, Shown(
                    GenerationProblems.Conflict(conflict.Message, conflict.Term, conflict.Sources), judged));
            }

            return null;
        }

        // Format output: every entry came from one of the job's input files
        var output = deprecatedKind
            ? MarkdownFormatter.FormatDeprecated(deprecated, options)
            : MarkdownFormatter.Format(approved, options);

        // Write output
        if (job.OutputFile == null)
        {
            return output;
        }

        return WriteOutputFile(problems, job, resolver, output) ? output : null;
    }

    /// <summary>
    ///     Writes a job's output to its output file, creating missing parent directories.
    /// </summary>
    /// <remarks>
    ///     The output path is expanded and rooted at <see cref="TableJob.BaseDirectoryText"/> as text; a judged output
    ///     is checked by the resolver on that text, before normalization, and the normalized path is used only for the
    ///     write.
    /// </remarks>
    /// <param name="problems">The problem list of the job.</param>
    /// <param name="job">The job whose output file is written.</param>
    /// <param name="resolver">The resolver that judges the judged paths of the job, or null for a trusted job.</param>
    /// <param name="output">The formatted Markdown.</param>
    /// <returns>True when the file was written; false after reporting an error.</returns>
    private static bool WriteOutputFile(List<GenerationProblem> problems, TableJob job, FileReferenceResolver? resolver, string output)
    {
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

            // Only a path the job judges (every table output; a command-line output the config root key relocates)
            // is checked; a rooted command-line output ignores the root and stays trusted
            judged = resolver != null && job.IsJudged(PathResolver.ExpandEnvironmentVariables(outputFile, "output path"));
        }
        catch (InvalidOperationException ex)
        {
            Report(problems, job, GenerationProblems.InvalidOutputPath(ex.Message));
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
                Report(problems, job, GenerationProblems.Refusal(
                    ex, outputFile, $"Failed to write output file '{outputFile}'", GenerationProblemCodes.WriteFailed));
                return false;
            }
        }

        // Create missing parent directories and write the file; a folder that cannot be created (IOException,
        // UnauthorizedAccessException, or a malformed path's ArgumentException or NotSupportedException) fails the job
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(fullPath));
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
            Report(problems, job, GenerationProblems.WriteFailed(outputFile, text));
            return false;
        }
    }

    /// <summary>
    ///     Reports a job problem, prefixed with the job label when the job has one.
    /// </summary>
    /// <param name="problems">The problem list of the job.</param>
    /// <param name="job">The job that has the problem.</param>
    /// <param name="problem">The problem, whose message has no job label yet.</param>
    private static void Report(List<GenerationProblem> problems, TableJob job, GenerationProblem problem) =>
        problems.Add(job.Label == null ? problem : problem.With($"{job.Label}: {problem.Message}"));

    /// <summary>
    ///     Shows a problem that names judged files the way the author wrote them.
    /// </summary>
    /// <remarks>
    ///     The conflict detector and the duplicate-input check name each file by its full path; this replaces the full
    ///     path of each judged file in the message (see <see cref="Redact"/>) and in the list of files with the text to
    ///     show for it, and keeps the full path of a file that is not judged.
    /// </remarks>
    /// <param name="problem">The problem.</param>
    /// <param name="judged">The map from the full path of each judged file to the text to show for it.</param>
    /// <returns>The problem with its message and files shown.</returns>
    private static GenerationProblem Shown(GenerationProblem problem, IReadOnlyDictionary<string, string> judged) =>
        problem.With(
            Redact(problem.Message, judged),
            [.. problem.Files.Select(file => judged.TryGetValue(file, out var shown) ? shown : file)]);

    /// <summary>
    ///     Resolves the input patterns of a job to the files to read.
    /// </summary>
    /// <remarks>
    ///     A pattern the job does not judge (every pattern of a fully trusted command-line job, and an absolute
    ///     pattern of a command-line job whose relative paths the config <c>root</c> key relocates) goes through the
    ///     strict <see cref="GlobMatcher.Resolve(IEnumerable{string}, string)"/>, which checks that each literal file
    ///     exists. A judged pattern (see <see cref="TableJob.IsJudged"/>) is untrusted content: a pattern without
    ///     wildcard characters
    ///     (after <c>${VAR}</c> expansion) is only expanded, rooted at the job's base directory and normalized as
    ///     text, never probed, because its file is read through the resolver, which applies the policy before it
    ///     looks for the file and reports a missing file as not found. Only a real wildcard pattern, which has already
    ///     passed the never-list check, is listed by the glob matcher; listing is the one access made for judged
    ///     content outside the resolver. Every file a judged pattern names is also returned in the judged map, which
    ///     tells the loader to read it through the resolver and gives the text to show for it in messages; a file
    ///     reached by both a trusted and a judged pattern is judged. The text shown for a judged file is never its
    ///     absolute path: a literal input is shown as written, a glob match relative to the job's base directory
    ///     (with <c>/</c> separators), or in full when the pattern itself is absolute. When two judged patterns reach
    ///     the same file, the first one's text is kept. Each judged glob is resolved on its own, with the same strict
    ///     semantics as the batch, so that its matches can be attributed to it. The files are collected in one
    ///     <see cref="InputFileSet"/>, so two files that differ only in letter case are both kept on a case-sensitive
    ///     file system, and two spellings of one file on a case-insensitive one are read once and reported as merged.
    /// </remarks>
    /// <param name="job">The job whose patterns are resolved.</param>
    /// <param name="files">
    ///     The set that receives the absolute file paths and records the spellings it merged. Filled as the patterns are
    ///     resolved, so it holds what was found before a pattern that fails.
    /// </param>
    /// <param name="judged">
    ///     The map that receives, for each file that a judged pattern named (and for each spelling that was merged into
    ///     it), the text to show for it.
    /// </param>
    /// <exception cref="ArgumentException">
    ///     Thrown when a pattern is empty or malformed, or a glob is rejected by the globbing library.
    /// </exception>
    /// <exception cref="PathTooLongException">Thrown when a literal path exceeds the platform's maximum length.</exception>
    /// <exception cref="InputNotFoundException">
    ///     Thrown when a glob matches no files, or (trusted pattern only) a literal directory or file does not exist.
    /// </exception>
    /// <exception cref="InvalidOperationException">Thrown when an environment variable is undefined or empty.</exception>
    private static void ResolveInputs(TableJob job, InputFileSet files, Dictionary<string, string> judged)
    {
        // Split the patterns: trusted ones go to the strict glob matcher; judged literal paths are resolved as text
        // and judged wildcard patterns are listed
        var trusted = new List<string>();
        var globs = new List<(string Pattern, bool Absolute)>();
        foreach (var pattern in job.InputPatterns)
        {
            var expandedPattern = PathResolver.ExpandEnvironmentVariables(pattern, "glossary path");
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
                AddJudged(files, judged, Path.GetFullPath(expanded), FileReferenceException.Printable(pattern));
            }
        }

        // The trusted patterns are resolved strictly, exactly as a fully trusted command-line job always was
        if (trusted.Count > 0)
        {
            GlobMatcher.Resolve(trusted, job.BaseDirectory, files);
        }

        // List the judged wildcard patterns (they passed the never-list check before this call), one at a time so
        // that each match is shown relative to the base directory, or in full when the pattern was absolute
        foreach (var (pattern, absolute) in globs)
        {
            foreach (var match in GlobMatcher.Resolve([pattern], job.BaseDirectory))
            {
                AddJudged(files, judged, match, ShownMatch(match, job.BaseDirectory, absolute));
            }
        }
    }

    /// <summary>
    ///     Resolves the input patterns of a job (see <see cref="ResolveInputs"/>), turning each expected failure into
    ///     the problem to report.
    /// </summary>
    /// <remarks>
    ///     Returns the failure instead of throwing, and leaves the set and the map as far as they were filled, so the
    ///     caller can report the merges found before the failing pattern next to the failure.
    /// </remarks>
    /// <param name="job">The job whose patterns are resolved.</param>
    /// <param name="files">The set that receives the files.</param>
    /// <param name="judged">The map that receives the text to show for judged files.</param>
    /// <returns>The problem, or null when every pattern resolved.</returns>
    private static GenerationProblem? TryResolveInputs(TableJob job, InputFileSet files, Dictionary<string, string> judged)
    {
        try
        {
            ResolveInputs(job, files, judged);
            return null;
        }
        catch (Exception ex) when (PathResolver.IsInvalidPathException(ex))
        {
            // Literal patterns are normalized, which rejects malformed (for example a null character)
            // or overlong paths; the globbing library rejects unsupported glob syntax
            return GenerationProblems.InvalidInputPattern($"Invalid input pattern: {ex.Message}");
        }
        catch (InputNotFoundException ex)
        {
            return GenerationProblems.InputNotFound(ex.Message, ex.Path);
        }
        catch (InvalidOperationException ex)
        {
            // An undefined or empty environment variable
            return GenerationProblems.InvalidInputPattern(ex.Message);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Glob matching enumerates directories, which can fail on unreadable or vanished directories
            return GenerationProblems.ResolveFailed(ex.Message);
        }
    }

    /// <summary>
    ///     Adds a file that a judged pattern named, and records the text to show for it.
    /// </summary>
    /// <remarks>
    ///     The file is judged whichever spelling the set keeps, so the kept spelling is recorded; the spelling that was
    ///     given is recorded too, so a message about a merge never shows its full path. When two judged patterns reach
    ///     the same file, the first one's text is kept.
    /// </remarks>
    /// <param name="files">The input files.</param>
    /// <param name="judged">The map from full path to the text to show.</param>
    /// <param name="path">The full path of the file.</param>
    /// <param name="shown">The text to show for it.</param>
    private static void AddJudged(InputFileSet files, Dictionary<string, string> judged, string path, string shown)
    {
        judged.TryAdd(files.Add(path), shown);
        judged.TryAdd(path, shown);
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
    ///     replaced first so that a path that is a prefix of another cannot garble it. Paths are matched by ordinal
    ///     comparison,
    ///     because a message quotes a path exactly as the library was given it, and on a case-sensitive file system
    ///     two files that differ only in letter case must keep their own text. Text that names other paths
    ///     (for example a missing parent directory in an operating system message) is left as is.
    /// </remarks>
    /// <param name="text">The message text.</param>
    /// <param name="shown">The map from full path to the text to show; may be empty.</param>
    /// <returns>The text with each judged full path replaced.</returns>
    private static string Redact(string text, IReadOnlyDictionary<string, string> shown) =>
        shown.OrderByDescending(pair => pair.Key.Length)
            .Aggregate(text, (current, pair) => current.Replace(pair.Key, pair.Value, StringComparison.Ordinal));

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
    /// <param name="problems">The problem list of the job.</param>
    /// <param name="job">The job with judged paths.</param>
    /// <returns><see langword="true"/> when every judged pattern passes; <see langword="false"/> when one is refused.</returns>
    private static bool CheckPatterns(List<GenerationProblem> problems, TableJob job)
    {
        foreach (var pattern in job.InputPatterns)
        {
            try
            {
                // A trusted pattern (an absolute command-line pattern) is not judged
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
                Report(problems, job, GenerationProblems.Refusal(
                    ex, shown, $"Failed to resolve input pattern '{shown}'", GenerationProblemCodes.InvalidInputPattern));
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
    ///     Loads files of one kind into the matching list, reporting the first error.
    /// </summary>
    /// <remarks>
    ///     With a resolver, every judged literal input and every judged file a glob matched is read
    ///     through it, so the file-access policy judges each one and the loader parses exactly the bytes that were
    ///     approved; the first refused file fails the job, so a denied match is never skipped. A file that is not
    ///     judged (or every file when there is no resolver) is read by name.
    /// </remarks>
    /// <returns>True when every file loaded; false after writing an error.</returns>
    private static bool LoadFiles(
        List<GenerationProblem> problems,
        TableJob job,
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
                        Report(problems, job, GenerationProblems.InputNotFound(shown));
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
                Report(problems, job, GenerationProblems.Refusal(
                    ex, shown, $"Failed to read file '{shown}'", GenerationProblemCodes.ReadFailed));
                return false;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException || PathResolver.IsInvalidPathException(ex))
            {
                Report(problems, job, GenerationProblems.ReadFailed(shown, Redact(ex.Message, judged)));
                return false;
            }
            catch (YamlException ex)
            {
                // Syntactically malformed YAML is rejected by the parser before structural checks run
                Report(problems, job, GenerationProblems.InvalidYaml(shown, ex, Redact(ex.Message, judged)));
                return false;
            }
            catch (InvalidOperationException ex)
            {
                // Valid YAML that is not a valid dictionary; an invalid entry names its term
                Report(problems, job, GenerationProblems.InvalidContent(
                    shown, Redact(ex.Message, judged), (ex as InvalidEntryException)?.Term));
                return false;
            }
        }

        return true;
    }
}
