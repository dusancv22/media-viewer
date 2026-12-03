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

        /// <summary>
        /// Rhino 8 loads its own Microsoft.Web.WebView2.Core 1.0.1938.49 before any plug-in,
        /// and the player hosts that Core directly. The WebView2 package must stay on that
        /// version, or the plug-in can call Core members Rhino's copy does not have.
        /// </summary>
        [Fact]
        public void WebView2_package_matches_the_core_assembly_Rhino_8_preloads()
        {
            string repositoryFiles = Path.Combine(System.AppContext.BaseDirectory, "Repository");
            string? webView2Version = XDocument
                .Load(Path.Combine(repositoryFiles, "MediaViewer.csproj"))
                .Descendants("PackageReference")
                .Single(reference => (string?)reference.Attribute("Include") == "Microsoft.Web.WebView2")
                .Attribute("Version")?
                .Value;

            Assert.Equal("1.0.1938.49", webView2Version);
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
