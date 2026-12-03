using System.IO;
using Xunit;

namespace MediaViewer.Core.Tests
{
    /// <summary>
    /// Guards the two WebView2 problems found when testing inside Rhino 8: a WinForms
    /// wrapper loaded by another plug-in expecting a newer Core than Rhino's, and a
    /// default browser data folder inside Program Files that is not writable.
    /// </summary>
    public class YouTubePlayerHostingTests
    {
        private static string ReadPlayerSource()
        {
            string repositoryFiles = Path.Combine(System.AppContext.BaseDirectory, "Repository");
            return File.ReadAllText(Path.Combine(repositoryFiles, "YouTubePlayerControl.cs"));
        }

        [Fact]
        public void Player_hosts_the_WebView2_core_directly_without_a_wrapper()
        {
            string source = ReadPlayerSource();

            Assert.DoesNotContain("Microsoft.Web.WebView2.WinForms", source);
            Assert.DoesNotContain("Microsoft.Web.WebView2.Wpf", source);
            Assert.Contains("CreateCoreWebView2ControllerAsync", source);
        }

        [Fact]
        public void Player_keeps_browser_data_in_a_per_user_folder()
        {
            string source = ReadPlayerSource();

            Assert.Contains("CoreWebView2Environment.CreateAsync(null, UserDataFolder, null)", source);
            Assert.Contains("Environment.SpecialFolder.LocalApplicationData", source);
        }
    }
}
