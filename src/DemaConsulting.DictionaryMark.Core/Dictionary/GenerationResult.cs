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
///     The outcome of a <see cref="DictionaryGenerator.Generate"/> run.
/// </summary>
/// <remarks>
///     Holds the result of every job, in job order, and the problems of the run as a whole, as text (<see cref="Errors"/>)
///     and as structured records (<see cref="Problems"/>). Instances are immutable and therefore thread-safe.
/// </remarks>
public sealed class GenerationResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="GenerationResult"/> class.
    /// </summary>
    /// <param name="jobs">The results of the jobs.</param>
    /// <param name="problems">The problems of the run.</param>
    internal GenerationResult(IReadOnlyList<JobResult> jobs, IReadOnlyList<GenerationProblem> problems)
    {
        // Keep read-only copies so the result stays immutable, and derive the strings from the records so the two
        // cannot differ
        Jobs = Array.AsReadOnly([.. jobs]);
        Problems = Array.AsReadOnly([.. problems]);
        Errors = Array.AsReadOnly([.. Problems.Where(p => p.Severity == ProblemSeverity.Error).Select(p => p.Message)]);
    }

    /// <summary>Gets the result of every job, in job order.</summary>
    public IReadOnlyList<JobResult> Jobs { get; }

    /// <summary>
    ///     Gets the errors of the run as a whole, after those of the jobs: <c>No input files found matching the
    ///     specified patterns.</c> when there were no jobs, and <c>{n} of {m} table jobs failed.</c> when
    ///     configuration-file jobs failed, counting only the configuration-file jobs (those with a
    ///     <see cref="TableJob.Index"/>); empty otherwise. The <c>dictionarymark</c> tool writes each one as
    ///     <c>Error: {message}</c>. They are the <see cref="GenerationProblem.Message"/> of the <see cref="Problems"/>
    ///     with <see cref="ProblemSeverity.Error"/>.
    /// </summary>
    public IReadOnlyList<string> Errors { get; }

    /// <summary>
    ///     Gets the problems of the run as a whole as structured records, with the codes
    ///     <see cref="GenerationProblemCodes.NoInputFiles"/> and <see cref="GenerationProblemCodes.TableJobsFailed"/>;
    ///     empty otherwise. The problems of each job are in <see cref="JobResult.Problems"/>, never repeated here.
    /// </summary>
    public IReadOnlyList<GenerationProblem> Problems { get; }

    /// <summary>Gets a value indicating whether every job succeeded and the run reported no error.</summary>
    public bool Succeeded => Errors.Count == 0 && Jobs.All(job => job.Succeeded);
}
