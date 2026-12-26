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
using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Runs table jobs: reads each job's dictionary files, checks them for conflicts, formats the Markdown and writes
///     it to the job's output file.
/// </summary>
/// <remarks>
///     <para>
///         This is the main entry point of the library. It combines <see cref="YamlDictionaryLoader"/>,
///         <see cref="ConflictDetector"/> and <see cref="MarkdownFormatter"/> for every <see cref="TableJob"/>, and
///         decides every file access through DemaConsulting.FileScope: the judged paths of each job (see
///         <see cref="TableJob.IsJudged"/>) are confined by the caller's <see cref="ScopeOptions"/>, and the other
///         paths are read and written through a trusted scope.
///     </para>
///     <para>
///         <b>Errors are data.</b> Every expected failure (an input that is missing, unreadable, invalid or denied, a
///         conflict, an output that cannot be written) is returned as a <see cref="GenerationError"/> in the result;
///         nothing is thrown for it, and a failing job never stops the jobs that follow it. Only a programming error
///         (a null argument) throws.
///     </para>
///     <para>
///         <b>Reduced guarantees.</b> A contained mode refuses a file system that is not known to be local (a
///         container's overlay file system, a WSL <c>/mnt</c> drive, a network share). A caller that accepts weaker
///         protection there sets <see cref="ScopeOptions.AcceptReducedGuarantees"/>; the jobs then run, and each
///         job whose file access used such a file system reports <see cref="JobResult.ReducedGuarantees"/>
///         (<see cref="GenerationResult.ReducedGuarantees"/> for the whole run), so the caller can warn that a link
///         changed there by another computer or program may go unnoticed.
///     </para>
///     <para>
///         <b>Side effects.</b> All file access goes through DemaConsulting.FileScope. For each job the generator
///         creates a scope from the caller's <see cref="ScopeOptions"/>, with the job's base folder, for the judged
///         paths, and a trusted FileScope scope with the same base folder for the other paths. Through these scopes it
///         reads the input files, lists the folders of glob patterns, creates missing parent folders of output files
///         and writes the output files atomically (a temporary file next to the output is renamed over it, so a link or
///         hard link at the output path is replaced, never written through). It reads the environment variables that
///         <c>${NAME}</c> references in job paths name. A contained scope holds handles to its root folders while a
///         job runs, and releases them when the job ends. Every outcome (the Markdown, the written outputs, the errors
///         and the reduced-guarantee report) is returned in <see cref="GenerationResult"/> and
///         <see cref="JobResult"/>: expected failures are <see cref="GenerationError"/>s, and only invalid arguments
///         throw.
///     </para>
///     <para>
///         <b>Thread safety.</b> All members are static and keep no state between calls, so they may be called
///         concurrently. Concurrent jobs that write the same output file race with each other (the last rename wins);
///         avoiding that is the caller's responsibility.
///     </para>
/// </remarks>
/// <example>
///     Run the tables of a configuration file that may come from someone you do not fully trust, confining the file
///     itself and every file its tables use to the repository folder. The configuration file
///     <c>tools/dictionarymark.yaml</c> sets defaults for every table, moves the base of relative paths to the
///     repository with <c>root</c>, and names an approved-terms table, a deprecated-terms table and a table that
///     reaches outside the repository:
///     <code language="yaml">
///     format: table
///     sort: alpha
///     root: ..
///     tables:
///       - input: glossary/*.yaml
///         output: docs/glossary.md
///         section: Glossary
///       - input: retired.yaml
///         output: docs/retired.md
///         kind: deprecated
///       - input: ../outside.yaml
///         output: docs/outside.md
///     </code>
///     The program loads the file and runs its jobs under the same scope options, warns about reduced guarantees,
///     prints every error, and exits 1 when anything failed. Here the first two tables are written and the third
///     fails with <c>Error: table job 3 ('docs/outside.md'): file-access-denied: ...</c>, followed by the run-level
///     <c>Error: 1 of 3 table jobs failed.</c>
///     <code language="csharp">
///     using DemaConsulting.DictionaryMark.Configuration;
///     using DemaConsulting.DictionaryMark.Dictionary;
///     using DemaConsulting.FileScope;
///
///     // Confine everything to the repository folder, following no link below it
///     var repo = Path.GetFullPath("/repo");
///     var fileAccess = new ScopeOptions { BaseDirectory = repo, LinkMode = LinkMode.Block, Roots = [repo] };
///
///     // A problem with the configuration file itself is an InvalidOperationException naming the file and the key
///     ConfigFile config;
///     try
///     {
///         config = ConfigFile.Load("tools/dictionarymark.yaml", fileAccess, allowEnvironmentVariables: false);
///     }
///     catch (InvalidOperationException ex)
///     {
///         Console.Error.WriteLine($"Error: {ex.Message}");
///         return 1;
///     }
///
///     if (config.ReducedGuarantees)
///     {
///         Console.Error.WriteLine("Warning: the configuration file was read with reduced guarantees.");
///     }
///
///     // Every job runs; the problems of its files come back as data
///     var result = DictionaryGenerator.Generate(TableJob.FromConfigFile(config), fileAccess);
///     foreach (var job in result.Jobs)
///     {
///         if (job.ReducedGuarantees)
///         {
///             Console.Error.WriteLine($"Warning: {job.Job.Label}: file access ran with reduced guarantees.");
///         }
///
///         foreach (var error in job.Errors)
///         {
///             Console.Error.WriteLine(error);
///         }
///
///         if (job.OutputWritten)
///         {
///             Console.WriteLine($"Wrote {job.Job.OutputFile}");
///         }
///     }
///
///     // The run-level errors follow, such as "Error: 1 of 3 table jobs failed."
///     foreach (var error in result.Errors)
///     {
///         Console.Error.WriteLine(error);
///     }
///
///     return result.Succeeded ? 0 : 1;
///     </code>
/// </example>
public static class DictionaryGenerator
{
    /// <summary>The message of a run without jobs.</summary>
    private const string NoJobsMessage = "No input files found matching the specified patterns.";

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
    ///     See <see cref="GenerateJob(TableJob, ScopeOptions)"/> for what each job does and how
    ///     <paramref name="fileAccess"/> is applied.
    /// </remarks>
    /// <param name="jobs">The jobs to run, for example from <see cref="TableJob.FromConfigFile"/>. Must not be null or contain null.</param>
    /// <param name="fileAccess">
    ///     The FileScope options that decide the judged paths of every job. Use
    ///     <c>new ScopeOptions { BaseDirectory = folder }</c> (the <see cref="LinkMode.Follow"/> mode) to only apply
    ///     the never-list refusals, or <see cref="LinkMode.Within"/> or <see cref="LinkMode.Block"/> with
    ///     <see cref="ScopeOptions.Roots"/> to confine them. Must not be null.
    /// </param>
    /// <returns>The result of every job in job order, plus the run-level errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="jobs"/> or <paramref name="fileAccess"/> is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="jobs"/> contains a null job.</exception>
    public static GenerationResult Generate(IReadOnlyList<TableJob> jobs, ScopeOptions fileAccess)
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
    ///         <see cref="TableJob.BaseDirectory"/>; <c>${NAME}</c> references are expanded first. A pattern with a
    ///         wildcard (<c>*</c>, <c>**</c>, <c>?</c> or <c>[...]</c>, matched ignoring letter case) must match at
    ///         least one file; a pattern without one names one file, which must exist. Only the entries of the job's
    ///         own inputs are checked for conflicts with each other. Missing parent folders of the output file are
    ///         created and the output is written atomically.
    ///     </para>
    ///     <para>
    ///         <b>How <paramref name="fileAccess"/> is applied.</b> For each job one FileScope scope is created from
    ///         the options with <see cref="ScopeOptions.BaseDirectory"/> replaced by the job's base directory (the
    ///         roots are first resolved against the base folder of the options), and disposed when the job ends; it
    ///         decides every judged path, which is handed to it as written. In <see cref="LinkMode.Follow"/> links are
    ///         followed and no roots apply; in <see cref="LinkMode.Within"/> every judged path must lie under a root
    ///         and a link may only lead to a root; in <see cref="LinkMode.Block"/> no link is followed below a root.
    ///         The contained modes also refuse a file with more than one hard link (unless
    ///         <see cref="ScopeOptions.AllowHardLinks"/>) and a file system that is not known to be local; with
    ///         <see cref="ScopeOptions.AcceptReducedGuarantees"/> such a file system is accepted and reported in
    ///         <see cref="JobResult.ReducedGuarantees"/>. Another mounted file system inside a root is refused even
    ///         then, so add the mounted folder itself to <see cref="ScopeOptions.Roots"/>. Paths the job does not
    ///         judge go through a trusted scope (FileScope's <see cref="Scope.Trusted(string)"/> semantics: follow
    ///         mode, no roots, no locality checks); <see cref="ScopeOptions.ReadOnly"/> and
    ///         <see cref="ScopeOptions.Durability"/> apply to both.
    ///     </para>
    ///     <para>
    ///         <b>Judged paths.</b> Before any folder is listed, each judged pattern is checked against the never list
    ///         (an empty path, a control character, a device or network path, a colon other than a Windows drive, a
    ///         reserved Windows device name), so such a pattern is refused without contacting a host; a judged output
    ///         gets the same check before anything is created. A judged literal input is opened through the scope,
    ///         which answers before the file is looked up, so a denied file's existence is never revealed. A judged
    ///         input larger than 16 MiB is refused. A refusal by the scope's rules is a
    ///         <see cref="GenerationErrorKind.FileAccessDenied"/> error. Every message about a judged path names the
    ///         path as written (a glob match relative to the base directory), never the absolute host path.
    ///     </para>
    ///     <para>Side effects and thread safety are those described on <see cref="DictionaryGenerator"/>.</para>
    /// </remarks>
    /// <param name="job">The job to run. Must not be null.</param>
    /// <param name="fileAccess">The FileScope options that decide the judged paths of the job. Must not be null.</param>
    /// <returns>The outcome of the job: its Markdown, or its errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="job"/> or <paramref name="fileAccess"/> is null.</exception>
    public static JobResult GenerateJob(TableJob job, ScopeOptions fileAccess)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(fileAccess);

