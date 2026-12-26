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

using DemaConsulting.DictionaryMark.Cli;
using DemaConsulting.DictionaryMark.Utilities;

namespace DemaConsulting.DictionaryMark.Tests.Cli;

/// <summary>
///     Subsystem tests for the CLI subsystem covering Context and Program integration.
/// </summary>
[Collection("Sequential")]
public class CliSubsystemTests
{
    /// <summary>
    ///     Test that Context and Program work together to handle version flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits()
    {
        // Arrange: command line arguments with version flag; capture console output
        var args = new[] { "--version" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: version flag is parsed, version text is displayed, and exit code is success
            Assert.True(context.Version, "Context should parse version flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains(Program.Version, capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -v short version flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_VersionFlow_ContextAndProgram_DisplaysVersionAndExits_WithShortVFlag()
    {
        // Arrange: command line arguments with -v short version flag; capture console output
        var args = new[] { "-v" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: version flag is parsed, version text is displayed, and exit code is success
            Assert.True(context.Version, "Context should parse -v flag as version");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains(Program.Version, capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle help flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits()
    {
        // Arrange: command line arguments with help flag; capture console output
        var args = new[] { "--help" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse help flag");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -? short help flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortQuestionFlag()
    {
        // Arrange: command line arguments with -? short help flag; capture console output
        var args = new[] { "-?" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse -? flag as help");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the -h short help flag.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpFlow_ContextAndProgram_DisplaysHelpAndExits_WithShortHFlag()
    {
        // Arrange: command line arguments with -h short help flag; capture console output
        var args = new[] { "-h" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: help flag is parsed, usage text is displayed, and exit code is success
            Assert.True(context.Help, "Context should parse -h flag as help");
            Assert.Equal(0, context.ExitCode);
            var output = capturedOut.ToString();
            Assert.Contains("Usage:", output);
            Assert.Contains("Options:", output);
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle validation flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_ValidateFlow_ContextAndProgram_RunsValidationAndExits()
    {
        // Arrange: command line arguments with validate flag; capture console output
        var args = new[] { "--validate" };
        var originalOut = Console.Out;
        using var capturedOut = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: validate flag is parsed, summary is output, and exit code is success
            Assert.True(context.Validate, "Context should parse validate flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Contains("Total Tests:", capturedOut.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle silent flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_SilentFlow_ContextAndProgram_SuppressesOutput()
    {
        // Arrange: command line arguments with version and silent flags; capture console streams
        var args = new[] { "--version", "--silent" };
        var originalOut = Console.Out;
        var originalError = Console.Error;
        using var capturedOut = new StringWriter();
        using var capturedError = new StringWriter();

        try
        {
            Console.SetOut(capturedOut);
            Console.SetError(capturedError);

            // Act: create context and run program logic
            using var context = Context.Create(args);
            Program.Run(context);

            // Assert: silent flag is parsed, exit code is success, and no console output is produced
            Assert.True(context.Silent, "Context should parse silent flag");
            Assert.Equal(0, context.ExitCode);
            Assert.Equal(string.Empty, capturedOut.ToString());
            Assert.Equal(string.Empty, capturedError.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle results flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_ResultsFlow_ContextAndProgram_WritesResultsFile()
    {
        // Arrange: temporary results file path and validation command with results output
        using var tmpDir = new TemporaryDirectory();
        var resultsFile = tmpDir.GetFilePath("results.trx");
        var args = new[] { "--validate", "--silent", "--results", resultsFile };

        // Act: create context and run program logic
        using var context = Context.Create(args);
        Program.Run(context);

        // Assert: results flag is parsed, validation runs, and results file is written
        Assert.Equal(resultsFile, context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
        Assert.True(File.Exists(resultsFile), "Results file should be written to specified path");
    }

    /// <summary>
    ///     Test that Context and Program work together to handle log flag workflow.
    /// </summary>
    [Fact]
    public void CliSubsystem_LogFlow_ContextAndProgram_WritesLogFile()
    {
        // Arrange: temporary log file path and version command with log output
        using var tmpDir = new TemporaryDirectory();
        var logFile = tmpDir.GetFilePath("cli_test.log");
        var args = new[] { "--version", "--log", logFile };

        // Act: create context and run program logic
        using (var context = Context.Create(args))
        {
            Program.Run(context);

            // Assert: version flag is parsed and exit code is success
            Assert.True(context.Version, "Context should parse version flag");
            Assert.Equal(0, context.ExitCode);
        }

        // Assert: log file is written with version output
        Assert.True(File.Exists(logFile), "Log file should be created at specified path");
        var logContent = File.ReadAllText(logFile);
        Assert.Contains(Program.Version, logContent);
    }

    /// <summary>
    ///     Test that Program rejects unknown arguments, writes an error to stderr, and exits non-zero.
    /// </summary>
    [Fact]
    public void CliSubsystem_InvalidArgs_ContextAndProgram_RejectsUnknownArgumentsAndExitsNonZero()
    {
        // Arrange: unknown command-line argument
        var args = new[] { "--unknown-flag" };

        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);

            // Act: invoke the actual CLI entry point with an unknown flag
            var result = Program.Main(args);

            // Assert: invalid arguments produce a non-zero exit code and an error on stderr
            Assert.Equal(1, result);
            var errorOutput = errWriter.ToString();
            Assert.False(string.IsNullOrWhiteSpace(errorOutput), "Program should write an error to stderr for unknown arguments");
            Assert.Contains("--unknown-flag", errorOutput);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context writes error messages to stderr.
    /// </summary>
    [Fact]
    public void CliSubsystem_ErrorOutput_ContextAndProgram_WritesErrorToStderr()
    {
        // Arrange: redirect stderr to capture error output
        var originalError = Console.Error;
        try
        {
            using var errWriter = new StringWriter();
            Console.SetError(errWriter);
            using var context = Context.Create([]);

            // Act: write an error message through the context
            context.WriteError("Test error message");

            // Assert: error is written to stderr and exit code reflects failure
            var errorOutput = errWriter.ToString();
            Assert.Contains("Test error message", errorOutput);
            Assert.Equal(1, context.ExitCode);
        }
        finally
        {
            Console.SetError(originalError);
        }
    }

    /// <summary>
    ///     Test that Context and Program work together to handle the --result legacy alias for results.
    /// </summary>
    [Fact]
    public void CliSubsystem_ResultAliasFlow_ContextAndProgram_WritesResultsFile()
    {
        // Arrange: temporary results file path and validation command with legacy --result alias
        using var tmpDir = new TemporaryDirectory();
        var resultsFile = tmpDir.GetFilePath("results.trx");
        var args = new[] { "--validate", "--silent", "--result", resultsFile };

        // Act: create context and run program logic
        using var context = Context.Create(args);
        Program.Run(context);

        // Assert: legacy --result alias is parsed, validation runs, and results file is written
        Assert.Equal(resultsFile, context.ResultsFile);
        Assert.Equal(0, context.ExitCode);
        Assert.True(File.Exists(resultsFile), "Results file should be written to specified path");
    }

    /// <summary>
    ///     Test that Context and Program work together to handle depth flag with self-validation.
    /// </summary>
    [Fact]
    public void CliSubsystem_DepthFlow_ContextAndProgram_AdjustsHeadingDepth()
    {
        // Arrange: dictionary-generation command with --depth 2, --section, and a log file to capture output
        using var tmpDir = new TemporaryDirectory();
        var inputFile = tmpDir.GetFilePath("input.yaml");
        var logFile = tmpDir.GetFilePath("cli_test.log");
        File.WriteAllText(inputFile, "API: Application Programming Interface\n");
        var args = new[] { "--input", inputFile, "--section", "CLI Depth", "--depth", "2", "--silent", "--log", logFile };

        // Act: create context and run program logic
        using (var context = Context.Create(args))
        {
            Program.Run(context);

            // Assert: depth is parsed correctly
            Assert.Equal(2, context.HeadingDepth);
            Assert.Equal(0, context.ExitCode);
        }

        // Assert: generated output in log contains level-2 heading
        var logContent = File.ReadAllText(logFile);
        Assert.Contains("## CLI Depth", logContent);
    }

    /// <summary>
    ///     Test that the CLI subsystem refuses a ${VAR} reference in any path of a config file under every
    ///     restrictive file-access spelling: the run exits 1 with an error naming the configuration file, the table
    ///     job and the key, the variable's value is not revealed, and nothing is created.
    /// </summary>
    [Theory]
    [InlineData("--file-access", "roots")]
    [InlineData("--file-access", "no-symlinks")]
    [InlineData("--file-access", "roots,no-symlinks")]
    [InlineData("--allow-root", ".")]
    public void CliSubsystem_RestrictiveModeConfigEnvironment_RefusedAndNothingCreated(string option, string value)
    {
        // Arrange: a config whose output is named by a defined variable holding a secret-looking name
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var secret = "DM_SECRET_" + Guid.NewGuid().ToString("N");
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: ${" + EnvironmentVariableName + "}.md\n");
        Environment.SetEnvironmentVariable(EnvironmentVariableName, secret);
        try
        {
            // Act
            var (exitCode, error) = RunMain("--config", config, option, value);

            // Assert: refused naming the file, the job and the key, the secret not revealed, and no file created
            Assert.Equal(1, exitCode);
            Assert.Contains(
                $"Error: Config file '{config}': table job 1: key 'output' must not contain environment variable references",
                error);
            Assert.DoesNotContain(secret, error);
            Assert.DoesNotContain(EnvironmentVariableName, error);
            Assert.Empty(Directory.GetFiles(tmpDir.DirectoryPath, secret + "*", SearchOption.AllDirectories));
        }
        finally
        {
            Environment.SetEnvironmentVariable(EnvironmentVariableName, null);
        }
    }

    /// <summary>
    ///     Test that the CLI subsystem refuses a ${VAR} reference in a config file's root key under every restrictive
    ///     file-access spelling: the run exits 1 with an error naming the configuration file and the 'root' key, the
    ///     variable's value is not revealed, and nothing is created.
    /// </summary>
    [Theory]
    [InlineData("--file-access", "roots")]
    [InlineData("--file-access", "no-symlinks")]
    [InlineData("--file-access", "roots,no-symlinks")]
    [InlineData("--allow-root", ".")]
    public void CliSubsystem_RestrictiveModeConfigRootEnvironment_RefusedNamingFileAndRoot(string option, string value)
    {
        // Arrange: a config whose root key is named by a defined variable holding a secret-looking name
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var secret = "DM_SECRET_" + Guid.NewGuid().ToString("N");
        var config = WriteConfig(
            tmpDir, "root: ${" + EnvironmentVariableName + "}\ntables:\n  - input: terms.yaml\n    output: out.md\n");
        Environment.SetEnvironmentVariable(EnvironmentVariableName, secret);
        try
        {
            // Act
            var (exitCode, error) = RunMain("--config", config, option, value);

            // Assert: refused naming the file and the root key, the secret not revealed, and no output created
            Assert.Equal(1, exitCode);
            Assert.Contains(
                $"Error: Config file '{config}': key 'root' must not contain environment variable references",
                error);
            Assert.DoesNotContain("table job", error);
            Assert.DoesNotContain(secret, error);
            Assert.DoesNotContain(EnvironmentVariableName, error);
            Assert.Empty(Directory.GetFiles(tmpDir.DirectoryPath, "out.md", SearchOption.AllDirectories));
        }
        finally
        {
            Environment.SetEnvironmentVariable(EnvironmentVariableName, null);
        }
    }

    /// <summary>
    ///     Test that the CLI subsystem still expands ${VAR} in a config file's paths when no restrictive file-access
    ///     mode is in effect, so the default behavior is unchanged.
    /// </summary>
    [Fact]
    public void CliSubsystem_AnyModeConfigEnvironment_ExpandedAsBefore()
    {
        // Arrange: a config whose output folder comes from a variable
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: ${" + EnvironmentVariableName + "}/terms.md\n");
        var outDir = tmpDir.GetFilePath("expanded");
        Environment.SetEnvironmentVariable(EnvironmentVariableName, outDir);
        try
        {
            // Act: default mode, then the explicit any mode
            var (defaultExit, defaultError) = RunMain("--config", config);
            var (anyExit, anyError) = RunMain("--config", config, "--file-access", "any");

            // Assert: the variable was expanded and the output written both times
            Assert.Equal(0, defaultExit);
            Assert.Equal(0, anyExit);
            Assert.Empty(defaultError);
            Assert.Empty(anyError);
            Assert.Contains("- **API**:", File.ReadAllText(Path.Combine(outDir, "terms.md")));
        }
        finally
        {
            Environment.SetEnvironmentVariable(EnvironmentVariableName, null);
        }
    }

    /// <summary>
    ///     Test that the CLI subsystem still expands ${VAR} in the paths named on the command line when a restrictive
    ///     file-access mode is in effect, because only the configuration file's content is untrusted.
    /// </summary>
    [Fact]
    public void CliSubsystem_RestrictiveModeCommandLineEnvironment_StillExpanded()
    {
        // Arrange: a variable naming the folder used by every command-line path, and a config without a root key
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath("terms.yaml"), "API: Application Programming Interface\n");
        WriteConfig(tmpDir, "format: table\n");
        var reference = "${" + EnvironmentVariableName + "}";
        Environment.SetEnvironmentVariable(EnvironmentVariableName, tmpDir.DirectoryPath);
        try
        {
            // Act: the config, root, input and output paths all use the variable under the roots mode
            var (exitCode, error) = RunMain(
                "--config", reference + "/config/dictionarymark.yaml",
                "--file-access", "roots",
                "--root", reference,
                "--input", "terms.yaml",
                "--output", reference + "/out.md");

            // Assert: every reference was expanded, so the config's table format applied and the output was written
            Assert.Equal(0, exitCode);
            Assert.Empty(error);
            Assert.Contains("| API |", File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out.md")));
        }
        finally
        {
            Environment.SetEnvironmentVariable(EnvironmentVariableName, null);
        }
    }

    /// <summary>Name of the environment variable used by the file-access tests of this class.</summary>
    private const string EnvironmentVariableName = "DICTIONARYMARK_CLI_SUBSYSTEM_TEST";

    /// <summary>Runs Program.Main with captured console output and returns the exit code and stderr.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The exit code and the captured standard error.</returns>
    private static (int ExitCode, string Error) RunMain(params string[] args)
    {
        var originalOut = Console.Out;
        var originalError = Console.Error;
        try
        {
            using var outWriter = new StringWriter();
            using var errWriter = new StringWriter();
            Console.SetOut(outWriter);
            Console.SetError(errWriter);
            var exitCode = Program.Main(args);
            return (exitCode, errWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
    }

    /// <summary>Writes a config file into a "config" sub-directory and returns its path.</summary>
    /// <param name="tmpDir">The temporary directory.</param>
    /// <param name="content">The YAML content.</param>
    /// <returns>The full path of the config file.</returns>
    private static string WriteConfig(TemporaryDirectory tmpDir, string content)
    {
        var path = tmpDir.GetFilePath(Path.Combine("config", "dictionarymark.yaml"));
        File.WriteAllText(path, content);
        return path;
    }

    /// <summary>Expected separator for column widths 25,75 (or 1,3).</summary>
    private static readonly string Separator2575 = $"| :{new string('-', 25)} | :{new string('-', 75)} |";

    /// <summary>
    ///     Test that Context and Program work together to apply --column-widths to a generated table.
    /// </summary>
    [Fact]
    public void CliSubsystem_ColumnWidthsFlow_ContextAndProgram_WritesProportionalTable()
    {
        // Arrange: a dictionary and a table command with column widths
        using var tmpDir = new TemporaryDirectory();
        var inputFile = tmpDir.GetFilePath("input.yaml");
        var outputFile = tmpDir.GetFilePath("output.md");
        File.WriteAllText(inputFile, "API: Application Programming Interface\n");
        var args = new[] { "--silent", "--input", inputFile, "--format", "table", "--column-widths", "25,75", "--output", outputFile };

        // Act: create context and run program logic
        using var context = Context.Create(args);
        Program.Run(context);

        // Assert: the widths are parsed and the table separator is proportional
        Assert.Equal(0, context.ExitCode);
        Assert.Equal([25, 75], context.ColumnWidths!);
        Assert.Contains(Separator2575, File.ReadAllText(outputFile));
    }

    /// <summary>
    ///     Test that an invalid --column-widths value exits non-zero with an error on stderr.
    /// </summary>
    [Fact]
    public void CliSubsystem_ColumnWidthsFlow_InvalidValue_ExitsNonZero()
    {
        // Act: run the entry point with a zero width
        var (exitCode, error) = RunMain("--column-widths", "0,1");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("--column-widths requires 2 or 3 comma-separated positive integers", error);
    }

    /// <summary>
    ///     Test that Context and Program work together to generate every table job of a config file.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_TableJobs_GeneratesEachOutput()
    {
        // Arrange: a dictionary and a config with two jobs
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("shared", "terms.yaml")), "API: Application Programming Interface\n");
        var config = WriteConfig(tmpDir,
            "format: table\ntables:\n  - input: ../shared/*.yaml\n    output: ../out/a.md\n" +
            "  - input: ../shared/terms.yaml\n    output: ../out/b.md\n    format: bullets\n");

        // Act: create context and run program logic
        using var context = Context.Create(["--silent", "--config", config]);
        Program.Run(context);

        // Assert: both outputs exist with their own format
        Assert.Equal(0, context.ExitCode);
        Assert.Contains("| API |", File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "a.md")));
        Assert.Contains("- **API**:", File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "b.md")));
    }

    /// <summary>
    ///     Test that command-line formatting options override the config file for every job.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_CommandLineOverride_AppliesToEveryJob()
    {
        // Arrange: a config whose jobs set bullets, overridden on the command line
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var config = WriteConfig(tmpDir,
            "format: bullets\ntables:\n  - input: terms.yaml\n    output: a.md\n" +
            "  - input: terms.yaml\n    output: b.md\n    format: bullets\n");

        // Act: override the format and widths on the command line
        using var context = Context.Create(["--silent", "--config", config, "--format", "table", "--column-widths", "1,3"]);
        Program.Run(context);

        // Assert: both outputs are proportional tables
        Assert.Equal(0, context.ExitCode);
        Assert.Contains(Separator2575, File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "a.md"))));
        Assert.Contains(Separator2575, File.ReadAllText(tmpDir.GetFilePath(Path.Combine("config", "b.md"))));
    }

    /// <summary>
    ///     Test that an invalid config file exits non-zero with an error naming the file.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_InvalidConfig_ExitsNonZero()
    {
        // Arrange: a config with an unknown key
        using var tmpDir = new TemporaryDirectory();
        var config = WriteConfig(tmpDir, "theme: dark\n");

        // Act
        var (exitCode, error) = RunMain("--config", config);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains($"Config file '{config}': unknown key 'theme'", error);
    }

    /// <summary>
    ///     Test that --input with a config that defines tables exits non-zero.
    /// </summary>
    [Fact]
    public void CliSubsystem_ConfigFlow_TablesWithInput_ExitsNonZero()
    {
        // Arrange: a config with tables
        using var tmpDir = new TemporaryDirectory();
        var config = WriteConfig(tmpDir, "tables:\n  - input: a.yaml\n    output: a.md\n");

        // Act
        var (exitCode, error) = RunMain("--config", config, "--input", "b.yaml");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains("--input cannot be used with config file", error);
    }

    /// <summary>
    ///     Test that --root is the base for command-line inputs and output.
    /// </summary>
    [Fact]
    public void CliSubsystem_RootFlow_CommandLineRoot_ResolvesInputsAndOutput()
    {
        // Arrange: a dictionary under a root directory
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("root", "dict", "terms.yaml")), "API: Application Programming Interface\n");
        var root = Path.Combine(tmpDir.DirectoryPath, "root");

        // Act: use relative paths that only exist under the root
        using var context = Context.Create(["--silent", "--root", root, "--input", "dict/*.yaml", "--output", "out/terms.md"]);
        Program.Run(context);

        // Assert
        Assert.Equal(0, context.ExitCode);
        Assert.Contains("API", File.ReadAllText(Path.Combine(root, "out", "terms.md")));
    }

    /// <summary>
    ///     Test that the config root key is the base for table jobs.
    /// </summary>
    [Fact]
    public void CliSubsystem_RootFlow_ConfigRoot_ResolvesTableJobs()
    {
        // Arrange: a config two levels below the root it names
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("dict", "terms.yaml")), "API: Application Programming Interface\n");
        var config = tmpDir.GetFilePath(Path.Combine("a", "b", "dictionarymark.yaml"));
        File.WriteAllText(config, "root: ../..\ntables:\n  - input: dict/*.yaml\n    output: out/terms.md\n");

        // Act
        using var context = Context.Create(["--silent", "--config", config]);
        Program.Run(context);

        // Assert
        Assert.Equal(0, context.ExitCode);
        Assert.Contains("API", File.ReadAllText(Path.Combine(tmpDir.DirectoryPath, "out", "terms.md")));
    }

    /// <summary>
    ///     Test that --root overrides the config root key for table jobs.
    /// </summary>
    [Fact]
    public void CliSubsystem_RootFlow_CommandLineRootOverridesConfigRoot_ResolvesTableJobs()
    {
        // Arrange: the config root names an empty directory; --root names the one with the dictionary
        using var tmpDir = new TemporaryDirectory();
        Directory.CreateDirectory(Path.Combine(tmpDir.DirectoryPath, "empty"));
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("real", "terms.yaml")), "API: Application Programming Interface\n");
        var config = WriteConfig(tmpDir, "root: ../empty\ntables:\n  - input: terms.yaml\n    output: out.md\n");
        var root = Path.Combine(tmpDir.DirectoryPath, "real");

        // Act
        using var context = Context.Create(["--silent", "--config", config, "--root", root]);
        Program.Run(context);

        // Assert: the job resolved against --root
        Assert.Equal(0, context.ExitCode);
        Assert.Contains("API", File.ReadAllText(Path.Combine(root, "out.md")));
    }

    /// <summary>
    ///     Test that a missing root directory exits non-zero with an error naming it.
    /// </summary>
    [Fact]
    public void CliSubsystem_RootFlow_MissingRoot_ExitsNonZero()
    {
        // Arrange: a root directory that does not exist
        using var tmpDir = new TemporaryDirectory();
        var missing = Path.Combine(tmpDir.DirectoryPath, "missing");

        // Act
        var (exitCode, error) = RunMain("--root", missing, "--input", "a.yaml");

        // Assert
        Assert.Equal(1, exitCode);
        Assert.Contains($"Directory '{missing}' specified by --root option", error);
    }

    /// <summary>
    ///     Test that a config root key naming a folder that does not exist is resolved as text only: the run is not
    ///     stopped while the file is loaded, the table job uses the missing folder as its base directory, and the job
    ///     then fails because its input is not found.
    /// </summary>
    [Fact]
    public void CliSubsystem_RootFlow_NonexistentConfigRoot_FailsJobNotLoad()
    {
        // Arrange: a config whose root does not exist, with one table relative to it
        using var tmpDir = new TemporaryDirectory();
        var config = WriteConfig(tmpDir, "root: ../missing\ntables:\n  - input: terms.yaml\n    output: out.md\n");
        var missing = Path.Combine(tmpDir.DirectoryPath, "missing");

        // Act
        using var context = Context.Create(["--silent", "--config", config]);
        Program.Run(context);

        // Assert: the root was accepted as the job's base directory; the job failed; nothing was created
        Assert.Equal(missing, context.RootDirectory);
        Assert.Equal(missing, context.Jobs[0].BaseDirectory);
        Assert.Equal(1, context.ExitCode);
        Assert.False(Directory.Exists(missing));
    }

    /// <summary>
    ///     Test that --allow-root confines the config-file table jobs: a table inside the folder is generated and a
    ///     table writing outside it fails with file-access-denied and a non-zero exit code.
    /// </summary>
    [Fact]
    public void CliSubsystem_FileAccessFlow_AllowRoot_ConfinesConfigTableJobs()
    {
        // Arrange: two tables, one writing inside the config folder and one outside it
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var config = WriteConfig(tmpDir,
            "tables:\n  - input: terms.yaml\n    output: inside.md\n  - input: terms.yaml\n    output: ../out/terms.md\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (exitCode, error) = RunMain("--config", config, "--allow-root", root);

        // Assert
        Assert.Equal(1, exitCode);
        Assert.True(File.Exists(Path.Combine(root, "inside.md")));
        Assert.Contains("file-access-denied:", error);
        Assert.False(Directory.Exists(Path.Combine(tmpDir.DirectoryPath, "out")));
    }

    /// <summary>
    ///     Test that a mistake in the file-access options exits non-zero with its usage error before any job runs.
    /// </summary>
    [Fact]
    public void CliSubsystem_FileAccessFlow_InvalidOptions_ExitsNonZero()
    {
        // Arrange: a config whose table would write a file if it ran
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: out.md\n");

        // Act
        var (modeExit, modeError) = RunMain("--config", config, "--file-access", "everything");
        var (conflictExit, conflictError) = RunMain("--config", config, "--file-access", "any", "--allow-root", tmpDir.DirectoryPath);
        var (reducedExit, reducedError) = RunMain("--config", config, "--accept-reduced-guarantees");

        // Assert: all are usage errors and no job ran
        Assert.Equal(1, modeExit);
        Assert.Contains("'everything' is not a value of --file-access.", modeError);
        Assert.Equal(1, conflictExit);
        Assert.Contains("The options --file-access any and --allow-root cannot be used together.", conflictError);
        Assert.Equal(1, reducedExit);
        Assert.Contains("The option --accept-reduced-guarantees applies only to the contained file-access modes.", reducedError);
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(config)!, "out.md")));
    }

    /// <summary>
    ///     Test that <c>--accept-reduced-guarantees</c> with a contained mode reaches the scope options of the run, and
    ///     that a run whose allowed folders are local completes without a reduced-guarantee warning.
    /// </summary>
    [Fact]
    public void CliSubsystem_FileAccessFlow_AcceptReducedGuarantees_ReachesScopeOptions()
    {
        // Arrange: a config whose table reads and writes inside its local folder
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("config", "terms.yaml")), "API: Application Programming Interface\n");
        var config = WriteConfig(tmpDir, "tables:\n  - input: terms.yaml\n    output: out.md\n");
        var root = Path.GetDirectoryName(config)!;
        string[] args = ["--config", config, "--allow-root", root, "--accept-reduced-guarantees"];

        // Act
        bool accepted;
        using (var context = Context.Create(args))
        {
            accepted = context.FileAccess.AcceptReducedGuarantees;
        }

        var (exitCode, error) = RunMain(args);

        // Assert: the opt-in is set, the table ran, and nothing ran with reduced guarantees
        Assert.True(accepted);
        Assert.Equal(0, exitCode);
        Assert.True(File.Exists(Path.Combine(root, "out.md")));
        Assert.DoesNotContain("Warning:", error);
    }

    /// <summary>
    ///     Test that the CLI flow judges the relative command-line paths that a config root key relocates: an input and
    ///     an output moved outside the allowed folder exit non-zero with file-access-denied and write nothing.
    /// </summary>
    [Fact]
    public void CliSubsystem_FileAccessFlow_ConfigRootRelocatedCommandLinePaths_AreJudged()
    {
        // Arrange: the config (no tables) has a root key naming a folder outside the only allowed root
        using var tmpDir = new TemporaryDirectory();
        var inside = tmpDir.GetFilePath(Path.Combine("config", "terms.yaml"));
        File.WriteAllText(inside, "API: Application Programming Interface\n");
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("other", "secret.yaml")), "Secret: Hidden\n");
        var config = WriteConfig(tmpDir, "root: ../other\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (inputExit, inputError) = RunMain(
            "--config", config, "--allow-root", root, "--input", "secret.yaml", "--output", inside + ".md");
        var (outputExit, outputError) = RunMain(
            "--config", config, "--allow-root", root, "--input", inside, "--output", "result.md");

