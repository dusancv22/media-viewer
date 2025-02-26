using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MediaViewer
{
    public class PictureInPictureForm : Form
    {
        // Win32 constants and imports for smoother resizing
        private const int WM_NCHITTEST = 0x84;
        private const int HTCLIENT = 0x1;
        private const int HTCAPTION = 0x2;
        
        private PictureBox pictureBox;
        private WebBrowser webBrowser;
        private Button closeButton;
        private Button leftButton;
        private Button rightButton;
        private bool isVideo;
        private bool isDragging = false;
        private Point dragStartPoint;
        private List<string> imagePaths;
        private int currentImageIndex;
        private const float AspectRatio = 16f / 9f; // 16:9 aspect ratio
        private Panel resizeHandle;
        private bool isResizing = false;
        private Point resizeStartPoint;
        private Size resizeStartSize;

        public PictureInPictureForm(Image image, string videoHtml = null, List<string> paths = null, int index = -1)
        {
            isVideo = videoHtml != null;
            imagePaths = paths;
            currentImageIndex = index;
            
            // Set form properties for a borderless window
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(400, (int)(400 / AspectRatio));
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.MinimumSize = new Size(200, (int)(200 / AspectRatio));
            this.DoubleBuffered = true; // Enable double buffering for smoother resizing
            
            // Add a border
            this.Padding = new Padding(2);
            this.BackColor = Color.FromArgb(50, 50, 50);
            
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
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.Click += (s, e) => this.Close();
            
            // Create resize handle in bottom right corner
            resizeHandle = new Panel
            {
                Size = new Size(16, 16),
                Location = new Point(this.Width - 16, this.Height - 16),
                BackColor = Color.Transparent,
                Cursor = Cursors.SizeNWSE,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            resizeHandle.MouseDown += ResizeHandle_MouseDown;
            resizeHandle.MouseMove += ResizeHandle_MouseMove;
            resizeHandle.MouseUp += ResizeHandle_MouseUp;
            
            if (isVideo)
            {
                // Create WebBrowser for video
                webBrowser = new WebBrowser
                {
                    Dock = DockStyle.Fill,
                    ScriptErrorsSuppressed = true
                };
                webBrowser.DocumentText = videoHtml;
                this.Controls.Add(webBrowser);
            }
            else
            {
                // Create PictureBox for image
                pictureBox = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = image,
                    BackColor = Color.FromArgb(50, 50, 50)
                };
                this.Controls.Add(pictureBox);
                
                // Add navigation buttons if we have multiple images
                if (imagePaths != null && imagePaths.Count > 1)
                {
                    // Left button
                    leftButton = CreateNavigationButton("◀", true);
                    leftButton.Click += (s, e) => NavigateImages(-1);
                    
                    // Right button
                    rightButton = CreateNavigationButton("▶", false);
                    rightButton.Click += (s, e) => NavigateImages(1);
                    
                    this.Controls.Add(leftButton);
                    this.Controls.Add(rightButton);
                    
                    // Make navigation buttons initially invisible
                    leftButton.Visible = false;
                    rightButton.Visible = false;
                }
            }
            
            // Add controls to form
            this.Controls.Add(closeButton);
            this.Controls.Add(resizeHandle);
            
            // Bring controls to front
            closeButton.BringToFront();
            resizeHandle.BringToFront();
            
            // Add mouse events for showing/hiding navigation buttons
            this.MouseEnter += (s, e) => ShowControls(true);
            this.MouseLeave += (s, e) => ShowControls(false);
            
            // Position navigation buttons
            PositionNavigationButtons();
            
            // Paint the resize grip
            resizeHandle.Paint += (s, e) => 
            {
                // Draw resize grip
                for (int i = 0; i < 3; i++)
                {
                    e.Graphics.DrawLine(new Pen(Color.White, 1),
                        resizeHandle.Width - 3 - i * 4, resizeHandle.Height - 1,
                        resizeHandle.Width - 1, resizeHandle.Height - 3 - i * 4);
                }
            };
        }

        // Override WndProc to enable dragging from anywhere on the form
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            
            if (m.Msg == WM_NCHITTEST && m.Result.ToInt32() == HTCLIENT)
            {
                // If not over a control that needs mouse events, treat as caption for dragging
                Point pos = PointToClient(new Point(m.LParam.ToInt32() & 0xffff, m.LParam.ToInt32() >> 16));
                
                if (!closeButton.Bounds.Contains(pos) && 
                    !resizeHandle.Bounds.Contains(pos) &&
                    !(leftButton != null && leftButton.Visible && leftButton.Bounds.Contains(pos)) &&
                    !(rightButton != null && rightButton.Visible && rightButton.Bounds.Contains(pos)))
                {
                    m.Result = (IntPtr)HTCAPTION;
                }
            }
        }

        private Button CreateNavigationButton(string text, bool isLeft)
        {
            var button = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", 16),
                Width = 40,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Visible = false
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void PositionNavigationButtons()
        {
            if (leftButton != null && rightButton != null)
            {
                leftButton.Location = new Point(10, (Height - leftButton.Height) / 2);
                rightButton.Location = new Point(Width - rightButton.Width - 10, (Height - rightButton.Height) / 2);
                
                leftButton.BringToFront();
                rightButton.BringToFront();
            }
        }

        private void ShowControls(bool visible)
        {
            // Don't hide controls if mouse is over them
            if (!visible)
            {
                Point cursorPos = PointToClient(Cursor.Position);
                
                // Check if cursor is over any control
                if (closeButton.Bounds.Contains(cursorPos) || 
                    resizeHandle.Bounds.Contains(cursorPos) ||
                    (leftButton != null && leftButton.Bounds.Contains(cursorPos)) ||
                    (rightButton != null && rightButton.Bounds.Contains(cursorPos)))
                {
                    return;
                }
                
                // Check if cursor is still within the form
                if (ClientRectangle.Contains(cursorPos))
                {
                    return;
                }
            }
            
            // Update navigation buttons visibility
            if (leftButton != null && rightButton != null)
            {
                leftButton.Visible = visible && currentImageIndex > 0;
                rightButton.Visible = visible && currentImageIndex < imagePaths.Count - 1;
            }
            
            // Show/hide close button and resize handle
            closeButton.Visible = visible;
            resizeHandle.Visible = visible;
        }

        private void NavigateImages(int direction)
        {
            int newIndex = currentImageIndex + direction;
            if (newIndex >= 0 && newIndex < imagePaths.Count)
            {
                currentImageIndex = newIndex;
                
                try
                {
                    if (pictureBox.Image != null)
                    {
                        var oldImage = pictureBox.Image;
                        pictureBox.Image = Image.FromFile(imagePaths[currentImageIndex]);
                        oldImage.Dispose();
                    }
                    else
                    {
                        pictureBox.Image = Image.FromFile(imagePaths[currentImageIndex]);
                    }
                    
                    // Update navigation buttons visibility
                    if (leftButton != null && rightButton != null)
                    {
                        leftButton.Visible = currentImageIndex > 0;
                        rightButton.Visible = currentImageIndex < imagePaths.Count - 1;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading image: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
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
                PositionNavigationButtons();
            }
        }
        
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionNavigationButtons();
        }
    }
} 