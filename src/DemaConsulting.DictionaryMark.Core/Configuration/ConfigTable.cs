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

namespace DemaConsulting.DictionaryMark.Configuration;

/// <summary>
///     One table job as written in a configuration file's <c>tables</c> sequence.
/// </summary>
/// <remarks>
///     <para>
///         A <see cref="ConfigFile"/> exposes its tables in file order through <see cref="ConfigFile.Tables"/>. The
///         input and output strings are kept exactly as written (not expanded, not rooted, not checked for existence),
///         because they are resolved only when the job runs, so a problem in one job never stops the others.
///         <see cref="TableJob.FromConfigFile"/> turns every table into a runnable <see cref="TableJob"/>.
///     </para>
///     <para>Instances are immutable and therefore thread-safe.</para>
/// </remarks>
/// <param name="Index">The 1-based position of the table in the <c>tables</c> sequence.</param>
/// <param name="Inputs">
///     The input file paths or glob patterns as written; at least one, each non-empty. They may contain <c>${NAME}</c>
///     environment-variable references unless the file was loaded with environment variables disallowed.
/// </param>
/// <param name="Output">The output file path as written; non-empty.</param>
/// <param name="Settings">The formatting keys given in the table; members that were not given are null.</param>
public sealed record ConfigTable(int Index, IReadOnlyList<string> Inputs, string Output, FormattingSettings Settings);
