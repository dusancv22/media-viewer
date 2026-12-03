using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MediaViewer.Core;
using Microsoft.Web.WebView2.Core;

namespace MediaViewer
{
    /// <summary>
    /// Plays one YouTube video through WebView2.
    /// </summary>
    /// <remarks>
    /// The browser is hosted with <see cref="CoreWebView2Controller"/> on the
    /// Microsoft.Web.WebView2.Core assembly that Rhino 8 preloads, instead of the
    /// WinForms WebView2 wrapper. Rhino and other plug-ins share one assembly load
    /// context, so a wrapper loaded by another plug-in can expect a newer Core than
    /// Rhino's and fail to start. Browser data lives in a per-user folder because the
    /// WebView2 default (next to Rhino.exe in Program Files) is not writable.
    /// </remarks>
    public sealed class YouTubePlayerControl : UserControl
    {
        private const string PlayerPageUrl = YouTubeEmbedPageBuilder.AppOrigin + "/player";
        private const int LoadTimeoutMilliseconds = 20000;
        private const uint EscapeVirtualKey = 0x1B;

        private static Task<CoreWebView2Environment>? sharedEnvironment;

        private readonly Panel browserHost;
        private readonly Label statusLabel;
        private readonly Timer loadTimeoutTimer;
        private CoreWebView2Environment? environment;
        private CoreWebView2Controller? controller;
        private Task? initializationTask;
        private Form? positionSource;
        private string currentHtml;
        private int pageRevision;
        private bool restoreAfterHandleRecreation;
        private bool disposed;

        public YouTubePlayerControl()
        {
            BackColor = Color.FromArgb(233, 235, 239);

            browserHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = BackColor
            };
            browserHost.SizeChanged += (sender, args) => UpdateBrowserBounds();
            browserHost.HandleCreated += BrowserHost_HandleCreated;
            browserHost.HandleDestroyed += BrowserHost_HandleDestroyed;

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
            Controls.Add(browserHost);
            Controls.Add(statusLabel);
            statusLabel.BringToFront();
        }

        public string CurrentVideoId { get; private set; } = string.Empty;

        public event EventHandler? EscapeRequested;

