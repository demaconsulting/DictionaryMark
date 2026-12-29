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
///     The failure of <see cref="YamlDictionaryLoader"/> for an entry that is not valid, which names its term.
/// </summary>
/// <remarks>
///     Derives from <see cref="InvalidOperationException"/>, which the loader has always thrown for an invalid entry,
///     so an existing handler keeps working; a caller that wants the term reads <see cref="Term"/> instead of parsing
///     the message, and <c>DictionaryGenerator</c> copies it to <see cref="GenerationProblem.Term"/>. A failure that
///     concerns no single term (a root that is not a mapping, a key that is not a scalar, an empty term) is a plain
///     <see cref="InvalidOperationException"/>. Instances are immutable.
/// </remarks>
public sealed class InvalidEntryException : InvalidOperationException
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="InvalidEntryException"/> class.
    /// </summary>
    /// <param name="term">The term of the entry that is not valid.</param>
    /// <param name="message">The message, which names the term and the file.</param>
    public InvalidEntryException(string term, string message)
        : base(message) => Term = term;

    /// <summary>Gets the term of the entry that is not valid, as the loader normalized it.</summary>
    public string Term { get; }
}
