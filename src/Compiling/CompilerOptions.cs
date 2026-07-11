// Copyright (c) Microsoft Corporation.
// Licensed under the MIT License.

using System.Diagnostics.CodeAnalysis;
using System.Xml;

using Microsoft.Extensions.Configuration;

namespace Microsoft.Azure.ApiManagement.PolicyToolkit.Compiling;

public class CompilerOptions
{
    private string SourcePath { get; }
    private string OutputPath { get; }
    private bool Format { get; }
    private bool IncludeDocumentation { get; }
    private string FileExtension { get; }
    private string IndentChars { get; }
    private bool RawXml { get; }

    private XmlWriterSettings XmlWriterSettings => new()
    {
        OmitXmlDeclaration = true,
        ConformanceLevel = ConformanceLevel.Fragment,
        Indent = Format,
        IndentChars = IndentChars,
    };

    public CompilerOptions(IConfigurationRoot configuration)
    {
        SourcePath = configuration["s"] ??
                     configuration["source"] ??
                     throw new NullReferenceException("Source path not provided");
        SourcePath = Path.GetFullPath(SourcePath);
        OutputPath = configuration["o"] ??
                     configuration["out"] ??
                     throw new NullReferenceException("Output path not provided");
        OutputPath = Path.GetFullPath(OutputPath);

        FileExtension = configuration["ext"] ?? "xml";
        Format = bool.TryParse(configuration["format"] ?? "true", out var fmt) && fmt;
        IncludeDocumentation = bool.TryParse(configuration["include-documentation"] ?? "false", out var includeDoc) && includeDoc;
        IndentChars = ParseIndentChars(configuration["indentation"] ?? configuration["indent"]);
        RawXml = ParseRawXml(configuration["policy-format"] ?? configuration["pf"]);
    }

    private static bool ParseRawXml(string? policyFormat)
    {
        if (string.IsNullOrEmpty(policyFormat))
        {
            return true;
        }

        if (policyFormat.Equals("rawxml", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (policyFormat.Equals("xml", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        throw new ArgumentException(
            $"Invalid policy format value '{policyFormat}'. Use 'rawxml' (default) or 'xml'.");
    }

    private static string ParseIndentChars(string? indentation)
    {
        if (string.IsNullOrEmpty(indentation))
        {
            return "  ";
        }

        if (indentation.Equals("tab", StringComparison.OrdinalIgnoreCase) ||
            indentation.Equals("tabs", StringComparison.OrdinalIgnoreCase) ||
            indentation.Equals("\\t", StringComparison.OrdinalIgnoreCase))
        {
            return "\t";
        }

        if (indentation.Equals("space", StringComparison.OrdinalIgnoreCase) ||
            indentation.Equals("spaces", StringComparison.OrdinalIgnoreCase))
        {
            return "  ";
        }

        if (int.TryParse(indentation, out var spaceCount))
        {
            if (spaceCount < 0)
            {
                throw new ArgumentException(
                    $"Invalid indentation value '{indentation}'. Number of spaces cannot be negative.");
            }

            return new string(' ', spaceCount);
        }

        throw new ArgumentException(
            $"Invalid indentation value '{indentation}'. Use 'tab', a number of spaces (e.g. '4'), or omit to use the default of two spaces.");
    }

    public bool IsProjectSource
    {
        get
        {
            return TryGetProjectPath(out _);
        }
    }

    bool TryGetProjectPath([NotNullWhen(true)] out string? projectPath)
    {
        if (Path.GetExtension(SourcePath).Equals(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            projectPath = SourcePath;
            return true;
        }

        var paths = Directory.GetFiles(SourcePath, "*.csproj", SearchOption.TopDirectoryOnly);
        if (paths.Length != 0)
        {
            return !string.IsNullOrEmpty(projectPath = paths.SingleOrDefault());
        }

        projectPath = null;
        return false;
    }

    public DirectoryCompilerOptions ToDirectoryCompilerOptions() => new()
    {
        SourceFolder = SourcePath,
        OutputFolder = OutputPath,
        FormatCode = Format,
        IncludeDocumentation = IncludeDocumentation,
        FileExtension = FileExtension,
        XmlWriterSettings = XmlWriterSettings,
        RawXml = RawXml,
    };

    public ProjectCompilerOptions ToProjectCompilerOptions() => new()
    {
        ProjectPath =
            TryGetProjectPath(out var projectPath)
                ? projectPath
                : throw new InvalidOperationException("Project path not found"),
        OutputFolder = OutputPath,
        FormatCode = Format,
        IncludeDocumentation = IncludeDocumentation,
        FileExtension = FileExtension,
        XmlWriterSettings = XmlWriterSettings,
        RawXml = RawXml,
    };
}