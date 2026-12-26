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

namespace DemaConsulting.DictionaryMark.Core.Tests.Configuration;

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
    private static string WriteConfig(TestDirectory tmpDir, string content)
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
        using var rootDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
        using var rootDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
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
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, MinimalTables);

        // Act: load the config
        var config = ConfigFile.Load(path);

        // Assert: no root directory
        Assert.Null(config.RootDirectory);
    }

    /// <summary>
    ///     Test that a table keeps its own copy of the input list, and that tables with equal inputs in different lists
    ///     are equal.
    /// </summary>
    [Fact]
    public void ConfigTable_Constructor_InputList_IsCopied()
    {
        // Arrange: an input list the caller keeps
        var inputs = new List<string> { "a.yaml" };

        // Act: build two tables from separate equal lists, then change the first list
        var table = new ConfigTable(1, inputs, "a.md", FormattingSettings.Empty);
        var same = new ConfigTable(1, new List<string> { "a.yaml" }, "a.md", FormattingSettings.Empty);
        inputs.Add("b.yaml");

        // Assert: the table does not see the change, and equality follows the content of the inputs
        Assert.Equal(["a.yaml"], table.Inputs);
        Assert.Equal(same, table);
        Assert.Equal(same.GetHashCode(), table.GetHashCode());
        Assert.NotEqual(same, table with { Index = 2 });
    }

    /// <summary>Test that the public constructor rejects each value a configuration file can never produce.</summary>
    /// <param name="index">The index to construct with.</param>
    /// <param name="inputsCase">Which input list to use: <c>valid</c>, <c>empty</c>, <c>null-entry</c> or <c>blank-entry</c>.</param>
    /// <param name="output">The output to construct with.</param>
    /// <param name="nullSettings">True to construct with null settings.</param>
    /// <param name="expected">The expected exception type.</param>
    /// <param name="paramName">The expected parameter name.</param>
    [Theory]
    [InlineData(0, "valid", "a.md", false, typeof(ArgumentOutOfRangeException), "Index")]
    [InlineData(-1, "valid", "a.md", false, typeof(ArgumentOutOfRangeException), "Index")]
    [InlineData(1, "empty", "a.md", false, typeof(ArgumentException), "Inputs")]
    [InlineData(1, "null-entry", "a.md", false, typeof(ArgumentException), "Inputs")]
    [InlineData(1, "blank-entry", "a.md", false, typeof(ArgumentException), "Inputs")]
    [InlineData(1, "valid", null, false, typeof(ArgumentNullException), "Output")]
    [InlineData(1, "valid", "", false, typeof(ArgumentException), "Output")]
    [InlineData(1, "valid", "  ", false, typeof(ArgumentException), "Output")]
    [InlineData(1, "valid", "a.md", true, typeof(ArgumentNullException), "Settings")]
    public void ConfigTable_Constructor_InvalidValues_Throw(
        int index, string inputsCase, string? output, bool nullSettings, Type expected, string paramName)
    {
        // Arrange: the input list for the case
        IReadOnlyList<string> inputs = inputsCase switch
        {
            "empty" => [],
            "null-entry" => ["a.yaml", null!],
            "blank-entry" => ["a.yaml", " "],
            _ => ["a.yaml"]
        };

        // Act
        var ex = Record.Exception(() => new ConfigTable(index, inputs, output!, nullSettings ? null! : FormattingSettings.Empty));

        // Assert: the exact exception type, naming the invalid member
        Assert.NotNull(ex);
        Assert.IsType(expected, ex);
        Assert.Equal(paramName, ((ArgumentException)ex).ParamName);
    }

    /// <summary>Test that the public constructor rejects a null input list.</summary>
    [Fact]
    public void ConfigTable_Constructor_NullInputs_ThrowsArgumentNullException()
    {
        // Act / Assert
        var ex = Assert.Throws<ArgumentNullException>(() => new ConfigTable(1, null!, "a.md", FormattingSettings.Empty));
        Assert.Equal("Inputs", ex.ParamName);
    }

    /// <summary>Test that a <c>with</c> expression enforces the same invariants as the constructor.</summary>
    [Fact]
    public void ConfigTable_With_InvalidValue_Throws()
    {
        // Arrange: a valid table
        var table = new ConfigTable(1, ["a.yaml"], "a.md", FormattingSettings.Empty);

        // Act / Assert: every invalid member is rejected, and a valid change still works
        Assert.Throws<ArgumentOutOfRangeException>(() => table with { Index = 0 });
        Assert.Throws<ArgumentException>(() => table with { Inputs = [] });
        Assert.Throws<ArgumentException>(() => table with { Inputs = [""] });
        Assert.Throws<ArgumentNullException>(() => table with { Inputs = null! });
        Assert.Throws<ArgumentException>(() => table with { Output = " " });
        Assert.Throws<ArgumentNullException>(() => table with { Output = null! });
        Assert.Throws<ArgumentNullException>(() => table with { Settings = null! });
        Assert.Equal("b.md", (table with { Output = "b.md" }).Output);
    }

    /// <summary>
    ///     Test that number and boolean scalars in text-valued keys are read as their text exactly as written, not
    ///     rejected.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_NumberAndBooleanScalars_ReadAsWrittenText()
    {
        // Arrange: a root, a section, a header, an input and an output written as plain numbers and booleans
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir,
            "root: 2024\nsection: 2024\nterm-header: true\n" +
            "tables:\n  - input: 2024\n    output: 2024.md\n    section: true\n  - input: [1.5, false]\n    output: 10\n");

        // Act
        var config = ConfigFile.Load(path);

        // Assert: every value is the scalar's text
        Assert.Equal(Path.Combine(Path.GetDirectoryName(path)!, "2024"), config.RootDirectory);
        Assert.Equal("2024", config.Defaults.SectionHeading);
        Assert.Equal("true", config.Defaults.TermHeader);
        Assert.Equal(["2024"], config.Tables[0].Inputs);
        Assert.Equal("2024.md", config.Tables[0].Output);
        Assert.Equal("true", config.Tables[0].Settings.SectionHeading);
        Assert.Equal(["1.5", "false"], config.Tables[1].Inputs);
        Assert.Equal("10", config.Tables[1].Output);
    }

    /// <summary>
    ///     Test that the overload with scope options takes a relative path from the base folder of the options and
    ///     loads a file inside the roots of a contained scope, reporting no reduced guarantees on a local folder.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_ContainedScopeOptions_LoadsFileInsideRootsFromBaseDirectory()
    {
        // Arrange: a configuration file in a folder that is the base folder and the only root
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, "format: table\n" + MinimalTables);
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        var fileAccess = new ScopeOptions { BaseDirectory = folder, LinkMode = LinkMode.Block, Roots = [folder] };

        // Act
        var config = ConfigFile.Load("dictionarymark.yaml", fileAccess, allowEnvironmentVariables: false);

        // Assert
        Assert.Equal(Path.GetFullPath(path), config.FilePath);
        Assert.Equal(OutputFormat.Table, config.Defaults.Format);
        Assert.Single(config.Tables);
        Assert.False(config.ReducedGuarantees);
    }

    /// <summary>
    ///     Test that the overload with scope options refuses a configuration file outside the roots of a contained
    ///     scope with an error that names the file and the reason, and that options that cannot be applied are an
    ///     error that names the file.
    /// </summary>
    [Fact]
    public void ConfigFile_Load_ContainedScopeOptions_FileOutsideRoots_ThrowsNamingFile()
    {
        // Arrange: the configuration file is in "config"; the only root is a sibling folder
        using var tmpDir = new TestDirectory();
        var path = WriteConfig(tmpDir, MinimalTables);
        var full = Path.GetFullPath(path);
        var other = Directory.CreateDirectory(Path.Combine(Path.GetFullPath(tmpDir.DirectoryPath), "other")).FullName;
        var missing = Path.Combine(other, "missing");
        var outside = new ScopeOptions { BaseDirectory = other, LinkMode = LinkMode.Within, Roots = [other] };
        var unusable = new ScopeOptions { BaseDirectory = other, LinkMode = LinkMode.Within, Roots = [missing] };

        // Act
        var refused = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(full, outside, allowEnvironmentVariables: false));
        var settings = Assert.Throws<InvalidOperationException>(() => ConfigFile.Load(full, unusable, allowEnvironmentVariables: false));

        // Assert
        Assert.StartsWith($"Config file '{full}': cannot be read: ", refused.Message);
        Assert.Contains("root", refused.Message, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith($"Config file '{full}': the file-access settings cannot be applied: ", settings.Message);
        Assert.IsAssignableFrom<PathException>(settings.InnerException);
    }

    /// <summary>
    ///     Test that a configuration file whose content was read with reduced guarantees reports them, and one read
    ///     with full guarantees does not.
    /// </summary>
    [Fact]
    public void ConfigFile_FromContent_ReducedRead_ReportsReducedGuarantees()
    {
        // Arrange
        var fullPath = Path.Combine(Path.GetTempPath(), "dictionarymark.yaml");

        // Act
        var reduced = ConfigFile.FromContent(fullPath, MinimalTables, allowEnvironmentVariables: false, reducedGuarantees: true);
        var full = ConfigFile.FromContent(fullPath, MinimalTables, allowEnvironmentVariables: false, reducedGuarantees: false);

        // Assert
        Assert.True(reduced.ReducedGuarantees);
        Assert.False(full.ReducedGuarantees);
        Assert.Single(reduced.Tables);
    }
}
