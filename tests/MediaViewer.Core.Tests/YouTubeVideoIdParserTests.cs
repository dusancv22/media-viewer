using MediaViewer.Core;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class YouTubeVideoIdParserTests
    {
        [Theory]
        [InlineData("dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        [InlineData("https://www.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        [InlineData("https://youtu.be/dQw4w9WgXcQ?t=10", "dQw4w9WgXcQ")]
        [InlineData("https://www.youtube.com/watch?list=PL123&v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        [InlineData("https://www.youtube.com/shorts/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        [InlineData("https://www.youtube.com/embed/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        [InlineData("https://www.youtube.com/live/dQw4w9WgXcQ?feature=share", "dQw4w9WgXcQ")]
        [InlineData("https://m.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        [InlineData("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        [InlineData("www.youtube.com/watch?v=dQw4w9WgXcQ", "dQw4w9WgXcQ")]
        public void TryParse_accepts_supported_video_references(string input, string expected)
        {
            bool parsed = YouTubeVideoIdParser.TryParse(input, out string actual);

            Assert.True(parsed);
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("too-short")]
        [InlineData("https://example.com/watch?v=dQw4w9WgXcQ")]
        [InlineData("https://notyoutube.com/watch?v=dQw4w9WgXcQ")]
        [InlineData("https://www.youtube.com/watch?v=invalid")]
        [InlineData("ftp://www.youtube.com/watch?v=dQw4w9WgXcQ")]
        public void TryParse_rejects_invalid_video_references(string? input)
        {
            bool parsed = YouTubeVideoIdParser.TryParse(input, out string videoId);

            Assert.False(parsed);
            Assert.Empty(videoId);
        }
    }
}
