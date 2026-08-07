using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MediaViewer.Core;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace MediaViewer
{
    public sealed class YouTubePlayerControl : UserControl
    {
        private const string PlayerPageUrl = YouTubeEmbedPageBuilder.AppOrigin + "/player";
        private const int LoadTimeoutMilliseconds = 20000;

        private readonly WebView2 webView;
        private readonly Label statusLabel;
        private readonly Timer loadTimeoutTimer;
        private Task? initializationTask;
        private string currentHtml;
        private int pageRevision;
        private bool coreEventsAttached;
        private bool disposed;

        public YouTubePlayerControl()
        {
            BackColor = Color.FromArgb(233, 235, 239);

            webView = new WebView2
            {
                Dock = DockStyle.Fill,
                DefaultBackgroundColor = BackColor
            };
            webView.KeyDown += WebView_KeyDown;

            statusLabel = new Label
            {
                Dock = DockStyle.Fill,
                BackColor = BackColor,
                ForeColor = Color.DimGray,
                TextAlign = ContentAlignment.MiddleCenter,
                Padding = new Padding(24),
                Visible = false
            };

            loadTimeoutTimer = new Timer { Interval = LoadTimeoutMilliseconds };
            loadTimeoutTimer.Tick += LoadTimeoutTimer_Tick;

            currentHtml = YouTubeEmbedPageBuilder.CreateBlankPage(BackColor);
            Controls.Add(webView);
            Controls.Add(statusLabel);
            statusLabel.BringToFront();
        }

        public string CurrentVideoId { get; private set; } = string.Empty;

        public event EventHandler? EscapeRequested;

        public async Task<bool> LoadVideoAsync(string videoId)
        {
            if (!YouTubeVideoIdParser.TryParse(videoId, out string parsedId) ||
                !string.Equals(videoId, parsedId, StringComparison.Ordinal))
            {
                ShowError("The YouTube video ID is invalid.");
                return false;
            }

            CurrentVideoId = parsedId;
            currentHtml = YouTubeEmbedPageBuilder.CreatePlayerPage(parsedId, BackColor);
            ShowStatus("Loading YouTube video...");

            try
            {
                await EnsureInitializedAsync();
                if (disposed || CurrentVideoId != parsedId)
                {
                    return false;
                }

                NavigateToCurrentPage();
                loadTimeoutTimer.Start();
                return true;
            }
            catch (WebView2RuntimeNotFoundException)
            {
                ShowError("Microsoft Edge WebView2 Runtime is required to play YouTube videos.");
            }
            catch (Exception exception)
            {
                ShowError("The video player could not start. " + exception.Message);
            }

            CurrentVideoId = string.Empty;
            return false;
        }

        public void Stop()
        {
            CurrentVideoId = string.Empty;
            loadTimeoutTimer.Stop();
            currentHtml = YouTubeEmbedPageBuilder.CreateBlankPage(BackColor);
            statusLabel.Visible = false;

            if (webView.CoreWebView2 != null)
            {
                NavigateToCurrentPage();
            }
        }

        public void SetTheme(Color backgroundColor, Color foregroundColor)
        {
            BackColor = backgroundColor;
            webView.DefaultBackgroundColor = backgroundColor;
            statusLabel.BackColor = backgroundColor;
            statusLabel.ForeColor = foregroundColor;

            if (CurrentVideoId.Length == 0)
            {
                currentHtml = YouTubeEmbedPageBuilder.CreateBlankPage(backgroundColor);
                if (webView.CoreWebView2 != null)
                {
                    NavigateToCurrentPage();
                }
            }
            else if (webView.CoreWebView2 != null)
            {
                UpdateDocumentBackgroundAsync(backgroundColor);
            }
        }

        private async Task EnsureInitializedAsync()
        {
            if (initializationTask == null)
            {
                initializationTask = InitializeCoreAsync();
            }

            await initializationTask;
        }

        private async Task InitializeCoreAsync()
        {
            await webView.EnsureCoreWebView2Async();
            if (disposed)
            {
                return;
            }

            CoreWebView2 core = webView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.AreDefaultScriptDialogsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsWebMessageEnabled = true;

            core.AddWebResourceRequestedFilter(
                YouTubeEmbedPageBuilder.AppOrigin + "/*",
                CoreWebView2WebResourceContext.Document);
            core.WebResourceRequested += Core_WebResourceRequested;
            core.NavigationStarting += Core_NavigationStarting;
            core.NavigationCompleted += Core_NavigationCompleted;
            core.NewWindowRequested += Core_NewWindowRequested;
            core.WebMessageReceived += Core_WebMessageReceived;
            core.ProcessFailed += Core_ProcessFailed;
            coreEventsAttached = true;
        }

        private void NavigateToCurrentPage()
        {
            pageRevision++;
            webView.CoreWebView2.Navigate(PlayerPageUrl + "?revision=" + pageRevision);
        }

        private void Core_WebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            if (!e.Request.Uri.StartsWith(PlayerPageUrl, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(currentHtml);
            e.Response = webView.CoreWebView2.Environment.CreateWebResourceResponse(
                new MemoryStream(bytes),
                200,
                "OK",
                "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
        }

        private void Core_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            bool isAppPage = e.Uri.StartsWith(PlayerPageUrl, StringComparison.OrdinalIgnoreCase);
            bool isBlankPage = string.Equals(e.Uri, "about:blank", StringComparison.OrdinalIgnoreCase);
            if (!isAppPage && !isBlankPage)
            {
                e.Cancel = true;
                ShowError("Navigation outside the embedded YouTube player was blocked.");
            }
        }

        private void Core_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!e.IsSuccess && CurrentVideoId.Length > 0)
            {
                ShowError("The YouTube player page could not be loaded. Check your internet connection.");
            }
        }

        private void Core_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
        }

        private void Core_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            string message;
            try
            {
                message = e.TryGetWebMessageAsString();
            }
            catch (ArgumentException)
            {
                return;
            }

            if (CurrentVideoId.Length == 0)
            {
                return;
            }

            string readyMessage = "ready:" + CurrentVideoId;
            string errorPrefix = "error:" + CurrentVideoId + ":";
            if (string.Equals(message, readyMessage, StringComparison.Ordinal))
            {
                loadTimeoutTimer.Stop();
                statusLabel.Visible = false;
            }
            else if (message.StartsWith(errorPrefix, StringComparison.Ordinal))
            {
                ShowError(GetPlayerErrorMessage(message.Substring(errorPrefix.Length)));
            }
        }

        private void Core_ProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
        {
            if (CurrentVideoId.Length > 0)
            {
                ShowError("The video player stopped unexpectedly. Load the video again to retry.");
            }
        }

        private void WebView_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Escape)
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;
            if (!disposed && IsHandleCreated)
            {
                BeginInvoke(new Action(() =>
                {
                    if (!disposed)
                    {
                        EscapeRequested?.Invoke(this, EventArgs.Empty);
                    }
                }));
            }
        }

        private void LoadTimeoutTimer_Tick(object? sender, EventArgs e)
        {
            loadTimeoutTimer.Stop();
            if (CurrentVideoId.Length > 0)
            {
                ShowError("The YouTube player did not respond. Check your internet connection and try again.");
            }
        }

        private void ShowStatus(string message)
        {
            if (disposed)
            {
                return;
            }

            loadTimeoutTimer.Stop();
            statusLabel.Text = message;
            statusLabel.Visible = true;
            statusLabel.BringToFront();
        }

        private void ShowError(string message)
        {
            ShowStatus(message);
        }

        private static string GetPlayerErrorMessage(string errorCode)
        {
            switch (errorCode)
            {
                case "2":
                    return "The YouTube video ID is invalid.";
                case "5":
                    return "This video cannot be played in the embedded HTML5 player.";
                case "100":
                    return "This video is unavailable, private, or has been removed.";
                case "101":
                case "150":
                    return "The video owner does not allow embedded playback.";
                case "153":
                    return "YouTube could not identify this embedded player request.";
                default:
                    return "YouTube could not load this video (error " + errorCode + ").";
            }
        }

        private async void UpdateDocumentBackgroundAsync(Color color)
        {
            try
            {
                string cssColor = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
                string script = "document.documentElement.style.backgroundColor='" + cssColor +
                                "'; document.body.style.backgroundColor='" + cssColor + "';";
                await webView.ExecuteScriptAsync(script);
            }
            catch (InvalidOperationException)
            {
                // The page may be unloading while the theme changes.
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                loadTimeoutTimer.Stop();
                loadTimeoutTimer.Dispose();

                if (coreEventsAttached && webView.CoreWebView2 != null)
                {
                    CoreWebView2 core = webView.CoreWebView2;
                    core.WebResourceRequested -= Core_WebResourceRequested;
                    core.NavigationStarting -= Core_NavigationStarting;
                    core.NavigationCompleted -= Core_NavigationCompleted;
                    core.NewWindowRequested -= Core_NewWindowRequested;
                    core.WebMessageReceived -= Core_WebMessageReceived;
                    core.ProcessFailed -= Core_ProcessFailed;
                }
            }

            base.Dispose(disposing);
        }
    }
}
