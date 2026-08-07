using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class VersionConsistencyTests
    {
        [Fact]
        public void Project_assembly_and_manifest_versions_match()
        {
            string repositoryFiles = Path.Combine(System.AppContext.BaseDirectory, "Repository");
            string projectVersion = XDocument
                .Load(Path.Combine(repositoryFiles, "MediaViewer.csproj"))
                .Descendants("Version")
                .Single()
                .Value;

            string assemblyInfo = File.ReadAllText(Path.Combine(repositoryFiles, "AssemblyInfo.cs"));
            string assemblyVersion = Regex.Match(
                assemblyInfo,
                @"AssemblyVersion\(""([^""]+)""\)").Groups[1].Value;
            string assemblyFileVersion = Regex.Match(
                assemblyInfo,
                @"AssemblyFileVersion\(""([^""]+)""\)").Groups[1].Value;

            string manifestVersion = File
                .ReadLines(Path.Combine(repositoryFiles, "manifest.yml"))
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("version:"))
                .Select(line => line.Substring("version:".Length).Trim())
                .Single();

            Assert.Equal(projectVersion, assemblyVersion);
            Assert.Equal(projectVersion, assemblyFileVersion);
            Assert.Equal(projectVersion, manifestVersion);
        }
    }
}
