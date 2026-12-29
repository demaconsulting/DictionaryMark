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
///     The outcome of one <see cref="TableJob"/> run by <see cref="DictionaryGenerator.Generate"/>.
/// </summary>
/// <remarks>
///     A job either produced its Markdown (<see cref="Markdown"/> is set and <see cref="Errors"/> is empty) or failed
///     (<see cref="Markdown"/> is null and <see cref="Errors"/> holds at least one message). <see cref="Problems"/>
///     holds the same failures as structured records, and also the warnings found while the job ran, whether or not it
///     went on to succeed: a warning found before a failure stays next to the error. Instances are
///     immutable and therefore thread-safe.
/// </remarks>
public sealed class JobResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="JobResult"/> class.
    /// </summary>
    /// <param name="job">The job.</param>
    /// <param name="markdown">The Markdown, or null when the job failed.</param>
    /// <param name="problems">The problems of the job, in the order they were found.</param>
    internal JobResult(TableJob job, string? markdown, IReadOnlyList<GenerationProblem> problems)
    {
        Job = job;
        Markdown = markdown;
        // Keep a read-only copy so the result stays immutable, and derive the strings from the records so the two
        // cannot differ
        Problems = Array.AsReadOnly([.. problems]);
        Errors = Array.AsReadOnly([.. Problems.Where(p => p.Severity == ProblemSeverity.Error).Select(p => p.Message)]);
    }

    /// <summary>Gets the job.</summary>
    public TableJob Job { get; }

    /// <summary>
    ///     Gets the formatted Markdown when the job succeeded, also when it was written to
    ///     <see cref="TableJob.OutputFile"/>; null when the job failed.
    /// </summary>
    public string? Markdown { get; }

    /// <summary>
    ///     Gets the error messages of the job, in the order they were found; empty when the job succeeded. The
    ///     messages of a configuration-file job start with its <see cref="TableJob.Label"/>. The <c>dictionarymark</c>
    ///     tool writes each one as <c>Error: {message}</c>. They are the <see cref="GenerationProblem.Message"/> of the
    ///     <see cref="Problems"/> with <see cref="ProblemSeverity.Error"/>.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    ///     Gets the problems of the job as structured records, in the order they were found: its errors, which are
    ///     also in <see cref="Errors"/> as text, and the warnings found while the job ran, also those of a job that
    ///     then failed. Empty when the job found
    ///     nothing to report. The <c>dictionarymark</c> tool writes each one as <c>Error: {message}</c> or
    ///     <c>Warning: {message}</c>.
    /// </summary>
    public IReadOnlyList<GenerationProblem> Problems { get; }

    /// <summary>Gets a value indicating whether the job produced its Markdown.</summary>
    public bool Succeeded => Markdown != null;
}
