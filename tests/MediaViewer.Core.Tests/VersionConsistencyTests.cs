using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class VersionConsistencyTests
    {
        [Fact]
        public void Project_is_the_single_version_source_for_assembly_and_manifest()
        {
            string repositoryFiles = Path.Combine(System.AppContext.BaseDirectory, "Repository");
            string projectVersion = XDocument
                .Load(Path.Combine(repositoryFiles, "MediaViewer.csproj"))
                .Descendants("Version")
                .Single()
                .Value;

            string assemblyInfo = File.ReadAllText(Path.Combine(repositoryFiles, "AssemblyInfo.cs"));
            string manifestVersion = File
                .ReadLines(Path.Combine(repositoryFiles, "manifest.yml"))
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("version:"))
                .Select(line => line.Substring("version:".Length).Trim())
                .Single();

            Assert.Equal("2.0.0", projectVersion);
            Assert.DoesNotContain("AssemblyVersion", assemblyInfo);
            Assert.DoesNotContain("AssemblyFileVersion", assemblyInfo);
            Assert.Equal("$version", manifestVersion);
        }

        [Fact]
        public void Manifest_uses_supported_local_metadata_only()
        {
            string repositoryFiles = Path.Combine(System.AppContext.BaseDirectory, "Repository");
            string manifest = File.ReadAllText(Path.Combine(repositoryFiles, "manifest.yml"));

            Assert.Contains("icon: icon.png", manifest);
            Assert.DoesNotContain("dependencies:", manifest);
            Assert.DoesNotContain("platform:", manifest);
            Assert.DoesNotContain("icon: http", manifest);
            Assert.True(File.Exists(Path.Combine(repositoryFiles, "icon.png")));
        }
    }
}
