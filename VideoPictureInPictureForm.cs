using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Rhino;

namespace MediaViewer
{
    public class VideoPictureInPictureForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int x,
            int y,
            int width,
            int height,
            uint flags);

        private const int WmNcLeftButtonDown = 0xA1;
        private const int HtCaption = 0x2;
        private const float AspectRatio = 16f / 9f;
        private const uint SwpNoSize = 0x0001;
        private const uint SwpNoMove = 0x0002;
        private const uint SwpNoActivate = 0x0010;

        private static readonly IntPtr HwndTopmost = new IntPtr(-1);
        private static readonly IntPtr HwndNotTopmost = new IntPtr(-2);

        private readonly string videoId;
        private readonly YouTubePlayerControl videoPlayer;
        private readonly Button closeButton;
        private readonly Button dragHandleButton;
        private readonly Panel dragPanel;
        private readonly Panel resizeHandle;
        private readonly Timer controlVisibilityTimer;
        private readonly Timer rhinoActiveCheckTimer;
        private readonly Timer initialFadeTimer;
        private readonly IntPtr rhinoWindowHandle;
        private bool isResizing;
        private Point resizeStartPoint;
        private Size resizeStartSize;

        public VideoPictureInPictureForm(string videoId, Color backgroundColor)
        {
            this.videoId = videoId ?? throw new ArgumentNullException(nameof(videoId));

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(400, (int)(400 / AspectRatio));
            MinimumSize = new Size(200, (int)(200 / AspectRatio));
            ShowInTaskbar = false;
            DoubleBuffered = true;
            BackColor = backgroundColor;
            Padding = new Padding(2);

            rhinoWindowHandle = RhinoApp.MainWindowHandle();

            videoPlayer = new YouTubePlayerControl
            {
                Dock = DockStyle.Fill
            };
            videoPlayer.SetTheme(
                backgroundColor,
                backgroundColor.GetBrightness() > 0.5f ? Color.DimGray : Color.Gainsboro);

            closeButton = CreateOverlayButton("×", Cursors.Hand);
            closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            closeButton.Location = new Point(Width - 30, 6);
            closeButton.Click += (sender, args) => Close();

            dragHandleButton = CreateOverlayButton("≡", Cursors.SizeAll);
            dragHandleButton.Location = new Point(6, 6);
            dragHandleButton.MouseDown += BeginDrag;

            dragPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 40,
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeAll,
                Visible = false
            };
            dragPanel.MouseDown += BeginDrag;

            resizeHandle = new Panel
            {
                Size = new Size(16, 16),
                Location = new Point(Width - 16, Height - 16),
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeNWSE,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Visible = false
            };
            resizeHandle.MouseDown += ResizeHandle_MouseDown;
            resizeHandle.MouseMove += ResizeHandle_MouseMove;
            resizeHandle.MouseUp += ResizeHandle_MouseUp;

            Controls.Add(videoPlayer);
            Controls.Add(dragPanel);
            Controls.Add(closeButton);
            Controls.Add(dragHandleButton);
            Controls.Add(resizeHandle);
            BringOverlayControlsToFront();

            controlVisibilityTimer = new Timer { Interval = 50 };
            controlVisibilityTimer.Tick += ControlVisibilityTimer_Tick;
            controlVisibilityTimer.Start();

            rhinoActiveCheckTimer = new Timer { Interval = 200 };
            rhinoActiveCheckTimer.Tick += CheckRhinoActiveState;
            rhinoActiveCheckTimer.Start();

            initialFadeTimer = new Timer { Interval = 3000 };
            initialFadeTimer.Tick += InitialFadeTimer_Tick;
            initialFadeTimer.Start();

            UpdateControlVisibility(true);
            UpdateWindowZOrder(IsRhinoActive());
        }

        private static Button CreateOverlayButton(string text, Cursor cursor)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Cursor = cursor,
                Visible = false
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            await videoPlayer.LoadVideoAsync(videoId);
        }

        private void BeginDrag(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            ReleaseCapture();
            SendMessage(Handle, WmNcLeftButtonDown, HtCaption, 0);
        }

        private void ControlVisibilityTimer_Tick(object sender, EventArgs e)
        {
            if (!IsDisposed && Visible)
            {
                UpdateControlVisibility(ClientRectangle.Contains(PointToClient(Cursor.Position)));
            }
        }

        private void InitialFadeTimer_Tick(object sender, EventArgs e)
        {
            initialFadeTimer.Stop();
            UpdateControlVisibility(false);
        }

        private void UpdateControlVisibility(bool visible)
        {
            closeButton.Visible = visible;
            dragHandleButton.Visible = visible;
            dragPanel.Visible = visible;
            resizeHandle.Visible = visible;

            if (visible)
            {
                BringOverlayControlsToFront();
            }
        }

        private void BringOverlayControlsToFront()
        {
            dragPanel.BringToFront();
            closeButton.BringToFront();
            dragHandleButton.BringToFront();
            resizeHandle.BringToFront();
        }

        private bool IsRhinoActive()
        {
            return PipNativeMethods.GetForegroundWindow() == rhinoWindowHandle;
        }

        private void CheckRhinoActiveState(object sender, EventArgs e)
        {
            if (!IsDisposed && Visible)
            {
                UpdateWindowZOrder(IsRhinoActive());
            }
        }

        private void UpdateWindowZOrder(bool isRhinoActive)
        {
            SetWindowPos(
                Handle,
                isRhinoActive ? HwndTopmost : HwndNotTopmost,
                0,
                0,
                0,
                0,
                SwpNoSize | SwpNoMove | SwpNoActivate);
        }

        private void ResizeHandle_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isResizing = true;
                resizeStartPoint = PointToScreen(e.Location);
                resizeStartSize = Size;
                SuspendLayout();
            }
        }

        private void ResizeHandle_MouseMove(object sender, MouseEventArgs e)
        {
            if (!isResizing)
            {
                return;
            }

            Point currentPosition = PointToScreen(e.Location);
            int newWidth = resizeStartSize.Width + currentPosition.X - resizeStartPoint.X;
            if (newWidth >= MinimumSize.Width)
            {
                Size = new Size(newWidth, (int)(newWidth / AspectRatio));
            }
        }

        private void ResizeHandle_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && isResizing)
            {
                isResizing = false;
                ResumeLayout();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                controlVisibilityTimer.Stop();
                controlVisibilityTimer.Dispose();
                rhinoActiveCheckTimer.Stop();
                rhinoActiveCheckTimer.Dispose();
                initialFadeTimer.Stop();
                initialFadeTimer.Dispose();
                videoPlayer.Stop();
            }

            base.Dispose(disposing);
        }

        protected override void WndProc(ref Message message)
        {
            const int WmNcHitTest = 0x84;
            if (message.Msg == WmNcHitTest)
            {
                Point cursorPosition = PointToClient(Cursor.Position);
                if (cursorPosition.Y < 40 &&
                    !closeButton.Bounds.Contains(cursorPosition) &&
                    !resizeHandle.Bounds.Contains(cursorPosition))
                {
                    message.Result = (IntPtr)HtCaption;
                    return;
                }
            }

            base.WndProc(ref message);
        }
    }

    internal static class PipNativeMethods
    {
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();
    }
}
