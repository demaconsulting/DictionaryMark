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
///     Identifies what went wrong in a <see cref="GenerationError"/>.
/// </summary>
/// <remarks>
///     Branch on this value, never on the message text, to decide how to react to a failure (for example to treat a
///     <see cref="FileAccessDenied"/> refusal as a security finding). New values may be added in later versions, so
///     handle unknown values as a generic failure.
/// </remarks>
public enum GenerationErrorKind
{
    /// <summary>
    ///     Run-level: <see cref="DictionaryGenerator.Generate"/> was given no jobs. Message:
    ///     <c>No input files found matching the specified patterns.</c>
    /// </summary>
    NoJobs,

    /// <summary>The job's input patterns resolved to no files at all.</summary>
    NoInputs,

    /// <summary>
    ///     An input pattern is not usable: it refers to an undefined or empty environment variable, is malformed or
    ///     unsupported glob syntax, or (for a judged pattern) breaks a never-list rule such as naming a network share,
    ///     a device or a path with a colon.
    /// </summary>
    InvalidPattern,

    /// <summary>
    ///     An input does not exist: a glob pattern matched no files, or a literal input file was not found.
    /// </summary>
    InputNotFound,

    /// <summary>
    ///     The FileScope scope built from the caller's <c>ScopeOptions</c> denied a judged input or output (outside the
    ///     roots, a link, a hard link, a file system not known to be local, another mounted file system, a short 8.3
    ///     name, or a file that changed while it was checked), or the options could not be applied (for example a root
    ///     that does not exist). Nothing was read from or written to that path. The message starts with
    ///     <c>file-access-denied:</c> and ends with a hint on how to allow the file.
    /// </summary>
    FileAccessDenied,

    /// <summary>
    ///     An input could not be read: an I/O or permission error, a folder that could not be listed, a file larger
    ///     than the size limit, or something that is not a regular file.
    /// </summary>
    ReadFailed,

    /// <summary>
    ///     An input is not a valid dictionary file: malformed YAML, or a structure or entry that breaks the dictionary
    ///     rules (see <see cref="DictionaryFormatException"/>).
    /// </summary>
    InvalidDictionary,

    /// <summary>
    ///     Two inputs of the job define the same term differently (see <see cref="ConflictDetector"/>). One error is
    ///     reported per conflict.
    /// </summary>
    Conflict,

    /// <summary>
    ///     The output file could not be written: its path is invalid or refers to an undefined variable, breaks a
    ///     never-list rule, its folder could not be created, or the write failed.
    /// </summary>
    OutputFailed,

    /// <summary>
    ///     Run-level summary added after the job errors when any job came from a configuration table and at least one
    ///     job failed. Message: <c>{failed} of {total} table jobs failed.</c>
    /// </summary>
    JobsFailed
}
