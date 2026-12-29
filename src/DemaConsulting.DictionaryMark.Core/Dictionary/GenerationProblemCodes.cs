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
///     The stable codes of <see cref="GenerationProblem.Code"/>.
/// </summary>
/// <remarks>
///     The set is part of the API: a code never changes its meaning and is never reused, and a new kind of failure gets
///     a new code, so a host may branch on a code. The wording of a <see cref="GenerationProblem.Message"/> is not
///     stable. Every code is lower-case words joined by hyphens.
/// </remarks>
public static class GenerationProblemCodes
{
    /// <summary>
    ///     The run, or a job, has no input file: there are no jobs, or the patterns of a job resolved to no file. An
    ///     error.
    /// </summary>
    public const string NoInputFiles = "no-input-files";

    /// <summary>
    ///     An input does not exist: a pattern matched no file, a literal file or its directory is missing, or a file
    ///     disappeared before it was read. An error; <see cref="GenerationProblem.File"/> names the file when it is
    ///     known.
    /// </summary>
    public const string InputNotFound = "input-not-found";

    /// <summary>
    ///     An input pattern cannot be used: it is malformed, too long, names an undefined or empty environment variable,
    ///     is rejected by the glob library, or is refused by a path rule (a network or device path). An error.
    /// </summary>
    public const string InvalidInputPattern = "invalid-input-pattern";

    /// <summary>
    ///     The file-access policy refused an input or the output file, or could not be applied to it. An error;
    ///     <see cref="GenerationProblem.File"/> names the path as the author wrote it.
    /// </summary>
    public const string FileAccessDenied = "file-access-denied";

    /// <summary>
    ///     An input file or folder exists but could not be read: an I/O error, a refusal by the operating system, a
    ///     file that is not a regular file, a file over the size limit, or a folder that could not be listed to match
    ///     a pattern. An error.
    /// </summary>
    public const string ReadFailed = "read-failed";

    /// <summary>
    ///     An input file is not valid strict YAML 1.2 (Core schema): a syntax error, a second document, an unknown
    ///     anchor, a repeated key, a tag outside the Core schema, or a limit exceeded. An error;
    ///     <see cref="GenerationProblem.Line"/> and <see cref="GenerationProblem.Column"/> locate it.
    /// </summary>
    public const string InvalidYaml = "invalid-yaml";

    /// <summary>
    ///     An input file is valid YAML but not a valid dictionary: its root is not a mapping, or an entry has an
    ///     unsupported shape, key or value. An error; <see cref="GenerationProblem.Term"/> names the term when the
    ///     problem is in one entry (an unknown key, a missing definition, a repeated term); a root that is not a mapping
    ///     has none.
    /// </summary>
    public const string InvalidContent = "invalid-content";

    /// <summary>
    ///     Two input files define the same term differently. An error; <see cref="GenerationProblem.Files"/> lists both
    ///     files and <see cref="GenerationProblem.Term"/> names the term.
    /// </summary>
    public const string Conflict = "conflict";

    /// <summary>
    ///     The output path cannot be used: it is malformed, too long, or names an undefined or empty environment
    ///     variable. An error.
    /// </summary>
    public const string InvalidOutputPath = "invalid-output-path";

    /// <summary>
    ///     The output file could not be created or written. An error; <see cref="GenerationProblem.File"/> names the
    ///     output as the author wrote it.
    /// </summary>
    public const string WriteFailed = "write-failed";

    /// <summary>
    ///     Configuration-file table jobs failed (a problem of the run, after the problems of the jobs). An error.
    /// </summary>
    public const string TableJobsFailed = "table-jobs-failed";

    /// <summary>
    ///     Two inputs differing only in letter case are the same file on this file system, so it is read once. A
    ///     warning; <see cref="GenerationProblem.Files"/> lists the file that was kept and the other spelling. On a
    ///     case-sensitive file system such inputs are different files and are all read.
    /// </summary>
    public const string DuplicateInput = "duplicate-input";
}
