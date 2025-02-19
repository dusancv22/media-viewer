using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Rhino;
using Rhino.UI;

namespace MediaViewer
{
    /// <summary>
    /// This is the user control that represents our panel.
    /// </summary>
    public class MediaViewerPanel : System.Windows.Forms.UserControl
    {
        private System.Windows.Forms.PictureBox pictureBox;
        private System.Windows.Forms.Button browseButton;
        
        public MediaViewerPanel()
        {
            InitializeComponents();
            
            // Set panel background to #323232 (50, 50, 50)
            var panelColor = Color.FromArgb(50, 50, 50);
            BackColor = panelColor;
            pictureBox.BackColor = panelColor;
            browseButton.BackColor = panelColor;
            browseButton.ForeColor = Color.White;
        }

        private void InitializeComponents()
        {
            var panelColor = Color.FromArgb(50, 50, 50);
            
            // Create and configure the PictureBox
            pictureBox = new System.Windows.Forms.PictureBox
            {
                Dock = System.Windows.Forms.DockStyle.Fill,
                SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom,
                BackColor = panelColor
            };

            // Create and configure the Browse button
            browseButton = new System.Windows.Forms.Button
            {
                Text = "Browse",
                Dock = System.Windows.Forms.DockStyle.Bottom,
                Height = 30,
                BackColor = panelColor,
                ForeColor = Color.White
            };
            browseButton.Click += BrowseButton_Click;

            // Add controls to panel
            Controls.Add(pictureBox);
            Controls.Add(browseButton);
        }

        private void BrowseButton_Click(object sender, EventArgs e)
        {
            using (System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog())
            {
                openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif;*.bmp|All files (*.*)|*.*";
                openFileDialog.FilterIndex = 1;

                if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    try
                    {
                        if (pictureBox.Image != null)
                        {
                            pictureBox.Image.Dispose();
                        }
                        pictureBox.Image = System.Drawing.Image.FromFile(openFileDialog.FileName);
                    }
                    catch (Exception ex)
                    {
                        System.Windows.Forms.MessageBox.Show($"Error loading image: {ex.Message}", "Error", 
                            System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Error);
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