using System;
using System.Windows.Forms;
using System.Text.RegularExpressions;

namespace MediaViewer
{
    public class VideoUrlDialog : Form
    {
        private TextBox urlTextBox;
        private Button okButton;
        private Button cancelButton;
        private Label errorLabel;

        public string VideoUrl { get; private set; }

        public VideoUrlDialog()
        {
            InitializeComponents();
        }

        private void InitializeComponents()
        {
            this.Text = "Enter YouTube URL";
            this.Size = new System.Drawing.Size(400, 150);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.StartPosition = FormStartPosition.CenterParent;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            urlTextBox = new TextBox
            {
                Location = new System.Drawing.Point(12, 12),
                Size = new System.Drawing.Size(360, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            errorLabel = new Label
            {
                Location = new System.Drawing.Point(12, 40),
                Size = new System.Drawing.Size(360, 20),
                ForeColor = System.Drawing.Color.Red,
                Visible = false
            };

            okButton = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Location = new System.Drawing.Point(216, 70),
                Size = new System.Drawing.Size(75, 23)
            };
            okButton.Click += OkButton_Click;

            cancelButton = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new System.Drawing.Point(297, 70),
                Size = new System.Drawing.Size(75, 23)
            };

            this.Controls.AddRange(new Control[] { urlTextBox, errorLabel, okButton, cancelButton });
            this.AcceptButton = okButton;
            this.CancelButton = cancelButton;
        }

        private void OkButton_Click(object sender, EventArgs e)
        {
            string videoId = ExtractVideoId(urlTextBox.Text);
            if (string.IsNullOrEmpty(videoId))
            {
                errorLabel.Text = "Invalid YouTube URL";
                errorLabel.Visible = true;
                this.DialogResult = DialogResult.None;
                return;
            }

            VideoUrl = videoId;
        }

        private string ExtractVideoId(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;

            // Handle standard YouTube URLs
            var standardMatch = Regex.Match(url, @"(?:youtube\.com\/watch\?v=|youtu\.be\/)([a-zA-Z0-9_-]{11})");
            if (standardMatch.Success)
            {
                return standardMatch.Groups[1].Value;
            }

            return null;
        }
    }
} 