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
using SharpYaml;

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
    ///     bad-data errors (<see cref="FormatException"/>, <see cref="InvalidDataException"/>), and YAML
    ///     parser errors (<see cref="YamlException"/>); otherwise <see langword="false"/>.
    /// </returns>
    /// <remarks>
    ///     These failures come from what the user supplied (arguments, files, YAML data), so a one-line
    ///     <c>Error:</c> message and exit code 1 serve the user better than a stack trace and a runtime
    ///     crash code. DictionaryMark parses YAML with SharpYaml and uses no network, so
    ///     <see cref="YamlException"/> is its only parser exception and no HTTP exception applies.
    ///     Stateless and thread-safe.
    /// </remarks>
    internal static bool IsExpectedError(Exception ex) =>
        ex is ArgumentException
            or InvalidOperationException
            or IOException
            or UnauthorizedAccessException
            or FormatException
            or InvalidDataException
            or YamlException;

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
        context.WriteLine("");
        context.WriteLine(HelpCommand.Default.Footer);
    }

    /// <summary>
    ///     Implements the default dispatch path: runs <see cref="Generate"/>
    ///     when there are generation jobs (from input patterns or config-file tables), or writes a usage
    ///     hint when there are none.
    /// </summary>
    /// <remarks>
    ///     Separates the two-branch default logic from <see cref="Run"/> so that each branch
    ///     can be understood and tested independently.
    /// </remarks>
    /// <param name="context">The context containing command line arguments and program state.</param>
    private static void RunToolLogic(Context context)
    {
        // If there are generation jobs, run dictionary generation
        if (context.Jobs.Count > 0)
        {
            Generate(context);
            return;
        }

        // No action specified - show help hint
        context.WriteLine("No input files specified. Use --input (-i) to specify input YAML files.");
        context.WriteLine("Run with --help for usage information.");
    }

    /// <summary>
    ///     Runs the generation jobs of the context with <see cref="DictionaryGenerator"/> and writes the outcome.
    /// </summary>
    /// <param name="context">The context containing the jobs and output channels. Must not be null.</param>
    /// <remarks>
    ///     As each job finishes, its problems are written in the order they were found: an error to
    ///     <c>context.WriteError</c> as <c>Error: {message}</c> (which sets the exit code to 1), a warning to
    ///     <c>context.WriteWarning</c> as <c>Warning: {message}</c> (which does not); then, for a job without an output
    ///     file, its Markdown is written to <c>context.WriteLine</c>. The problems of the run follow, in the same form.
    /// </remarks>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
    internal static void Generate(Context context)
    {
        // Validate input
        ArgumentNullException.ThrowIfNull(context);

        // Write the outcome of each job as it finishes, then the problems of the run
        var result = DictionaryGenerator.Generate(context.Jobs, context.FileAccess, context.ConfigFilePath, job =>
        {
            WriteProblems(context, job.Problems);

            if (job.Succeeded && job.Job.OutputFile == null)
            {
                context.WriteLine(job.Markdown!);
            }
        });

        WriteProblems(context, result.Problems);
    }

    /// <summary>
    ///     Writes problems to the error channels of the context, each with the prefix of its severity.
    /// </summary>
    /// <param name="context">The context that writes the problems.</param>
    /// <param name="problems">The problems to write, in order.</param>
    private static void WriteProblems(Context context, IReadOnlyList<GenerationProblem> problems)
    {
        foreach (var problem in problems)
        {
            if (problem.Severity == ProblemSeverity.Warning)
            {
                context.WriteWarning($"Warning: {problem.Message}");
            }
            else
            {
                context.WriteError($"Error: {problem.Message}");
            }
        }
    }
}
