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

using System.Reflection;
using DemaConsulting.DictionaryMark.Cli;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.SelfTest;

namespace DemaConsulting.DictionaryMark;

/// <summary>
///     Main program entry point for the DictionaryMark.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Gets the application version string.
    /// </summary>
    /// <value>
    ///     The assembly informational version string, falling back to assembly version, or "0.0.0" if neither is
    ///     available.
    /// </value>
    /// <remarks>
    ///     The version is read from the <see cref="AssemblyInformationalVersionAttribute"/> via
    ///     reflection on every access. There is no caching; callers that need the value more than
    ///     once should store the result locally.
    /// </remarks>
    public static string Version
    {
        get
        {
            // Get the assembly containing this program
            var assembly = typeof(Program).Assembly;

            // Try to get version from assembly attributes, fallback to AssemblyVersion, or default to 0.0.0
            return assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
                   ?? assembly.GetName().Version?.ToString()
                   ?? "0.0.0";
        }
    }

    /// <summary>
    ///     Main entry point for the DictionaryMark.
    /// </summary>
    /// <param name="args">Command-line arguments.</param>
    /// <returns>Exit code: 0 for success, non-zero for failure.</returns>
    /// <exception cref="Exception">Thrown when an unexpected error occurs; re-thrown after writing to stderr.</exception>
    /// <remarks>
    ///     <para>
    ///         The <c>help</c> command is answered first, by <see cref="HelpCommand"/>, before the
    ///         command-line options are parsed: <c>help</c> is a command and not an option, so
    ///         <see cref="Context.Create"/> would reject it. Its exit code is returned as is.
    ///     </para>
    ///     <para>
    ///         Expected failures (see <see cref="IsExpectedError"/>) have their messages written to
    ///         stderr as <c>Error: {message}</c>, and exit code 1 is returned without a stack trace. Any
    ///         other exception is written to stderr and then re-thrown so that the runtime can record it
    ///         in event logs.
    ///     </para>
    /// </remarks>
    public static int Main(string[] args)
    {
        try
        {
            // Answer the help command before the options are parsed
            if (HelpCommand.Default.TryRun(args, out var helpExitCode))
            {
                return helpExitCode;
            }

            // Create context from command-line arguments
            using var context = Context.Create(args);

            // Run the program logic
            Run(context);

            // Return the exit code from the context
            return context.ExitCode;
        }
        catch (Exception ex) when (IsExpectedError(ex))
        {
            // Print expected failures (bad arguments, file or data problems) and return error code
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
        catch (Exception ex)
        {
            // Print unexpected exceptions and re-throw to generate event logs
            Console.Error.WriteLine($"Unexpected error: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    ///     Determines whether an exception is an expected failure that is reported as a plain error.
    /// </summary>
    /// <param name="ex">The exception that reached <see cref="Main"/>. Must not be null.</param>
    /// <returns>
    ///     <see langword="true"/> for argument and operation errors, file-system errors
    ///     (<see cref="IOException"/> and its subclasses, <see cref="UnauthorizedAccessException"/>),
    ///     and bad-data errors (<see cref="FormatException"/>, <see cref="InvalidDataException"/>);
    ///     otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     These failures come from what the user supplied (arguments, files, YAML data), so a one-line
    ///     <c>Error:</c> message and exit code 1 serve the user better than a stack trace and a runtime
    ///     crash code. No YAML parser exception reaches the tool: the DictionaryMark Core library reports a
    ///     malformed configuration file as an <see cref="InvalidOperationException"/> and a malformed dictionary
    ///     file as a generation error. The tool uses no network, so no HTTP exception applies.
    ///     Stateless and thread-safe.
    /// </remarks>
    internal static bool IsExpectedError(Exception ex) =>
        ex is ArgumentException
            or InvalidOperationException
            or IOException
            or UnauthorizedAccessException
            or FormatException
            or InvalidDataException;

    /// <summary>
    ///     Runs the program logic based on the provided context.
    /// </summary>
    /// <param name="context">
    ///     The context containing command line arguments and program state. Must not be null.
    /// </param>
    /// <remarks>
    ///     Dispatch is priority-ordered: version check first, then help, then self-validation,
    ///     then main tool logic. Only the highest-priority matching action is executed per invocation.
    /// </remarks>
    public static void Run(Context context)
    {
        // Priority 1: Version query
        if (context.Version)
        {
            context.WriteLine(Version);
            return;
        }

        // Print application banner
        PrintBanner(context);

        // Priority 2: Help
        if (context.Help)
        {
            PrintHelp(context);
            return;
        }

        // Priority 3: Self-Validation
        if (context.Validate)
        {
            Validation.Run(context);
            return;
        }

        // Priority 4: Main tool functionality
        RunToolLogic(context);
    }

    /// <summary>
    ///     Writes the tool name, version, and copyright notice to the context output.
    /// </summary>
    /// <remarks>
    ///     Extracted into a separate method to keep the primary dispatch logic in <see cref="Run"/> uncluttered.
    ///     Called for all dispatch paths except the version-only path, which suppresses the banner.
    /// </remarks>
    /// <param name="context">The context for output.</param>
    private static void PrintBanner(Context context)
    {
        context.WriteLine($"DictionaryMark version {Version}");
        context.WriteLine("Copyright (c) DEMA Consulting");
        context.WriteLine("");
    }

    /// <summary>
    ///     Writes the complete usage reference — all available flags and options — to the context output,
    ///     ending with a pointer to the built-in help topics.
    /// </summary>
    /// <remarks>
    ///     Called when the help flag is active to give users an inline, self-contained usage reference
    ///     without requiring access to external documentation.
    /// </remarks>
    /// <param name="context">The context for output.</param>
    private static void PrintHelp(Context context)
    {
        context.WriteLine($"Usage: {HelpCommand.ToolName} [options]");
        context.WriteLine($"       {HelpCommand.ToolName} help [topic]");
        context.WriteLine("");
        context.WriteLine("Options:");
        context.WriteLine("  -v, --version          Display version information");
        context.WriteLine("  -?, -h, --help         Display this help message");
        context.WriteLine("  --silent               Suppress console output");
        context.WriteLine("  --validate             Run self-validation");
        context.WriteLine("  --results FILE         Write validation results to file (.trx or .xml)");
        context.WriteLine("  --depth N              Set heading depth for markdown output (default: 1)");
        context.WriteLine("  --log FILE             Write output to log file");
        context.WriteLine("");
        context.WriteLine("Dictionary Generation Options:");
        context.WriteLine("  -i, --input PATTERN    Input YAML file or glob pattern (repeatable)");
        context.WriteLine("  -o, --output FILE      Output Markdown file (default: stdout)");
        context.WriteLine("  -f, --format FORMAT    Output format: bullets (default) or table");
        context.WriteLine("  -s, --section TEXT     Section heading text");
        context.WriteLine("  --term-header TEXT     Term header (default: Term; deprecated: Not used)");
        context.WriteLine("  --def-header TEXT      Definition column header (default: Definition)");
        context.WriteLine("  --sort ORDER           Sort order: file (default) or alpha");
        context.WriteLine("  --kind KIND            Input kind: terms (default) or deprecated");
        context.WriteLine("  --use-header TEXT      Use column header (default: Use instead)");
        context.WriteLine("  --where-header TEXT    Where column header (default: Where it was used)");
        context.WriteLine("  --column-widths LIST   Relative column widths, such as 25,75 or 20,50,30");
        context.WriteLine("  --config FILE          Read defaults and table jobs from a YAML file");
        context.WriteLine("  --root DIR             Base directory for relative input and output paths");
        context.WriteLine("  --file-access MODE     any (default), roots, no-symlinks, roots,no-symlinks");
        context.WriteLine("  --allow-root DIR       Folder that roots allows (repeatable; implies roots)");
        context.WriteLine("  --accept-reduced-guarantees  Let contained modes use non-local file systems");
        context.WriteLine("");
        context.WriteLine(HelpCommand.Default.Footer);
    }

    /// <summary>
    ///     Implements the default dispatch path: runs the generation jobs through the library's
    ///     <see cref="DictionaryGenerator"/> and reports the result when there are jobs (from input patterns or
    ///     config-file tables), or writes a usage hint when there are none.
    /// </summary>
    /// <remarks>
    ///     Separates the two-branch default logic from <see cref="Run"/> so that each branch
    ///     can be understood and tested independently.
    /// </remarks>
    /// <param name="context">The context containing command line arguments and program state.</param>
    private static void RunToolLogic(Context context)
    {
        // If there are generation jobs, run dictionary generation and report the result
        if (context.Jobs.Count > 0)
        {
            ReportGeneration(context, DictionaryGenerator.Generate(context.Jobs, context.FileAccess));
            return;
        }

        // No action specified - show help hint
        context.WriteLine("No input files specified. Use --input (-i) to specify input YAML files.");
        context.WriteLine("Run with --help for usage information.");
    }

    /// <summary>
    ///     Writes the outcome of a generation run to the context output.
    /// </summary>
    /// <remarks>
    ///     The library returns the outcome of every job as data, so the tool decides how a run is shown: for each job in
    ///     order, a warning when its file access ran with reduced guarantees (see
    ///     <see cref="ReducedGuaranteesWarning"/>; it goes to the error output, and the exit code reflects errors
    ///     only), then its errors to the error output (which sets the exit code to 1) and, for a job without an output
    ///     file, its Markdown to the standard output; the run-level errors (the summary of failed table jobs) follow.
    ///     Each error is written as <c>Error: {label}: {message}</c>, or <c>Error: {message}</c> for a job without a
    ///     label.
    /// </remarks>
    /// <param name="context">The context for output.</param>
    /// <param name="result">The outcome of the generation run.</param>
    private static void ReportGeneration(Context context, GenerationResult result)
    {
        // Each job's reduced-guarantee warning and errors, or its Markdown when it is not written to a file
        foreach (var job in result.Jobs)
        {
            if (job.ReducedGuarantees)
            {
                context.WriteWarning(ReducedGuaranteesWarning(job.Job.Label));
            }

            foreach (var error in job.Errors)
            {
                context.WriteError(error.ToString());
            }

            if (job.Succeeded && job.Job.OutputFile == null)
            {
                context.WriteLine(job.Markdown!);
            }
        }

        // The run-level errors follow the job errors
        foreach (var error in result.Errors)
        {
            context.WriteError(error.ToString());
        }
    }

    /// <summary>
    ///     Builds the warning shown for a job whose file access ran with reduced guarantees.
    /// </summary>
    /// <remarks>
    ///     The user opted in with <c>--accept-reduced-guarantees</c>, so the run goes on, but the user must still learn
    ///     which table used a file system that is not known to be local and what that weakens. The <c>Warning:</c>
    ///     prefix follows the warning form of FileScope's command-line contract. Pure.
    /// </remarks>
    /// <param name="label">The job's label (<see cref="DemaConsulting.DictionaryMark.Configuration.TableJob.Label"/>), or null for a job without one.</param>
    /// <returns>The warning line.</returns>
    internal static string ReducedGuaranteesWarning(string? label) =>
        $"Warning: {(label == null ? string.Empty : $"{label}: ")}file access ran with reduced guarantees "
        + "(--accept-reduced-guarantees): a file or folder it used is not on a file system known to be local, so a link "
        + "or hard link changed there by another computer or program may go unnoticed.";
}
