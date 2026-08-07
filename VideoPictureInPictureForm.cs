using System;
using System.Drawing;
using System.Windows.Forms;

namespace MediaViewer
{
    public sealed class VideoPictureInPictureForm : PictureInPictureFormBase
    {
        private const float VideoAspectRatio = 16f / 9f;

        private readonly string videoId;
        private readonly YouTubePlayerControl videoPlayer;
        private readonly Button dragHandleButton;

        public VideoPictureInPictureForm(string videoId, Color backgroundColor)
            : base(VideoAspectRatio, backgroundColor)
        {
            this.videoId = videoId ?? throw new ArgumentNullException(nameof(videoId));

            videoPlayer = new YouTubePlayerControl
            {
                Dock = DockStyle.Fill,
                AccessibleName = "Picture-in-picture YouTube player"
            };
            videoPlayer.SetTheme(
                backgroundColor,
                backgroundColor.GetBrightness() > 0.5f ? Color.DimGray : Color.Gainsboro);
            videoPlayer.EscapeRequested += (sender, args) => Close();

            dragHandleButton = new Button
            {
                Name = "MovePictureInPictureButton",
                AccessibleName = "Move picture-in-picture window",
                Text = "≡",
                Size = new Size(24, 24),
                Location = new Point(6, 6),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(80, 80, 80),
                ForeColor = Color.White,
                Cursor = Cursors.SizeAll,
                Visible = false
            };
            dragHandleButton.FlatAppearance.BorderSize = 0;
            dragHandleButton.MouseDown += (sender, args) => BeginWindowDrag(args);
            SetToolTip(dragHandleButton, "Drag to move the window");

            Controls.Add(videoPlayer);
            Controls.Add(dragHandleButton);
            BringOverlayControlsToFront();
        }

        protected override async void OnShown(EventArgs e)
        {
            base.OnShown(e);
            await videoPlayer.LoadVideoAsync(videoId);
        }

        protected override void SetOverlayVisibility(bool visible)
        {
            base.SetOverlayVisibility(visible);
            if (dragHandleButton == null)
            {
                return;
            }

            dragHandleButton.Visible = visible;
            if (visible)
            {
                BringOverlayControlsToFront();
            }
        }

        protected override void BringOverlayControlsToFront()
        {
            base.BringOverlayControlsToFront();
            dragHandleButton?.BringToFront();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                videoPlayer?.Stop();
            }

            base.Dispose(disposing);
        }
    }
}
