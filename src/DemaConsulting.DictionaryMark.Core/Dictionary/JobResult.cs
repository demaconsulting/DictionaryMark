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

namespace DemaConsulting.DictionaryMark.Dictionary;

/// <summary>
///     The outcome of running one <see cref="TableJob"/>: the generated Markdown, or the errors that stopped it.
/// </summary>
/// <remarks>
///     A job either succeeds completely (<see cref="Markdown"/> is set, and the output file is written when the job has
///     one) or fails with at least one error and produces nothing: no partial output file is written. Instances are
///     immutable and safe to share between threads.
/// </remarks>
public sealed class JobResult
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="JobResult"/> class.
    /// </summary>
    /// <param name="job">The job that ran. Must not be null.</param>
    /// <param name="markdown">The generated Markdown, or null when the job failed.</param>
    /// <param name="outputWritten">True when the Markdown was written to the job's output file.</param>
    /// <param name="errors">The errors of the job; empty when it succeeded. Must not be null.</param>
    /// <param name="reducedGuarantees">True when the job's file access ran with reduced guarantees.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="job"/> or <paramref name="errors"/> is null.</exception>
    internal JobResult(
        TableJob job, string? markdown, bool outputWritten, IReadOnlyList<GenerationError> errors, bool reducedGuarantees)
    {
        ArgumentNullException.ThrowIfNull(job);
        ArgumentNullException.ThrowIfNull(errors);
        Job = job;
        Markdown = markdown;
        OutputWritten = outputWritten;
        Errors = [.. errors];
        ReducedGuarantees = reducedGuarantees;
    }

    /// <summary>Gets the job that ran.</summary>
    public TableJob Job { get; }

    /// <summary>
    ///     Gets the generated Markdown text, or null when the job failed. It is set whether or not the job has an
    ///     output file, so a caller can use the text directly; when <see cref="TableJob.OutputFile"/> is null this is
    ///     the only place the Markdown goes.
    /// </summary>
    public string? Markdown { get; }

    /// <summary>
    ///     Gets a value indicating whether the Markdown was written to <see cref="TableJob.OutputFile"/> (missing parent
    ///     folders are created first). False for a job without an output file and for a failed job.
    /// </summary>
    public bool OutputWritten { get; }

    /// <summary>
    ///     Gets the errors that stopped the job, in the order they were found; empty when the job succeeded. Usually
    ///     one error, but a <see cref="GenerationErrorKind.Conflict"/> failure reports every conflict.
    /// </summary>
    public IReadOnlyList<GenerationError> Errors { get; }

    /// <summary>Gets a value indicating whether the job succeeded (it has no errors).</summary>
    public bool Succeeded => Errors.Count == 0;

    /// <summary>
    ///     Gets a value indicating whether the job's file access ran with reduced guarantees.
    /// </summary>
    /// <remarks>
    ///     <para>
    ///         True when the scope that judged the job's paths had no race safety (FileScope's
    ///         <see cref="DemaConsulting.FileScope.Scope.HasRaceSafety"/>), or when a judged read, folder listing or
    ///         write met a file system that is not known to be local (a container's overlay file system, a WSL
    ///         <c>/mnt</c> drive, a network or virtual file system) and FileScope marked it
    ///         <see cref="DemaConsulting.FileScope.PathDecision.ReducedGuarantees"/>. This is only possible when the
    ///         caller passed <see cref="DemaConsulting.FileScope.ScopeOptions.AcceptReducedGuarantees"/> with
    ///         <see cref="DemaConsulting.FileScope.LinkMode.Within"/> or
    ///         <see cref="DemaConsulting.FileScope.LinkMode.Block"/>; without that opt-in such a file system is refused
    ///         instead. It is always false in the <see cref="DemaConsulting.FileScope.LinkMode.Follow"/> mode and for
    ///         paths the job does not judge, and it is also set on a failed job.
    ///     </para>
    ///     <para>
    ///         Reduced guarantees mean that a link or hard link changed there by another computer or program while the
    ///         job ran may go unnoticed. A caller that accepts them shows a warning when this is true (the
    ///         <c>dictionarymark</c> tool prints one per job). Another mounted file system inside an allowed folder is
    ///         refused even with the opt-in; add the mounted folder itself to
    ///         <see cref="DemaConsulting.FileScope.ScopeOptions.Roots"/>.
    ///     </para>
    /// </remarks>
    public bool ReducedGuarantees { get; }
}
