using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MediaViewer
{
    public class ImagePictureInPictureForm : Form
    {
        // Import Windows API for dragging
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        
        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;
        
        private PictureBox pictureBox;
        private Button closeButton;
        private Button leftButton;
        private Button rightButton;
        private List<string> imagePaths;
        private int currentImageIndex;
        private const float AspectRatio = 16f / 9f;
        private Panel resizeHandle;
        private bool isResizing = false;
        private Point resizeStartPoint;
        private Size resizeStartSize;
        private Timer controlVisibilityTimer;

        public ImagePictureInPictureForm(Image image, List<string> paths = null, int index = -1)
        {
            imagePaths = paths;
            currentImageIndex = index;
            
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
            resizeHandle.MouseDown += ResizeHandle_MouseDown;
            resizeHandle.MouseMove += ResizeHandle_MouseMove;
            resizeHandle.MouseUp += ResizeHandle_MouseUp;
            
            // Create PictureBox
            pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = image
            };
            
            // Add mouse event for dragging
            pictureBox.MouseDown += (s, e) => {
                if (e.Button == MouseButtons.Left)
                {
                    ReleaseCapture();
                    SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                }
            };
            
            this.Controls.Add(pictureBox);
            
            // Create navigation buttons if we have multiple images
            if (paths != null && paths.Count > 1)
            {
                leftButton = new Button
                {
                    Text = "◀",
                    Size = new Size(30, 30),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(80, 80, 80),
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand,
                    Visible = false
                };
                leftButton.FlatAppearance.BorderSize = 0;
                leftButton.Click += (s, e) => NavigateImages(-1);
                
                rightButton = new Button
                {
                    Text = "▶",
                    Size = new Size(30, 30),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(80, 80, 80),
                    ForeColor = Color.White,
                    Cursor = Cursors.Hand,
                    Visible = false
                };
                rightButton.FlatAppearance.BorderSize = 0;
                rightButton.Click += (s, e) => NavigateImages(1);
                
                this.Controls.Add(leftButton);
                this.Controls.Add(rightButton);
                PositionNavigationButtons();
            }
            
            // Add controls to form
            this.Controls.Add(closeButton);
            this.Controls.Add(resizeHandle);
            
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
            
            // Bring controls to front
            closeButton.BringToFront();
            resizeHandle.BringToFront();
            if (leftButton != null) leftButton.BringToFront();
            if (rightButton != null) rightButton.BringToFront();
        }
        
        private void UpdateControlVisibility(bool visible)
        {
            closeButton.Visible = visible;
            resizeHandle.Visible = visible;
            
            if (leftButton != null && rightButton != null)
            {
                leftButton.Visible = visible && currentImageIndex > 0;
                rightButton.Visible = visible && currentImageIndex < imagePaths.Count - 1;
            }
        }
        
        private void PositionNavigationButtons()
        {
            if (leftButton != null && rightButton != null)
            {
                leftButton.Location = new Point(10, (Height - leftButton.Height) / 2);
                rightButton.Location = new Point(Width - rightButton.Width - 10, (Height - rightButton.Height) / 2);
            }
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
                    
                    UpdateControlVisibility(true);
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
        
        protected override void Dispose(bool disposing)
        {
            if (disposing && controlVisibilityTimer != null)
            {
                controlVisibilityTimer.Stop();
                controlVisibilityTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
} 