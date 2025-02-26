using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Rhino;
using Rhino.UI;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MediaViewer
{
    /// <summary>
    /// This is the user control that represents our panel.
    /// </summary>
    public class MediaViewerPanel : System.Windows.Forms.UserControl
    {
        private System.Windows.Forms.PictureBox pictureBox;
        private System.Windows.Forms.Button browseButton;
        private System.Windows.Forms.Button browseFolderButton;
        private System.Windows.Forms.Button leftButton;
        private System.Windows.Forms.Button rightButton;
        private List<string> imagePaths = new List<string>();
        private int currentImageIndex = -1;
        private Panel bottomPanel;
        private bool isHovering = false;
        private Button darkThemeButton;
        private Button lightThemeButton;
        private Button toggleModeButton;
        private Button addVideoButton;
        private bool isVideoMode = false;
        private WebBrowser webBrowser;
        private TextBox videoUrlTextBox;
        private Label videoUrlLabel;
        private Button pipButton;

        public MediaViewerPanel()
        {
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            // Create bottom panel with light theme initially
            bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                BackColor = Color.FromArgb(233, 235, 239) // Light theme
            };

            // Picture Box with light theme
            pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(233, 235, 239) // Light theme
            };

            // Browse buttons with light theme
            browseButton = CreateThemedButton("Select Files", true);
            browseButton.Click += BrowseButton_Click;

            browseFolderButton = CreateThemedButton("Select Folder", true);
            browseFolderButton.Click += BrowseFolderButton_Click;
            
            // Add WebBrowser instead of WebView2
            webBrowser = new WebBrowser
            {
                Dock = DockStyle.Fill,
                Visible = false,
                ScriptErrorsSuppressed = true // Suppress script errors
            };
            Controls.Add(webBrowser);

            // Initialize WebBrowser with current theme
            InitializeWebBrowserBackground();

            // Add toggle mode button
            toggleModeButton = CreateThemedButton("Switch to Video", true);
            toggleModeButton.Width = 120;
            toggleModeButton.Click += ToggleModeButton_Click;

            // Replace Add Video button with URL input field and label
            videoUrlLabel = new Label
            {
                Text = "YouTube URL:",
                AutoSize = true,
                Visible = false,
                ForeColor = Color.Black
            };
            
            videoUrlTextBox = new TextBox
            {
                Width = 250,
                Height = 23,
                Visible = false
            };
            videoUrlTextBox.KeyDown += (s, e) => {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    LoadVideoFromTextBox();
                }
            };
            
            addVideoButton = CreateThemedButton("Load Video", true);
            addVideoButton.Width = 90;
            addVideoButton.Visible = false;
            addVideoButton.Click += (s, e) => LoadVideoFromTextBox();
            
            // Navigation Buttons with light theme
            leftButton = CreateThemedButton("◀", true);
            leftButton.Font = new Font("Segoe UI", 16);
            leftButton.Width = leftButton.Height = 40;
            leftButton.Visible = false;
            leftButton.Click += PrevButton_Click;

            rightButton = CreateThemedButton("▶", true);
            rightButton.Font = new Font("Segoe UI", 16);
            rightButton.Width = rightButton.Height = 40;
            rightButton.Visible = false;
            rightButton.Click += NextButton_Click;

            // Create color swatch buttons
            darkThemeButton = new Button
            {
                Width = 20,
                Height = 20,
                BackColor = Color.FromArgb(50, 50, 50),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            darkThemeButton.FlatAppearance.BorderColor = Color.Gray;
            darkThemeButton.Click += (s, e) => ChangeTheme(false);

            lightThemeButton = new Button
            {
                Width = 20,
                Height = 20,
                BackColor = Color.FromArgb(233, 235, 239),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            lightThemeButton.FlatAppearance.BorderColor = Color.Gray;
            lightThemeButton.Click += (s, e) => ChangeTheme(true);

            // Add Picture-in-Picture button
            pipButton = CreateThemedButton("PiP", true);
            pipButton.Width = 40;
            pipButton.Click += PipButton_Click;
            
            // Add controls to form
            Controls.AddRange(new Control[] { pictureBox, webBrowser, bottomPanel, leftButton, rightButton });
            bottomPanel.Controls.AddRange(new Control[] { 
                browseButton, browseFolderButton, toggleModeButton, 
                videoUrlLabel, videoUrlTextBox, addVideoButton, 
                darkThemeButton, lightThemeButton, pipButton 
            });

            // Position buttons
            browseButton.Left = 5;
            browseButton.Top = (bottomPanel.Height - browseButton.Height) / 2;
            browseFolderButton.Left = browseButton.Right + 5;
            browseFolderButton.Top = browseButton.Top;
            toggleModeButton.Left = browseFolderButton.Right + 5;
            toggleModeButton.Top = browseButton.Top;
            
            // Position URL input elements - align to left
            videoUrlLabel.Left = 5; // Start from the left edge
            videoUrlLabel.Top = (bottomPanel.Height - videoUrlLabel.Height) / 2;
            videoUrlLabel.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            
            videoUrlTextBox.Left = videoUrlLabel.Right + 5;
            videoUrlTextBox.Top = (bottomPanel.Height - videoUrlTextBox.Height) / 2;
            videoUrlTextBox.Width = 200;
            videoUrlTextBox.Anchor = AnchorStyles.Left | AnchorStyles.Top;
            
            addVideoButton.Left = videoUrlTextBox.Right + 5;
            addVideoButton.Top = browseButton.Top;
            addVideoButton.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            
            // Position the color swatches at the right edge
            darkThemeButton.Top = (bottomPanel.Height - darkThemeButton.Height) / 2;
            lightThemeButton.Top = (bottomPanel.Height - lightThemeButton.Height) / 2;
            darkThemeButton.Left = bottomPanel.Width - darkThemeButton.Width - lightThemeButton.Width - 10;
            lightThemeButton.Left = bottomPanel.Width - lightThemeButton.Width - 5;
            darkThemeButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            lightThemeButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            
            // Position PiP button between toggle button and color swatches
            pipButton.Top = browseButton.Top;
            pipButton.Left = toggleModeButton.Right + 10;
            pipButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            
            // Set initial size
            this.Size = new Size(800, 600);
            PositionNavigationButtons();

            // Initialize arrows as invisible
            leftButton.Visible = false;
            rightButton.Visible = false;

            // Add mouse events to pictureBox and arrows
            pictureBox.MouseEnter += Control_MouseEnter;
            pictureBox.MouseLeave += Control_MouseLeave;
            leftButton.MouseEnter += Control_MouseEnter;
            leftButton.MouseLeave += Control_MouseLeave;
            rightButton.MouseEnter += Control_MouseEnter;
            rightButton.MouseLeave += Control_MouseLeave;
        }

        private Button CreateThemedButton(string text, bool isLight)
        {
            var button = new Button
            {
                Text = text,
                Width = 100,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                BackColor = isLight ? Color.FromArgb(233, 235, 239) : Color.FromArgb(50, 50, 50),
                ForeColor = isLight ? Color.Black : Color.White
            };
            button.FlatAppearance.BorderColor = Color.Gray;
            return button;
        }

        private void PositionNavigationButtons()
        {
            if (pictureBox != null)
            {
                // Position buttons with more padding from edges
                leftButton.Location = new Point(20, (Height - leftButton.Height) / 2);
                rightButton.Location = new Point(Width - rightButton.Width - 20, (Height - rightButton.Height) / 2);
                
                // Ensure buttons stay on top
                leftButton.BringToFront();
                rightButton.BringToFront();
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            PositionNavigationButtons();
        }

        private void Control_MouseEnter(object sender, EventArgs e)
        {
            UpdateArrowsVisibility(true);
        }

        private void Control_MouseLeave(object sender, EventArgs e)
        {
            // Check if the mouse is still over any of the controls
            Point mousePoint = this.PointToClient(Cursor.Position);
            bool overPicture = pictureBox.ClientRectangle.Contains(pictureBox.PointToClient(Cursor.Position));
            bool overLeftArrow = leftButton.Bounds.Contains(mousePoint);
            bool overRightArrow = rightButton.Bounds.Contains(mousePoint);

            if (!overPicture && !overLeftArrow && !overRightArrow)
            {
                UpdateArrowsVisibility(false);
            }
        }

        private void UpdateArrowsVisibility(bool isHovering)
        {
            if (isHovering && imagePaths.Any())
            {
                leftButton.Visible = currentImageIndex > 0;
                rightButton.Visible = currentImageIndex < imagePaths.Count - 1;
            }
            else
            {
                leftButton.Visible = false;
                rightButton.Visible = false;
            }
        }

        private void LoadImage(int index)
        {
            if (index >= 0 && index < imagePaths.Count)
            {
                try
                {
                    if (pictureBox.Image != null)
                    {
                        pictureBox.Image.Dispose();
                    }
                    pictureBox.Image = Image.FromFile(imagePaths[index]);
                    currentImageIndex = index;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading image: {ex.Message}", "Error", 
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            using (System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog())
            {
                openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif;*.bmp|All files (*.*)|*.*";
                openFileDialog.FilterIndex = 1;
                openFileDialog.Multiselect = true;

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    imagePaths = openFileDialog.FileNames.ToList();
                    LoadImage(0);
                }
            }
        }

        private void BrowseFolderButton_Click(object sender, EventArgs e)
        {
            using (System.Windows.Forms.FolderBrowserDialog folderDialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                if (folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    string[] supportedExtensions = { "*.jpg", "*.jpeg", "*.png", "*.gif", "*.bmp" };
                    imagePaths = supportedExtensions
                        .SelectMany(ext => Directory.GetFiles(folderDialog.SelectedPath, ext))
                        .ToList();
                    
                    if (imagePaths.Any())
                    {
                        LoadImage(0);
                    }
                    else
                    {
                        System.Windows.Forms.MessageBox.Show("No supported images found in the selected folder.", 
                            "No Images", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information);
                    }
                }
            }
        }

        private void PrevButton_Click(object sender, EventArgs e)
        {
            if (currentImageIndex > 0)
            {
                LoadImage(currentImageIndex - 1);
            }
        }

        private void NextButton_Click(object sender, EventArgs e)
        {
            if (currentImageIndex < imagePaths.Count - 1)
            {
                LoadImage(currentImageIndex + 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (pictureBox?.Image != null)
                {
                    pictureBox.Image.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        private void ChangeTheme(bool isLight)
        {
            Color backgroundColor = isLight ? Color.FromArgb(233, 235, 239) : Color.FromArgb(50, 50, 50);
            
            // Update panel backgrounds
            this.BackColor = backgroundColor;
            pictureBox.BackColor = backgroundColor;
            bottomPanel.BackColor = backgroundColor;
            
            // Update text color for label
            videoUrlLabel.ForeColor = isLight ? Color.Black : Color.White;
            
            // Update button themes
            foreach (Control control in bottomPanel.Controls)
            {
                if (control is Button button && button != darkThemeButton && button != lightThemeButton && button != pipButton)
                {
                    button.BackColor = backgroundColor;
                    button.ForeColor = isLight ? Color.Black : Color.White;
                    button.FlatAppearance.BorderColor = Color.Gray;
                }
            }

            // Update navigation buttons
            leftButton.BackColor = backgroundColor;
            leftButton.ForeColor = isLight ? Color.Black : Color.White;
            leftButton.FlatAppearance.BorderColor = Color.Gray;
            
            rightButton.BackColor = backgroundColor;
            rightButton.ForeColor = isLight ? Color.Black : Color.White;
            rightButton.FlatAppearance.BorderColor = Color.Gray;
            
            // If in video mode, update the WebBrowser background
            if (isVideoMode)
            {
                if (!string.IsNullOrEmpty(videoUrlTextBox.Text))
                {
                    // If a video is loaded, reload it to apply the new theme
                    LoadVideoFromTextBox();
                }
                else
                {
                    // If no video is loaded, just update the background
                    InitializeWebBrowserBackground();
                }
            }

            // Update PiP button
            pipButton.BackColor = backgroundColor;
            pipButton.ForeColor = isLight ? Color.Black : Color.White;
            pipButton.FlatAppearance.BorderColor = Color.Gray;
        }

        // Toggle between image and video modes
        private void ToggleModeButton_Click(object sender, EventArgs e)
        {
            isVideoMode = !isVideoMode;
            
            // Initialize WebBrowser background when switching to video mode
            if (isVideoMode)
            {
                InitializeWebBrowserBackground();
            }
            
            UpdateModeUI();
            
            // Apply current theme to the video mode
            if (isVideoMode)
            {
                // Force the background color to match current theme
                bool isLight = this.BackColor.GetBrightness() > 0.5;
                ChangeTheme(isLight);
            }
        }

        // Update UI based on current mode
        private void UpdateModeUI()
        {
            pictureBox.Visible = !isVideoMode;
            webBrowser.Visible = isVideoMode;
            
            // Show/hide elements based on mode
            if (isVideoMode)
            {
                // Video mode layout
                browseButton.Visible = false;
                browseFolderButton.Visible = false;
                
                // Show video controls
                videoUrlLabel.Visible = true;
                videoUrlTextBox.Visible = true;
                addVideoButton.Visible = true;
                toggleModeButton.Visible = true;
                
                // Position toggle button at the left
                toggleModeButton.Left = 5;
                toggleModeButton.Top = browseButton.Top;
                
                // Position URL controls after the toggle button
                videoUrlLabel.Left = toggleModeButton.Right + 10;
                videoUrlTextBox.Left = videoUrlLabel.Right + 5;
                addVideoButton.Left = videoUrlTextBox.Right + 5;
            }
            else
            {
                // Image mode layout
                browseButton.Visible = true;
                browseFolderButton.Visible = true;
                
                // Hide video controls
                videoUrlLabel.Visible = false;
                videoUrlTextBox.Visible = false;
                addVideoButton.Visible = false;
                toggleModeButton.Visible = true;
                
                // Position toggle button after browse folder button
                toggleModeButton.Left = browseFolderButton.Right + 5;
            }
            
            // Update navigation buttons
            leftButton.Visible = !isVideoMode && currentImageIndex > 0;
            rightButton.Visible = !isVideoMode && currentImageIndex < imagePaths.Count - 1;
            
            // Update toggle button text
            toggleModeButton.Text = isVideoMode ? "Switch to Images" : "Switch to Video";
            
            // Update label color based on theme
            videoUrlLabel.ForeColor = this.BackColor.GetBrightness() < 0.5 ? Color.White : Color.Black;
            
            // Ensure proper layout
            OnResize(EventArgs.Empty);
        }

        // Update the OnResize method to ensure proper layout
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            
            // Always position color swatches at the right edge
            darkThemeButton.Left = bottomPanel.Width - darkThemeButton.Width - lightThemeButton.Width - 10;
            lightThemeButton.Left = bottomPanel.Width - lightThemeButton.Width - 5;
            
            // Position PiP button to the left of the color swatches
            pipButton.Left = darkThemeButton.Left - pipButton.Width - 10;
            
            // Adjust URL textbox width based on available space
            if (isVideoMode)
            {
                // Calculate maximum width for textbox to prevent overlap with PiP button
                int maxWidth = pipButton.Left - videoUrlLabel.Right - addVideoButton.Width - 20;
                if (maxWidth > 50) // Ensure we have at least some minimum width
                {
                    videoUrlTextBox.Width = maxWidth;
                    addVideoButton.Left = videoUrlTextBox.Right + 5;
                }
            }
            
            PositionNavigationButtons();
        }

        // Load video from text box
        private void LoadVideoFromTextBox()
        {
            if (string.IsNullOrWhiteSpace(videoUrlTextBox.Text))
            {
                MessageBox.Show("Please enter a YouTube URL", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            try
            {
                string videoId = ExtractVideoId(videoUrlTextBox.Text);
                if (string.IsNullOrEmpty(videoId))
                {
                    MessageBox.Show("Invalid YouTube URL", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // Get the current theme color
                Color panelColor = this.BackColor;
                string backgroundColor = $"#{panelColor.R:X2}{panelColor.G:X2}{panelColor.B:X2}";
                
                // Create HTML with embedded YouTube player that maintains 16:9 ratio
                string html = $@"
                    <!DOCTYPE html>
                    <html style='background-color: {backgroundColor}; margin: 0; padding: 0; height: 100%; overflow: hidden;'>
                    <head>
                        <style>
                            html, body {{
                                margin: 0;
                                padding: 0;
                                background-color: {backgroundColor};
                                overflow: hidden;
                                width: 100%;
                                height: 100%;
                            }}
                            body {{
                                display: flex;
                                align-items: center;
                                justify-content: center;
                            }}
                            .video-container {{
                                position: relative;
                                width: 100%;
                                height: 0;
                                padding-bottom: 56.25%; /* 16:9 Aspect Ratio */
                                max-width: 1200px;
                            }}
                            iframe {{
                                position: absolute;
                                top: 0;
                                left: 0;
                                width: 100%;
                                height: 100%;
                                border: none;
                            }}
                        </style>
                    </head>
                    <body>
                        <div class='video-container'>
                            <iframe 
                                src='https://www.youtube.com/embed/{videoId}?autoplay=0&rel=0&showinfo=0&modestbranding=1&color=white&iv_load_policy=3&fs=0'
                                frameborder='0'
                                allow='accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture'
                                allowfullscreen>
                            </iframe>
                        </div>
                    </body>
                    </html>";

                // Load the HTML into the WebBrowser
                webBrowser.DocumentText = html;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Extract video ID from URL
        private string ExtractVideoId(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;

            // Handle standard YouTube URLs
            var standardMatch = System.Text.RegularExpressions.Regex.Match(url, @"(?:youtube\.com\/watch\?v=|youtu\.be\/)([a-zA-Z0-9_-]{11})");
            if (standardMatch.Success)
            {
                return standardMatch.Groups[1].Value;
            }

            // If it's just the ID (11 characters)
            if (url.Length == 11 && System.Text.RegularExpressions.Regex.IsMatch(url, @"^[a-zA-Z0-9_-]{11}$"))
            {
                return url;
            }

            return null;
        }

        // Add this method to initialize the WebBrowser with the current theme
        private void InitializeWebBrowserBackground()
        {
            Color panelColor = this.BackColor;
            string backgroundColor = $"#{panelColor.R:X2}{panelColor.G:X2}{panelColor.B:X2}";
            
            string html = $@"
                <!DOCTYPE html>
                <html style='background-color: {backgroundColor}; margin: 0; padding: 0; height: 100%; overflow: hidden;'>
                <head>
                    <style>
                        html, body {{
                            margin: 0;
                            padding: 0;
                            background-color: {backgroundColor};
                            overflow: hidden;
                            width: 100%;
                            height: 100%;
                        }}
                    </style>
                </head>
                <body>
                    <!-- Empty body with background color -->
                </body>
                </html>";
            
            webBrowser.DocumentText = html;
        }

        // Handle PiP button click
        private void PipButton_Click(object sender, EventArgs e)
        {
            if (isVideoMode)
            {
                // For video mode, get the current HTML
                if (!string.IsNullOrEmpty(videoUrlTextBox.Text))
                {
                    string videoId = ExtractVideoId(videoUrlTextBox.Text);
                    if (!string.IsNullOrEmpty(videoId))
                    {
                        // Get the current theme color
                        Color panelColor = this.BackColor;
                        string backgroundColor = $"#{panelColor.R:X2}{panelColor.G:X2}{panelColor.B:X2}";
                        
                        // Create HTML for PiP window with better YouTube branding removal
                        string html = $@"
                            <!DOCTYPE html>
                            <html style='background-color: {backgroundColor}; margin: 0; padding: 0; height: 100%; overflow: hidden;'>
                            <head>
                                <style>
                                    html, body {{
                                        margin: 0;
                                        padding: 0;
                                        background-color: {backgroundColor};
                                        overflow: hidden;
                                        width: 100%;
                                        height: 100%;
                                    }}
                                    body {{
                                        display: flex;
                                        align-items: center;
                                        justify-content: center;
                                    }}
                                    iframe {{
                                        width: 100%;
                                        height: 100%;
                                        border: none;
                                    }}
                                    /* Hide YouTube title and other elements */
                                    iframe {{
                                        position: relative;
                                        z-index: 1;
                                    }}
                                    /* This creates an overlay that blocks the top part of the video where the title is */
                                    body::before {{
                                        content: '';
                                        position: absolute;
                                        top: 0;
                                        left: 0;
                                        right: 0;
                                        height: 40px; /* Height of the YouTube title bar */
                                        background-color: {backgroundColor};
                                        z-index: 2;
                                    }}
                                </style>
                            </head>
                            <body>
                                <iframe 
                                    src='https://www.youtube.com/embed/{videoId}?autoplay=0&rel=0&showinfo=0&modestbranding=1&color=white&iv_load_policy=3&fs=0&controls=1'
                                    frameborder='0'
                                    allow='accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture'
                                    allowfullscreen>
                                </iframe>
                            </body>
                            </html>";
                        
                        var pipForm = new PictureInPictureForm(null, html);
                        pipForm.Show();
                    }
                }
            }
            else
            {
                // For image mode, get the current image
                if (pictureBox.Image != null && imagePaths.Count > 0)
                {
                    // Create a copy of the image to avoid disposal issues
                    Image imageCopy = new Bitmap(pictureBox.Image);
                    var pipForm = new PictureInPictureForm(imageCopy, null, imagePaths, currentImageIndex);
                    pipForm.Show();
                }
            }
        }
    }

    /// <summary>
    /// This represents the actual panel that will be saved in Rhino.
    /// </summary>
    [System.Runtime.InteropServices.Guid("FC647413-3ED6-42DC-B089-0DA35AEE59DE")]
    public class MediaViewerPanelHost : System.Windows.Forms.UserControl
    {
        private static MediaViewerPanelHost instance;
        public static MediaViewerPanelHost Instance => instance ?? (instance = new MediaViewerPanelHost(0));

        private MediaViewerPanel panelUserControl;

        public MediaViewerPanelHost(uint documentSerialNumber)
        {
            // Create the user control
            panelUserControl = new MediaViewerPanel();
            
            // Add it directly to this control
            Controls.Add(panelUserControl);
            panelUserControl.Dock = DockStyle.Fill;
        }

        /// <summary>
        /// Show or hide the panel.
        /// </summary>
        public static void TogglePanel()
        {
            var panelId = new Guid("FC647413-3ED6-42DC-B089-0DA35AEE59DE");

            if (Rhino.UI.Panels.IsPanelVisible(panelId))
            {
                Rhino.UI.Panels.ClosePanel(panelId);
            }
            else
            {
                Rhino.UI.Panels.OpenPanel(panelId);
            }
        }
    }
} 