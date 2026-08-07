using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using MediaViewer.Core;
using Rhino;
using Rhino.ApplicationSettings;

namespace MediaViewer
{
    public class MediaViewerPanel : UserControl
    {
        private readonly ImageCatalog imageCatalog = new ImageCatalog();
        private readonly ZoomableImageControl pictureBox;
        private readonly YouTubePlayerControl videoPlayer;
        private readonly Button browseButton;
        private readonly Button browseFolderButton;
        private readonly Button leftButton;
        private readonly Button rightButton;
        private readonly Button toggleModeButton;
        private readonly Button addVideoButton;
        private readonly Button pipButton;
        private readonly Button resetZoomButton;
        private readonly TextBox videoUrlTextBox;
        private readonly Label videoUrlLabel;
        private readonly Label statusLabel;
        private readonly TableLayoutPanel toolbar;
        private readonly FlowLayoutPanel imageActionsPanel;
        private readonly TableLayoutPanel videoActionsPanel;
        private readonly ToolTip toolTip;
        private bool isVideoMode;
        private bool navigationHover;

        public MediaViewerPanel()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            MinimumSize = new Size(340, 240);
            AccessibleName = "Media Viewer";

            toolTip = new ToolTip
            {
                AutoPopDelay = 6000,
                InitialDelay = 400,
                ReshowDelay = 100,
                ShowAlways = true
            };

            pictureBox = new ZoomableImageControl
            {
                Dock = DockStyle.Fill,
                AccessibleName = "Image viewer"
            };
            pictureBox.ZoomChanged += PictureBox_ZoomChanged;
            pictureBox.MouseEnter += NavigationControl_MouseEnter;
            pictureBox.MouseLeave += NavigationControl_MouseLeave;

            videoPlayer = new YouTubePlayerControl
            {
                Dock = DockStyle.Fill,
                Visible = false,
                AccessibleName = "YouTube player"
            };

            browseButton = CreateButton("Open Files");
            browseButton.AccessibleName = "Open image files";
            browseButton.Click += BrowseButton_Click;
            toolTip.SetToolTip(browseButton, "Choose one or more image files (Ctrl+O)");

            browseFolderButton = CreateButton("Open Folder");
            browseFolderButton.AccessibleName = "Open image folder";
            browseFolderButton.Click += BrowseFolderButton_Click;
            toolTip.SetToolTip(browseFolderButton, "Load supported images from a folder (Ctrl+Shift+O)");

            toggleModeButton = CreateButton("View Videos");
            toggleModeButton.AccessibleName = "Switch between image and video modes";
            toggleModeButton.Click += ToggleModeButton_Click;
            toolTip.SetToolTip(toggleModeButton, "Switch between image and YouTube viewing");

            addVideoButton = CreateButton("Load Video");
            addVideoButton.AccessibleName = "Load YouTube video";
            addVideoButton.Click += async (sender, args) => await LoadVideoFromTextBoxAsync();
            toolTip.SetToolTip(addVideoButton, "Load the entered YouTube URL");

            pipButton = CreateButton("Open in Window");
            pipButton.AccessibleName = "Open current media in a separate window";
            pipButton.Click += PipButton_Click;
            toolTip.SetToolTip(pipButton, "Open the current image or video in a Rhino-owned window");

            resetZoomButton = CreateButton("Fit Image");
            resetZoomButton.AccessibleName = "Reset image zoom to fit";
            resetZoomButton.Visible = false;
            resetZoomButton.Click += (sender, args) => pictureBox.ResetZoom();
            toolTip.SetToolTip(resetZoomButton, "Reset zoom and fit the image (0)");

            leftButton = CreateNavigationButton("◀", "Previous image");
            leftButton.Click += PrevButton_Click;
            leftButton.MouseEnter += NavigationControl_MouseEnter;
            leftButton.MouseLeave += NavigationControl_MouseLeave;
            toolTip.SetToolTip(leftButton, "Previous image (Left Arrow)");

