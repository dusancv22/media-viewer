using System;
using System.Drawing;
using MediaViewer.Core;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class YouTubeEmbedPageBuilderTests
    {
        [Fact]
        public void CreatePlayerPage_UsesPrivacyEnhancedEmbedAndRestrictedPermissions()
        {
            string html = YouTubeEmbedPageBuilder.CreatePlayerPage("dQw4w9WgXcQ", Color.FromArgb(10, 20, 30));

            Assert.Contains("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", html);
            Assert.Contains("#0A141E", html);
            Assert.Contains("onError", html);
            Assert.Contains("autoplay; encrypted-media; picture-in-picture; fullscreen", html);
            Assert.DoesNotContain("clipboard-write", html);
            Assert.DoesNotContain("accelerometer", html);
            Assert.DoesNotContain("gyroscope", html);
        }

        [Fact]
        public void CreatePlayerPage_RejectsUrlsAndInvalidIds()
        {
            Assert.Throws<ArgumentException>(() =>
                YouTubeEmbedPageBuilder.CreatePlayerPage("https://youtu.be/dQw4w9WgXcQ", Color.Black));
            Assert.Throws<ArgumentException>(() =>
                YouTubeEmbedPageBuilder.CreatePlayerPage("not-an-id", Color.Black));
        }

        [Fact]
        public void CreateBlankPage_ContainsOnlyTheThemedShell()
        {
            string html = YouTubeEmbedPageBuilder.CreateBlankPage(Color.White);

            Assert.Contains("#FFFFFF", html);
            Assert.DoesNotContain("iframe", html);
            Assert.DoesNotContain("youtube", html, StringComparison.OrdinalIgnoreCase);
        }
    }
}
