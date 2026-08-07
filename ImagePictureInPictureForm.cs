using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using MediaViewer.Core;

namespace MediaViewer
{
    public sealed class ImagePictureInPictureForm : PictureInPictureFormBase
    {
        private const float InitialAspectRatio = 16f / 9f;

        private readonly List<string> imagePaths;
        private readonly ZoomableImageControl pictureBox;
        private readonly Button leftButton;
        private readonly Button rightButton;
        private readonly Button dragHandleButton;
        private readonly TrackBar zoomTrackBar;
        private readonly Button resetZoomButton;
        private int currentImageIndex;

        public ImagePictureInPictureForm(List<string> paths, int index)
            : base(InitialAspectRatio, Color.FromArgb(50, 50, 50))
        {
            if (paths == null || paths.Count == 0 || index < 0 || index >= paths.Count)
            {
                throw new ArgumentException("A valid image list and selected index are required.");
            }

            imagePaths = new List<string>(paths);
            currentImageIndex = index;

            pictureBox = new ZoomableImageControl
            {
                Dock = DockStyle.Fill,
                BackColor = BackColor,
                AccessibleName = "Picture-in-picture image viewer"
            };
            pictureBox.MouseDown += PictureBox_MouseDown;
            pictureBox.ZoomChanged += PictureBox_ZoomChanged;

            leftButton = CreateOverlayButton("◀", "Previous image");
            leftButton.Click += (sender, args) => NavigateImages(-1);

            rightButton = CreateOverlayButton("▶", "Next image");
            rightButton.Click += (sender, args) => NavigateImages(1);

            dragHandleButton = CreateOverlayButton("≡", "Move picture-in-picture window");
            dragHandleButton.Size = new Size(24, 24);
            dragHandleButton.Location = new Point(6, 6);
            dragHandleButton.Cursor = Cursors.SizeAll;
            dragHandleButton.MouseDown += (sender, args) => BeginWindowDrag(args);
            SetToolTip(dragHandleButton, "Drag to move the window");
            SetToolTip(leftButton, "Previous image (Left Arrow)");
            SetToolTip(rightButton, "Next image (Right Arrow)");

            zoomTrackBar = new TrackBar
            {
                Name = "ImageZoomTrackBar",
                AccessibleName = "Image zoom",
                Minimum = 10,
                Maximum = 500,
                Value = 100,
                TickFrequency = 50,
                LargeChange = 50,
                SmallChange = 10,
                Width = 150,
                Height = 30,
                Anchor = AnchorStyles.Bottom,
                BackColor = Color.FromArgb(70, 70, 70),
                ForeColor = Color.White,
                Visible = false
            };
            zoomTrackBar.ValueChanged += (sender, args) =>
                pictureBox.SetZoom(zoomTrackBar.Value / 100f);
            SetToolTip(zoomTrackBar, "Adjust image zoom (+/-)");

            resetZoomButton = CreateOverlayButton("Fit", "Reset image to fit");
            resetZoomButton.Size = new Size(36, 24);
            resetZoomButton.Anchor = AnchorStyles.Bottom;
            resetZoomButton.Click += (sender, args) => pictureBox.ResetZoom();
            SetToolTip(resetZoomButton, "Reset zoom and fit the image (0)");

            Controls.Add(pictureBox);
            Controls.Add(leftButton);
            Controls.Add(rightButton);
            Controls.Add(dragHandleButton);
            Controls.Add(zoomTrackBar);
            Controls.Add(resetZoomButton);

            try
            {
                LoadImageFromPath(imagePaths[index], resizeWindow: true);
            }
            catch
            {
                Dispose();
                throw;
            }
            PositionImageControls();
            SetOverlayVisibility(true);
            BringOverlayControlsToFront();
        }

        private static Button CreateOverlayButton(string text, string accessibleName)
        {
            var button = new Button
            {
                Text = text,
                AccessibleName = accessibleName,
                Size = new Size(30, 30),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Visible = false
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void PictureBox_MouseDown(object? sender, MouseEventArgs e)
        {
            if (!pictureBox.CanPan)
            {
                BeginWindowDrag(e);
            }
        }

        private void PictureBox_ZoomChanged(object? sender, EventArgs e)
        {
            int percentage = (int)Math.Round(pictureBox.Zoom * 100f);
            percentage = Math.Max(zoomTrackBar.Minimum, Math.Min(zoomTrackBar.Maximum, percentage));
            if (zoomTrackBar.Value != percentage)
            {
                zoomTrackBar.Value = percentage;
            }
        }

        private void LoadImageFromPath(string path, bool resizeWindow)
        {
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The image file no longer exists.", path);
            }

            Bitmap? replacement = null;
            try
            {
                replacement = ImageLoader.LoadUnlocked(path);
                float aspectRatio = replacement.Width / (float)replacement.Height;
                int preferredLongSide = resizeWindow ? 400 : Math.Max(Width, Height);

                pictureBox.Image = replacement;
                replacement = null;
                ConfigureAspectRatio(
                    aspectRatio,
                    resizeWindow: true,
                    preferredLongSide: preferredLongSide);
            }
            catch
            {
                replacement?.Dispose();
                throw;
            }
        }

        private void NavigateImages(int direction)
        {
            int newIndex = currentImageIndex + direction;
            if (newIndex < 0 || newIndex >= imagePaths.Count)
            {
                return;
            }

            try
            {
                LoadImageFromPath(imagePaths[newIndex], resizeWindow: false);
                currentImageIndex = newIndex;
                SetOverlayVisibility(true);
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    "Error loading image: " + exception.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void PositionImageControls()
        {
            if (leftButton == null)
            {
                return;
            }

            leftButton.Location = new Point(10, (ClientSize.Height - leftButton.Height) / 2);
            rightButton.Location = new Point(
                ClientSize.Width - rightButton.Width - 10,
                (ClientSize.Height - rightButton.Height) / 2);
            zoomTrackBar.Location = new Point(
                Math.Max(4, (ClientSize.Width - zoomTrackBar.Width - resetZoomButton.Width - 5) / 2),
                ClientSize.Height - zoomTrackBar.Height - 10);
            resetZoomButton.Location = new Point(zoomTrackBar.Right + 5, zoomTrackBar.Top);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionImageControls();
        }

        protected override void SetOverlayVisibility(bool visible)
        {
            base.SetOverlayVisibility(visible);
            if (leftButton == null)
            {
                return;
            }

            zoomTrackBar.Visible = visible;
            resetZoomButton.Visible = visible;
            dragHandleButton.Visible = visible;
            leftButton.Visible = visible && currentImageIndex > 0;
            rightButton.Visible = visible && currentImageIndex < imagePaths.Count - 1;

            if (visible)
            {
                BringOverlayControlsToFront();
            }
        }

        protected override void BringOverlayControlsToFront()
        {
            base.BringOverlayControlsToFront();
            leftButton?.BringToFront();
            rightButton?.BringToFront();
            dragHandleButton?.BringToFront();
            zoomTrackBar?.BringToFront();
            resetZoomButton?.BringToFront();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Left:
                    NavigateImages(-1);
                    return true;
                case Keys.Right:
                    NavigateImages(1);
                    return true;
                case Keys.Add:
                case Keys.Oemplus:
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
                default:
                    return base.ProcessCmdKey(ref msg, keyData);
            }
        }
    }
}
