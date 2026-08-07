using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Rhino;
using System.IO;

namespace MediaViewer
{
    public class ImagePictureInPictureForm : Form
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
        
        // UI elements
        private PictureBox pictureBox;
        private Button closeButton;
        private Button leftButton;
        private Button rightButton;
        private Panel resizeHandle;
        private TrackBar zoomTrackBar;
        private Button resetZoomButton;
        
        // State
        private List<string> imagePaths;
        private int currentImageIndex;
        private bool isResizing = false;
        private Point resizeStartPoint;
        private Size resizeStartSize;
        private const float AspectRatio = 16f / 9f;
        private Timer controlVisibilityTimer;
        private Timer rhinoActiveCheckTimer;
        private IntPtr rhinoWindowHandle = IntPtr.Zero;
        private float currentZoom = 1.0f;
        
        // Panning support
        private bool isPanning = false;
        private Point lastMousePosition;
        private Point imageOffset = new Point(0, 0); // For panning when zoomed
        private Image originalImage = null;
        
        public ImagePictureInPictureForm(List<string> paths = null, int index = -1)
        {
            // Validate input parameters
            if (paths == null || paths.Count == 0 || index < 0 || index >= paths.Count)
            {
                MessageBox.Show("Invalid image path or index specified.", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
                return;
            }
            
            Application.EnableVisualStyles();
            
            imagePaths = paths != null ? new List<string>(paths) : new List<string>();
            currentImageIndex = index;
            
            // Set form properties
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Size = new Size(400, (int)(400 / AspectRatio));
            this.ShowInTaskbar = false;
            this.MinimumSize = new Size(200, (int)(200 / AspectRatio));
            this.DoubleBuffered = true;
            this.BackColor = Color.FromArgb(50, 50, 50);
            this.Padding = new Padding(2);
            
            try
            {
                // Store Rhino's main window handle to track its active state
                rhinoWindowHandle = RhinoApp.MainWindowHandle();
            }
            catch (Exception ex)
            {
                // If Rhino handle fails, just continue without it
                rhinoWindowHandle = IntPtr.Zero;
                System.Diagnostics.Debug.WriteLine($"Failed to get Rhino window handle: {ex.Message}");
            }
            
            // Initialize UI
            InitializeComponents();
            
            // Load the image - do this last after all UI is initialized
            try
            {
                if (File.Exists(paths[index]))
                {
                    LoadImageFromPath(paths[index]);
                }
                else
                {
                    MessageBox.Show($"Image file not found: {paths[index]}", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading image: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }
        
        private void InitializeComponents()
        {
            try
            {
                // Create PictureBox with ScrollBarStyle.Both for native panning
                pictureBox = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    SizeMode = PictureBoxSizeMode.Zoom, // Default to Zoom
                    BackColor = this.BackColor
                };
                
                // Add mouse events for panning
                pictureBox.MouseDown += (s, e) => {
                    if (e.Button == MouseButtons.Left)
                    {
                        if (ModifierKeys == Keys.Control || currentZoom > 1.01f)
                        {
                            // Start panning
                            isPanning = true;
                            lastMousePosition = e.Location;
                            pictureBox.Cursor = Cursors.Hand;
                        }
                        else
                        {
                            // Drag the window
                            ReleaseCapture();
                            SendMessage(this.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                        }
                    }
                };
                
                pictureBox.MouseMove += (s, e) => {
                    if (isPanning && currentZoom > 1.01f)
                    {
                        // Calculate movement delta
                        int deltaX = e.Location.X - lastMousePosition.X;
                        int deltaY = e.Location.Y - lastMousePosition.Y;
                        
                        // Update offset for panning
                        imageOffset.X += deltaX;
                        imageOffset.Y += deltaY;
                        
                        // Update mouse position
                        lastMousePosition = e.Location;
                        
                        // Refresh display
                        pictureBox.Invalidate();
                    }
                };
                
                pictureBox.MouseUp += (s, e) => {
                    if (e.Button == MouseButtons.Left && isPanning)
                    {
                        isPanning = false;
                        pictureBox.Cursor = Cursors.Default;
                    }
                };
                
                // Handle custom painting for zoom
                pictureBox.Paint += PictureBox_Paint;
                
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
                resizeHandle.MouseDown += (s, e) => {
                    if (e.Button == MouseButtons.Left)
                    {
                        isResizing = true;
                        resizeStartPoint = PointToScreen(e.Location);
                        resizeStartSize = this.Size;
                        this.SuspendLayout();
                    }
                };
                resizeHandle.MouseMove += (s, e) => {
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
                };
                resizeHandle.MouseUp += (s, e) => {
                    if (e.Button == MouseButtons.Left)
                    {
                        isResizing = false;
                        this.ResumeLayout();
                        PositionControls();
                    }
                };
                
                // Create zoom controls
                zoomTrackBar = new TrackBar
                {
                    Minimum = 10,  // 10% 
                    Maximum = 500, // 500%
                    Value = 100,   // 100% (normal)
                    TickFrequency = 50,
                    LargeChange = 50,
                    SmallChange = 10,
                    Visible = false,
                    Width = 150,
                    Height = 30,
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                    BackColor = Color.FromArgb(70, 70, 70),
                    ForeColor = Color.White
                };
                zoomTrackBar.ValueChanged += (s, e) => {
                    currentZoom = zoomTrackBar.Value / 100f;
                    UpdateZoom();
                };
                
                resetZoomButton = new Button
                {
                    Text = "1:1",
                    Size = new Size(30, 24),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.FromArgb(70, 70, 70),
                    ForeColor = Color.White,
                    Visible = false,
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Left
                };
                resetZoomButton.FlatAppearance.BorderSize = 0;
                resetZoomButton.Click += (s, e) => {
                    zoomTrackBar.Value = 100;
                };
                
                // Create navigation buttons if we have multiple images
                if (imagePaths != null && imagePaths.Count > 1)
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
                }
                
                // Add controls to form
                this.Controls.Add(pictureBox);
                this.Controls.Add(closeButton);
                this.Controls.Add(resizeHandle);
                this.Controls.Add(zoomTrackBar);
                this.Controls.Add(resetZoomButton);
                
                if (leftButton != null) this.Controls.Add(leftButton);
                if (rightButton != null) this.Controls.Add(rightButton);
                
                PositionControls();
                
                // Set up visibility timer for UI
                controlVisibilityTimer = new Timer { Interval = 100 };
                controlVisibilityTimer.Tick += (s, e) => {
                    if (!this.IsDisposed && this.Visible)
                    {
                        Point cursorPos = PointToClient(Cursor.Position);
                        bool isMouseOver = this.ClientRectangle.Contains(cursorPos);
                        UpdateControlVisibility(isMouseOver);
                    }
                };
                controlVisibilityTimer.Start();
                
                // Add Rhino active state check timer (only if we have a valid handle)
                if (rhinoWindowHandle != IntPtr.Zero)
                {
                    rhinoActiveCheckTimer = new Timer { Interval = 500 };
                    rhinoActiveCheckTimer.Tick += (s, e) => {
                        if (!this.IsDisposed && this.Visible)
                        {
                            UpdateWindowZOrder(IsRhinoActive());
                        }
                    };
                    rhinoActiveCheckTimer.Start();
                }
                
                // Also handle form mouse wheel for zoom
                this.MouseWheel += (s, e) => {
                    int change = e.Delta > 0 ? 10 : -10;
                    int newValue = Math.Max(zoomTrackBar.Minimum, Math.Min(zoomTrackBar.Maximum, zoomTrackBar.Value + change));
                    zoomTrackBar.Value = newValue;
                };
                
                // Mouse events for form dragging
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
                
                // Ensure controls are on top
                BringControlsToFront();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error initializing components: {ex.Message}", "Error", 
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                this.Close();
            }
        }
        
        private void BringControlsToFront()
        {
            closeButton?.BringToFront();
            resizeHandle?.BringToFront();
            zoomTrackBar?.BringToFront();
            resetZoomButton?.BringToFront();
            if (leftButton != null) leftButton.BringToFront();
            if (rightButton != null) rightButton.BringToFront();
        }
        
        private void PositionControls()
        {
            try 
            {
                // Position navigation buttons
                if (leftButton != null && rightButton != null)
                {
                    leftButton.Location = new Point(10, (Height - leftButton.Height) / 2);
                    rightButton.Location = new Point(Width - rightButton.Width - 10, (Height - rightButton.Height) / 2);
                }
                
                // Position zoom controls at bottom
                zoomTrackBar.Location = new Point((Width - zoomTrackBar.Width) / 2, Height - zoomTrackBar.Height - 10);
                resetZoomButton.Location = new Point(zoomTrackBar.Right + 5, zoomTrackBar.Top);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error positioning controls: {ex.Message}");
            }
        }
        
        private void UpdateControlVisibility(bool visible)
        {
            if (this.IsDisposed) return;

            try 
            {
                if (closeButton != null) closeButton.Visible = visible;
                if (resizeHandle != null) resizeHandle.Visible = visible;
                if (zoomTrackBar != null) zoomTrackBar.Visible = visible;
                if (resetZoomButton != null) resetZoomButton.Visible = visible;
                
                if (leftButton != null && rightButton != null && imagePaths != null)
                {
                    leftButton.Visible = visible && currentImageIndex > 0;
                    rightButton.Visible = visible && currentImageIndex < imagePaths.Count - 1;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating control visibility: {ex.Message}");
            }
        }
        
        private bool IsRhinoActive()
        {
            if (rhinoWindowHandle == IntPtr.Zero) return true;
            
            try
            {
                // Get the foreground window and check if it's Rhino
                IntPtr activatedHandle = Win32API.GetForegroundWindow();
                return activatedHandle == rhinoWindowHandle;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error checking Rhino active state: {ex.Message}");
                return true; // Default to assuming Rhino is active
            }
        }
        
        private void UpdateWindowZOrder(bool isRhinoActive)
        {
            if (this.IsDisposed) return;
            
            try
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
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating window z-order: {ex.Message}");
            }
        }
        
        private void LoadImageFromPath(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                throw new Exception($"Image file not found: {path}");
            }
            
            try
            {
                // Dispose of any existing images
                if (pictureBox?.Image != null)
                {
                    pictureBox.Image.Dispose();
                    pictureBox.Image = null;
                }
                
                if (originalImage != null)
                {
                    originalImage.Dispose();
                    originalImage = null;
                }
                
                // Load image directly from file
                originalImage = Image.FromFile(path);
                pictureBox.Image = originalImage;
                
                // Reset zoom and pan
                if (zoomTrackBar != null)
                {
                    zoomTrackBar.Value = 100;
                }
                currentZoom = 1.0f;
                imageOffset = new Point(0, 0);
                
                // Invalidate to force redraw
                pictureBox.Invalidate();
            }
            catch (Exception ex)
            {
                throw new Exception($"Failed to load image from {path}: {ex.Message}", ex);
            }
        }
        
        private void NavigateImages(int direction)
        {
            if (imagePaths == null || imagePaths.Count == 0) return;
            
            int newIndex = currentImageIndex + direction;
            if (newIndex >= 0 && newIndex < imagePaths.Count)
            {
                currentImageIndex = newIndex;
                
                try
                {
                    // Load the new image from file
                    LoadImageFromPath(imagePaths[currentImageIndex]);
                    
                    // Update buttons
                    UpdateControlVisibility(true);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading image: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        
        private void PictureBox_Paint(object sender, PaintEventArgs e)
        {
            // Don't paint if we have no image
            if (pictureBox.Image == null) return;
            
            try
            {
                // Configure high quality rendering
                e.Graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                
                // If we're not zoomed, just use normal drawing
                if (Math.Abs(currentZoom - 1.0f) < 0.01f)
                {
                    // Calculate the centered display rectangle with proper aspect ratio
                    Rectangle displayRect = CalculateDisplayRectangle();
                    e.Graphics.DrawImage(pictureBox.Image, displayRect);
                }
                else
                {
                    // Calculate the scaled size
                    int scaledWidth = (int)(pictureBox.Image.Width * currentZoom);
                    int scaledHeight = (int)(pictureBox.Image.Height * currentZoom);
                    
                    // Calculate the centered position (with panning offset)
                    int x = (pictureBox.Width - scaledWidth) / 2 + imageOffset.X;
                    int y = (pictureBox.Height - scaledHeight) / 2 + imageOffset.Y;
                    
                    // Create the destination rectangle
                    Rectangle destRect = new Rectangle(x, y, scaledWidth, scaledHeight);
                    
                    // Draw the zoomed image
                    e.Graphics.DrawImage(pictureBox.Image, destRect);
                }
            }
            catch (Exception ex)
            {
                // Just fill with background color on error
                e.Graphics.Clear(pictureBox.BackColor);
                System.Diagnostics.Debug.WriteLine($"Error painting: {ex.Message}");
            }
        }
        
        private Rectangle CalculateDisplayRectangle()
        {
            if (pictureBox.Image == null) return new Rectangle(0, 0, pictureBox.Width, pictureBox.Height);
            
            // Calculate aspect ratios
            float imageRatio = (float)pictureBox.Image.Width / pictureBox.Image.Height;
            float controlRatio = (float)pictureBox.Width / pictureBox.Height;
            
            int x, y, width, height;
            
            if (imageRatio > controlRatio)
            {
                // Image is wider than control - constrain by width
                width = pictureBox.Width;
                height = (int)(width / imageRatio);
                x = 0;
                y = (pictureBox.Height - height) / 2;
            }
            else
            {
                // Image is taller than control - constrain by height
                height = pictureBox.Height;
                width = (int)(height * imageRatio);
                x = (pictureBox.Width - width) / 2;
                y = 0;
            }
            
            return new Rectangle(x, y, width, height);
        }
        
        private void UpdateZoom()
        {
            if (pictureBox == null || pictureBox.Image == null) return;
            
            try
            {
                // Update the current zoom level
                currentZoom = zoomTrackBar.Value / 100f;
                
                // Reset panning offset when returning to 100% zoom
                if (Math.Abs(currentZoom - 1.0f) < 0.01f)
                {
                    imageOffset = new Point(0, 0);
                }
                
                // Force a redraw with the new zoom
                pictureBox.Invalidate();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error updating zoom: {ex.Message}");
            }
        }
        
        protected override void OnResize(EventArgs e)
        {
            if (this.IsDisposed) return;
            
            try
            {
                base.OnResize(e);
                PositionControls();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in OnResize: {ex.Message}");
            }
        }
        
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try
                {
                    // Clean up resources
                    if (controlVisibilityTimer != null)
                    {
                        controlVisibilityTimer.Stop();
                        controlVisibilityTimer.Dispose();
                        controlVisibilityTimer = null;
                    }
                    
                    if (rhinoActiveCheckTimer != null)
                    {
                        rhinoActiveCheckTimer.Stop();
                        rhinoActiveCheckTimer.Dispose();
                        rhinoActiveCheckTimer = null;
                    }
                    
                    if (pictureBox != null && pictureBox.Image != null)
                    {
                        pictureBox.Image.Dispose();
                        pictureBox.Image = null;
                    }
                    
                    if (originalImage != null)
                    {
                        originalImage.Dispose();
                        originalImage = null;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error in Dispose: {ex.Message}");
                }
            }
            
            try
            {
                base.Dispose(disposing);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in base.Dispose: {ex.Message}");
            }
        }
    }
    
    // Helper class for Win32 API
    internal static class Win32API
    {
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();
    }
} 