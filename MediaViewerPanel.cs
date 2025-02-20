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
        private Button toggleModeButton;
        private Button addVideoButton;
        private bool isVideoMode = false;

        public MediaViewerPanel()
        {
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            // Create bottom panel
            bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 40,
                BackColor = Color.FromArgb(50, 50, 50)
            };

            // Picture Box
            pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(50, 50, 50)
            };

            // Browse buttons
            browseButton = new Button
            {
                Text = "Select Files",
                Width = 100,
                Height = 30,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 60),
                FlatStyle = FlatStyle.Flat
            };
            browseButton.FlatAppearance.BorderSize = 0;
            browseButton.Click += BrowseButton_Click;

            browseFolderButton = new Button
            {
                Text = "Select Folder",
                Width = 100,
                Height = 30,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 60),
                FlatStyle = FlatStyle.Flat
            };
            browseFolderButton.FlatAppearance.BorderSize = 0;
            browseFolderButton.Click += BrowseFolderButton_Click;

            // Add toggle and video buttons
            toggleModeButton = new Button
            {
                Text = "Switch to Video",
                Width = 100,
                Height = 30,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 60),
                FlatStyle = FlatStyle.Flat
            };
            toggleModeButton.FlatAppearance.BorderSize = 0;
            toggleModeButton.Click += ToggleModeButton_Click;

            addVideoButton = new Button
            {
                Text = "Add Video",
                Width = 100,
                Height = 30,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 60),
                FlatStyle = FlatStyle.Flat,
                Visible = false
            };
            addVideoButton.FlatAppearance.BorderSize = 0;
            addVideoButton.Click += AddVideoButton_Click;

            // Navigation Buttons
            leftButton = new Button
            {
                Text = "◀",
                Width = 40,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16),
                Visible = false
            };
            leftButton.FlatAppearance.BorderSize = 0;
            leftButton.Click += PrevButton_Click;

            rightButton = new Button
            {
                Text = "▶",
                Width = 40,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16),
                Visible = false
            };
            rightButton.FlatAppearance.BorderSize = 0;
            rightButton.Click += NextButton_Click;

            // Add controls to bottom panel
            bottomPanel.Controls.Add(browseButton);
            bottomPanel.Controls.Add(browseFolderButton);
            bottomPanel.Controls.Add(toggleModeButton);
            bottomPanel.Controls.Add(addVideoButton);

            // Position all buttons
            browseButton.Left = 5;
            browseButton.Top = (bottomPanel.Height - browseButton.Height) / 2;
            browseFolderButton.Left = browseButton.Right + 5;
            browseFolderButton.Top = browseButton.Top;
            toggleModeButton.Left = browseFolderButton.Right + 5;
            toggleModeButton.Top = browseButton.Top;
            addVideoButton.Left = toggleModeButton.Right + 5;
            addVideoButton.Top = browseButton.Top;

            // Add controls to form
            Controls.Add(pictureBox);
            Controls.Add(bottomPanel);
            Controls.Add(leftButton);
            Controls.Add(rightButton);

            // Set initial size
            this.Size = new Size(800, 600);
            PositionNavigationButtons();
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
                    
                    // Update navigation buttons
                    leftButton.Visible = currentImageIndex > 0;
                    rightButton.Visible = currentImageIndex < imagePaths.Count - 1;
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

        private void ToggleModeButton_Click(object sender, EventArgs e)
        {
            isVideoMode = !isVideoMode;
            UpdateModeUI();
        }

        private void UpdateModeUI()
        {
            pictureBox.Visible = !isVideoMode;
            browseButton.Visible = !isVideoMode;
            browseFolderButton.Visible = !isVideoMode;
            addVideoButton.Visible = isVideoMode;
            leftButton.Visible = !isVideoMode && currentImageIndex > 0;
            rightButton.Visible = !isVideoMode && currentImageIndex < imagePaths.Count - 1;
            toggleModeButton.Text = isVideoMode ? "Switch to Images" : "Switch to Video";
        }

        private void AddVideoButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new VideoUrlDialog())
            {
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        string videoId = dialog.VideoUrl;
                        string url = $"https://www.youtube.com/watch?v={videoId}";
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = url,
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error opening video: {ex.Message}", "Error", 
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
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