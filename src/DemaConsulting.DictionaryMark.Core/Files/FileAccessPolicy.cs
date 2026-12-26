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

namespace DemaConsulting.DictionaryMark.Files;

/// <summary>
///     Decides which local files the judged paths of table jobs may read and write: the single hook through which a
///     host confines what an untrusted configuration file can reach.
/// </summary>
/// <remarks>
///     <para>
///         <b>Why it exists.</b> A configuration file names the dictionary files its tables read and the Markdown files
///         they write, and the right answer to "may this file be used" depends on the host: a desktop tool reads
///         anything its user can, a build server confines configurations to the repository, a service may refuse
///         links entirely. A policy expresses that answer once; pass it to
///         <see cref="Dictionary.DictionaryGenerator.Generate"/>, which applies it to every judged path (see
///         <see cref="Configuration.TableJob.IsJudged"/>). Paths your own code chose (a job made with
///         <see cref="Configuration.TableJob.ForInputs"/>) are never judged.
///     </para>
///     <para>
///         <b>How it is applied.</b> An input is judged <b>after</b> the file was opened and before any byte is read,
///         with the real path of the open handle, so a link swapped in between a check and the open cannot slip
///         through; a path clearly outside the allowed area is refused before it is even opened, so its existence is
///         never revealed. An output path is judged before any folder or file is created. A denial fails only its job,
///         with <see cref="Dictionary.GenerationErrorKind.FileAccessDenied"/>.
///     </para>
///     <para>
///         <b>Built-in policies.</b> The set of policies is closed: use the members of this class. <see cref="AllowAll"/>
///         (named <c>any</c>) reads and writes every regular local file. <see cref="UnderRoots(string[])"/> (named
///         <c>roots</c>) requires both the path as written and the real path to lie inside one of the given folders,
///         so a link is followed only when it stays inside them. <see cref="NoSymlinks"/> (named <c>no-symlinks</c>)
///         refuses a file whose real path differs from the path as written below the trusted folder the job starts
///         from. <see cref="Combine(FileAccessPolicy[])"/> requires every part to allow the file.
///     </para>
///     <para>
///         <b>Always refused.</b> Whatever the policy, a judged path that is a network path (UNC and <c>//host</c>), a
///         device path (on Windows also a reserved device name such as <c>NUL</c>), an alternate data stream or a path
///         with control characters is refused, as is anything that is not a regular file, a file larger than 16 MiB,
///         and, on Windows, a link from a local path to a network share. These refusals keep a configuration file from
///         reaching devices and the network. A policy other than <see cref="AllowAll"/> is never applied without the
///         real path of the file: where the platform cannot tell it, the file is refused (fail closed).
///     </para>
///     <para>
///         <b>Thread safety.</b> Every policy is immutable and safe to share between threads and jobs; one policy is
///         normally created per run.
///     </para>
/// </remarks>
public abstract partial class FileAccessPolicy
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="FileAccessPolicy"/> class. Not accessible outside this
    ///     library, so that the set of policies stays closed: only the built-in policies of this library exist.
    /// </summary>
    private protected FileAccessPolicy()
    {
    }

    /// <summary>
    ///     Gets the policy that allows every regular local file (named <c>any</c>): <c>..</c>, absolute paths and
    ///     symbolic links are followed. It never needs the real path of a file. The never-list refusals described on
    ///     <see cref="FileAccessPolicy"/> still apply.
    /// </summary>
    public static FileAccessPolicy AllowAll { get; } = new AllowAllPolicy();

    /// <summary>
    ///     Gets the policy that refuses a file reached through a symbolic link or junction (named <c>no-symlinks</c>).
    /// </summary>
    /// <remarks>
    ///     The folder a reference starts from is the deepest folder shared by the path as written and the trusted
    ///     folder of the job (<see cref="Configuration.TableJob.ConfigDirectory"/>, normally the folder of the
    ///     configuration file); it and every folder above it are trusted (the host chose them). Below it, the real
    ///     path of the opened file must equal the path as written, so a link anywhere below that folder - a directory
    ///     or the file itself - is denied, whatever its target. Both are brought to the letter case stored on disk and
    ///     then compared exactly, so a path written in another letter case on a case-insensitive folder still matches.
    ///     A hard link cannot be told apart from the file itself and is not denied. The real location of the starting
    ///     folder is captured before the file is opened, so a starting folder renamed and replaced by a link in
    ///     between is denied. Compose it with <see cref="UnderRoots(string[])"/> through <see cref="Combine"/>.
    /// </remarks>
    public static FileAccessPolicy NoSymlinks { get; } = new NoSymlinksPolicy();

    /// <summary>
    ///     Gets the name of the policy, used in denial messages: <c>any</c>, <c>roots</c>, <c>no-symlinks</c>, or the
    ///     names of combined policies joined with <c>+</c> (for example <c>roots+no-symlinks</c>).
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    ///     Gets a value indicating whether the policy needs the real path of a file. Only <see cref="AllowAll"/> (alone
    ///     or combined only with itself) does not; every other policy fails closed where the real path is unavailable.
    /// </summary>
    internal virtual bool RequiresRealPath => true;

    /// <summary>
    ///     Creates the policy that allows a file only when both the path as written and its real path lie inside one of
    ///     the given folders (named <c>roots</c>).
    /// </summary>
    /// <remarks>
    ///     A root is a folder chosen by the host; it and everything above it are trusted, so a root that is itself a
    ///     link is fine. A file reached through a link is allowed when the link stays inside a root. The path as written
    ///     is checked before the file is opened, so a file outside every root is never opened (no existence oracle and
    ///     no device outside the roots is touched); the real path is checked after the open. The path as written is
    ///     compared case-insensitively on Windows and macOS, which only pre-filters; the real path decides, compared
    ///     exactly after it and each root are brought to the letter case stored on disk. Relative roots are made full
    ///     against the current directory now, and the real location of each root is captured <b>now</b>, when the
    ///     policy is created, and never looked up again, so a root renamed and replaced by a link later cannot widen
    ///     the policy. Create the root folders before the policy: a root that does not exist yet (or whose real
    ///     location cannot be determined) allows no file, even once it exists (fail closed).
    ///     Side effects: reads the file system (the real location of each root); writes nothing.
    /// </remarks>
    /// <param name="roots">The folders; at least one, none null, empty or invalid.</param>
    /// <returns>The policy.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="roots"/> or one of its entries is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when there is no root, or a root is empty, white space, not a valid path, or (on Windows) in a device
    ///     namespace.
    /// </exception>
    public static FileAccessPolicy UnderRoots(params string[] roots) => UnderRoots((IEnumerable<string>)roots);

    /// <summary>
    ///     Creates the policy that allows a file only when both the path as written and its real path lie inside one of
    ///     the given folders (named <c>roots</c>). See <see cref="UnderRoots(string[])"/>.
    /// </summary>
    /// <param name="roots">The folders; at least one, none null, empty or invalid. The sequence is copied.</param>
    /// <returns>The policy.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="roots"/> or one of its entries is null.</exception>
    /// <exception cref="ArgumentException">
    ///     Thrown when there is no root, or a root is empty, white space, not a valid path, or (on Windows) in a device
    ///     namespace.
    /// </exception>
    public static FileAccessPolicy UnderRoots(IEnumerable<string> roots) => new UnderRootsPolicy(roots);

    /// <summary>
    ///     Creates the policy that allows a file only when every given policy allows it.
    /// </summary>
    /// <remarks>
    ///     The policies are asked in order and the first denial wins, so put the cheapest or most specific first.
    ///     Nested combinations are flattened. A single policy is returned as it is. The name is the names of the parts
    ///     joined with <c>+</c>, for example <c>roots+no-symlinks</c>. Pure; thread-safe.
    /// </remarks>
    /// <param name="policies">The policies; at least one, none null.</param>
    /// <returns>The combined policy.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="policies"/> or one of its entries is null.</exception>
    /// <exception cref="ArgumentException">Thrown when <paramref name="policies"/> is empty.</exception>
    public static FileAccessPolicy Combine(params FileAccessPolicy[] policies)
    {
        ArgumentNullException.ThrowIfNull(policies);
        if (policies.Length == 0)
        {
            throw new ArgumentException("At least one policy is required.", nameof(policies));
        }

        // Nested combinations are flattened, so the name and the order of evaluation read as one list
        var parts = new List<FileAccessPolicy>();
        foreach (var policy in policies)
        {
            if (policy is null)
            {
                throw new ArgumentNullException(nameof(policies), "A policy must not be null.");
            }

            if (policy is CombinedPolicy combined)
            {
                parts.AddRange(combined.Parts);
            }
            else
            {
                parts.Add(policy);
            }
        }

        return parts.Count == 1 ? parts[0] : new CombinedPolicy(parts);
    }

    /// <summary>
    ///     Decides whether an opened file may be read.
    /// </summary>
    /// <remarks>
    ///     Called by <see cref="FileReferenceResolver"/> after the open and before any byte is read. A policy that throws
    ///     an exception other than <see cref="OperationCanceledException"/>, or returns a <see langword="null"/>
    ///     decision, is treated as a denial (fail closed).
    /// </remarks>
    /// <param name="request">The facts of the opened file. Never null when called by <see cref="FileReferenceResolver"/>.</param>
    /// <returns>The decision; must not be null.</returns>
    internal abstract FileAccessDecision Check(FileAccessRequest request);

    /// <summary>
    ///     Decides, before a file is opened, whether the path as written can be denied already: a lexical check that
    ///     keeps a file outside the allowed area from being opened at all.
    /// </summary>
    /// <param name="requestedPath">The full path as written.</param>
    /// <returns>A denial, or <see langword="null"/> when the open may go ahead (the real check follows the open).</returns>
    internal virtual FileAccessDecision? PreCheck(string requestedPath) => null;

    /// <summary>
    ///     Names the trusted folders whose real location the policy compares against after the open, so the resolver can
    ///     capture them <b>before</b> the open (<see cref="FileAccessRequest.Snapshot"/>) and the policy never resolves a
    ///     folder by name after it.
    /// </summary>
    /// <param name="requestedPath">The full path as written.</param>
    /// <param name="baseDirectory">The trusted directory the lookup started from.</param>
    /// <returns>The folders, as written; none by default.</returns>
    internal virtual IEnumerable<string> AnchorsOf(string requestedPath, string baseDirectory) => [];

    /// <summary>
    ///     Returns the name of the policy.
    /// </summary>
    /// <returns>The value of <see cref="Name"/>, for example <c>roots+no-symlinks</c>.</returns>
    public override string ToString() => Name;
}
