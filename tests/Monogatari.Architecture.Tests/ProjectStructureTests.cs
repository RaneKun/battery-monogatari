using System.Xml.Linq;

namespace Monogatari.Architecture.Tests;

public sealed class ProjectStructureTests
{
    private static readonly string[] _projectFolders = ["src", "tests"];

    [Fact]
    public void ProjectReferences_EveryProject_StaysWithinTheAllowedList()
    {
        var allowedByProject = AllowedReferences();
        var violations = new List<string>();

        foreach (var project in EnumerateProjects())
        {
            var name = Path.GetFileNameWithoutExtension(project);

            if (string.Equals(name, "Monogatari.Architecture.Tests", StringComparison.Ordinal))
            {
                continue;
            }

            if (!TryGetAllowedReferences(name, allowedByProject, out var allowed))
            {
                violations.Add($"{name} is not in the architecture table. Add it to this test and to Handbook section 2.4.");
                continue;
            }

            foreach (var reference in AttributeValues(project, "ProjectReference", "Include").Select(NameOfProject))
            {
                if (!allowed.Contains(reference, StringComparer.Ordinal))
                {
                    violations.Add($"{name} references {reference}, which Handbook section 2.4 does not allow.");
                }
            }
        }

        violations.ShouldBeEmpty();
    }

    [Fact]
    public void PackageReferences_Avalonia_AppearsOnlyInTheAppProjects()
    {
        var violations = new List<string>();

        foreach (var project in EnumerateProjects())
        {
            var name = Path.GetFileNameWithoutExtension(project);
            var isAppProject = string.Equals(name, "Monogatari.App", StringComparison.Ordinal)
                || string.Equals(name, "Monogatari.App.Tests", StringComparison.Ordinal);

            foreach (var package in AttributeValues(project, "PackageReference", "Include"))
            {
                if (!isAppProject && package.StartsWith("Avalonia", StringComparison.OrdinalIgnoreCase))
                {
                    violations.Add($"{name} references {package}. Avalonia belongs only in Monogatari.App.");
                }
            }
        }

        violations.ShouldBeEmpty();
    }

    [Fact]
    public void PackageReferences_CsWin32_AppearsOnlyWhereWin32CallsAreAllowed()
    {
        string[] allowedProjects =
        [
            "Monogatari.Providers.Windows",
            "Monogatari.Providers.Devices",
            "Monogatari.Diagnostics",
            "Monogatari.Collector",
            "Monogatari.App",
        ];
        var violations = new List<string>();

        foreach (var project in EnumerateProjects())
        {
            var name = Path.GetFileNameWithoutExtension(project);

            foreach (var package in AttributeValues(project, "PackageReference", "Include"))
            {
                if (string.Equals(package, "Microsoft.Windows.CsWin32", StringComparison.OrdinalIgnoreCase)
                    && !allowedProjects.Contains(name, StringComparer.Ordinal))
                {
                    violations.Add($"{name} references {package}. Win32 calls belong in Providers.*, Diagnostics, Collector and App.");
                }
            }
        }

        violations.ShouldBeEmpty();
    }

    private static Dictionary<string, string[]> AllowedReferences()
    {
        string[] coreOnly = ["Monogatari.Core"];

        return new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["Monogatari.Core"] = [],
            ["Monogatari.Themes"] = coreOnly,
            ["Monogatari.Analytics"] = coreOnly,
            ["Monogatari.Storage"] = coreOnly,
            ["Monogatari.Reports"] = coreOnly,
            ["Monogatari.Charts"] = coreOnly,
            ["Monogatari.Export"] = ["Monogatari.Core", "Monogatari.Charts", "Monogatari.Themes"],
            ["Monogatari.Providers.Windows"] = coreOnly,
            ["Monogatari.Providers.Devices"] = coreOnly,
            ["Monogatari.Diagnostics"] = ["Monogatari.Core", "Monogatari.Providers.Windows", "Monogatari.Reports"],
            ["Monogatari.Collector"] = ["Monogatari.Core", "Monogatari.Providers.Windows", "Monogatari.Storage", "Monogatari.Analytics"],
            ["Monogatari.Probe"] = ["Monogatari.Core", "Monogatari.Providers.Windows", "Monogatari.Diagnostics"],
            ["Monogatari.App"] =
            [
                "Monogatari.Core",
                "Monogatari.Themes",
                "Monogatari.Analytics",
                "Monogatari.Storage",
                "Monogatari.Reports",
                "Monogatari.Charts",
                "Monogatari.Export",
                "Monogatari.Providers.Windows",
                "Monogatari.Providers.Devices",
                "Monogatari.Diagnostics",
                "Monogatari.Collector",
            ],
        };
    }

    private static bool TryGetAllowedReferences(string projectName, Dictionary<string, string[]> allowedByProject, out string[] allowed)
    {
        if (projectName.EndsWith(".Tests", StringComparison.Ordinal))
        {
            var subject = projectName[..^".Tests".Length];
            allowed = [subject, "Monogatari.Core"];
            return true;
        }

        return allowedByProject.TryGetValue(projectName, out allowed!);
    }

    private static string NameOfProject(string include)
    {
        return Path.GetFileNameWithoutExtension(include.Replace('\\', '/'));
    }

    private static IEnumerable<string> AttributeValues(string projectPath, string elementName, string attributeName)
    {
        return XDocument.Load(projectPath)
            .Descendants(elementName)
            .Select(element => (string?)element.Attribute(attributeName))
            .OfType<string>();
    }

    private static IEnumerable<string> EnumerateProjects()
    {
        var root = FindRepositoryRoot();

        return _projectFolders
            .Select(folder => Path.Combine(root, folder))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*.csproj", SearchOption.AllDirectories))
            .OrderBy(static path => path, StringComparer.Ordinal);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Monogatari.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Monogatari.slnx was not found above the test output folder.");
    }
}
