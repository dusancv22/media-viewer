using System;
using System.Drawing;

namespace MediaViewer.Core
{
    public static class WindowBoundsCalculator
    {
        public static Rectangle FitInsideWorkingArea(Rectangle bounds, Rectangle workingArea)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bounds));
            }

            if (workingArea.Width <= 0 || workingArea.Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(workingArea));
            }

            double scale = Math.Min(
                1d,
                Math.Min(
                    workingArea.Width / (double)bounds.Width,
                    workingArea.Height / (double)bounds.Height));

            int width = Math.Max(1, (int)Math.Floor(bounds.Width * scale));
            int height = Math.Max(1, (int)Math.Floor(bounds.Height * scale));
            int x = Math.Max(workingArea.Left, Math.Min(bounds.X, workingArea.Right - width));
            int y = Math.Max(workingArea.Top, Math.Min(bounds.Y, workingArea.Bottom - height));

            return new Rectangle(x, y, width, height);
        }

        public static Size CalculateAspectSize(float aspectRatio, Size workingArea, int preferredLongSide)
        {
            if (aspectRatio <= 0f || float.IsNaN(aspectRatio) || float.IsInfinity(aspectRatio))
            {
                throw new ArgumentOutOfRangeException(nameof(aspectRatio));
            }

            if (workingArea.Width <= 0 || workingArea.Height <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(workingArea));
            }

            if (preferredLongSide <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(preferredLongSide));
            }

            int width;
            int height;
            if (aspectRatio >= 1f)
            {
                width = preferredLongSide;
                height = Math.Max(1, (int)Math.Round(width / aspectRatio));
            }
            else
            {
                height = preferredLongSide;
                width = Math.Max(1, (int)Math.Round(height * aspectRatio));
            }

            double scale = Math.Min(
                1d,
                Math.Min(
                    workingArea.Width * 0.8d / width,
                    workingArea.Height * 0.8d / height));

            return new Size(
                Math.Max(1, (int)Math.Round(width * scale)),
                Math.Max(1, (int)Math.Round(height * scale)));
        }
    }
}
