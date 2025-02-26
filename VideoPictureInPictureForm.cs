using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace MediaViewer
{
    public class VideoPictureInPictureForm : Form
    {
        // Import Windows API for dragging
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        
        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;
        
        private WebBrowser webBrowser;
        private Button closeButton;
        private Panel resizeHandle;
        private bool isResizing = false;
        private Point resizeStartPoint;
        private Size resizeStartSize;
        private const float AspectRatio = 16f / 9f;
        private Timer controlVisibilityTimer;

        public VideoPictureInPictureForm(string videoHtml)
        {
            // Set form properties
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(400, (int)(400 / AspectRatio));
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.MinimumSize = new Size(200, (int)(200 / AspectRatio));
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(50, 50, 50);
            this.Padding = new Padding(2);
            
            // Create WebBrowser first to ensure it's at the bottom of the z-order
            webBrowser = new WebBrowser
            {
                Dock = DockStyle.Fill,
                ScriptErrorsSuppressed = true,
                ScrollBarsEnabled = false,
                AllowNavigation = true, // Changed to true to allow iframe navigation
                WebBrowserShortcutsEnabled = false
            };
            
            // Add the WebBrowser to the form first (bottom z-order)
            this.Controls.Add(webBrowser);
            
            // Create close button
            closeButton = new Button
            {
                Text = "×",
                Size = new Size(24, 24),
                Location = new Point(this.Width - 30, 6),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Visible = false
            };
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.Click += (s, e) => this.Close();
            
            // Create resize handle
            resizeHandle = new Panel
            {
                Size = new Size(16, 16),
                Location = new Point(this.Width - 16, this.Height - 16),
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeNWSE,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Visible = false
            };
            
            // Add event handlers for resize handle
            resizeHandle.MouseDown += ResizeHandle_MouseDown;
            resizeHandle.MouseMove += ResizeHandle_MouseMove;
            resizeHandle.MouseUp += ResizeHandle_MouseUp;
            
            // Add controls to form (on top of WebBrowser)
            this.Controls.Add(closeButton);
            this.Controls.Add(resizeHandle);
            
            // Setup form-wide mouse events for dragging
            this.MouseDown += (s, e) => {
                if (e.Button == MouseButtons.Left)
                {
                    Point pos = this.PointToClient(Cursor.Position);
                    if (!closeButton.Bounds.Contains(pos) && !resizeHandle.Bounds.Contains(pos))
                    {
                        ReleaseCapture();
                        SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                    }
                }
            };
            
            // Set up visibility timer
            controlVisibilityTimer = new Timer();
            controlVisibilityTimer.Interval = 50;
            controlVisibilityTimer.Tick += (s, e) => {
                if (!this.IsDisposed && this.Visible)
                {
                    Point cursorPos = PointToClient(Cursor.Position);
                    bool isMouseOver = this.ClientRectangle.Contains(cursorPos);
                    UpdateControlVisibility(isMouseOver);
                }
            };
            controlVisibilityTimer.Start();
            
            // Add mouse events for control visibility
            this.MouseEnter += (s, e) => UpdateControlVisibility(true);
            this.MouseLeave += (s, e) => UpdateControlVisibility(false);
            
            // Load the HTML content last (after all controls are set up)
            webBrowser.DocumentText = videoHtml;
            
            // Ensure controls are visible on startup then fade out after a delay
            UpdateControlVisibility(true);
            Timer initialFadeTimer = new Timer { Interval = 3000, Enabled = true };
            initialFadeTimer.Tick += (s, e) => {
                UpdateControlVisibility(false);
                initialFadeTimer.Dispose();
            };
            
            // Bring controls to front once more
            closeButton.BringToFront();
            resizeHandle.BringToFront();
        }
        
        private void UpdateControlVisibility(bool visible)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(() => UpdateControlVisibility(visible)));
                return;
            }
            
            closeButton.Visible = visible;
            resizeHandle.Visible = visible;
        }
        
        private void ResizeHandle_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isResizing = true;
                resizeStartPoint = PointToScreen(e.Location);
                resizeStartSize = this.Size;
                this.SuspendLayout();
            }
        }
        
        private void ResizeHandle_MouseMove(object sender, MouseEventArgs e)
        {
            if (isResizing)
            {
                Point currentPosition = PointToScreen(e.Location);
                int deltaX = currentPosition.X - resizeStartPoint.X;
                
                int newWidth = resizeStartSize.Width + deltaX;
                int newHeight = (int)(newWidth / AspectRatio);
                
                if (newWidth >= MinimumSize.Width)
                {
                    this.Size = new Size(newWidth, newHeight);
                }
            }
        }
        
        private void ResizeHandle_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isResizing = false;
                this.ResumeLayout();
            }
        }
        
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (controlVisibilityTimer != null)
                {
                    controlVisibilityTimer.Stop();
                    controlVisibilityTimer.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }
} 