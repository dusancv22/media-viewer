using System;
using System.Drawing;

namespace MediaViewer.Core
{
    public static class YouTubeEmbedPageBuilder
    {
        public const string AppOrigin = "https://app.media-viewer.invalid";

        public static string CreatePlayerPage(string videoId, Color backgroundColor)
        {
            if (!YouTubeVideoIdParser.TryParse(videoId, out string parsedId) ||
                !string.Equals(videoId, parsedId, StringComparison.Ordinal))
            {
                throw new ArgumentException("A valid YouTube video ID is required.", nameof(videoId));
            }

            string color = ToCssColor(backgroundColor);

            return $@"<!DOCTYPE html>
<html>
<head>
  <meta charset='utf-8'>
  <meta http-equiv='Content-Security-Policy' content=""default-src 'none'; frame-src https://www.youtube-nocookie.com; script-src 'unsafe-inline' https://www.youtube.com https://s.ytimg.com; style-src 'unsafe-inline'"">
  <meta name='referrer' content='strict-origin-when-cross-origin'>
  <style>
    html, body {{ margin: 0; width: 100%; height: 100%; overflow: hidden; background: {color}; }}
    body {{ display: flex; align-items: center; justify-content: center; }}
    .video-container {{ position: relative; width: 100%; max-width: 1200px; aspect-ratio: 16 / 9; }}
    iframe {{ position: absolute; inset: 0; width: 100%; height: 100%; border: 0; }}
  </style>
</head>
<body>
  <div class='video-container'>
    <iframe id='player'
      src='https://www.youtube-nocookie.com/embed/{parsedId}?enablejsapi=1&amp;origin=https%3A%2F%2Fapp.media-viewer.invalid&amp;rel=0&amp;playsinline=1'
      title='YouTube video player'
      allow='autoplay; encrypted-media; picture-in-picture; fullscreen'
      referrerpolicy='strict-origin-when-cross-origin'
      allowfullscreen></iframe>
  </div>
  <script src='https://www.youtube.com/iframe_api'></script>
  <script>
    var player;
    function notifyHost(message) {{
      if (window.chrome && window.chrome.webview) {{
        window.chrome.webview.postMessage(message);
      }}
    }}
    function onYouTubeIframeAPIReady() {{
      player = new YT.Player('player', {{
        events: {{
          onReady: function () {{ notifyHost('ready:{parsedId}'); }},
          onError: function (event) {{ notifyHost('error:{parsedId}:' + event.data); }}
        }}
      }});
    }}
    window.addEventListener('error', function () {{ notifyHost('error:{parsedId}:api'); }});
  </script>
</body>
</html>";
        }

        public static string CreateBlankPage(Color backgroundColor)
        {
            string color = ToCssColor(backgroundColor);
            return $@"<!DOCTYPE html>
<html><head><meta charset='utf-8'><style>
html, body {{ margin: 0; width: 100%; height: 100%; background: {color}; }}
</style></head><body></body></html>";
        }

        private static string ToCssColor(Color color)
        {
            return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }
}
