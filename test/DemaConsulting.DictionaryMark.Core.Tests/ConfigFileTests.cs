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

using DemaConsulting.DictionaryMark.Dictionary;
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Core.Tests;

/// <summary>
///     Unit tests for the ConfigFile class.
/// </summary>
[Collection("Sequential")]
public class ConfigFileTests
{
    /// <summary>Name of the environment variable used by these tests.</summary>
    private const string VariableName = "DICTIONARYMARK_CONFIG_TEST";

    /// <summary>A minimal valid table job, appended to configs that only test top-level keys.</summary>
    private const string MinimalTables = "tables:\n  - input: a.yaml\n    output: a.md\n";

    /// <summary>Writes a config file in a sub-directory of the temporary directory and returns its path.</summary>
    /// <param name="tmpDir">The temporary directory.</param>
    /// <param name="content">The YAML content.</param>
    /// <returns>The full path of the config file.</returns>
    private static string WriteConfig(TemporaryDirectory tmpDir, string content)
    {
        var path = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Test that every formatting key and the tables are parsed.</summary>
    [Fact]
    public void ConfigFile_Load_DefaultsAndTables_ParsesAllKeys()
    {
        // Arrange: a config using every top-level formatting key and one job overriding some
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir,
            "format: TABLE\nsection: Glossary\ndepth: 2\nsort: alpha\nterm-header: Word\ndef-header: Meaning\n" +
            "kind: deprecated\nuse-header: Prefer\nwhere-header: Seen in\ncolumn-widths: [20, 50, 30]\n" +
            "tables:\n  - input: a.yaml\n    output: out/a.md\n    format: bullets\n    kind: terms\n    column-widths: [1, 3]\n");

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: defaults, job and paths are all read
        Assert.Equal(path, config.FilePath);
        Assert.Equal(Path.GetDirectoryName(path), config.BaseDirectory);
        Assert.Null(config.RootDirectory);
        Assert.Equal(OutputFormat.Table, config.Defaults.Format);
        Assert.Equal("Glossary", config.Defaults.SectionHeading);
        Assert.Equal(2, config.Defaults.HeadingDepth);
        Assert.Equal(SortOrder.Alphabetical, config.Defaults.SortBy);
        Assert.Equal("Word", config.Defaults.TermHeader);
        Assert.Equal("Meaning", config.Defaults.DefinitionHeader);
        Assert.Equal(InputKind.Deprecated, config.Defaults.Kind);
        Assert.Equal("Prefer", config.Defaults.UseHeader);
        Assert.Equal("Seen in", config.Defaults.WhereHeader);
        Assert.Equal([20, 50, 30], config.Defaults.ColumnWidths!);
        var table = Assert.Single(config.Tables);
        Assert.Equal(1, table.Index);
        Assert.Equal(["a.yaml"], table.Inputs);
        Assert.Equal("out/a.md", table.Output);
        Assert.Equal(OutputFormat.Bullets, table.Settings.Format);
        Assert.Equal(InputKind.Terms, table.Settings.Kind);
        Assert.Equal([1, 3], table.Settings.ColumnWidths!);
    }