        // Assert: both are denied and nothing is written
        Assert.Equal(1, inputExit);
        Assert.Contains("file-access-denied:", inputError);
        Assert.Equal(1, outputExit);
        Assert.Contains("file-access-denied:", outputError);
        Assert.False(File.Exists(inside + ".md"));
        Assert.False(File.Exists(tmpDir.GetFilePath(Path.Combine("other", "result.md"))));
    }

    /// <summary>
    ///     Test that --root, and absolute paths, keep the command-line paths trusted under a config root key.
    /// </summary>
    [Fact]
    public void CliSubsystem_FileAccessFlow_RootFlagOrAbsolutePaths_StayTrustedUnderConfigRoot()
    {
        // Arrange: the config folder is the only allowed root; all dictionaries and outputs lie outside it
        using var tmpDir = new TemporaryDirectory();
        File.WriteAllText(tmpDir.GetFilePath(Path.Combine("cli-root", "terms.yaml")), "API: Application Programming Interface\n");
        var absoluteInput = tmpDir.GetFilePath(Path.Combine("outside", "terms.yaml"));
        File.WriteAllText(absoluteInput, "CI: Continuous Integration\n");
        var absoluteOutput = tmpDir.GetFilePath(Path.Combine("outside", "absolute.md"));
        var config = WriteConfig(tmpDir, "root: ../other\n");
        var root = Path.GetDirectoryName(config)!;

        // Act
        var (rootExit, rootError) = RunMain(
            "--config", config, "--allow-root", root, "--root", tmpDir.GetFilePath("cli-root"),
            "--input", "terms.yaml", "--output", "relative.md");
        var (absoluteExit, absoluteError) = RunMain(
            "--config", config, "--allow-root", root, "--input", absoluteInput, "--output", absoluteOutput);

        // Assert: both runs succeed and write their outputs
        Assert.Equal(0, rootExit);
        Assert.Equal(string.Empty, rootError);
        Assert.True(File.Exists(tmpDir.GetFilePath(Path.Combine("cli-root", "relative.md"))));
        Assert.Equal(0, absoluteExit);
        Assert.Equal(string.Empty, absoluteError);
        Assert.True(File.Exists(absoluteOutput));
    }

    /// <summary>
    ///     Test that the help command prints a requested topic from the built-in help cards.
    /// </summary>
    [Fact]
    public void CliSubsystem_HelpCommand_TopicRequested_PrintsTopic()
    {
        // Arrange: a help command that writes to memory
        using var output = new StringWriter();
        using var error = new StringWriter();
        var command = HelpCommand.Create(output, error);

        // Act: ask for the command-line topic
        var answered = command.TryRun(["help", "command-line"], out var exitCode);

        // Assert: the topic card is printed and the exit code is success
        Assert.True(answered);
        Assert.Equal(0, exitCode);
        Assert.Contains("# Command-line options", output.ToString());
    }
}
