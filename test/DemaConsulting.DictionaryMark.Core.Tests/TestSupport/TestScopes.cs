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

using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Core.Tests.TestSupport;

/// <summary>
///     The FileScope scope options the library's tests pass to the generator: the trusted follow mode, and the two
///     contained modes over given roots.
/// </summary>
/// <remarks>
///     The base folder is the current directory, as the dotnet tool passes it; the roots are full paths, so the base
///     folder does not matter for them.
/// </remarks>
internal static class TestScopes
{
    /// <summary>
    ///     Gets the trusted options: <see cref="LinkMode.Follow"/>, no roots; only the never-list refusals apply.
    /// </summary>
    public static ScopeOptions Any => new() { BaseDirectory = Environment.CurrentDirectory };

    /// <summary>
    ///     Creates contained options in the <see cref="LinkMode.Within"/> mode: judged paths must lie under a root, and
    ///     a link may only lead to a root.
    /// </summary>
    /// <param name="roots">The allowed folders. Must not be empty.</param>
    /// <returns>The options.</returns>
    public static ScopeOptions Within(params string[] roots) =>
        new() { BaseDirectory = Environment.CurrentDirectory, LinkMode = LinkMode.Within, Roots = roots };

    /// <summary>
    ///     Creates contained options in the <see cref="LinkMode.Block"/> mode: judged paths must lie under a root, and
    ///     no link below a root is followed.
    /// </summary>
    /// <param name="roots">The allowed folders. Must not be empty.</param>
    /// <returns>The options.</returns>
    public static ScopeOptions Block(params string[] roots) =>
        new() { BaseDirectory = Environment.CurrentDirectory, LinkMode = LinkMode.Block, Roots = roots };
}
