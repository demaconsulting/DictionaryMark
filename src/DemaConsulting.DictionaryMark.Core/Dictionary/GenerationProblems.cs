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
using SharpYaml;

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     Creates every <see cref="GenerationProblem"/>: the one place that pairs a code with the text, files and position
///     of a failure.
/// </summary>
/// <remarks>
///     Before problems were structured, the generator wrote each error as a string where it was found. Creating them
///     here keeps the text of an error and its structured form from drifting apart: the string lists of
///     <see cref="JobResult"/> and <see cref="GenerationResult"/> are derived from the problems, and nothing else
///     creates one. The factories take the parts that vary and format the text exactly as the tool has always written
///     it, without the job label, which the generator adds. Stateless and thread-safe.
/// </remarks>
internal static class GenerationProblems
{
    /// <summary>The hint added to every <c>file-access-denied</c> error.</summary>
    private const string FileAccessDeniedHint = "Allow the file in the file-access policy, or reference a file it allows.";

    /// <summary>Creates the error for a run or a job with no input file.</summary>
    /// <returns>The problem.</returns>
    internal static GenerationProblem NoInputFiles() =>
        Error(GenerationProblemCodes.NoInputFiles, "No input files found matching the specified patterns.");

    /// <summary>Creates the error for configuration-file table jobs that failed.</summary>
    /// <param name="failed">The number of table jobs that failed.</param>
    /// <param name="total">The number of table jobs.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem TableJobsFailed(int failed, int total) =>
        Error(GenerationProblemCodes.TableJobsFailed, $"{failed} of {total} table jobs failed.");

    /// <summary>Creates the error for an input that does not exist.</summary>
    /// <param name="message">The text.</param>
    /// <param name="file">The file that is missing, or null when the problem names no single file.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem InputNotFound(string message, string? file) =>
        Error(GenerationProblemCodes.InputNotFound, message, file);

    /// <summary>Creates the error for an input file that the file-access resolver did not find.</summary>
    /// <param name="file">The file, as shown.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem InputNotFound(string file) =>
        InputNotFound($"Input file '{file}' was not found.", file);

    /// <summary>Creates the error for an input pattern that cannot be used.</summary>
    /// <param name="message">The text.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem InvalidInputPattern(string message) =>
        Error(GenerationProblemCodes.InvalidInputPattern, message);

    /// <summary>Creates the error for an input file that could not be read.</summary>
    /// <param name="file">The file, as shown.</param>
    /// <param name="detail">What went wrong, already safe to show.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem ReadFailed(string file, string detail) =>
        Error(GenerationProblemCodes.ReadFailed, $"Failed to read file '{file}': {detail}", file);

    /// <summary>Creates the error for input patterns whose folders could not be listed.</summary>
    /// <param name="detail">What went wrong.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem ResolveFailed(string detail) =>
        Error(GenerationProblemCodes.ReadFailed, $"Failed to resolve input patterns: {detail}");

    /// <summary>Creates the error for an input file that is not valid YAML.</summary>
    /// <param name="file">The file, as shown.</param>
    /// <param name="exception">The parser's failure, which gives the position.</param>
    /// <param name="reason">The reason, already safe to show.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem InvalidYaml(string file, YamlException exception, string reason)
    {
        var (line, column) = YamlDictionaryLoader.LocationOf(exception);
        return new GenerationProblem(
            GenerationProblemCodes.InvalidYaml,
            ProblemSeverity.Error,
            $"Invalid YAML in file '{file}': {reason}",
            [file],
            line,
            column);
    }

    /// <summary>Creates the error for an input file that is valid YAML but not a valid dictionary.</summary>
    /// <param name="file">The file, as shown.</param>
    /// <param name="reason">The reason, already safe to show.</param>
    /// <param name="term">The term the problem is in, or null when it concerns no single term.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem InvalidContent(string file, string reason, string? term) =>
        new(
            GenerationProblemCodes.InvalidContent,
            ProblemSeverity.Error,
            $"Invalid YAML in file '{file}': {reason}",
            [file],
            term: term);

    /// <summary>Creates the error for two files that define a term differently.</summary>
    /// <param name="message">The text.</param>
    /// <param name="term">The term.</param>
    /// <param name="files">The files that define it differently.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem Conflict(string message, string term, IReadOnlyList<string> files) =>
        new(GenerationProblemCodes.Conflict, ProblemSeverity.Error, message, files, term: term);

    /// <summary>Creates the error for an output path that cannot be used.</summary>
    /// <param name="message">The text.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem InvalidOutputPath(string message) =>
        Error(GenerationProblemCodes.InvalidOutputPath, message);

    /// <summary>Creates the error for an output file that could not be written.</summary>
    /// <param name="output">The output, as shown.</param>
    /// <param name="detail">What went wrong.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem WriteFailed(string output, string detail) =>
        Error(GenerationProblemCodes.WriteFailed, $"Failed to write output file '{output}': {detail}", output);

    /// <summary>Creates the warning for two inputs that are one file on a case-insensitive file system.</summary>
    /// <param name="kept">The spelling that was read.</param>
    /// <param name="spelling">The other spelling.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem DuplicateInput(string kept, string spelling) =>
        new(
            GenerationProblemCodes.DuplicateInput,
            ProblemSeverity.Warning,
            $"Input file '{spelling}' is the same file as '{kept}' on this case-insensitive file system; it is read once.",
            [kept, spelling]);

    /// <summary>
    ///     Creates the error for a refusal of the file-access resolver: a policy denial (or a policy that cannot be
    ///     applied) is a <c>file-access-denied</c> error with its hint; any other refusal is an ordinary error of the
    ///     given code.
    /// </summary>
    /// <remarks>
    ///     The resolver reports the path it was given, which for a judged path is an absolute host path. The refusal
    ///     is therefore rebuilt around the path as the user wrote it, so a message never reveals where the base
    ///     directory or the root sits on the host; the policy name and the rule text are kept (a policy's own reason is
    ///     never part of the message).
    /// </remarks>
    /// <param name="exception">The refusal.</param>
    /// <param name="written">The path as the user wrote it (or the text to show for it).</param>
    /// <param name="prefix">The text that introduces an ordinary read or write error.</param>
    /// <param name="otherCode">The code of a refusal that is not a denial.</param>
    /// <returns>The problem.</returns>
    internal static GenerationProblem Refusal(
        FileReferenceException exception, string written, string prefix, string otherCode)
    {
        // Same failure, but naming the path as written
        var message = new FileReferenceException(exception.Kind, written, exception.Reason)
        {
            PolicyName = exception.PolicyName
        }.Message;
        return exception.Kind is FileReferenceFailureKind.AccessDenied or FileReferenceFailureKind.RealPathUnavailable
            ? Error(GenerationProblemCodes.FileAccessDenied, $"file-access-denied: {message} {FileAccessDeniedHint}", written)
            : Error(otherCode, $"{prefix}: {message}", written);
    }

    /// <summary>Creates an error with a code, a text and at most one file.</summary>
    /// <param name="code">The code.</param>
    /// <param name="message">The text.</param>
    /// <param name="file">The file, or null.</param>
    /// <returns>The problem.</returns>
    private static GenerationProblem Error(string code, string message, string? file = null) =>
        new(code, ProblemSeverity.Error, message, file == null ? null : [file]);
}