        // Run the job, collecting its errors; a failed job keeps no Markdown
        var run = new JobRun(job);
        var markdown = RunJob(run, fileAccess, out var written);
        return new JobResult(job, run.Errors.Count == 0 ? markdown : null, written, run.Errors, run.ReducedGuarantees);
    }

    /// <summary>
    ///     Runs the steps of one job, stopping at the first problem.
    /// </summary>
    /// <remarks>
    ///     Applies an early-return-on-error strategy within the job: each error condition is reported to
    ///     <paramref name="run"/> and the job stops with no output. The file access reports its own failures, so a
    ///     failing job never stops the jobs that follow it.
    /// </remarks>
    /// <param name="run">The job and its error list.</param>
    /// <param name="fileAccess">The options that decide the judged paths.</param>
    /// <param name="written">Set to true when the output file was written.</param>
    /// <returns>The Markdown, or null after reporting an error.</returns>
    private static string? RunJob(JobRun run, ScopeOptions fileAccess, out bool written)
    {
        written = false;
        var job = run.Job;

        // The judged patterns of the job are checked against the never list before any scope or folder is opened
        if (job.HasJudgedPaths && !JobFileAccess.CheckPatterns(job, run.Report))
        {
            return null;
        }

        // Open the job's scopes, then run its steps; the job then reports whether its file access ran with reduced
        // guarantees, which a failed job reports too
        using var files = JobFileAccess.Open(job, fileAccess, run.Report);
        if (files == null)
        {
            return null;
        }

        var markdown = RunSteps(run, files, out written);
        run.ReducedGuarantees = files.ReducedGuarantees;
        return markdown;
    }

    /// <summary>
    ///     Runs the steps of one job after its file access is open: resolve the inputs (every wildcard pattern must
    ///     match), load them, check them for conflicts, format the Markdown and write it.
    /// </summary>
    /// <param name="run">The job and its error list.</param>
    /// <param name="files">The job's open file access.</param>
    /// <param name="written">Set to true when the output file was written.</param>
    /// <returns>The Markdown, or null after reporting an error.</returns>
    private static string? RunSteps(JobRun run, JobFileAccess files, out bool written)
    {
        written = false;
        var job = run.Job;
        var inputs = files.ResolveInputs();
        if (inputs == null)
        {
            return null;
        }

        if (inputs.Count == 0)
        {
            run.Report(GenerationErrorKind.NoInputs, NoJobsMessage);
            return null;
        }

        // Load the input files as the selected kind
        var options = job.Options;
        var deprecatedKind = options.Kind == InputKind.Deprecated;
        var approved = new List<DictionaryEntry>();
        var deprecated = new List<DeprecatedEntry>();
        if (!LoadFiles(run, files, inputs, deprecatedKind, approved, deprecated))
        {
            return null;
        }

        // Check for conflicts between this job's files; a conflict names the files by full path, so a judged file
        // is named as it was written
        var conflicts = ConflictDetector.Detect(approved, deprecated);
        if (conflicts.Count > 0)
        {
            foreach (var conflict in conflicts)
            {
                run.Report(GenerationErrorKind.Conflict, Redact(conflict, files.Shown));
            }

            return null;
        }

        // Format the output
        var sources = inputs.Select(input => input.FullPath).ToList();
        var output = deprecatedKind
            ? MarkdownFormatter.FormatDeprecated([.. deprecated.Where(e => sources.Contains(e.Source, PathIdentity.Comparer))], options)
            : MarkdownFormatter.Format([.. approved.Where(e => sources.Contains(e.Source, PathIdentity.Comparer))], options);

        // Without an output file the Markdown is only returned; otherwise it is written atomically
        if (job.OutputFile == null)
        {
            return output;
        }

        written = files.Write(output);
        return written ? output : null;
    }

    /// <summary>
    ///     Replaces the full path of each judged file in a text with the text shown for it.
    /// </summary>
    /// <remarks>
    ///     Messages written by the YAML loader and the conflict detector quote the full path of the file they concern;
    ///     this keeps that text from reaching the user for a judged file. Longer paths are replaced first so that a
    ///     path that is a prefix of another cannot garble it. Paths are matched by the host letter-case rule
    ///     (<see cref="PathIdentity.Comparison"/>: ignoring case on Windows and macOS, exactly elsewhere), so two
    ///     judged files that differ only in letter case on a case-sensitive file system are each replaced by their
    ///     own text.
    /// </remarks>
    /// <param name="text">The message text.</param>
    /// <param name="shown">The map from full path to the text to show; may be empty.</param>
    /// <returns>The text with each judged full path replaced.</returns>
    internal static string Redact(string text, IReadOnlyDictionary<string, string> shown) =>
        Redact(text, shown, PathIdentity.Comparison);

    /// <summary>
    ///     Replaces the full path of each judged file in a text with the text shown for it, matching paths with a
    ///     given comparison.
    /// </summary>
    /// <remarks>
    ///     The comparison is a parameter so that tests can prove the case-sensitive rule on any host;
    ///     <see cref="Redact(string, IReadOnlyDictionary{string, string})"/> passes the host rule. Longer paths are
    ///     replaced first, and paths of equal length in ordinal order, so the result never depends on map order.
    /// </remarks>
    /// <param name="text">The message text.</param>
    /// <param name="shown">The map from full path to the text to show; may be empty.</param>
    /// <param name="comparison">How a full path is matched in the text.</param>
    /// <returns>The text with each judged full path replaced.</returns>
    internal static string Redact(string text, IReadOnlyDictionary<string, string> shown, StringComparison comparison) =>
        shown.OrderByDescending(pair => pair.Key.Length)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Aggregate(text, (current, pair) => current.Replace(pair.Key, pair.Value, comparison));

    /// <summary>
    ///     Loads files of one kind into the matching list, reporting the first error.
    /// </summary>
    /// <remarks>
    ///     Each file is read through the job's file access, so a judged file's bytes are exactly the bytes the scope
    ///     approved; the first file that cannot be read or parsed fails the job, so a denied match is never skipped.
    /// </remarks>
    /// <param name="run">The job and its error list.</param>
    /// <param name="files">The job's file access.</param>
    /// <param name="inputs">The files to load, in order.</param>
    /// <param name="asDeprecated">True to load deprecated-terms files; false for approved-terms files.</param>
    /// <param name="approved">The list the approved entries are added to.</param>
    /// <param name="deprecated">The list the deprecated entries are added to.</param>
    /// <returns>True when every file loaded; false after reporting an error.</returns>
    private static bool LoadFiles(
        JobRun run,
        JobFileAccess files,
        IReadOnlyList<JobFileAccess.Input> inputs,
        bool asDeprecated,
        List<DictionaryEntry> approved,
        List<DeprecatedEntry> deprecated)
    {
        foreach (var input in inputs)
        {
            // Read the file through the scope that serves it
            var content = files.Read(input);
            if (content == null)
            {
                return false;
            }

            // Parse it; the source of every entry is the file's full path
            try
            {
                if (asDeprecated)
                {
                    deprecated.AddRange(YamlDictionaryLoader.LoadDeprecated(input.FullPath, content));
                }
                else
                {
                    approved.AddRange(YamlDictionaryLoader.Load(input.FullPath, content));
                }
            }
            catch (DictionaryFormatException ex)
            {
                // Malformed YAML, or a structure or entry the dictionary rules reject
                run.Report(GenerationErrorKind.InvalidDictionary, $"Invalid YAML in file '{input.Shown}': {Redact(ex.Message, files.Shown)}");
                return false;
            }
        }

        return true;
    }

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

        /// <summary>Gets or sets a value indicating whether the job's file access ran with reduced guarantees.</summary>
        public bool ReducedGuarantees { get; set; }

        /// <summary>
        ///     Reports one error of the job, labeled with the job's label.
        /// </summary>
        /// <param name="kind">What went wrong.</param>
        /// <param name="text">The error text without any prefix.</param>
        public void Report(GenerationErrorKind kind, string text) =>
            _errors.Add(new GenerationError(kind, text, Job.Label));
    }
}
