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

namespace DemaConsulting.DictionaryMark.Utilities;

/// <summary>
///     The failure of <see cref="GlobMatcher.Resolve(IEnumerable{string}, string)"/> for an input that does not exist.
/// </summary>
/// <remarks>
///     A subclass of <see cref="InvalidOperationException"/>, which the matcher has always thrown, so that the
///     generator can tell a missing input (a pattern that matched no file, a missing directory, a missing file) from the
///     other failures of the same type (an undefined variable) without reading the message.
/// </remarks>
internal sealed class InputNotFoundException : InvalidOperationException
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="InputNotFoundException"/> class.
    /// </summary>
    /// <param name="message">The message, which names the pattern or full path.</param>
    /// <param name="path">The full path of the missing file, or null when the failure names a pattern or a directory.</param>
    public InputNotFoundException(string message, string? path = null)
        : base(message) => Path = path;

    /// <summary>Gets the full path of the missing file, or null when the failure names a pattern or a directory.</summary>
    public string? Path { get; }
}
