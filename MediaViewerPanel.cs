using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Rhino;
using Rhino.UI;
using System.Collections.Generic;
using System.IO;
using System.Linq;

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

        public MediaViewerPanel()
        {
            InitializeComponents();
            
            var panelColor = Color.FromArgb(50, 50, 50);
            BackColor = panelColor;
            UpdateControlColors(panelColor);
        }

        private void UpdateControlColors(Color panelColor)
        {
            pictureBox.BackColor = panelColor;
            browseButton.BackColor = panelColor;
            browseFolderButton.BackColor = panelColor;
            
            browseButton.ForeColor = Color.White;
            browseFolderButton.ForeColor = Color.White;
        }

        private void InitializeComponents()
        {
            var panelColor = Color.FromArgb(50, 50, 50);
            
            // Picture Box
            pictureBox = new PictureBox
            {
                Dock = DockStyle.Fill,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = panelColor
            };

            // Navigation Buttons with improved visibility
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
            leftButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 80, 80);
            leftButton.Click += PrevButton_Click;
            leftButton.BringToFront();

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
            rightButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(80, 80, 80);
            rightButton.Click += NextButton_Click;
            rightButton.BringToFront();

            // Bottom panel for buttons
            var bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 30,
                BackColor = panelColor
            };

            // Browse buttons
            browseButton = new Button
            {
                Text = "Select Files",
                Width = 100,
                BackColor = panelColor,
                ForeColor = Color.White
            };
            browseButton.Click += BrowseButton_Click;

            browseFolderButton = new Button
            {
                Text = "Select Folder",
                Width = 100,
                BackColor = panelColor,
                ForeColor = Color.White
            };
            browseFolderButton.Click += BrowseFolderButton_Click;

            // Layout
            bottomPanel.Controls.Add(browseButton);
            bottomPanel.Controls.Add(browseFolderButton);
            browseButton.Left = 5;
            browseFolderButton.Left = browseButton.Right + 5;

            // Add controls in specific order
            Controls.Add(pictureBox);
            Controls.Add(bottomPanel);
            Controls.Add(leftButton);    // Add buttons last to keep them on top
            Controls.Add(rightButton);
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