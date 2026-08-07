using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace MediaViewer.Core
{
    public static class ImageLoader
    {
        private const int ExifOrientationPropertyId = 0x0112;

        public static Bitmap LoadUnlocked(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new ArgumentException("An image path is required.", nameof(path));
            }

            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The image file was not found.", path);
            }

            using (var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete))
            using (var source = Image.FromStream(
                stream,
                useEmbeddedColorManagement: true,
                validateImageData: true))
            {
                ApplyExifOrientation(source);

                var copy = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppPArgb);
                if (source.HorizontalResolution > 0f && source.VerticalResolution > 0f)
                {
                    copy.SetResolution(source.HorizontalResolution, source.VerticalResolution);
                }

                using (Graphics graphics = Graphics.FromImage(copy))
                {
                    graphics.DrawImage(source, new Rectangle(0, 0, copy.Width, copy.Height));
                }

                return copy;
            }
        }

        private static void ApplyExifOrientation(Image image)
        {
            if (Array.IndexOf(image.PropertyIdList, ExifOrientationPropertyId) < 0)
            {
                return;
            }

            PropertyItem? property = image.GetPropertyItem(ExifOrientationPropertyId);
            byte[]? value = property?.Value;
            if (value == null || value.Length == 0)
            {
                return;
            }

            RotateFlipType transformation;
            switch (value[0])
            {
                case 2:
                    transformation = RotateFlipType.RotateNoneFlipX;
                    break;
                case 3:
                    transformation = RotateFlipType.Rotate180FlipNone;
                    break;
                case 4:
                    transformation = RotateFlipType.Rotate180FlipX;
                    break;
                case 5:
                    transformation = RotateFlipType.Rotate90FlipX;
                    break;
                case 6:
                    transformation = RotateFlipType.Rotate90FlipNone;
                    break;
                case 7:
                    transformation = RotateFlipType.Rotate270FlipX;
                    break;
                case 8:
                    transformation = RotateFlipType.Rotate270FlipNone;
                    break;
                default:
                    return;
            }

            image.RotateFlip(transformation);
            image.RemovePropertyItem(ExifOrientationPropertyId);
        }
    }
}
