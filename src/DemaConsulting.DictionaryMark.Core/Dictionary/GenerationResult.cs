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
///     The outcome of <see cref="DictionaryGenerator.Generate"/>: one <see cref="JobResult"/> per job, plus run-level
///     errors.
/// </summary>
/// <remarks>
///     <para>
///         To report a run the way the <c>dictionarymark</c> tool does, go through <see cref="Jobs"/> in order, show
///         a warning for each job whose <see cref="JobResult.ReducedGuarantees"/> is true, show each job's errors
///         (or use its Markdown), then show <see cref="Errors"/>. <see cref="AllErrors"/> gives every error in that
///         same order, and <see cref="ReducedGuarantees"/> tells whether any job needs the warning.
///     </para>
///     <para>Instances are immutable and safe to share between threads.</para>
/// </remarks>
public sealed class GenerationResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="GenerationResult"/> class.
    /// </summary>
    /// <param name="jobs">The job results, in job order. Must not be null.</param>
    /// <param name="errors">The run-level errors. Must not be null.</param>
    /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
    internal GenerationResult(IReadOnlyList<JobResult> jobs, IReadOnlyList<GenerationError> errors)
    {
        ArgumentNullException.ThrowIfNull(jobs);
        ArgumentNullException.ThrowIfNull(errors);
        Jobs = [.. jobs];
        Errors = [.. errors];
        AllErrors = [.. jobs.SelectMany(job => job.Errors), .. errors];
    }

    /// <summary>Gets the result of every job, in the order the jobs were given; every job ran.</summary>
    public IReadOnlyList<JobResult> Jobs { get; }

    /// <summary>
    ///     Gets the run-level errors (no jobs, or the summary of failed configuration-table jobs); job errors are in
    ///     <see cref="JobResult.Errors"/>.
    /// </summary>
    public IReadOnlyList<GenerationError> Errors { get; }

    /// <summary>Gets a value indicating whether every job succeeded and there is no run-level error.</summary>
    public bool Succeeded => Errors.Count == 0 && Jobs.All(job => job.Succeeded);

    /// <summary>
    ///     Gets every error of the run: the errors of each job in job order, then the run-level errors. Empty when the
    ///     run succeeded.
    /// </summary>
    public IReadOnlyList<GenerationError> AllErrors { get; }

    /// <summary>
    ///     Gets a value indicating whether the file access of any job ran with reduced guarantees: true when at least
    ///     one <see cref="JobResult.ReducedGuarantees"/> is true. See that property for when it happens and what it
    ///     means.
    /// </summary>
    public bool ReducedGuarantees => Jobs.Any(job => job.ReducedGuarantees);
}
