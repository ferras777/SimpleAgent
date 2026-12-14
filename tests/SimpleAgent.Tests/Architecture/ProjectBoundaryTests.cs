using System.Reflection;
using System.Xml.Linq;
using Xunit;

namespace SimpleAgent.Tests;

[Trait("Category", "Architecture")]
public sealed class ProjectBoundaryTests
{
    [Fact]
    public void EveryProjectHasExplicitDependencyAndPackageBoundaries()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "SimpleAgent.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var projects = Directory.EnumerateDirectories(Path.Combine(root.FullName, "src"))
            .SelectMany(directory => Directory.EnumerateFiles(directory, "*.csproj"))
            .ToDictionary(file => Path.GetFileNameWithoutExtension(file));
        Assert.Equal(_dependencies.Keys.Order(), projects.Keys.Order());
        foreach (var (name, path) in projects)
        {
            var project = XDocument.Load(path);
            var declared = project.Descendants("ProjectReference")
                .Select(reference => Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value));
            Assert.Empty(declared.Except(_dependencies[name]));
            var packages = project.Descendants("PackageReference").Select(item => item.Attribute("Include")!.Value);
            Assert.Empty(packages.Except(_packages[name]));

            // The desktop and stdio executables have their own output directories.
            if (name is "SealBot" or "ResearchMcp")
            {
                continue;
            }

            var compiled = Assembly.Load(name).GetReferencedAssemblies().Select(reference => reference.Name!);
            Assert.Empty(compiled.Where(projects.ContainsKey).Except(_dependencies[name]));
        }
    }

    private static readonly Dictionary<string, string[]> _dependencies = new()
    {
        ["ResearchMcp"] = [],
        ["ResearchMcp.Http"] = [],
        ["SealBot"] = ["SimpleAgent.Hosting"],
        ["SimpleAgent"] = ["SimpleAgent.Hosting", "SimpleAgent.Abstractions", "SimpleAgent.Models", "SimpleAgent.Logic", "SimpleAgent.OpenAI"],
        ["SimpleAgent.Abstractions"] = ["SimpleAgent.Models"],
        ["SimpleAgent.Hosting"] = ["SimpleAgent.Tools", "SimpleAgent.Abstractions", "SimpleAgent.Logic", "SimpleAgent.OpenAI", "SimpleAgent.Models"],
        ["SimpleAgent.Logic"] = ["SimpleAgent.Models", "SimpleAgent.Abstractions"],
        ["SimpleAgent.Models"] = [],
        ["SimpleAgent.OpenAI"] = ["SimpleAgent.Tools", "SimpleAgent.Models", "SimpleAgent.Abstractions"],
        ["SimpleAgent.Tools"] = ["SimpleAgent.Models", "SimpleAgent.Abstractions"],
    };

    private static readonly Dictionary<string, string[]> _packages = new()
    {
        ["ResearchMcp"] = ["Microsoft.Extensions.Hosting", "ModelContextProtocol"],
        ["ResearchMcp.Http"] = ["ModelContextProtocol.AspNetCore"],
        ["SealBot"] = ["Markdig"],
        ["SimpleAgent"] = ["Microsoft.Extensions.Hosting", "Spectre.Console"],
        ["SimpleAgent.Abstractions"] = [],
        ["SimpleAgent.Hosting"] = ["Microsoft.Extensions.Hosting", "ModelContextProtocol.Core", "Microsoft.Playwright", "SQLitePCLRaw.bundle_e_sqlite3", "AngleSharp", "DocumentFormat.OpenXml", "ExcelDataReader", "NAudio.Core", "NLayer", "PDFtoImage", "TesseractOCR", "Tesseract.Data.English", "PdfPig", "SkiaSharp", "SkiaSharp.NativeAssets.Linux.NoDependencies"],
        ["SimpleAgent.Logic"] = ["Microsoft.Extensions.Options", "Microsoft.Extensions.Logging.Abstractions"],
        ["SimpleAgent.Models"] = [],
        ["SimpleAgent.OpenAI"] = ["NAudio.Core", "Microsoft.Extensions.Options"],
        ["SimpleAgent.Tools"] = [],
    };
}