        /// <summary>
        /// The per-user WebView2 data folder shared by every Media Viewer player.
        /// </summary>
        internal static string UserDataFolder => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MediaViewer",
            "WebView2");

        /// <summary>
        /// The live browser, or null when there is none or its process has gone.
        /// </summary>
        private CoreWebView2? Browser
        {
            get
            {
                if (controller == null)
                {
                    return null;
                }

                try
                {
                    return controller.CoreWebView2;
                }
                catch (Exception exception) when (IsClosedBrowserError(exception))
                {
                    return null;
                }
            }
        }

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
                if (controller != null && Browser == null)
                {
                    // The browser process ended without a ProcessFailed event: rebuild it.
                    CloseBrowser();
                }

                await EnsureInitializedAsync();
                if (disposed || CurrentVideoId != parsedId || Browser == null)
                {
                    // When the host window was recreated during start-up, the browser is
                    // rebuilt and the page loaded as soon as the new window exists.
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
            NavigateToCurrentPage();
        }

        public void SetTheme(Color backgroundColor, Color foregroundColor)
        {
            BackColor = backgroundColor;
            browserHost.BackColor = backgroundColor;
            statusLabel.BackColor = backgroundColor;
            statusLabel.ForeColor = foregroundColor;
            WithController(browser => browser.DefaultBackgroundColor = backgroundColor);

            if (CurrentVideoId.Length == 0)
            {
                currentHtml = YouTubeEmbedPageBuilder.CreateBlankPage(backgroundColor);
                NavigateToCurrentPage();
            }
            else
            {
                UpdateDocumentBackgroundAsync(backgroundColor);
            }
        }

        private static Task<CoreWebView2Environment> GetEnvironmentAsync()
        {
            if (sharedEnvironment == null || sharedEnvironment.IsFaulted || sharedEnvironment.IsCanceled)
            {
                sharedEnvironment = CoreWebView2Environment.CreateAsync(null, UserDataFolder, null);
            }

            return sharedEnvironment;
        }

        private static bool IsClosedBrowserError(Exception exception)
        {
            return exception is InvalidOperationException ||
                   exception is COMException ||
                   exception is NullReferenceException;
        }

        private async Task EnsureInitializedAsync()
        {
            if (initializationTask == null || initializationTask.IsFaulted || initializationTask.IsCanceled)
            {
                initializationTask = InitializeBrowserAsync();
            }

            await initializationTask;
        }

        private async Task InitializeBrowserAsync()
        {
            CoreWebView2Controller? created = null;
            CoreWebView2Environment? createdIn = null;

            for (int attempt = 0; attempt < 2 && created == null; attempt++)
            {
                Task<CoreWebView2Environment> environmentTask = GetEnvironmentAsync();
                CoreWebView2Environment candidate = await environmentTask;
                if (disposed)
                {
                    return;
                }

                IntPtr hostHandle = browserHost.Handle;
                try
                {
                    created = await candidate.CreateCoreWebView2ControllerAsync(hostHandle);
                }
                catch (Exception) when (attempt == 0)
                {
                    // A cached environment can go stale, for example after a WebView2
                    // runtime update: discard it and try once more with a new one.
                    if (ReferenceEquals(sharedEnvironment, environmentTask))
                    {
                        sharedEnvironment = null;
                    }

                    continue;
                }

                if (disposed)
                {
                    TryClose(created);
                    return;
                }

                if (!browserHost.IsHandleCreated)
                {
                    // The host window went away during start-up; rebuild when it returns.
                    TryClose(created);
                    restoreAfterHandleRecreation = true;
                    return;
                }

                if (browserHost.Handle != hostHandle)
                {
                    // The host window was recreated during start-up; start again on the new one.
                    TryClose(created);
                    created = null;
                    continue;
                }

                createdIn = candidate;
            }

            if (created == null || createdIn == null)
            {
                throw new InvalidOperationException("The browser could not be created.");
            }

            try
            {
                ConfigureBrowser(created);
            }
            catch
            {
                TryClose(created);
                throw;
            }

            environment = createdIn;
            controller = created;
            UpdateBrowserBounds();
            WithController(browser => browser.IsVisible = Visible);
            if (ContainsFocus)
            {
                TryMoveFocus();
            }
        }

        private void ConfigureBrowser(CoreWebView2Controller created)
        {
            created.DefaultBackgroundColor = BackColor;
            created.AcceleratorKeyPressed += Controller_AcceleratorKeyPressed;
            created.MoveFocusRequested += Controller_MoveFocusRequested;

            CoreWebView2 browser = created.CoreWebView2;
            browser.Settings.AreDefaultContextMenusEnabled = false;
            browser.Settings.AreDevToolsEnabled = false;
            browser.Settings.AreBrowserAcceleratorKeysEnabled = false;
            browser.Settings.AreDefaultScriptDialogsEnabled = false;
            browser.Settings.IsStatusBarEnabled = false;
            browser.Settings.IsZoomControlEnabled = false;
            browser.Settings.AreHostObjectsAllowed = false;
            browser.Settings.IsWebMessageEnabled = true;

            browser.AddWebResourceRequestedFilter(
                YouTubeEmbedPageBuilder.AppOrigin + "/*",
                CoreWebView2WebResourceContext.Document);
            browser.WebResourceRequested += Browser_WebResourceRequested;
            browser.NavigationStarting += Browser_NavigationStarting;
            browser.NavigationCompleted += Browser_NavigationCompleted;
            browser.NewWindowRequested += Browser_NewWindowRequested;
            browser.WebMessageReceived += Browser_WebMessageReceived;
            browser.ProcessFailed += Browser_ProcessFailed;
        }

        private void NavigateToCurrentPage()
        {
            CoreWebView2? browser = Browser;
            if (browser == null)
            {
                return;
            }

            pageRevision++;
            try
            {
                browser.Navigate(PlayerPageUrl + "?revision=" + pageRevision);
            }
            catch (Exception exception) when (IsClosedBrowserError(exception))
            {
                CloseBrowser();
            }
        }

        /// <summary>
        /// Runs an action on the controller; a browser that has gone away is closed so the
        /// next load rebuilds it.
        /// </summary>
        private void WithController(Action<CoreWebView2Controller> action)
        {
            if (controller == null)
            {
                return;
            }

            try
            {
                action(controller);
            }
            catch (Exception exception) when (IsClosedBrowserError(exception))
            {
                CloseBrowser();
            }
        }

        private void UpdateBrowserBounds()
        {
            WithController(browser => browser.Bounds = browserHost.ClientRectangle);
        }

        private void TryMoveFocus()
        {
            WithController(browser => browser.MoveFocus(CoreWebView2MoveFocusReason.Programmatic));
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            WithController(browser => browser.IsVisible = Visible);
        }

        protected override void OnEnter(EventArgs e)
        {
            base.OnEnter(e);
            TryMoveFocus();
        }

        protected override void OnGotFocus(EventArgs e)
        {
            base.OnGotFocus(e);
            TryMoveFocus();
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);

            // WebView2 needs to know when its window moves on screen (for IME, accessibility
            // and native pop-ups); a picture-in-picture window moves its whole form.
            Form? form = FindForm();
            if (ReferenceEquals(form, positionSource))
            {
                return;
            }

            if (positionSource != null)
            {
                positionSource.LocationChanged -= PositionSource_LocationChanged;
            }

            positionSource = form;
            if (positionSource != null)
            {
                positionSource.LocationChanged += PositionSource_LocationChanged;
            }
        }

        private void PositionSource_LocationChanged(object? sender, EventArgs e)
        {
            WithController(browser => browser.NotifyParentWindowPositionChanged());
        }

        private void BrowserHost_HandleDestroyed(object? sender, EventArgs e)
        {
            // A browser cannot follow its window to a recreated handle: close it now and
            // rebuild it, with the current page, when the new handle exists. A start-up
            // still in progress notices the lost window itself.
            if (disposed || controller == null)
            {
                return;
            }

            restoreAfterHandleRecreation = true;
            CloseBrowser();
        }

        private void BrowserHost_HandleCreated(object? sender, EventArgs e)
        {
            if (disposed || !restoreAfterHandleRecreation)
            {
                return;
            }

            // Run outside the handle-creation call, which may itself be part of a start-up.
            browserHost.BeginInvoke(new Action(RestoreBrowserAsync));
        }

        private async void RestoreBrowserAsync()
        {
            if (disposed || !restoreAfterHandleRecreation)
            {
                return;
            }

            restoreAfterHandleRecreation = false;
            try
            {
                await EnsureInitializedAsync();
                if (!disposed)
                {
                    NavigateToCurrentPage();
                }
            }
            catch (Exception exception)
            {
                ShowError("The video player could not restart. " + exception.Message);
            }
        }

        private void Browser_WebResourceRequested(object? sender, CoreWebView2WebResourceRequestedEventArgs e)
        {
            if (environment == null ||
                !e.Request.Uri.StartsWith(PlayerPageUrl, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            byte[] bytes = Encoding.UTF8.GetBytes(currentHtml);
            e.Response = environment.CreateWebResourceResponse(
                new MemoryStream(bytes),
                200,
                "OK",
                "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
        }

        private void Browser_NavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
        {
            bool isAppPage = e.Uri.StartsWith(PlayerPageUrl, StringComparison.OrdinalIgnoreCase);
            bool isBlankPage = string.Equals(e.Uri, "about:blank", StringComparison.OrdinalIgnoreCase);
            if (!isAppPage && !isBlankPage)
            {
                e.Cancel = true;
                ShowError("Navigation outside the embedded YouTube player was blocked.");
            }
        }

        private void Browser_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (!e.IsSuccess && CurrentVideoId.Length > 0)
            {
                ShowError("The YouTube player page could not be loaded. Check your internet connection.");
            }
        }

        private void Browser_NewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true;
        }

        private void Browser_WebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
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

        private void Browser_ProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
        {
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
            {
                // The browser is gone for good; the next load creates a new one.
                CloseBrowser();
            }

            if (CurrentVideoId.Length > 0)
            {
                ShowError("The video player stopped unexpectedly. Load the video again to retry.");
            }
        }

        private void Controller_AcceleratorKeyPressed(object? sender, CoreWebView2AcceleratorKeyPressedEventArgs e)
        {
            if (e.VirtualKey != EscapeVirtualKey ||
                e.KeyEventKind != CoreWebView2KeyEventKind.KeyDown)
            {
                return;
            }

            e.Handled = true;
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

        private void Controller_MoveFocusRequested(object? sender, CoreWebView2MoveFocusRequestedEventArgs e)
        {
            // Tab and Shift+Tab leave the browser for the next or previous control.
            e.Handled = true;
            bool forward = e.Reason != CoreWebView2MoveFocusReason.Previous;
            if (!disposed && IsHandleCreated)
            {
                BeginInvoke(new Action(() => Parent?.SelectNextControl(this, forward, true, true, true)));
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
            CoreWebView2? browser = Browser;
            if (browser == null)
            {
                return;
            }

            try
            {
                string cssColor = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
                string script = "document.documentElement.style.backgroundColor='" + cssColor +
                                "'; document.body.style.backgroundColor='" + cssColor + "';";
                await browser.ExecuteScriptAsync(script);
            }
            catch (Exception exception) when (IsClosedBrowserError(exception))
            {
                // The page may be unloading, or the browser closing, while the theme changes.
            }
        }

        private static void TryClose(CoreWebView2Controller? closing)
        {
            if (closing == null)
            {
                return;
            }

            try
            {
                closing.Close();
            }
            catch (Exception exception) when (IsClosedBrowserError(exception))
            {
                // Already closed with its browser process.
            }
        }

        /// <summary>
        /// Closes the current browser, if any. Never throws: it runs from event handlers and
        /// from <see cref="Dispose(bool)"/>. Closing the controller also releases its event
        /// handlers.
        /// </summary>
        private void CloseBrowser()
        {
            CoreWebView2Controller? closing = controller;
            controller = null;
            initializationTask = null;
            TryClose(closing);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && !disposed)
            {
                disposed = true;
                loadTimeoutTimer.Stop();
                loadTimeoutTimer.Dispose();
                if (positionSource != null)
                {
                    positionSource.LocationChanged -= PositionSource_LocationChanged;
                    positionSource = null;
                }

                CloseBrowser();
            }

            base.Dispose(disposing);
        }
    }
}
