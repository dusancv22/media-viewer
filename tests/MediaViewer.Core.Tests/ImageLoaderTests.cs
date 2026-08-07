using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using MediaViewer.Core;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class ImageLoaderTests
    {
        [Fact]
        public void LoadUnlocked_returns_independent_bitmap_and_releases_source_file()
        {
            string path = CreateTemporaryImage();

            try
            {
                using (Bitmap image = ImageLoader.LoadUnlocked(path))
                {
                    Assert.Equal(24, image.Width);
                    Assert.Equal(12, image.Height);

                    File.Delete(path);
                    Assert.False(File.Exists(path));

                    using (var canvas = new Bitmap(image.Width, image.Height))
                    using (Graphics graphics = Graphics.FromImage(canvas))
                    {
                        graphics.DrawImageUnscaled(image, 0, 0);
                    }
                }
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }

        [Fact]
        public void LoadUnlocked_rejects_missing_and_corrupt_files()
        {
            string missingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png");
            Assert.Throws<FileNotFoundException>(() => ImageLoader.LoadUnlocked(missingPath));

            string corruptPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png");
            File.WriteAllText(corruptPath, "not an image");

            try
            {
                Assert.Throws<ArgumentException>(() => ImageLoader.LoadUnlocked(corruptPath));
            }
            finally
            {
                File.Delete(corruptPath);
            }
        }

        private static string CreateTemporaryImage()
        {
            string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".png");
            using (var image = new Bitmap(24, 12))
            using (Graphics graphics = Graphics.FromImage(image))
            {
                graphics.Clear(Color.CornflowerBlue);
                image.Save(path, ImageFormat.Png);
            }

            return path;
        }
    }
}