    /// <summary>Test that a string input gives a single pattern.</summary>
    [Fact]
    public void ConfigFile_Load_InputAsString_ReturnsSinglePattern()
    {
        // Arrange: a job with a string input
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: ../shared/*.yaml\n    output: a.md\n");

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: the input is a single pattern, kept as written
        Assert.Equal(["../shared/*.yaml"], config.Tables[0].Inputs);
    }

    /// <summary>Test that a sequence input gives every pattern.</summary>
    [Fact]
    public void ConfigFile_Load_InputAsSequence_ReturnsAllPatterns()
    {
        // Arrange: a job with a sequence input, and a second job
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir,
            "tables:\n  - input: [a.yaml, b/*.yaml]\n    output: a.md\n  - input: c.yaml\n    output: c.md\n");

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: both patterns are kept in order, and jobs are numbered from 1
        Assert.Equal(["a.yaml", "b/*.yaml"], config.Tables[0].Inputs);
        Assert.Equal(2, config.Tables[1].Index);
    }

    /// <summary>Test that the definition-header alias is accepted.</summary>
    [Fact]
    public void ConfigFile_Load_DefinitionHeaderAlias_IsAccepted()
    {
        // Arrange: the long alias of def-header
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "definition-header: Meaning\n");

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: the alias sets the definition header, and no tables are defined
        Assert.Equal("Meaning", config.Defaults.DefinitionHeader);
        Assert.Empty(config.Tables);
    }

    /// <summary>Test that giving both definition-header aliases is an error.</summary>
    [Fact]
    public void ConfigFile_Load_BothDefHeaderAliases_Throws()
    {
        // Arrange: both aliases in one mapping
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "def-header: A\ndefinition-header: B\n");

        // Act / Assert: the error names both keys
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("'def-header' and 'definition-header'", ex.Message);
    }

    /// <summary>Test that a missing file is an error naming the file.</summary>
    [Fact]
    public void ConfigFile_Load_MissingFile_ThrowsNamingFile()
    {
        // Arrange: a path that does not exist
        using var tmpDir = new TemporaryDirectory();
        var path = Path.Combine(tmpDir.DirectoryPath, "missing.yaml");

        // Act / Assert: the error names the file
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': file not found", ex.Message);
    }

    /// <summary>Test that invalid YAML is an error naming the file.</summary>
    [Fact]
    public void ConfigFile_Load_InvalidYaml_ThrowsNamingFile()
    {
        // Arrange: malformed YAML
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "format: [table\n");

        // Act / Assert: the error names the file and says the YAML is invalid
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': invalid YAML", ex.Message);
    }

    /// <summary>Test that a non-mapping root is an error.</summary>
    [Fact]
    public void ConfigFile_Load_NonMappingRoot_Throws()
    {
        // Arrange: a sequence at the root
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "- a\n- b\n");

        // Act / Assert: the error says the root must be a mapping
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("root must be a YAML mapping", ex.Message);
    }

    /// <summary>Test that an empty file is an error.</summary>
    [Fact]
    public void ConfigFile_Load_EmptyFile_Throws()
    {
        // Arrange: an empty file
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, string.Empty);

        // Act / Assert: the error says the file is empty
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': file is empty", ex.Message);
    }

    /// <summary>Test that tables that are not a sequence are an error.</summary>
    [Fact]
    public void ConfigFile_Load_TablesNotSequence_Throws()
    {
        // Arrange: tables as a mapping
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  input: a.yaml\n");

        // Act / Assert: the error names the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("key 'tables' must be a non-empty sequence", ex.Message);
    }

    /// <summary>Test that empty tables are an error.</summary>
    [Fact]
    public void ConfigFile_Load_TablesEmpty_Throws()
    {
        // Arrange: an empty tables sequence
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables: []\n");

        // Act / Assert: the error names the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("key 'tables' must be a non-empty sequence", ex.Message);
    }

    /// <summary>Test that a job that is not a mapping is an error naming the job.</summary>
    [Fact]
    public void ConfigFile_Load_JobNotMapping_ThrowsNamingJob()
    {
        // Arrange: a scalar job
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - a.yaml\n");

        // Act / Assert: the error names the file and the job
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': table job 1: must be a mapping", ex.Message);
    }

    /// <summary>Test that a job without input is an error naming the job.</summary>
    [Fact]
    public void ConfigFile_Load_JobMissingInput_ThrowsNamingJob()
    {
        // Arrange: the second job lacks input
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, MinimalTables + "  - output: b.md\n");

        // Act / Assert: the error names the job and the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': table job 2: missing required key 'input'", ex.Message);
    }

    /// <summary>Test that a job without output is an error naming the job.</summary>
    [Fact]
    public void ConfigFile_Load_JobMissingOutput_ThrowsNamingJob()
    {
        // Arrange: a job without output
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n");

        // Act / Assert: the error names the job and the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': table job 1: missing required key 'output'", ex.Message);
    }

    /// <summary>Test that keys reserved for jobs or the command line are rejected at the top level.</summary>
    /// <param name="key">The disallowed key.</param>
    [Theory]
    [InlineData("input")]
    [InlineData("output")]
    [InlineData("log")]
    [InlineData("results")]
    [InlineData("validate")]
    [InlineData("silent")]
    [InlineData("version")]
    [InlineData("help")]
    public void ConfigFile_Load_DisallowedTopLevelKey_ThrowsNamingKey(string key)
    {
        // Arrange: the disallowed key at the top level
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"{key}: x\n");

        // Act / Assert: the error names the file and the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': key '{key}'", ex.Message);
    }

    /// <summary>Test that an unknown top-level key is rejected.</summary>
    [Fact]
    public void ConfigFile_Load_UnknownTopLevelKey_ThrowsNamingKey()
    {
        // Arrange: a key that is not part of the schema
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "style: table\n");

        // Act / Assert: the error names the file and the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': unknown key 'style'", ex.Message);
    }

    /// <summary>Test that an unknown job key is rejected.</summary>
    [Fact]
    public void ConfigFile_Load_UnknownJobKey_ThrowsNamingKeyAndJob()
    {
        // Arrange: a job with an unknown key
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n    log: x.log\n");

        // Act / Assert: the error names the file, the job and the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': table job 1: unknown key 'log'", ex.Message);
    }

    /// <summary>Test that an invalid depth is rejected.</summary>
    /// <param name="value">The invalid depth value.</param>
    [Theory]
    [InlineData("0")]
    [InlineData("7")]
    [InlineData("x")]
    public void ConfigFile_Load_InvalidDepth_Throws(string value)
    {
        // Arrange: an out-of-range or non-integer depth
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"depth: {value}\n");

        // Act / Assert: the error names the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("key 'depth' must be an integer between 1 and 6", ex.Message);
    }

    /// <summary>Test that invalid choice values are rejected.</summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The invalid value.</param>
    [Theory]
    [InlineData("format", "list")]
    [InlineData("sort", "random")]
    [InlineData("kind", "approved")]
    public void ConfigFile_Load_InvalidFormatSortKind_Throws(string key, string value)
    {
        // Arrange: an unsupported choice
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"{key}: {value}\n");

        // Act / Assert: the error names the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains($"key '{key}' must be", ex.Message);
    }

    /// <summary>Test that column widths that are not a sequence are rejected.</summary>
    [Fact]
    public void ConfigFile_Load_ColumnWidthsNotSequence_Throws()
    {
        // Arrange: column widths written as a comma-separated string
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "column-widths: 25,75\n");

        // Act / Assert: the error names the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("key 'column-widths' must be a sequence of 2 or 3 positive integers", ex.Message);
    }

    /// <summary>Test that invalid column-width values or counts are rejected.</summary>
    /// <param name="value">The invalid sequence.</param>
    [Theory]
    [InlineData("[0, 1]")]
    [InlineData("[-1, 2]")]
    [InlineData("[1.5, 2]")]
    [InlineData("[a, b]")]
    [InlineData("[1]")]
    [InlineData("[1, 2, 3, 4]")]
    public void ConfigFile_Load_ColumnWidthsInvalidValues_Throws(string value)
    {
        // Arrange: an invalid column-widths sequence
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"column-widths: {value}\n");

        // Act / Assert: the error names the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("key 'column-widths'", ex.Message);
    }

    /// <summary>Test that the root key resolves relative to the config file's directory.</summary>
    [Fact]
    public void ConfigFile_Load_Root_ResolvedRelativeToConfigDirectory()
    {
        // Arrange: a root sub-directory next to the config file
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: docs\n");
        var docs = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(path)!, "docs")).FullName;

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: the root is the full path of the sub-directory
        Assert.Equal(docs, config.RootDirectory);
    }

    /// <summary>Test that '..' segments in the root key are normalized.</summary>
    [Fact]
    public void ConfigFile_Load_RootWithParentSegments_Normalized()
    {
        // Arrange: a config two levels below the intended root
        using var tmpDir = new TemporaryDirectory();
        var path = tmpDir.GetFilePath(Path.Combine("a", "b", "dictionarymark.yaml"));
        File.WriteAllText(path, "root: ../..\n");

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: the root is the normalized ancestor directory
        Assert.Equal(Path.GetFullPath(tmpDir.DirectoryPath).TrimEnd(Path.DirectorySeparatorChar), config.RootDirectory);
    }

    /// <summary>Test that ${VAR} references in the root key are expanded.</summary>
    [Fact]
    public void ConfigFile_Load_RootEnvironmentVariable_Expanded()
    {
        // Arrange: a variable naming the root directory
        using var tmpDir = new TemporaryDirectory();
        using var rootDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: ${" + VariableName + "}\n");
        Environment.SetEnvironmentVariable(VariableName, rootDir.DirectoryPath);
        try
        {
            // Act: load the config
            var config = ConfigFile.Load(path);

            // Assert: the variable's directory is the root
            Assert.Equal(Path.GetFullPath(rootDir.DirectoryPath), config.RootDirectory);
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>Test that an undefined variable in the root key is an error naming the file.</summary>
    [Fact]
    public void ConfigFile_Load_RootUndefinedVariable_ThrowsNamingFile()
    {
        // Arrange: a root referencing an undefined variable
        using var tmpDir = new TemporaryDirectory();
        Environment.SetEnvironmentVariable(VariableName, null);
        var path = WriteConfig(tmpDir, "root: ${" + VariableName + "}/docs\n");

        // Act / Assert: the error names the file and the variable
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': Environment variable '{VariableName}' referenced by root key", ex.Message);
    }

    /// <summary>
    ///     Test that when environment references are not allowed, a root reference is refused with an error that
    ///     names the file and the key and is identical whether the variable is defined or not, so the refusal never
    ///     reveals the variable's name, value or whether it is defined.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_EnvironmentReferencesNotAllowed_RootReference_ThrowsNamingFileAndKeyWithoutLeak()
    {
        // Arrange: one config that references the variable, loaded once with it defined and once without
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: ${" + VariableName + "}/docs\n");
        var secret = "DM_SECRET_" + Guid.NewGuid().ToString("N");

        // Act: load with the variable defined, then undefined
        Environment.SetEnvironmentVariable(VariableName, secret);
        string defined;
        try
        {
            defined = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path, allowEnvironmentVariables: false)).Message;
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }

        var undefined = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path, allowEnvironmentVariables: false)).Message;

        // Assert: the message names the file and key, leaks nothing, and does not depend on the definition
        Assert.StartsWith($"Config file '{path}': key 'root' must not contain environment variable references", defined);
        Assert.Equal(defined, undefined);
        Assert.DoesNotContain(secret, defined);
        Assert.DoesNotContain(VariableName, defined);
        Assert.DoesNotContain("is not defined", undefined);
    }

    /// <summary>
    ///     Test that when environment references are not allowed, a table input reference (as a string or in a
    ///     sequence) is refused with an error naming the file, the job and the key.
    /// </summary>
    [Theory]
    [InlineData("tables:\n  - input: a.yaml\n    output: a.md\n  - input: ${DICTIONARYMARK_CONFIG_TEST}/a.yaml\n    output: b.md\n")]
    [InlineData("tables:\n  - input: a.yaml\n    output: a.md\n  - input: [b.yaml, '${DICTIONARYMARK_CONFIG_TEST}/*.yaml']\n    output: b.md\n")]
    public void ConfigFile_Load_EnvironmentReferencesNotAllowed_InputReference_ThrowsNamingJobAndKey(string content)
    {
        // Arrange: the second table job references a variable in its input
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, content);

        // Act
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path, allowEnvironmentVariables: false));

        // Assert: the error names the file, job 2 and the input key, and not the variable
        Assert.StartsWith($"Config file '{path}': table job 2: key 'input' must not contain environment variable references", ex.Message);
        Assert.DoesNotContain(VariableName, ex.Message);
    }

    /// <summary>
    ///     Test that when environment references are not allowed, a table output reference is refused with an error
    ///     naming the file, the job and the key, even when the variable is undefined.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_EnvironmentReferencesNotAllowed_OutputReference_ThrowsNamingJobAndKey()
    {
        // Arrange: the second table job references an undefined variable in its output
        using var tmpDir = new TemporaryDirectory();
        Environment.SetEnvironmentVariable(VariableName, null);
        var path = WriteConfig(tmpDir,
            "tables:\n  - input: a.yaml\n    output: a.md\n  - input: b.yaml\n    output: ${" + VariableName + "}.md\n");

        // Act
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path, allowEnvironmentVariables: false));

        // Assert: refused (not reported as an undefined variable), naming the file, job and key
        Assert.StartsWith($"Config file '{path}': table job 2: key 'output' must not contain environment variable references", ex.Message);
        Assert.DoesNotContain(VariableName, ex.Message);
        Assert.DoesNotContain("is not defined", ex.Message);
    }

    /// <summary>
    ///     Test that when environment references are not allowed, a config that writes its paths literally still
    ///     loads, including text that merely looks like another variable syntax.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_EnvironmentReferencesNotAllowed_NoReferences_Loads()
    {
        // Arrange: literal paths, with $NAME and %NAME% text that is never expanded
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir,
            "root: docs\ntables:\n  - input: [a.yaml, '$NAME/b.yaml']\n    output: '%NAME%.md'\n");

        // Act
        var config = ConfigFile.Load(path, allowEnvironmentVariables: false);

        // Assert: loaded as written
        Assert.Single(config.Tables);
        Assert.Equal(["a.yaml", "$NAME/b.yaml"], config.Tables[0].Inputs);
        Assert.Equal("%NAME%.md", config.Tables[0].Output);
        Assert.EndsWith("docs", config.RootDirectory);
    }

    /// <summary>Test that when environment references are allowed explicitly, they are expanded in the root.</summary>
    [Fact]
    public void ConfigFile_Load_EnvironmentReferencesAllowed_RootReferenceExpanded()
    {
        // Arrange: a root that references a defined variable
        using var tmpDir = new TemporaryDirectory();
        using var rootDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: ${" + VariableName + "}\ntables:\n  - input: ${" + VariableName + "}/a.yaml\n    output: a.md\n");
        Environment.SetEnvironmentVariable(VariableName, rootDir.DirectoryPath);
        try
        {
            // Act
            var config = ConfigFile.Load(path, allowEnvironmentVariables: true);

            // Assert: the root is expanded and the job keeps its input as written
            Assert.Equal(Path.GetFullPath(rootDir.DirectoryPath), config.RootDirectory);
            Assert.Equal("${" + VariableName + "}/a.yaml", config.Tables[0].Inputs[0]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(VariableName, null);
        }
    }

    /// <summary>
    ///     Test that a root naming a folder that does not exist is accepted as text: the key is never probed, so its
    ///     full path is returned and the jobs that use it are judged when they run.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_RootMissingDirectory_ResolvedAsTextWithoutError()
    {
        // Arrange: a root that does not exist
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: missing\n");
        var full = Path.Combine(Path.GetDirectoryName(path)!, "missing");

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: the root is the full path of the missing folder, which was not created
        Assert.Equal(full, config.RootDirectory);
        Assert.False(Directory.Exists(full));
    }

    /// <summary>
    ///     Test that a root naming a network share is accepted as text without contacting the host: loading returns
    ///     at once and leaves the share to the file-access resolver when the jobs run.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_RootNetworkShare_ResolvedAsTextWithoutError()
    {
        // Arrange: a root naming a share on a host that cannot exist (the .invalid top-level domain)
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: //dictionarymark-test.invalid/share\n");

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: the root is the normalized text of the share; on Windows it is the UNC path. The root text keeps
        // the leading "//" that normalization collapses on Linux and macOS
        Assert.NotNull(config.RootDirectory);
        Assert.Equal("//dictionarymark-test.invalid/share", config.RootText);
        if (OperatingSystem.IsWindows())
        {
            Assert.Equal(@"\\dictionarymark-test.invalid\share", config.RootDirectory);
        }
    }

    /// <summary>Test that a root with a character invalid on every platform is an error naming the file.</summary>
    [Fact]
    public void ConfigFile_Load_RootInvalidCharacter_ThrowsNamingFile()
    {
        // Arrange: a root containing a null character (YAML "\0" escape in a double-quoted scalar)
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "root: \"bad\\0dir\"\n");

        // Act / Assert: the malformed path is reported with the file's context rather than escaping
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': Invalid root key 'bad\0dir': ", ex.Message);
    }

    /// <summary>Test that a config file path with an invalid character is an error naming the path.</summary>
    [Fact]
    public void ConfigFile_Load_PathInvalidCharacter_ThrowsNamingFile()
    {
        // Arrange: a config file path containing a null character, which is invalid on every platform
        const string path = "bad\0config.yaml";

        // Act / Assert: the malformed path is reported with the config-file context
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': invalid path: ", ex.Message);
    }

    /// <summary>Test that a root value that is not a non-empty string is rejected.</summary>
    /// <param name="value">The invalid root value.</param>
    [Theory]
    [InlineData("[a, b]")]
    [InlineData("{ a: b }")]
    [InlineData("\"\"")]
    public void ConfigFile_Load_RootInvalidValue_Throws(string value)
    {
        // Arrange: a sequence, mapping or empty root
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"root: {value}\n");

        // Act / Assert: the error names the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': key 'root' must be a non-empty string", ex.Message);
    }

    /// <summary>Test that the root key inside a job is rejected.</summary>
    [Fact]
    public void ConfigFile_Load_RootInTableJob_ThrowsNamingJob()
    {
        // Arrange: a job with a root key
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n    root: ..\n");

        // Act / Assert: the error names the file, the job and the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': table job 1: key 'root' is only allowed at the top level", ex.Message);
    }

    /// <summary>Test that the root directory is null when the key is absent.</summary>
    [Fact]
    public void ConfigFile_Load_NoRoot_RootDirectoryIsNull()
    {
        // Arrange: a config without a root key
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, MinimalTables);

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: no root directory
        Assert.Null(config.RootDirectory);
    }

    /// <summary>
    ///     Test that the tables of a loaded file, and the inputs of a table built from a caller's list, are read-only
    ///     copies that a caller cannot change.
    /// </summary>
    [Fact]
    public void ConfigFile_Tables_ReadOnlyCopies_CannotBeChanged()
    {
        // Arrange: a loaded config, and a table built from a list the caller still holds
        using var tmpDir = new TemporaryDirectory();
        var config = ConfigFile.Load(WriteConfig(tmpDir, MinimalTables));
        var inputs = new List<string> { "a.yaml" };
        var table = new ConfigFile.ConfigTable(1, inputs, "a.md", FormattingSettings.Empty);

        // Act: change the caller's list after the table was built
        inputs[0] = "changed.yaml";

        // Assert: the table kept its own copy, and no list can be cast back to a mutable list
        Assert.Equal(["a.yaml"], table.Inputs);
        Assert.True(((ICollection<string>)table.Inputs).IsReadOnly);
        Assert.True(((ICollection<ConfigFile.ConfigTable>)config.Tables).IsReadOnly);
        Assert.True(((ICollection<string>)Assert.Single(config.Tables).Inputs).IsReadOnly);
    }

    /// <summary>Test that a key repeated in the file or in a job is an invalid-YAML error naming the key.</summary>
    /// <param name="content">The YAML content.</param>
    /// <param name="key">The repeated key.</param>
    [Theory]
    [InlineData("format: table\nformat: bullets\n", "format")]
    [InlineData("tables:\n  - input: a\n    input: b\n    output: c\n", "input")]
    [InlineData("tables:\n  - input: a\n    \"input\": b\n    output: c\n", "input")]
    public void ConfigFile_Load_RepeatedKey_ThrowsInvalidYaml(string content, string key)
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, content);

        // Act / Assert: the repeated key is reported as invalid YAML, naming the file and the key
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': invalid YAML: Duplicate key {key}", ex.Message);
    }

    /// <summary>Test that an alias of an unknown anchor is an invalid-YAML error.</summary>
    [Fact]
    public void ConfigFile_Load_UnknownAnchor_ThrowsInvalidYaml()
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "term-header: *nope\n" + MinimalTables);

        // Act / Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': invalid YAML: The anchor 'nope' does not exists", ex.Message);
    }

    /// <summary>Test that aliases read as the node they name.</summary>
    [Fact]
    public void ConfigFile_Load_Aliases_ReadAsTheNamedNode()
    {
        // Arrange: a scalar alias and a whole table job named twice
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "term-header: &h Term\ndef-header: *h\ntables:\n  - &t\n    input: a.yaml\n    output: a.md\n  - *t\n");

        // Act
        var config = ConfigFile.Load(path);

        // Assert: both headers carry the anchored text, and both jobs are the same job
        Assert.Equal("Term", config.Defaults.TermHeader);
        Assert.Equal("Term", config.Defaults.DefinitionHeader);
        Assert.Equal(2, config.Tables.Count);
        Assert.Equal(config.Tables[0].Output, config.Tables[1].Output);
        Assert.Equal(config.Tables[0].Inputs, config.Tables[1].Inputs);
    }

    /// <summary>Test that a merge key is an ordinary key, not a merge.</summary>
    [Fact]
    public void ConfigFile_Load_MergeKey_IsNotExpanded()
    {
        // Arrange: a second job that merges the first, which is anchored, and is otherwise valid
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "tables:\n  - &job\n    input: a.yaml\n    output: a.md\n  - <<: *job\n    output: b.md\n");

        // Act / Assert: the merge key is an ordinary key, so it is an unknown job key rather than a merge
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': table job 2: unknown key '<<'", ex.Message);
    }

    /// <summary>Test that a second document is an invalid-YAML error, whatever it holds.</summary>
    /// <param name="second">The text after the first document.</param>
    /// <param name="line">The zero-based line where the second document starts.</param>
    [Theory]
    [InlineData("---\nother: x\n", 3)]
    [InlineData("...\n---\nother: x\n", 4)]
    [InlineData("---\n", 3)]
    [InlineData("---\na: [\n", 3)]
    public void ConfigFile_Load_SecondDocument_ThrowsInvalidYaml(string second, int line)
    {
        // Arrange: a valid first document followed by a second one
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, MinimalTables + second);

        // Act / Assert: the second document is refused where it starts
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': invalid YAML: Expected 'StreamEnd', got 'DocumentStart'", ex.Message);
        var reason = Assert.IsAssignableFrom<SharpYaml.YamlException>(ex.InnerException);
        var original = Assert.IsAssignableFrom<SharpYaml.YamlException>(reason.InnerException);
        Assert.Equal(line, original.Start.Line);
    }

    /// <summary>Test that document markers around the one document are accepted.</summary>
    [Fact]
    public void ConfigFile_Load_DocumentMarkers_AreOneDocument()
    {
        // Arrange: one document with an explicit start and end marker
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "---\n" + MinimalTables + "...\n");

        // Act / Assert: the document is read
        Assert.Single(ConfigFile.Load(path).Tables);
    }

    /// <summary>Test that a tag outside the Core schema is an invalid-YAML error that names the tag.</summary>
    /// <param name="content">The YAML content.</param>
    /// <param name="tag">The resolved tag that the message names.</param>
    [Theory]
    [InlineData("section: !foo x\n", "!foo")]
    [InlineData("section: !!timestamp 2001-01-01\n", "tag:yaml.org,2002:timestamp")]
    [InlineData("depth: !!octal 3\n", "tag:yaml.org,2002:octal")]
    [InlineData("tables: !custom\n  - input: a.yaml\n    output: a.md\n", "!custom")]
    [InlineData("!!set\nsection: x\n", "tag:yaml.org,2002:set")]
    public void ConfigFile_Load_TagOutsideCoreSchema_ThrowsInvalidYaml(string content, string tag)
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, content + MinimalTables);

        // Act / Assert: the tag is refused, naming the file and the tag
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': invalid YAML: Encountered an unresolved tag '{tag}'", ex.Message);
    }

    /// <summary>Test that a Core tag that does not match its value is an invalid-YAML error.</summary>
    /// <param name="value">The tagged value of <c>depth</c>.</param>
    [Theory]
    [InlineData("!!int abc")]
    [InlineData("!!int 1_000")]
    [InlineData("!!int 0b11")]
    [InlineData("!!int 1.5")]
    [InlineData("!!bool yes")]
    [InlineData("!!float abc")]
    [InlineData("!!null x")]
    [InlineData("!!seq x")]
    [InlineData("!!map [a]")]
    public void ConfigFile_Load_CoreTagNotMatchingValue_ThrowsInvalidYaml(string value)
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"depth: {value}\n" + MinimalTables);

        // Act / Assert: a tag never converts a value
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': invalid YAML: The tag 'tag:yaml.org,2002:", ex.Message);
        Assert.EndsWith("does not match the value", ex.Message);
    }

    /// <summary>Test that Core tags that match their values are accepted, and tagged text stays text.</summary>
    [Fact]
    public void ConfigFile_Load_CoreTagMatchingValue_IsAccepted()
    {
        // Arrange: matching tags on an integer, a string that looks like a number, a sequence and a mapping
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir,
            "!!map\ndepth: !!int 3\nsection: !!str 123\ncolumn-widths: !!seq [!!int 25, 75]\n" +
            "tables: !!seq\n  - !!map\n    input: a.yaml\n    output: a.md\n");

        // Act
        var config = ConfigFile.Load(path);

        // Assert: the integer is read, and the string keeps its written text
        Assert.Equal(3, config.Defaults.HeadingDepth);
        Assert.Equal("123", config.Defaults.SectionHeading);
        Assert.Equal([25, 75], config.Defaults.ColumnWidths!);
    }

    /// <summary>Test that an integer setting is read only as a plain decimal Core integer.</summary>
    /// <param name="depth">The depth, as written.</param>
    [Theory]
    [InlineData("0x3")]
    [InlineData("0o3")]
    [InlineData("0b11")]
    [InlineData("1_0")]
    [InlineData("3.0")]
    [InlineData("+3")]
    [InlineData("1:30")]
    [InlineData("\"3\"")]
    [InlineData("'3'")]
    [InlineData("\" 3\"")]
    [InlineData("!!str 3")]
    [InlineData("!!int \"3\"")]
    [InlineData("null")]
    [InlineData("''")]
    public void ConfigFile_Load_DepthWrittenAnotherWay_IsRefused(string depth)
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"depth: {depth}\n" + MinimalTables);

        // Act / Assert: only a plain decimal integer is a depth; a quoted or text-tagged value is text
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': key 'depth' must be an integer between 1 and 6", ex.Message);
    }

    /// <summary>Test that a column width is read only as a plain decimal Core integer.</summary>
    /// <param name="widths">The widths, as written.</param>
    [Theory]
    [InlineData("['25', 75]")]
    [InlineData("[25, \"75\"]")]
    [InlineData("[0x19, 75]")]
    [InlineData("[25, 7_5]")]
    [InlineData("[25, !!str 75]")]
    [InlineData("[25, !!int '75']")]
    public void ConfigFile_Load_ColumnWidthNotPlainInteger_IsRefused(string widths)
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"column-widths: {widths}\n" + MinimalTables);

        // Act / Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': key 'column-widths' must be a sequence of 2 or 3 positive integers", ex.Message);
    }

    /// <summary>Test that Null and NULL are nulls of the Core schema, so they are not a heading.</summary>
    /// <param name="spelling">The spelling of null.</param>
    [Theory]
    [InlineData("Null")]
    [InlineData("NULL")]
    public void ConfigFile_Load_NullSpellings_AreNullNotText(string spelling)
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, $"section: {spelling}\n" + MinimalTables);

        // Act / Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': key 'section' must be a string value", ex.Message);
    }

    /// <summary>Test that a null of the Core schema is not a path, so `root`, `input` and `output` refuse it.</summary>
    /// <param name="spelling">The spelling of null.</param>
    [Theory]
    [InlineData("~")]
    [InlineData("null")]
    [InlineData("Null")]
    [InlineData("NULL")]
    public void ConfigFile_Load_NullSpellingsAsPaths_AreRefused(string spelling)
    {
        // Arrange: a null as the root, as an output, as an input, and as an item of an input list
        using var tmpDir = new TemporaryDirectory();
        const string inputError = "key 'input' must be a non-empty string or a non-empty sequence of non-empty strings";
        (string Content, string Error)[] cases =
        [
            ($"root: {spelling}\n" + MinimalTables, "key 'root' must be a non-empty string"),
            ($"tables:\n  - input: a.yaml\n    output: {spelling}\n", "table job 1: key 'output' must be a non-empty string"),
            ($"tables:\n  - input: {spelling}\n    output: a.md\n", inputError),
            ($"tables:\n  - input: [a.yaml, {spelling}]\n    output: a.md\n", inputError),
        ];

        // Act / Assert: each is a null, not the text of a path
        foreach (var (content, error) in cases)
        {
            var path = WriteConfig(tmpDir, content);
            var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
            Assert.Contains(error, ex.Message);
        }
    }

    /// <summary>Test that a merge key at the top level is an unknown key, never silently ignored.</summary>
    [Fact]
    public void ConfigFile_Load_TopLevelMergeKey_IsUnknownKey()
    {
        // Arrange: a merge key at the top level
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "base: &b\n  depth: 2\n<<: *b\n" + MinimalTables);

        // Act / Assert: the first key that is not a setting is the one reported
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': unknown key 'base'", ex.Message);
        File.WriteAllText(path, "<<: {depth: 2}\n" + MinimalTables);
        ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Equal($"Config file '{path}': unknown key '<<'", ex.Message);
    }

    /// <summary>Test that nesting beyond 64 levels is an invalid-YAML error, and that 64 levels still load.</summary>
    [Fact]
    public void ConfigFile_Load_NestingBeyondLimit_ThrowsInvalidYaml()
    {
        // Arrange: the root mapping is the first level, so 63 nested sequences are 64 levels, and 64 are 65
        using var tmpDir = new TemporaryDirectory();
        string Nested(int levels) => $"section: {new string('[', levels)}{new string(']', levels)}\n" + MinimalTables;

        // Act / Assert: 64 levels are read (the key is then invalid on its own terms); 65 levels are invalid YAML
        var atLimit = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(WriteConfig(tmpDir, Nested(63))));
        Assert.EndsWith("key 'section' must be a string value", atLimit.Message);
        var beyond = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(WriteConfig(tmpDir, Nested(64))));
        Assert.Contains("invalid YAML", beyond.Message);
        Assert.Contains("64", beyond.Message);
    }

    /// <summary>Test that a control character outside the YAML character set is an invalid-YAML error.</summary>
    [Fact]
    public void ConfigFile_Load_ControlCharacter_ThrowsInvalidYaml()
    {
        // Arrange
        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, "section: x\u0001y\n" + MinimalTables);

        // Act / Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.Contains("invalid YAML", ex.Message);
    }

    /// <summary>Test that aliases that expand to more than 100,000 nodes are an invalid-YAML error.</summary>
    [Fact]
    public void ConfigFile_Load_AliasBomb_ThrowsInvalidYaml()
    {
        // Arrange: forty levels of ten aliases each, which would expand to 10^40 nodes
        var yaml = new System.Text.StringBuilder("l0: &l0 [x, x, x, x, x, x, x, x, x, x]\n");
        for (var level = 1; level <= 40; level++)
        {
            yaml.Append($"l{level}: &l{level} [{string.Join(", ", Enumerable.Repeat($"*l{level - 1}", 10))}]\n");
        }

        using var tmpDir = new TemporaryDirectory();
        var path = WriteConfig(tmpDir, yaml + MinimalTables);

        // Act / Assert: the expansion is refused instead of exhausting memory
        var ex = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(path));
        Assert.StartsWith($"Config file '{path}': invalid YAML", ex.Message);
        Assert.Contains("100000", ex.Message);
    }
}
