using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace HRManager.Tests.Unit.Versioning;

[Trait("Category", "Unit")]
public partial class ProjectVersioningTests
{
    [Fact]
    public void VersionManifestCoversEveryProjectAndMatchesProjectReferences()
    {
        var root = FindRepositoryRoot();
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "versioning", "versions.json")));
        Assert.Equal(1, manifest.RootElement.GetProperty("schemaVersion").GetInt32());
        var projects = manifest.RootElement.GetProperty("projects")
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value);

        var projectFiles = Directory.EnumerateDirectories(root, "HRManager.*")
            .SelectMany(directory => Directory.EnumerateFiles(directory, "*.csproj", SearchOption.TopDirectoryOnly))
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path)!, StringComparer.Ordinal);

        var missingProjects = projects.Keys.Except(projectFiles.Keys).Order(StringComparer.Ordinal).ToList();
        Assert.Equal(["HRManager.UI"], missingProjects);

        foreach (var (name, file) in projectFiles)
        {
            var entry = projects[name];
            var version = entry.GetProperty("version").GetString();
            Assert.Matches(VersionPattern(), version ?? string.Empty);

            var references = XDocument.Load(file)
                .Descendants()
                .Where(element => element.Name.LocalName == "ProjectReference")
                .Select(element => Path.GetFileNameWithoutExtension(
                    element.Attribute("Include")!.Value.Replace('\\', '/')))
                .ToHashSet(StringComparer.Ordinal);
            var compatibility = entry.GetProperty("compatibility")
                .EnumerateObject()
                .ToDictionary(property => property.Name, property => property.Value.GetString()!);

            Assert.Equal(references.Order(StringComparer.Ordinal), compatibility.Keys.Order(StringComparer.Ordinal));
            foreach (var (dependency, expectedVersion) in compatibility)
            {
                Assert.Equal(projects[dependency].GetProperty("version").GetString(), expectedVersion);
            }
        }

        Assert.Empty(projects["HRManager.UI"].GetProperty("compatibility").EnumerateObject());
    }

    [Fact]
    public void GeneratedBuildPropsAndAssembliesUseManifestVersions()
    {
        var root = FindRepositoryRoot();
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "versioning", "versions.json")));
        var versions = manifest.RootElement.GetProperty("projects")
            .EnumerateObject()
            .ToDictionary(
                property => property.Name,
                property => property.Value.GetProperty("version").GetString()!,
                StringComparer.Ordinal);

        var props = XDocument.Load(Path.Combine(root, "versioning", "versions.props"));
        var generatedVersions = props.Descendants("Version")
            .Select(element =>
            {
                var condition = element.Attribute("Condition")?.Value ?? string.Empty;
                var match = ProjectNamePattern().Match(condition);
                Assert.True(match.Success, $"Unexpected Version condition: {condition}");
                return (Project: match.Groups[1].Value, Version: element.Value);
            })
            .ToDictionary(item => item.Project, item => item.Version, StringComparer.Ordinal);
        Assert.Equal(versions, generatedVersions);

        var checkedAssemblies = 0;
        foreach (var (project, version) in versions)
        {
            var assemblyPath = Path.Combine(AppContext.BaseDirectory, project + ".dll");
            if (!File.Exists(assemblyPath))
                continue;

            checkedAssemblies++;
            var assemblyName = AssemblyName.GetAssemblyName(assemblyPath);
            var expected = Version.Parse(version);
            Assert.NotNull(assemblyName.Version);
            Assert.Equal(expected.Major, assemblyName.Version.Major);
            Assert.Equal(expected.Minor, assemblyName.Version.Minor);
            Assert.Equal(expected.Build, assemblyName.Version.Build);
        }

        Assert.True(checkedAssemblies > 0, "No versioned project assemblies found in the test output.");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "versioning", "versions.json")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root containing versioning/versions.json.");
    }

    [GeneratedRegex(@"^(0|[1-9]\d*)\.(0|[1-9]\d*)\.(0|[1-9]\d*)$")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"== '([^']+)'")]
    private static partial Regex ProjectNamePattern();
}