            rightButton = CreateNavigationButton("▶", "Next image");
            rightButton.Click += NextButton_Click;
            rightButton.MouseEnter += NavigationControl_MouseEnter;
            rightButton.MouseLeave += NavigationControl_MouseLeave;
            toolTip.SetToolTip(rightButton, "Next image (Right Arrow)");

            videoUrlLabel = new Label
            {
                Text = "YouTube URL",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(0, 6, 6, 6)
            };

            videoUrlTextBox = new TextBox
            {
                AccessibleName = "YouTube URL",
                Dock = DockStyle.Fill,
                MinimumSize = new Size(100, 0),
                Margin = new Padding(0, 4, 6, 4)
            };
            videoUrlTextBox.KeyDown += VideoUrlTextBox_KeyDown;
            toolTip.SetToolTip(videoUrlTextBox, "Paste a YouTube URL or an 11-character video ID");

            statusLabel = new Label
            {
                AccessibleName = "Current media status",
                AutoEllipsis = true,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Margin = new Padding(0, 4, 8, 4)
            };

            imageActionsPanel = CreateFlowPanel();
            imageActionsPanel.Controls.Add(browseButton);
            imageActionsPanel.Controls.Add(browseFolderButton);

            videoActionsPanel = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 3,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            videoActionsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            videoActionsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            videoActionsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            videoActionsPanel.Controls.Add(videoUrlLabel, 0, 0);
            videoActionsPanel.Controls.Add(videoUrlTextBox, 1, 0);
            videoActionsPanel.Controls.Add(addVideoButton, 2, 0);
            videoActionsPanel.Visible = false;

            FlowLayoutPanel utilityActionsPanel = CreateFlowPanel();
            utilityActionsPanel.WrapContents = true;
            utilityActionsPanel.Controls.Add(resetZoomButton);
            utilityActionsPanel.Controls.Add(pipButton);
            utilityActionsPanel.Controls.Add(toggleModeButton);

            var utilityRow = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            utilityRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            utilityRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            utilityRow.Controls.Add(statusLabel, 0, 0);
            utilityRow.Controls.Add(utilityActionsPanel, 1, 0);

            toolbar = new TableLayoutPanel
            {
                AccessibleName = "Media Viewer toolbar",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 3,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = new Padding(6, 4, 6, 4)
            };
            toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            toolbar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            toolbar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            toolbar.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            toolbar.Controls.Add(imageActionsPanel, 0, 0);
            toolbar.Controls.Add(videoActionsPanel, 0, 1);
            toolbar.Controls.Add(utilityRow, 0, 2);

            var contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                AccessibleName = "Media content"
            };
            contentPanel.Controls.Add(pictureBox);
            contentPanel.Controls.Add(videoPlayer);
            contentPanel.Controls.Add(leftButton);
            contentPanel.Controls.Add(rightButton);
            contentPanel.Resize += (sender, args) => PositionNavigationButtons();

            var rootLayout = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 2,
                Dock = DockStyle.Fill,
                Margin = Padding.Empty,
                Padding = Padding.Empty
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            rootLayout.Controls.Add(contentPanel, 0, 0);
            rootLayout.Controls.Add(toolbar, 0, 1);
            Controls.Add(rootLayout);

