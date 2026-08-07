using System;

namespace MediaViewer.Core
{
    public static class YouTubeVideoIdParser
    {
        private const int VideoIdLength = 11;

        public static bool TryParse(string? input, out string videoId)
        {
            videoId = string.Empty;

            if (input == null)
            {
                return false;
            }

            string candidate = input.Trim();
            if (candidate.Length == 0)
            {
                return false;
            }

            if (IsValidVideoId(candidate))
            {
                videoId = candidate;
                return true;
            }

            if (!candidate.Contains("://"))
            {
                candidate = "https://" + candidate;
            }

            Uri? uri;
            if (!Uri.TryCreate(candidate, UriKind.Absolute, out uri) ||
                !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string host = uri.Host.ToLowerInvariant();
            string extractedId = string.Empty;

            if (host == "youtu.be" || host == "www.youtu.be")
            {
                extractedId = GetPathSegment(uri, 0);
            }
            else if (IsYouTubeHost(host))
            {
                string firstSegment = GetPathSegment(uri, 0);
                if (string.Equals(firstSegment, "watch", StringComparison.OrdinalIgnoreCase))
                {
                    extractedId = GetQueryParameter(uri.Query, "v");
                }
                else if (string.Equals(firstSegment, "embed", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(firstSegment, "shorts", StringComparison.OrdinalIgnoreCase) ||
                         string.Equals(firstSegment, "live", StringComparison.OrdinalIgnoreCase))
                {
                    extractedId = GetPathSegment(uri, 1);
                }
            }

            if (!IsValidVideoId(extractedId))
            {
                return false;
            }

            videoId = extractedId;
            return true;
        }

        private static bool IsYouTubeHost(string host)
        {
            return host == "youtube.com" ||
                   host == "www.youtube.com" ||
                   host == "m.youtube.com" ||
                   host == "music.youtube.com" ||
                   host == "youtube-nocookie.com" ||
                   host == "www.youtube-nocookie.com";
        }

        private static bool IsValidVideoId(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length != VideoIdLength)
            {
                return false;
            }

            for (int index = 0; index < value.Length; index++)
            {
                char character = value[index];
                if (!char.IsLetterOrDigit(character) && character != '_' && character != '-')
                {
                    return false;
                }
            }

            return true;
        }

        private static string GetPathSegment(Uri uri, int index)
        {
            string[] segments = uri.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            return index >= 0 && index < segments.Length
                ? Uri.UnescapeDataString(segments[index])
                : string.Empty;
        }

        private static string GetQueryParameter(string query, string name)
        {
            if (string.IsNullOrEmpty(query))
            {
                return string.Empty;
            }

            string trimmedQuery = query[0] == '?' ? query.Substring(1) : query;
            string[] pairs = trimmedQuery.Split('&');

            foreach (string pair in pairs)
            {
                string[] parts = pair.Split(new[] { '=' }, 2);
                string key = Uri.UnescapeDataString(parts[0].Replace("+", " "));
                if (!string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return parts.Length == 2
                    ? Uri.UnescapeDataString(parts[1].Replace("+", " "))
                    : string.Empty;
            }

            return string.Empty;
        }
    }
}
