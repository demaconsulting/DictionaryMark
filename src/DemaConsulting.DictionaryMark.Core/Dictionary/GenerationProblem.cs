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
///     One problem found by <see cref="DictionaryGenerator.Generate"/>: what kind it is, how serious, the text the tool
///     writes, and where it is.
/// </summary>
/// <remarks>
///     Lets an in-process host act on a failure without parsing text. The <see cref="Message"/> of every problem with
///     <see cref="ProblemSeverity.Error"/> is, character for character, one of the strings of
///     <see cref="JobResult.Errors"/> or <see cref="GenerationResult.Errors"/>, which are derived from the problems, so
///     the two can never differ. Every location (<see cref="Files"/>) is shown as the message shows it: a path that came
///     from a configuration file is as the author wrote it, never an absolute host path. Instances are immutable and
///     therefore thread-safe, and only the library creates them.
/// </remarks>
public sealed class GenerationProblem
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="GenerationProblem"/> class.
    /// </summary>
    /// <param name="code">One of the <see cref="GenerationProblemCodes"/>.</param>
    /// <param name="severity">The severity.</param>
    /// <param name="message">The text, without the <c>Error:</c> or <c>Warning:</c> prefix of the tool.</param>
    /// <param name="files">The files the problem concerns, as shown; null for none.</param>
    /// <param name="line">The one-based line, or null.</param>
    /// <param name="column">The one-based column, or null.</param>
    /// <param name="term">The term, or null.</param>
    internal GenerationProblem(
        string code,
        ProblemSeverity severity,
        string message,
        IReadOnlyList<string>? files = null,
        int? line = null,
        int? column = null,
        string? term = null)
    {
        Code = code;
        Severity = severity;
        Message = message;
        // Keep a read-only copy so the problem stays immutable
        Files = Array.AsReadOnly([.. files ?? []]);
        Line = line;
        Column = column;
        Term = term;
    }

    /// <summary>Gets the stable code of the kind of problem; one of the <see cref="GenerationProblemCodes"/>.</summary>
    public string Code { get; }

    /// <summary>Gets how serious the problem is.</summary>
    public ProblemSeverity Severity { get; }

    /// <summary>
    ///     Gets the text of the problem, without the <c>Error:</c> or <c>Warning:</c> prefix that the
    ///     <c>dictionarymark</c> tool adds. The message of a configuration-file job starts with its
    ///     <see cref="TableJob.Label"/>. Its wording is not stable; branch on <see cref="Code"/>.
    /// </summary>
    public string Message { get; }

    /// <summary>
    ///     Gets every file the problem concerns, as shown in <see cref="Message"/>; empty when it concerns no file. A
    ///     conflict lists both files that define the term.
    /// </summary>
    public IReadOnlyList<string> Files { get; }

    /// <summary>Gets the first of <see cref="Files"/>, or null when the problem concerns no file.</summary>
    public string? File => Files.Count > 0 ? Files[0] : null;

    /// <summary>
    ///     Gets the one-based line in <see cref="File"/> where the problem is, or null when it has no position. Set for
    ///     <see cref="GenerationProblemCodes.InvalidYaml"/>.
    /// </summary>
    public int? Line { get; }

    /// <summary>
    ///     Gets the one-based column on <see cref="Line"/>, or null when the problem has no position. Set for
    ///     <see cref="GenerationProblemCodes.InvalidYaml"/>.
    /// </summary>
    public int? Column { get; }

    /// <summary>
    ///     Gets the term the problem concerns, or null when it concerns no single term. Set for
    ///     <see cref="GenerationProblemCodes.Conflict"/> and for <see cref="GenerationProblemCodes.InvalidContent"/>
    ///     when the invalid entry has a term.
    /// </summary>
    public string? Term { get; }

    /// <summary>
    ///     Gets a copy with another message and, optionally, other files.
    /// </summary>
    /// <remarks>
    ///     Used where a problem is made for text that is not yet safe to show: the generator replaces the full path of
    ///     a judged file and adds the job label, and the copy keeps the code, severity, position and term.
    /// </remarks>
    /// <param name="message">The new message.</param>
    /// <param name="files">The new files, or null to keep the files.</param>
    /// <returns>The copy.</returns>
    internal GenerationProblem With(string message, IReadOnlyList<string>? files = null) =>
        new(Code, Severity, message, files ?? Files, Line, Column, Term);
}
