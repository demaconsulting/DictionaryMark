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

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     One problem reported by <see cref="DictionaryGenerator"/>: a failure of one job, or a run-level problem.
/// </summary>
/// <remarks>
///     <para>
///         Generation reports expected failures (missing or invalid inputs, denied paths, conflicts, write failures) as
///         data instead of throwing, so one failing job never stops the others and the caller decides how to show
///         them. <see cref="Kind"/> says what went wrong; <see cref="Message"/> is a complete English sentence that is
///         safe to show to the user. A message about a judged path names the path as it was written (a glob match
///         relative to the job's base directory) and never the absolute host path, because it may be shown to the
///         author of an untrusted configuration file; a message about a trusted path may name its full path.
///     </para>
///     <para>Instances are immutable and safe to share between threads.</para>
/// </remarks>
public sealed class GenerationError
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="GenerationError"/> class.
    /// </summary>
    /// <param name="kind">What went wrong.</param>
    /// <param name="message">The message without any prefix. Must not be null.</param>
    /// <param name="jobLabel">The label of the job that failed, or null for a job without a label or a run-level error.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="message"/> is null.</exception>
    internal GenerationError(GenerationErrorKind kind, string message, string? jobLabel)
    {
        ArgumentNullException.ThrowIfNull(message);
        Kind = kind;
        Message = message;
        JobLabel = jobLabel;
    }

    /// <summary>Gets what went wrong; branch on this value rather than on <see cref="Message"/>.</summary>
    public GenerationErrorKind Kind { get; }

    /// <summary>
    ///     Gets the message: a complete English sentence without any <c>Error:</c> or job prefix, for example
    ///     <c>Input pattern 'terms/*.yaml' matched no files.</c>
    /// </summary>
    public string Message { get; }

    /// <summary>
    ///     Gets the label of the job that failed (<see cref="Configuration.TableJob.Label"/>, for example
    ///     <c>table job 2 ('docs/glossary.md')</c>), or null for a job without a label and for a run-level error.
    /// </summary>
    public string? JobLabel { get; }

    /// <summary>
    ///     Returns the error as one line for a console or log: <c>Error: {JobLabel}: {Message}</c>, or
    ///     <c>Error: {Message}</c> when there is no label.
    /// </summary>
    /// <returns>The formatted error line, without a line terminator.</returns>
    public override string ToString() =>
        JobLabel == null ? $"Error: {Message}" : $"Error: {JobLabel}: {Message}";
}
