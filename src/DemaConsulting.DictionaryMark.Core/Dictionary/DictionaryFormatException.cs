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
///     The exception thrown by <see cref="YamlDictionaryLoader"/> when a dictionary file is not valid: malformed YAML
///     syntax, or a structure or entry that breaks the dictionary rules.
/// </summary>
/// <remarks>
///     <para>
///         The loader reports every content problem with this one type, so a caller catches a single exception to
///         tell "the file is wrong" from "the file cannot be read" (<see cref="IOException"/>,
///         <see cref="UnauthorizedAccessException"/>). <see cref="Exception.Message"/> is a complete English sentence
///         that names the file by its full path and, for an entry problem, the term (for example
///         <c>Term 'API' in '/repo/terms.yaml' is invalid: 'definition' is required and must be a non-empty string.</c>);
///         it is suitable to show to the user as is. For a YAML syntax error the message names the file, the line and
///         the column, followed by the parser's message (for example <c>File '/repo/terms.yaml' is not valid YAML at
///         line 2, column 1: While parsing a flow sequence, did not find expected ',' or ']'.</c>), and
///         <see cref="Exception.InnerException"/> holds the parser's exception. <see cref="FilePath"/> is set by every
///         loader overload; the overloads that take the bytes use the full path of the path the caller passes with them.
///     </para>
///     <para>
///         <see cref="DictionaryGenerator"/> never lets this exception escape: it reports the problem as a
///         <see cref="GenerationErrorKind.InvalidDictionary"/> error of the job. Instances are immutable after
///         construction and safe to share between threads.
///     </para>
/// </remarks>
public sealed class DictionaryFormatException : FormatException
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryFormatException"/> class with a default message.
    /// </summary>
    public DictionaryFormatException()
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryFormatException"/> class with a message.
    /// </summary>
    /// <param name="message">The message that describes the problem, or null for a default message.</param>
    public DictionaryFormatException(string? message)
        : base(message)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryFormatException"/> class with a message and the
    ///     exception that caused it.
    /// </summary>
    /// <param name="message">The message that describes the problem, or null for a default message.</param>
    /// <param name="innerException">The exception that caused this one, or null.</param>
    public DictionaryFormatException(string? message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="DictionaryFormatException"/> class for a problem in a known
    ///     file.
    /// </summary>
    /// <param name="message">The message that describes the problem and names the file.</param>
    /// <param name="filePath">The full path of the dictionary file, or null when it is unknown.</param>
    /// <param name="innerException">The exception that caused this one (for example a YAML parser error), or null.</param>
    public DictionaryFormatException(string? message, string? filePath, Exception? innerException = null)
        : base(message, innerException)
    {
        FilePath = filePath;
    }

    /// <summary>
    ///     Gets the full path of the dictionary file that is not valid, or null when it is unknown. Exception
    ///     messages already include it; use it to locate the file programmatically.
    /// </summary>
    public string? FilePath { get; }
}
