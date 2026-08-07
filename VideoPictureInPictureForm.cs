using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Rhino;

namespace MediaViewer
{
    public class VideoPictureInPictureForm : Form
    {
        // Import Windows API for dragging
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        
        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        
        // Import API for window ordering
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
        
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;
        
        // Window positioning constants
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        
        private WebBrowser webBrowser;
        private Button closeButton;
        private Button dragHandleButton;
        private Panel resizeHandle;
        private bool isResizing = false;
        private Point resizeStartPoint;
        private Size resizeStartSize;
        private const float AspectRatio = 16f / 9f;
        private Timer controlVisibilityTimer;
        private Timer rhinoActiveCheckTimer;
        private IntPtr rhinoWindowHandle;

        public VideoPictureInPictureForm(string videoHtml)
        {
            // Set form properties
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(400, (int)(400 / AspectRatio));
            this.ShowInTaskbar = false;
            this.MinimumSize = new Size(200, (int)(200 / AspectRatio));
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(50, 50, 50);
            this.Padding = new Padding(2);
            
            // Store Rhino's main window handle to track its active state
            rhinoWindowHandle = RhinoApp.MainWindowHandle();
            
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
            
            // Create drag handle button for top left
            dragHandleButton = new Button
            {
                Text = "≡", // Three horizontal lines (hamburger menu icon)
                Size = new Size(24, 24),
                Location = new Point(6, 6),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Cursor = Cursors.SizeAll,
                Anchor = AnchorStyles.Top | AnchorStyles.Left,
                Visible = false // Initially hidden like other controls
            };
            dragHandleButton.FlatAppearance.BorderSize = 0;
            dragHandleButton.MouseDown += (s, ev) => {
                if (ev.Button == MouseButtons.Left)
                {
                    ReleaseCapture();
                    SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                }
            };
            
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
            this.Controls.Add(dragHandleButton);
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
            
            // Add Rhino active state check timer
            rhinoActiveCheckTimer = new Timer();
            rhinoActiveCheckTimer.Interval = 200; // Check every 200ms
            rhinoActiveCheckTimer.Tick += CheckRhinoActiveState;
            rhinoActiveCheckTimer.Start();
            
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
            dragHandleButton.BringToFront();
            
            // Initial z-order setup
            UpdateWindowZOrder(IsRhinoActive());
        }
        
        private bool IsRhinoActive()
        {
            // Get the foreground window and check if it's Rhino
            IntPtr activatedHandle = PipNativeMethods.GetForegroundWindow();
            return activatedHandle == rhinoWindowHandle;
        }
        
        private void CheckRhinoActiveState(object sender, EventArgs e)
        {
            if (!this.IsDisposed && this.Visible)
            {
                UpdateWindowZOrder(IsRhinoActive());
            }
        }
        
        private void UpdateWindowZOrder(bool isRhinoActive)
        {
            if (isRhinoActive)
            {
                // When Rhino is active, place our window on top
                SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
            }
            else
            {
                // When Rhino is inactive, make our window not topmost
                SetWindowPos(this.Handle, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
            }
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
            dragHandleButton.Visible = visible;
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
                
                if (rhinoActiveCheckTimer != null)
                {
                    rhinoActiveCheckTimer.Stop();
                    rhinoActiveCheckTimer.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            
            // Add event handlers for the WebBrowser control
            webBrowser.MouseDown += WebBrowser_MouseDown;
            
            // Register for document completed event to add event handlers to the HTML document
            webBrowser.DocumentCompleted += WebBrowser_DocumentCompleted;
            
            // Add a transparent overlay panel to help with dragging
            Panel dragPanel = new Panel
            {
                Dock = DockStyle.None,
                Location = new Point(0, 0),
                Width = 400,
                Height = 40,  // Only cover the top portion where YouTube controls typically are
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeAll
            };
            
            dragPanel.MouseDown += (s, ev) => 
            {
                if (ev.Button == MouseButtons.Left)
                {
                    ReleaseCapture();
                    SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                }
            };
            
            this.Controls.Add(dragPanel);
            dragPanel.BringToFront();
            
            // Set a long timeout for the WebBrowser
            webBrowser.ScriptErrorsSuppressed = true;
            
            // Bring all buttons to front
            closeButton.BringToFront();
            resizeHandle.BringToFront();
            dragHandleButton.BringToFront();
        }

        private void WebBrowser_DocumentCompleted(object sender, WebBrowserDocumentCompletedEventArgs e)
        {
            try
            {
                // Try to modify the HTML document to improve dragging
                if (webBrowser.Document != null && webBrowser.Document.Body != null)
                {
                    // Add a style to make unselectable items
                    HtmlElement head = webBrowser.Document.GetElementsByTagName("head")[0];
                    HtmlElement style = webBrowser.Document.CreateElement("style");
                    style.InnerHtml = @"
                        * { 
                            -webkit-user-select: none;
                            -moz-user-select: none;
                            -ms-user-select: none;
                            user-select: none;
                        }
                    ";
                    head.AppendChild(style);
                    
                    // Add dragging capability to the body element
                    webBrowser.Document.Body.MouseDown += (s, ev) => 
                    {
                        if (ev.MouseButtonsPressed == MouseButtons.Left)
                        {
                            ReleaseCapture();
                            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                        }
                    };
                }
            }
            catch (Exception)
            {
                // Silently fail - we'll rely on our fallback mechanisms
            }
        }

        private void WebBrowser_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Point cursorPos = PointToClient(Cursor.Position);
                if (!closeButton.Bounds.Contains(cursorPos) && !resizeHandle.Bounds.Contains(cursorPos))
                {
                    ReleaseCapture();
                    SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                }
            }
        }

        // Also add this override for low-level dragging support
        protected override void WndProc(ref Message m)
        {
            // Handle non-client area mouse clicks
            const int WM_NCHITTEST = 0x84;
            const int HTCAPTION = 2;
            
            if (m.Msg == WM_NCHITTEST)
            {
                // Get the cursor position in screen coordinates
                Point cursorPos = PointToClient(Cursor.Position);
                
                // If the mouse is over the top 40 pixels of the form (except for buttons), 
                // treat it as a caption area for dragging
                if (cursorPos.Y < 40 && 
                    !closeButton.Bounds.Contains(cursorPos) && 
                    !resizeHandle.Bounds.Contains(cursorPos))
                {
                    m.Result = (IntPtr)HTCAPTION;
                    return;
                }
            }
            
            base.WndProc(ref m);
        }
    }
    
    // Helper class for native methods
    internal static class PipNativeMethods
    {
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();
    }
} 