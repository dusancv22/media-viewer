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

            // Add controls to form
            Controls.AddRange(new Control[] { pictureBox, bottomPanel, leftButton, rightButton });
            bottomPanel.Controls.AddRange(new Control[] { browseButton, browseFolderButton, darkThemeButton, lightThemeButton });

            // Add back the button positioning
            browseButton.Left = 5;
            browseButton.Top = (bottomPanel.Height - browseButton.Height) / 2;
            browseFolderButton.Left = browseButton.Right + 5;
            browseFolderButton.Top = browseButton.Top;

            // Position the color swatches
            darkThemeButton.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            lightThemeButton.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            darkThemeButton.Left = bottomPanel.Width - darkThemeButton.Width - lightThemeButton.Width - 10;
            lightThemeButton.Left = bottomPanel.Width - lightThemeButton.Width - 5;
            darkThemeButton.Top = (bottomPanel.Height - darkThemeButton.Height) / 2;
            lightThemeButton.Top = (bottomPanel.Height - lightThemeButton.Height) / 2;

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

            // Update button themes
            foreach (Control control in bottomPanel.Controls)
            {
                if (control is Button button && button != darkThemeButton && button != lightThemeButton)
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