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
using DemaConsulting.DictionaryMark.Core.Tests.TestSupport;
using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.FileScope;

namespace DemaConsulting.DictionaryMark.Core.Tests.Dictionary;

/// <summary>
///     Unit tests for <see cref="JobFileAccess"/>: the never list, the resolution of input patterns through FileScope,
///     the reading of inputs with the size limit and the scope's refusals, and the atomic writing of the output, each
///     observed through the errors it reports and the files on disk.
/// </summary>
public class JobFileAccessTests
{
    /// <summary>
    ///     Test that a judged pattern that breaks a never-list rule is refused with the rule's reason, in the follow mode
    ///     and in a contained mode, naming the pattern as written.
    /// </summary>
    /// <param name="pattern">The pattern as written.</param>
    /// <param name="reason">The reason of the broken rule.</param>
    [Theory]
    [InlineData("//dictionarymark-test.invalid/share/*.yaml", "network paths are not permitted")]
    [InlineData("glossary/a:b/*.yaml", "the path contains a colon")]
    [InlineData("terms\u0007.yaml", "the path contains a control character")]
    [InlineData("//./pipe/*.yaml", "device paths are not permitted")]
    public void JobFileAccess_CheckPatterns_NeverListPattern_RefusedWithReason(string pattern, string reason)
    {
        // Arrange: a judged job (it has an index) with the pattern
        using var tmpDir = new TestDirectory();
        var job = TableJob.Create(1, [pattern], "out.md", tmpDir.DirectoryPath, []);
        var errors = new List<(GenerationErrorKind Kind, string Text)>();

        // Act: the never list needs no scope, so it is the same in every link mode
        var passed = JobFileAccess.CheckPatterns(job, (kind, text) => errors.Add((kind, text)));

        // Assert
        Assert.False(passed);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.InvalidPattern, error.Kind);
        var shown = JobFileAccess.Printable(pattern);
        Assert.Equal($"Failed to resolve input pattern '{shown}': The path '{shown}' is not allowed: {reason}.", error.Text);
    }

    /// <summary>
    ///     Test that a pattern the job trusts (a job without an index) is not checked against the never list.
    /// </summary>
    [Fact]
    public void JobFileAccess_CheckPatterns_TrustedPattern_NotChecked()
    {
        // Arrange: a trusted job naming a network share
        using var tmpDir = new TestDirectory();
        var job = TableJob.ForInputs(["//dictionarymark-test.invalid/share/*.yaml"], tmpDir.DirectoryPath);
        var errors = new List<(GenerationErrorKind Kind, string Text)>();

        // Act
        var passed = JobFileAccess.CheckPatterns(job, (kind, text) => errors.Add((kind, text)));

        // Assert
        Assert.True(passed);
        Assert.Empty(errors);
    }

    /// <summary>
    ///     Test that <c>?</c> matches exactly one character and <c>[...]</c> one character of a set.
    /// </summary>
    [Fact]
    public void JobFileAccess_ResolveInputs_QuestionMarkAndCharacterClass_AreWildcards()
    {
        // Arrange: four files; two patterns that select two of them each
        using var tmpDir = new TestDirectory();
        foreach (var name in new[] { "a1.yaml", "a2.yaml", "b1.yaml", "a10.yaml" })
        {
            File.WriteAllText(tmpDir.GetFilePath(name), "Alpha: First\n");
        }

        // Act
        var question = Resolve(TableJob.Create(1, ["a?.yaml"], "out.md", tmpDir.DirectoryPath, []), TestScopes.Any);
        var set = Resolve(TableJob.Create(1, ["[ab]1.yaml"], "out.md", tmpDir.DirectoryPath, []), TestScopes.Any);

        // Assert: the files are shown relative to the base folder
        Assert.Equal(["a1.yaml", "a2.yaml"], question.Inputs!.Select(input => input.Shown));
        Assert.Equal(["a1.yaml", "b1.yaml"], set.Inputs!.Select(input => input.Shown));
    }

    /// <summary>
    ///     Test that a wildcard pattern matches names regardless of letter case, on every operating system.
    /// </summary>
    [Fact]
    public void JobFileAccess_ResolveInputs_WildcardPattern_IgnoresLetterCase()
    {
        // Arrange: a file whose name and extension are in upper case
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("TERMS.YAML"), "Alpha: First\n");

        // Act
        var (inputs, errors) = Resolve(TableJob.Create(1, ["terms.*"], "out.md", tmpDir.DirectoryPath, []), TestScopes.Any);

        // Assert
        Assert.Empty(errors);
        Assert.Equal(["TERMS.YAML"], inputs!.Select(input => input.Shown));
    }

    /// <summary>
    ///     Test that a leading <c>!</c> is an ordinary character of a pattern, not an exclusion.
    /// </summary>
    [Fact]
    public void JobFileAccess_ResolveInputs_LeadingExclamationMark_IsOrdinaryName()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath("!draft.yaml"), "Alpha: First\n");

        // Act
        var (inputs, errors) = Resolve(TableJob.Create(1, ["!draft*.yaml"], "out.md", tmpDir.DirectoryPath, []), TestScopes.Any);

        // Assert
        Assert.Empty(errors);
        Assert.Equal(Path.GetFullPath(tmpDir.GetFilePath("!draft.yaml")), Assert.Single(inputs!).FullPath);
    }

    /// <summary>
    ///     Test that a wildcard pattern that matches no file is an input-not-found error naming the pattern as written.
    /// </summary>
    [Fact]
    public void JobFileAccess_ResolveInputs_GlobWithoutMatch_ReportsInputNotFound()
    {
        // Arrange
        using var tmpDir = new TestDirectory();

        // Act
        var (inputs, errors) = Resolve(TableJob.Create(1, ["none*.yaml"], "out.md", tmpDir.DirectoryPath, []), TestScopes.Any);

        // Assert
        Assert.Null(inputs);
        Assert.Equal((GenerationErrorKind.InputNotFound, "Input pattern 'none*.yaml' matched no files."), Assert.Single(errors));
    }

    /// <summary>
    ///     Test that a pattern FileScope cannot parse (<c>**</c> that is not a whole segment) is an invalid-pattern error.
    /// </summary>
    [Fact]
    public void JobFileAccess_ResolveInputs_InvalidGlob_ReportsInvalidPattern()
    {
        // Arrange
        using var tmpDir = new TestDirectory();

        // Act
        var (inputs, errors) = Resolve(TableJob.Create(1, ["a**b.yaml"], "out.md", tmpDir.DirectoryPath, []), TestScopes.Any);

        // Assert
        Assert.Null(inputs);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.InvalidPattern, error.Kind);
        Assert.StartsWith("Invalid input pattern: ", error.Text);
    }

    /// <summary>
    ///     Test that a judged input of exactly the size limit is read.
    /// </summary>
    [Fact]
    public void JobFileAccess_Read_InputOfExactlyMaxSize_IsRead()
    {
        // Arrange: a YAML comment of exactly 16 MiB
        using var tmpDir = new TestDirectory();
        WriteComment(tmpDir.GetFilePath("big.yaml"), JobFileAccess.MaxInputBytes);
        var job = TableJob.Create(1, ["big.yaml"], "out.md", tmpDir.DirectoryPath, []);

        // Act
        var (content, errors) = ReadSingle(job, TestScopes.Within(tmpDir.DirectoryPath));

        // Assert
        Assert.Empty(errors);
        Assert.Equal(JobFileAccess.MaxInputBytes, content!.LongLength);
    }

    /// <summary>
    ///     Test that a judged input one byte larger than the size limit is refused with a read error naming the input as
    ///     written.
    /// </summary>
    [Fact]
    public void JobFileAccess_Read_InputOneByteOverMaxSize_ReportsReadFailed()
    {
        // Arrange: a YAML comment of 16 MiB + 1 bytes
        using var tmpDir = new TestDirectory();
        WriteComment(tmpDir.GetFilePath("big.yaml"), JobFileAccess.MaxInputBytes + 1);
        var job = TableJob.Create(1, ["big.yaml"], "out.md", tmpDir.DirectoryPath, []);

        // Act
        var (content, errors) = ReadSingle(job, TestScopes.Within(tmpDir.DirectoryPath));

        // Assert
        Assert.Null(content);
        Assert.Equal(
            (GenerationErrorKind.ReadFailed, "Failed to read file 'big.yaml': The file 'big.yaml' is larger than the allowed size."),
            Assert.Single(errors));
    }

    /// <summary>
    ///     Test that a judged input outside the roots of a contained scope is a file-access-denied error that names the
    ///     input as written and no host path.
    /// </summary>
    [Fact]
    public void JobFileAccess_Read_OutsideRoots_ReportsFileAccessDenied()
    {
        // Arrange: the input lies next to the only allowed folder
        using var tmpDir = new TestDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "terms.yaml")), "Alpha: First\n");
        var allowed = Path.GetFullPath(tmpDir.GetFilePath("config"));
        Directory.CreateDirectory(allowed);
        var job = TableJob.Create(1, ["../other/terms.yaml"], "out.md", allowed, []);

        // Act
        var (content, errors) = ReadSingle(job, TestScopes.Within(allowed));

        // Assert
        Assert.Null(content);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, error.Kind);
        Assert.Equal(
            "file-access-denied: The file '../other/terms.yaml' was denied by the file-access settings: it is outside the allowed "
            + "folders. Allow the file in the file-access settings, or reference a file they allow.",
            error.Text);
    }

    /// <summary>
    ///     Test that in the block link mode a judged input reached through a folder link is a file-access-denied error.
    /// </summary>
    [Fact]
    public void JobFileAccess_Read_ThroughLinkInBlockMode_ReportsFileAccessDenied()
    {
        // Arrange: alias is a folder link to real, both inside the allowed folder
        using var tmpDir = new TestDirectory();
        var root = Path.GetFullPath(tmpDir.DirectoryPath);
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("real", "terms.yaml")), "Alpha: First\n");
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(root, "alias"), Path.Combine(root, "real"));
        var job = TableJob.Create(1, ["alias/terms.yaml"], "out.md", root, []);

        // Act
        var (content, errors) = ReadSingle(job, TestScopes.Block(root));

        // Assert
        Assert.Null(content);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, error.Kind);
        Assert.Contains("it is reached through a symbolic link or junction", error.Text);
    }

    /// <summary>
    ///     Test that in a contained link mode a judged input with a second hard link is a file-access-denied error.
    /// </summary>
    [Fact]
    public void JobFileAccess_Read_HardLinkedInContainedMode_ReportsFileAccessDenied()
    {
        // Arrange: terms.yaml has a second hard link
        using var scratch = ScratchDirectory.Create("dictionarymark-");
        scratch.WriteText("terms.yaml", "Alpha: First\n");
        if (!scratch.TryCreateLink(LinkKind.HardLink, "alias.yaml", "terms.yaml", out _, out var reason))
        {
            Assert.Skip("Hard links cannot be created in this environment: " + reason);
        }

        var job = TableJob.Create(1, ["terms.yaml"], "out.md", scratch.Path, []);

        // Act
        var (content, errors) = ReadSingle(job, TestScopes.Within(scratch.Path));

        // Assert
        Assert.Null(content);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, error.Kind);
        Assert.Contains("it has more than one hard link", error.Text);
    }

    /// <summary>
    ///     Test that an input naming a folder is a read error saying it is not a regular file.
    /// </summary>
    [Fact]
    public void JobFileAccess_Read_Folder_ReportsNotRegularFile()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        Directory.CreateDirectory(tmpDir.GetFilePath("glossary"));
        var job = TableJob.Create(1, ["glossary"], "out.md", tmpDir.DirectoryPath, []);

        // Act
        var (content, errors) = ReadSingle(job, TestScopes.Any);

        // Assert
        Assert.Null(content);
        Assert.Equal(
            (GenerationErrorKind.ReadFailed, "Failed to read file 'glossary': The file 'glossary' is not a regular file."),
            Assert.Single(errors));
    }

    /// <summary>
    ///     Test that a literal input that does not exist is an input-not-found error naming it as written.
    /// </summary>
    [Fact]
    public void JobFileAccess_Read_MissingLiteral_ReportsInputNotFound()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var job = TableJob.Create(1, ["missing.yaml"], "out.md", tmpDir.DirectoryPath, []);

        // Act
        var (content, errors) = ReadSingle(job, TestScopes.Within(tmpDir.DirectoryPath));

        // Assert
        Assert.Null(content);
        Assert.Equal((GenerationErrorKind.InputNotFound, "Input file 'missing.yaml' was not found."), Assert.Single(errors));
    }

    /// <summary>
    ///     Test that scope options that cannot be applied (a root that does not exist) are a file-access-denied error
    ///     that names no folder.
    /// </summary>
    [Fact]
    public void JobFileAccess_Open_MissingRoot_ReportsFileAccessDenied()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var missing = Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "missing");
        var job = TableJob.Create(1, ["terms.yaml"], "out.md", tmpDir.DirectoryPath, []);
        var errors = new List<(GenerationErrorKind Kind, string Text)>();

        // Act
        using var access = JobFileAccess.Open(job, TestScopes.Within(missing), (kind, text) => errors.Add((kind, text)));

        // Assert
        Assert.Null(access);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, error.Kind);
        Assert.StartsWith("file-access-denied: The file-access settings cannot be applied: an allowed folder does not exist", error.Text);
        Assert.DoesNotContain(missing, error.Text);
    }

    /// <summary>
    ///     Test that a judged scope over a root on a file system that is not known to be local (Linux's <c>/proc</c>)
    ///     opens when the caller accepts reduced guarantees and reports them, while a local root reports none. Linux
    ///     only.
    /// </summary>
    [Fact]
    public void JobFileAccess_Open_RootNotLocalWithAcceptReducedGuarantees_ReportsReducedGuarantees()
    {
        if (!OperatingSystem.IsLinux() || !Directory.Exists("/proc/self"))
        {
            Assert.Skip("This scenario needs Linux and its /proc file system.");
        }

        // Arrange: the same judged job under a /proc root and under a local root, both accepting reduced guarantees
        using var tmpDir = new TestDirectory();
        var local = Path.GetFullPath(tmpDir.DirectoryPath);
        var job = TableJob.Create(1, ["terms.yaml"], "out.md", local, []);
        var errors = new List<(GenerationErrorKind Kind, string Text)>();

        // Act
        using var reduced = JobFileAccess.Open(
            job, TestScopes.Within("/proc") with { AcceptReducedGuarantees = true }, (kind, text) => errors.Add((kind, text)));
        using var full = JobFileAccess.Open(
            job, TestScopes.Within(local) with { AcceptReducedGuarantees = true }, (kind, text) => errors.Add((kind, text)));

        // Assert
        Assert.Empty(errors);
        Assert.NotNull(reduced);
        Assert.True(reduced.ReducedGuarantees);
        Assert.NotNull(full);
        Assert.False(full.ReducedGuarantees);
    }

    /// <summary>
    ///     Test that the output is written with its missing folders created.
    /// </summary>
    [Fact]
    public void JobFileAccess_Write_MissingFolders_CreatedAndWritten()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var job = TableJob.Create(1, ["terms.yaml"], "docs/out/terms.md", tmpDir.DirectoryPath, []);

        // Act
        var (written, errors) = Write(job, TestScopes.Within(tmpDir.DirectoryPath), "# Terms\n");

        // Assert
        Assert.True(written);
        Assert.Empty(errors);
        Assert.Equal("# Terms\n", File.ReadAllText(tmpDir.GetFilePath(Path.Combine("docs", "out", "terms.md"))));
    }

    /// <summary>
    ///     Test that an output path holding a second hard link of another file is replaced by a new file, so the other
    ///     file keeps its content: the write never goes through a link.
    /// </summary>
    [Fact]
    public void JobFileAccess_Write_HardLinkAtOutput_ReplacedNotWrittenThrough()
    {
        // Arrange: out.md is a second hard link of keep.md
        using var scratch = ScratchDirectory.Create("dictionarymark-");
        scratch.WriteText("keep.md", "kept\n");
        if (!scratch.TryCreateLink(LinkKind.HardLink, "out.md", "keep.md", out _, out var reason))
        {
            Assert.Skip("Hard links cannot be created in this environment: " + reason);
        }

        var job = TableJob.ForInputs(["terms.yaml"], scratch.Path, outputFile: "out.md");

        // Act
        var (written, errors) = Write(job, TestScopes.Any, "# Terms\n");

        // Assert: the output has the new text and the other name keeps the old one
        Assert.True(written);
        Assert.Empty(errors);
        Assert.Equal("# Terms\n", File.ReadAllText(scratch.PathOf("out.md")));
        Assert.Equal("kept\n", File.ReadAllText(scratch.PathOf("keep.md")));
    }

    /// <summary>
    ///     Test that an output path holding a symbolic link is replaced by a regular file, so the link's target keeps its
    ///     content. Skipped where symbolic links to files cannot be created.
    /// </summary>
    [Fact]
    public void JobFileAccess_Write_SymbolicLinkAtOutput_ReplacedNotWrittenThrough()
    {
        // Arrange: out.md is a symbolic link to target.md
        using var tmpDir = new TestDirectory();
        var target = Path.GetFullPath(tmpDir.GetFilePath("target.md"));
        File.WriteAllText(target, "kept\n");
        var link = Path.GetFullPath(tmpDir.GetFilePath("out.md"));
        FileTestSupport.CreateFileLinkOrSkip(link, target);
        var job = TableJob.ForInputs(["terms.yaml"], tmpDir.DirectoryPath, outputFile: "out.md");

        // Act
        var (written, errors) = Write(job, TestScopes.Any, "# Terms\n");

        // Assert: out.md is now a regular file with the new text; the target is unchanged
        Assert.True(written);
        Assert.Empty(errors);
        Assert.Null(new FileInfo(link).LinkTarget);
        Assert.Equal("# Terms\n", File.ReadAllText(link));
        Assert.Equal("kept\n", File.ReadAllText(target));
    }

    /// <summary>
    ///     Test that a judged output that breaks a never-list rule is refused before anything is written.
    /// </summary>
    [Fact]
    public void JobFileAccess_Write_NeverListOutput_RefusedWithoutWriting()
    {
        // Arrange: an output with a colon, which on Windows would name an alternate data stream
        using var tmpDir = new TestDirectory();
        var job = TableJob.Create(1, ["terms.yaml"], "terms.md:stream", tmpDir.DirectoryPath, []);

        // Act
        var (written, errors) = Write(job, TestScopes.Any, "# Terms\n");

        // Assert
        Assert.False(written);
        Assert.Equal(
            (GenerationErrorKind.OutputFailed,
             "Failed to write output file 'terms.md:stream': The path 'terms.md:stream' is not allowed: the path contains a colon."),
            Assert.Single(errors));
        Assert.Empty(Directory.GetFileSystemEntries(tmpDir.DirectoryPath));
    }

    /// <summary>
    ///     Test that a judged output outside the roots of a contained scope is a file-access-denied error and nothing is
    ///     created.
    /// </summary>
    [Fact]
    public void JobFileAccess_Write_OutsideRoots_ReportsFileAccessDeniedAndCreatesNothing()
    {
        // Arrange
        using var tmpDir = new TestDirectory();
        var allowed = Path.GetFullPath(tmpDir.GetFilePath("config"));
        Directory.CreateDirectory(allowed);
        var job = TableJob.Create(1, ["terms.yaml"], "../out/terms.md", allowed, []);

        // Act
        var (written, errors) = Write(job, TestScopes.Within(allowed), "# Terms\n");

        // Assert
        Assert.False(written);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, error.Kind);
        Assert.StartsWith("file-access-denied: The file '../out/terms.md' was denied by the file-access settings: it is outside", error.Text);
        Assert.False(Directory.Exists(tmpDir.GetFilePath("out")));
    }

    /// <summary>
    ///     Test that an empty or white-space path text breaks the first never-list rule.
    /// </summary>
    /// <param name="text">The path text.</param>
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void JobFileAccess_NeverListReason_EmptyPath_IsRefused(string text)
    {
        // Act
        var reason = JobFileAccess.NeverListReason(text);

        // Assert
        Assert.Equal("the path is empty", reason);
    }

    /// <summary>
    ///     Test that on Windows a judged pattern with a reserved device name in any segment is refused before any
    ///     folder is listed. Windows only.
    /// </summary>
    /// <param name="pattern">The pattern as written.</param>
    [Theory]
    [InlineData("NUL")]
    [InlineData("glossary/con.yaml")]
    [InlineData("COM1/*.yaml")]
    public void JobFileAccess_CheckPatterns_ReservedDeviceNameOnWindows_Refused(string pattern)
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Skip(FileTestSupport.WindowsOnly);
        }

        // Arrange
        using var tmpDir = new TestDirectory();
        var job = TableJob.Create(1, [pattern], "out.md", tmpDir.DirectoryPath, []);
        var errors = new List<(GenerationErrorKind Kind, string Text)>();

        // Act
        var passed = JobFileAccess.CheckPatterns(job, (kind, text) => errors.Add((kind, text)));

        // Assert
        Assert.False(passed);
        Assert.Equal(
            (GenerationErrorKind.InvalidPattern, $"Failed to resolve input pattern '{pattern}': The path '{pattern}' is not allowed: the path names a device."),
            Assert.Single(errors));
    }

    /// <summary>
    ///     Test that a glob whose walk meets a folder link the block mode refuses fails with a file-access-denied error
    ///     naming the link as written, instead of skipping it.
    /// </summary>
    [Fact]
    public void JobFileAccess_ResolveInputs_RefusedMatchInBlockMode_ReportsFileAccessDenied()
    {
        // Arrange: a match in the folder and a folder link beside it
        using var tmpDir = new TestDirectory();
        var root = Path.GetFullPath(tmpDir.DirectoryPath);
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("real", "terms.yaml")), "Alpha: First\n");
        FileTestSupport.CreateDirectoryLinkOrSkip(Path.Combine(root, "alias"), Path.Combine(root, "real"));
        var job = TableJob.Create(1, ["**/*.yaml"], "out.md", root, []);

        // Act
        var (inputs, errors) = Resolve(job, TestScopes.Block(root));

        // Assert
        Assert.Null(inputs);
        var error = Assert.Single(errors);
        Assert.Equal(GenerationErrorKind.FileAccessDenied, error.Kind);
        Assert.StartsWith(
            "file-access-denied: The path 'alias' was denied by the file-access settings: it is reached through a symbolic link or junction.",
            error.Text);
    }
    /// <summary>
    ///     Writes a YAML file holding one comment of the given length.
    /// </summary>
    /// <param name="path">The file to write.</param>
    /// <param name="length">The length of the file in bytes.</param>
    private static void WriteComment(string path, long length)
    {
        var bytes = new byte[length];
        Array.Fill(bytes, (byte)' ');
        bytes[0] = (byte)'#';
        File.WriteAllBytes(path, bytes);
    }

    /// <summary>
    ///     Opens the file access of a job and resolves its inputs.
    /// </summary>
    /// <param name="job">The job.</param>
    /// <param name="options">The scope options.</param>
    /// <returns>The resolved inputs, or null on failure, and the errors reported.</returns>
    private static (IReadOnlyList<JobFileAccess.Input>? Inputs, List<(GenerationErrorKind Kind, string Text)> Errors) Resolve(
        TableJob job, ScopeOptions options)
    {
        var errors = new List<(GenerationErrorKind Kind, string Text)>();
        using var access = JobFileAccess.Open(job, options, (kind, text) => errors.Add((kind, text)));
        Assert.NotNull(access);
        return (access.ResolveInputs(), errors);
    }

    /// <summary>
    ///     Opens the file access of a job with one input, resolves it and reads it.
    /// </summary>
    /// <param name="job">The job.</param>
    /// <param name="options">The scope options.</param>
    /// <returns>The content, or null on failure, and the errors reported.</returns>
    private static (byte[]? Content, List<(GenerationErrorKind Kind, string Text)> Errors) ReadSingle(TableJob job, ScopeOptions options)
    {
        var errors = new List<(GenerationErrorKind Kind, string Text)>();
        using var access = JobFileAccess.Open(job, options, (kind, text) => errors.Add((kind, text)));
        Assert.NotNull(access);
        var inputs = access.ResolveInputs();
        Assert.NotNull(inputs);
        return (access.Read(Assert.Single(inputs)), errors);
    }

    /// <summary>
    ///     Opens the file access of a job and writes its output.
    /// </summary>
    /// <param name="job">The job, which has an output file.</param>
    /// <param name="options">The scope options.</param>
    /// <param name="markdown">The text to write.</param>
    /// <returns>Whether the output was written, and the errors reported.</returns>
    private static (bool Written, List<(GenerationErrorKind Kind, string Text)> Errors) Write(
        TableJob job, ScopeOptions options, string markdown)
    {
        var errors = new List<(GenerationErrorKind Kind, string Text)>();
        using var access = JobFileAccess.Open(job, options, (kind, text) => errors.Add((kind, text)));
        Assert.NotNull(access);
        return (access.Write(markdown), errors);
    }
}
