using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class PanelLifecycleMetadataTests
    {
        [Fact]
        public void Panel_and_plugin_have_distinct_stable_ids()
        {
            string repositoryFiles = Path.Combine(AppContext.BaseDirectory, "Repository");
            string assemblyInfo = File.ReadAllText(Path.Combine(repositoryFiles, "AssemblyInfo.cs"));
            string panelSource = File.ReadAllText(Path.Combine(repositoryFiles, "MediaViewerPanel.cs"));

            Guid pluginId = ReadGuid(assemblyInfo, @"assembly:\s*Guid\(""([^""]+)""\)");
            Guid panelId = ReadGuid(
                panelSource,
                @"Guid\(""([^""]+)""\)\]\s*public class MediaViewerPanelHost");

            Assert.NotEqual(Guid.Empty, pluginId);
            Assert.NotEqual(Guid.Empty, panelId);
            Assert.NotEqual(pluginId, panelId);
        }

        [Fact]
        public void Panel_is_registered_as_system_wide_without_a_manual_singleton()
        {
            string repositoryFiles = Path.Combine(AppContext.BaseDirectory, "Repository");
            string pluginSource = File.ReadAllText(Path.Combine(repositoryFiles, "MediaViewerPlugin.cs"));
            string panelSource = File.ReadAllText(Path.Combine(repositoryFiles, "MediaViewerPanel.cs"));

            Assert.Contains("Rhino.UI.PanelType.System", pluginSource);
            Assert.Contains("typeof(MediaViewerPanelHost).GUID", panelSource);
            Assert.DoesNotContain("static MediaViewerPanelHost instance", panelSource);
            Assert.DoesNotContain("documentSerialNumber", panelSource);
        }

        [Fact]
        public void Panel_does_not_run_navigation_layout_during_partial_construction()
        {
            string repositoryFiles = Path.Combine(AppContext.BaseDirectory, "Repository");
            string panelSource = File.ReadAllText(Path.Combine(repositoryFiles, "MediaViewerPanel.cs"));

            Assert.DoesNotContain("protected override void OnResize", panelSource);
            Assert.Contains("contentPanel.Resize +=", panelSource);
        }

        [Fact]
        public void Rhino_uses_the_original_How_to_Rhino_icon_resources()
        {
            string repositoryFiles = Path.Combine(AppContext.BaseDirectory, "Repository");
            string pluginSource = File.ReadAllText(Path.Combine(repositoryFiles, "MediaViewerPlugin.cs"));
            string assemblyInfo = File.ReadAllText(Path.Combine(repositoryFiles, "AssemblyInfo.cs"));

            Assert.Contains("MediaViewer.Resources.plugin-utility16.ico", pluginSource);
            Assert.Contains("MediaViewer.Resources.plugin-utility24.ico", assemblyInfo);
            Assert.True(File.Exists(Path.Combine(repositoryFiles, "Resources", "plugin-utility16.ico")));
            Assert.True(File.Exists(Path.Combine(repositoryFiles, "Resources", "plugin-utility24.ico")));
        }

        private static Guid ReadGuid(string source, string pattern)
        {
            Match match = Regex.Match(source, pattern, RegexOptions.IgnoreCase);
            Assert.True(match.Success, "Expected GUID metadata was not found.");
            return Guid.Parse(match.Groups[1].Value);
        }
    }
}