            Size = new Size(800, 600);
            RhinoApp.AppSettingsChanged += RhinoApp_AppSettingsChanged;
            ApplyRhinoTheme();
            UpdateModeUI();
            UpdateMediaStatus();
        }

        private static Button CreateButton(string text)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 30),
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 2, 6, 2),
                Padding = new Padding(6, 1, 6, 1),
                UseMnemonic = false
            };
            button.FlatAppearance.BorderSize = 1;
            return button;
        }

        private static Button CreateNavigationButton(string text, string accessibleName)
        {
            Button button = CreateButton(text);
            button.AccessibleName = accessibleName;
            button.AutoSize = false;
            button.Size = new Size(40, 40);
            button.Padding = Padding.Empty;
            button.Visible = false;
            return button;
        }

        private static FlowLayoutPanel CreateFlowPanel()
        {
            return new FlowLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                WrapContents = true
            };
        }

        private void RhinoApp_AppSettingsChanged(object? sender, EventArgs e)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action(ApplyRhinoTheme));
            }
            else
            {
                ApplyRhinoTheme();
            }
        }

        private void ApplyRhinoTheme()
        {
            Color background = AppearanceSettings.GetPaintColor(PaintColor.PanelBackground, true);
            Color text = AppearanceSettings.GetPaintColor(PaintColor.TextEnabled, true);
            Color buttonBackground = AppearanceSettings.GetPaintColor(PaintColor.NormalStart, true);
            Color border = AppearanceSettings.GetPaintColor(PaintColor.NormalBorder, true);
            Color editBackground = AppearanceSettings.GetPaintColor(PaintColor.EditBoxBackground, true);
            Color hover = AppearanceSettings.GetPaintColor(PaintColor.MouseOverControlStart, true);

            BackColor = background;
            ForeColor = text;
            toolbar.BackColor = background;
            pictureBox.BackColor = background;
            videoUrlLabel.ForeColor = text;
            statusLabel.ForeColor = text;
            videoUrlTextBox.BackColor = editBackground;
            videoUrlTextBox.ForeColor = text;

            ApplyButtonTheme(this, buttonBackground, text, border, hover);
            videoPlayer.SetTheme(background, text);
        }

        private static void ApplyButtonTheme(
            Control parent,
            Color background,
            Color foreground,
            Color border,
            Color hover)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is Button button)
                {
                    button.BackColor = background;
                    button.ForeColor = foreground;
                    button.FlatAppearance.BorderColor = border;
                    button.FlatAppearance.MouseOverBackColor = hover;
                }

                if (control.HasChildren)
                {
                    ApplyButtonTheme(control, background, foreground, border, hover);
                }
            }
        }

        private void PictureBox_ZoomChanged(object? sender, EventArgs e)
        {
            resetZoomButton.Visible = !isVideoMode && pictureBox.IsZoomed;
            UpdateMediaStatus();
        }

        private async void VideoUrlTextBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.Handled = true;
            e.SuppressKeyPress = true;
            await LoadVideoFromTextBoxAsync();
        }

        private void NavigationControl_MouseEnter(object? sender, EventArgs e)
        {
            navigationHover = true;
            UpdateNavigationVisibility();
        }

        private void NavigationControl_MouseLeave(object? sender, EventArgs e)
        {
            Point panelPoint = PointToClient(Cursor.Position);
            bool overPicture = pictureBox.Visible &&
                pictureBox.ClientRectangle.Contains(pictureBox.PointToClient(Cursor.Position));
            bool overLeft = leftButton.Visible && leftButton.Bounds.Contains(panelPoint);
            bool overRight = rightButton.Visible && rightButton.Bounds.Contains(panelPoint);

            navigationHover = overPicture || overLeft || overRight;
            UpdateNavigationVisibility();
        }

        private void UpdateNavigationVisibility()
        {
            leftButton.Visible = !isVideoMode && navigationHover && imageCatalog.CurrentIndex > 0;
            rightButton.Visible = !isVideoMode && navigationHover &&
                                  imageCatalog.CurrentIndex < imageCatalog.Count - 1;

            if (leftButton.Visible)
            {
                leftButton.BringToFront();
            }

            if (rightButton.Visible)
            {
                rightButton.BringToFront();
            }
        }

        private void PositionNavigationButtons()
        {
            if (pictureBox.Parent == null)
            {
                return;
            }

            int verticalCenter = (pictureBox.Parent.ClientSize.Height - leftButton.Height) / 2;
            leftButton.Location = new Point(12, verticalCenter);
            rightButton.Location = new Point(
                pictureBox.Parent.ClientSize.Width - rightButton.Width - 12,
                verticalCenter);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionNavigationButtons();
        }

        private bool ReplaceImageSelection(IEnumerable<string> paths)
        {
            var candidateCatalog = new ImageCatalog();
            candidateCatalog.ReplacePaths(paths);
            if (!candidateCatalog.TryGetPath(0, out string firstPath))
            {
                return false;
            }

            Bitmap? replacement = null;
            try
            {
                replacement = ImageLoader.LoadUnlocked(firstPath);
                imageCatalog.ReplacePaths(candidateCatalog.Paths);
                pictureBox.Image = replacement;
                replacement = null;
                imageCatalog.TryCommitIndex(0);
                UpdateNavigationVisibility();
                UpdateMediaStatus();
                return true;
            }
            catch (Exception exception)
            {
                replacement?.Dispose();
                MessageBox.Show(
                    "Error loading image: " + exception.Message,
                    "Image Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return false;
            }
        }

        private void LoadImage(int index)
        {
            if (!imageCatalog.TryGetPath(index, out string imagePath))
            {
                return;
            }

            Bitmap? replacement = null;
            try
            {
                replacement = ImageLoader.LoadUnlocked(imagePath);
                pictureBox.Image = replacement;
                replacement = null;
                imageCatalog.TryCommitIndex(index);
                UpdateNavigationVisibility();
                UpdateMediaStatus();
            }
            catch (Exception exception)
            {
                replacement?.Dispose();
                MessageBox.Show(
                    "Error loading image: " + exception.Message,
                    "Image Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void BrowseButton_Click(object? sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp",
                FilterIndex = 1,
                Multiselect = true,
                Title = "Open images"
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    ReplaceImageSelection(dialog.FileNames);
                }
            }
        }

        private void BrowseFolderButton_Click(object? sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog
            {
                Description = "Choose a folder containing JPG, PNG, or BMP images"
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    string[] extensions = { "*.jpg", "*.jpeg", "*.png", "*.bmp" };
                    string[] paths = extensions
                        .SelectMany(extension => Directory.GetFiles(dialog.SelectedPath, extension))
                        .ToArray();

                    if (paths.Length == 0)
                    {
                        MessageBox.Show(
                            "No supported images were found in the selected folder.",
                            "No Images",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
                        return;
                    }

                    ReplaceImageSelection(paths);
                }
                catch (Exception exception)
                {
                    MessageBox.Show(
                        "The folder could not be read: " + exception.Message,
                        "Folder Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void PrevButton_Click(object? sender, EventArgs e)
        {
            if (imageCatalog.TryGetAdjacentIndex(-1, out int index))
            {
                LoadImage(index);
            }
        }

        private void NextButton_Click(object? sender, EventArgs e)
        {
            if (imageCatalog.TryGetAdjacentIndex(1, out int index))
            {
                LoadImage(index);
            }
        }

        private void ToggleModeButton_Click(object? sender, EventArgs e)
        {
            isVideoMode = !isVideoMode;
            if (!isVideoMode)
            {
                videoPlayer.Stop();
                pictureBox.ResetZoom();
            }

            UpdateModeUI();
        }

        private void UpdateModeUI()
        {
            pictureBox.Visible = !isVideoMode;
            videoPlayer.Visible = isVideoMode;
            imageActionsPanel.Visible = !isVideoMode;
            videoActionsPanel.Visible = isVideoMode;
            resetZoomButton.Visible = !isVideoMode && pictureBox.IsZoomed;
            toggleModeButton.Text = isVideoMode ? "View Images" : "View Videos";

            if (isVideoMode)
            {
                videoPlayer.BringToFront();
            }
            else
            {
                pictureBox.BringToFront();
            }

            UpdateNavigationVisibility();
            UpdateMediaStatus();
            toolbar.PerformLayout();
        }

        private async Task LoadVideoFromTextBoxAsync()
        {
            if (!YouTubeVideoIdParser.TryParse(videoUrlTextBox.Text, out string videoId))
            {
                MessageBox.Show(
                    "Enter a valid YouTube URL or 11-character video ID.",
                    "Invalid YouTube URL",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            await videoPlayer.LoadVideoAsync(videoId);
            UpdateMediaStatus();
        }

        private void UpdateMediaStatus()
        {
            if (isVideoMode)
            {
                statusLabel.Text = string.IsNullOrEmpty(videoPlayer.CurrentVideoId)
                    ? "Enter a YouTube URL to begin"
                    : "YouTube video • " + videoPlayer.CurrentVideoId;
                return;
            }

            if (imageCatalog.CurrentIndex < 0 || string.IsNullOrEmpty(imageCatalog.CurrentPath))
            {
                statusLabel.Text = "No image selected";
                return;
            }

            statusLabel.Text = string.Format(
                "{0}  •  {1} of {2}  •  {3:0}%",
                Path.GetFileName(imageCatalog.CurrentPath),
                imageCatalog.CurrentIndex + 1,
                imageCatalog.Count,
                pictureBox.Zoom * 100f);
        }

        private void PipButton_Click(object? sender, EventArgs e)
        {
            try
            {
                if (isVideoMode)
                {
                    OpenVideoPictureInPicture();
                }
                else
                {
                    OpenImagePictureInPicture();
                }
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "The media window could not be opened: " + exception.Message,
                    "Window Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void OpenVideoPictureInPicture()
        {
            if (!YouTubeVideoIdParser.TryParse(videoUrlTextBox.Text, out string videoId))
            {
                MessageBox.Show(
                    "Enter a valid YouTube URL before opening a separate window.",
                    "Missing Video",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var form = new VideoPictureInPictureForm(videoId, BackColor);
            form.ShowOwnedByRhino();
        }

        private void OpenImagePictureInPicture()
        {
            string currentPath = imageCatalog.CurrentPath;
            if (pictureBox.Image == null || string.IsNullOrEmpty(currentPath))
            {
                MessageBox.Show(
                    "Open an image before opening a separate window.",
                    "No Image",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!File.Exists(currentPath))
            {
                MessageBox.Show(
                    "The image file no longer exists: " + currentPath,
                    "File Missing",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            var form = new ImagePictureInPictureForm(
                new List<string>(imageCatalog.Paths),
                imageCatalog.CurrentIndex);
            form.ShowOwnedByRhino();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.O))
            {
                BrowseButton_Click(this, EventArgs.Empty);
                return true;
            }

            if (keyData == (Keys.Control | Keys.Shift | Keys.O))
            {
                BrowseFolderButton_Click(this, EventArgs.Empty);
                return true;
            }

            if (!isVideoMode)
            {
                switch (keyData)
                {
                    case Keys.Left:
                        PrevButton_Click(this, EventArgs.Empty);
                        return true;
                    case Keys.Right:
                        NextButton_Click(this, EventArgs.Empty);
                        return true;
                    case Keys.Add:
                    case Keys.Oemplus:
                    case Keys.Shift | Keys.Oemplus:
                        pictureBox.SetZoom(pictureBox.Zoom + 0.1f);
                        return true;
                    case Keys.Subtract:
                    case Keys.OemMinus:
                        pictureBox.SetZoom(pictureBox.Zoom - 0.1f);
                        return true;
                    case Keys.D0:
                    case Keys.NumPad0:
                        pictureBox.ResetZoom();
                        return true;
                }
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                RhinoApp.AppSettingsChanged -= RhinoApp_AppSettingsChanged;
                toolTip.Dispose();
                pictureBox.Image = null;
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Hosts the application-wide Media Viewer panel created and owned by Rhino.
    /// </summary>
    [System.Runtime.InteropServices.Guid("D07FB512-DCD3-4D06-B0AB-8CB5648709F1")]
    public class MediaViewerPanelHost : UserControl
    {
        public static Guid PanelId => typeof(MediaViewerPanelHost).GUID;

        private readonly MediaViewerPanel panelUserControl;

        public MediaViewerPanelHost()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            panelUserControl = new MediaViewerPanel
            {
                Dock = DockStyle.Fill
            };
            Controls.Add(panelUserControl);
        }

        public static void TogglePanel()
        {
            if (Rhino.UI.Panels.IsPanelVisible(PanelId))
            {
                Rhino.UI.Panels.ClosePanel(PanelId);
            }
            else
            {
                Rhino.UI.Panels.OpenPanel(PanelId);
            }
        }
    }
}
