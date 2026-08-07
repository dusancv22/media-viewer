using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MediaViewer.Core;
using Rhino;

namespace MediaViewer
{
    public abstract class PictureInPictureFormBase : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WmNcLeftButtonDown = 0xA1;
        private const int HtCaption = 0x2;
        private const int WmDisplayChange = 0x007E;

        private readonly Timer controlVisibilityTimer;
        private readonly Timer initialFadeTimer;
        private readonly ToolTip toolTip;
        private bool isResizing;
        private Point resizeStartPoint;
        private Size resizeStartSize;
        private float resizeAspectRatio;

        protected PictureInPictureFormBase(float aspectRatio, Color backgroundColor)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            DoubleBuffered = true;
            KeyPreview = true;
            AutoScaleMode = AutoScaleMode.Dpi;
            BackColor = backgroundColor;
            Padding = new Padding(2);

            toolTip = new ToolTip
            {
                AutoPopDelay = 6000,
                InitialDelay = 400,
                ReshowDelay = 100,
                ShowAlways = true
            };

            CloseButton = new Button
            {
                Name = "ClosePictureInPictureButton",
                AccessibleName = "Close picture-in-picture",
                Text = "×",
                Size = new Size(24, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Visible = false,
                TabStop = true
            };
            CloseButton.FlatAppearance.BorderSize = 0;
            CloseButton.Click += (sender, args) => Close();
            toolTip.SetToolTip(CloseButton, "Close window (Esc)");

            ResizeHandle = new Panel
            {
                Name = "ResizePictureInPictureHandle",
                AccessibleName = "Resize picture-in-picture window",
                Size = new Size(16, 16),
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeNWSE,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Visible = false
            };
            ResizeHandle.MouseDown += ResizeHandle_MouseDown;
            ResizeHandle.MouseMove += ResizeHandle_MouseMove;
            ResizeHandle.MouseUp += ResizeHandle_MouseUp;
            toolTip.SetToolTip(ResizeHandle, "Drag to resize the window");

            Controls.Add(CloseButton);
            Controls.Add(ResizeHandle);

            controlVisibilityTimer = new Timer { Interval = 100 };
            controlVisibilityTimer.Tick += ControlVisibilityTimer_Tick;
            controlVisibilityTimer.Start();

            initialFadeTimer = new Timer { Interval = 3000 };
            initialFadeTimer.Tick += InitialFadeTimer_Tick;
            initialFadeTimer.Start();

            ConfigureAspectRatio(aspectRatio, resizeWindow: true);
            CloseButton.Visible = true;
            ResizeHandle.Visible = true;
            CloseButton.BringToFront();
            ResizeHandle.BringToFront();
        }

        protected Button CloseButton { get; }

        protected Panel ResizeHandle { get; }

        protected void SetToolTip(Control control, string text)
        {
            toolTip.SetToolTip(control, text);
        }

        public void ShowOwnedByRhino()
        {
            try
            {
                IntPtr ownerHandle = RhinoApp.MainWindowHandle();
                if (ownerHandle == IntPtr.Zero)
                {
                    Show();
                    return;
                }

                Show(new WindowHandle(ownerHandle));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        protected void ConfigureAspectRatio(
            float aspectRatio,
            bool resizeWindow,
            int preferredLongSide = 400)
        {
            if (aspectRatio <= 0f || float.IsNaN(aspectRatio) || float.IsInfinity(aspectRatio))
            {
                throw new ArgumentOutOfRangeException(nameof(aspectRatio));
            }

            resizeAspectRatio = aspectRatio;
            Rectangle workingArea = Screen.FromHandle(RhinoApp.MainWindowHandle()).WorkingArea;
            MinimumSize = WindowBoundsCalculator.CalculateAspectSize(aspectRatio, workingArea.Size, 200);

            if (resizeWindow)
            {
                Size = WindowBoundsCalculator.CalculateAspectSize(
                    aspectRatio,
                    workingArea.Size,
                    preferredLongSide);
            }
        }

        protected void BeginWindowDrag(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            ReleaseCapture();
            SendMessage(Handle, WmNcLeftButtonDown, HtCaption, 0);
        }

        protected virtual void SetOverlayVisibility(bool visible)
        {
            CloseButton.Visible = visible;
            ResizeHandle.Visible = visible;

            if (visible)
            {
                BringOverlayControlsToFront();
            }
        }

        protected virtual void BringOverlayControlsToFront()
        {
            CloseButton.BringToFront();
            ResizeHandle.BringToFront();
        }

        private void PositionBaseControls()
        {
            CloseButton.Location = new Point(ClientSize.Width - CloseButton.Width - 6, 6);
            ResizeHandle.Location = new Point(
                ClientSize.Width - ResizeHandle.Width,
                ClientSize.Height - ResizeHandle.Height);
        }

        protected void EnsureVisibleOnScreen()
        {
            Rectangle workingArea = Screen.FromRectangle(Bounds).WorkingArea;
            Rectangle visibleBounds = WindowBoundsCalculator.FitInsideWorkingArea(Bounds, workingArea);
            if (Bounds != visibleBounds)
            {
                Bounds = visibleBounds;
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            EnsureVisibleOnScreen();
            Activate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionBaseControls();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape)
            {
                Close();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void WndProc(ref Message message)
        {
            base.WndProc(ref message);

            if (message.Msg == WmDisplayChange && !IsDisposed && IsHandleCreated)
            {
                BeginInvoke(new Action(EnsureVisibleOnScreen));
            }
        }

        private void ControlVisibilityTimer_Tick(object? sender, EventArgs e)
        {
            if (!IsDisposed && Visible)
            {
                SetOverlayVisibility(ClientRectangle.Contains(PointToClient(Cursor.Position)));
            }
        }

        private void InitialFadeTimer_Tick(object? sender, EventArgs e)
        {
            initialFadeTimer.Stop();
            SetOverlayVisibility(false);
        }

        private void ResizeHandle_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isResizing = true;
                resizeStartPoint = PointToScreen(e.Location);
                resizeStartSize = Size;
                SuspendLayout();
            }
        }

        private void ResizeHandle_MouseMove(object? sender, MouseEventArgs e)
        {
            if (!isResizing)
            {
                return;
            }

            Point currentPosition = PointToScreen(e.Location);
            int deltaX = currentPosition.X - resizeStartPoint.X;
            int deltaY = currentPosition.Y - resizeStartPoint.Y;

            int width;
            int height;
            if (Math.Abs(deltaX) >= Math.Abs(deltaY * resizeAspectRatio))
            {
                width = resizeStartSize.Width + deltaX;
                height = (int)Math.Round(width / resizeAspectRatio);
            }
            else
            {
                height = resizeStartSize.Height + deltaY;
                width = (int)Math.Round(height * resizeAspectRatio);
            }

            if (width >= MinimumSize.Width && height >= MinimumSize.Height)
            {
                Size = new Size(width, height);
            }
        }

        private void ResizeHandle_MouseUp(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && isResizing)
            {
                isResizing = false;
                ResumeLayout();
                EnsureVisibleOnScreen();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                controlVisibilityTimer.Stop();
                controlVisibilityTimer.Dispose();
                initialFadeTimer.Stop();
                initialFadeTimer.Dispose();
                toolTip.Dispose();

            }

            base.Dispose(disposing);
        }

        private sealed class WindowHandle : IWin32Window
        {
            public WindowHandle(IntPtr handle)
            {
                Handle = handle;
            }

            public IntPtr Handle { get; }
        }
    }
}
