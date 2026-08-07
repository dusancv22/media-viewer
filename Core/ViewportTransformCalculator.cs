using System;
using System.Drawing;

namespace MediaViewer.Core
{
    public static class ViewportTransformCalculator
    {
        public static RectangleF CalculateFitRectangle(SizeF viewportSize, SizeF imageSize)
        {
            ValidateSize(viewportSize, nameof(viewportSize));
            ValidateSize(imageSize, nameof(imageSize));

            float scale = Math.Min(
                viewportSize.Width / imageSize.Width,
                viewportSize.Height / imageSize.Height);
            float width = imageSize.Width * scale;
            float height = imageSize.Height * scale;

            return new RectangleF(
                (viewportSize.Width - width) / 2f,
                (viewportSize.Height - height) / 2f,
                width,
                height);
        }

        public static RectangleF CalculateDrawRectangle(
            SizeF viewportSize,
            SizeF imageSize,
            float zoom,
            PointF pan)
        {
            if (zoom <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(zoom), "Zoom must be greater than zero.");
            }

            RectangleF fit = CalculateFitRectangle(viewportSize, imageSize);
            PointF clampedPan = ClampPan(viewportSize, imageSize, zoom, pan);
            float width = fit.Width * zoom;
            float height = fit.Height * zoom;

            return new RectangleF(
                (viewportSize.Width - width) / 2f + clampedPan.X,
                (viewportSize.Height - height) / 2f + clampedPan.Y,
                width,
                height);
        }

        public static PointF CalculatePanForZoom(
            SizeF viewportSize,
            SizeF imageSize,
            float oldZoom,
            float newZoom,
            PointF currentPan,
            PointF anchor)
        {
            if (oldZoom <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(oldZoom));
            }

            if (newZoom <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(newZoom));
            }

            float centerX = viewportSize.Width / 2f;
            float centerY = viewportSize.Height / 2f;
            float ratio = newZoom / oldZoom;
            PointF newPan = new PointF(
                anchor.X - centerX - (anchor.X - centerX - currentPan.X) * ratio,
                anchor.Y - centerY - (anchor.Y - centerY - currentPan.Y) * ratio);

            return ClampPan(viewportSize, imageSize, newZoom, newPan);
        }

        public static PointF ClampPan(
            SizeF viewportSize,
            SizeF imageSize,
            float zoom,
            PointF pan)
        {
            if (zoom <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(zoom));
            }

            RectangleF fit = CalculateFitRectangle(viewportSize, imageSize);
            float scaledWidth = fit.Width * zoom;
            float scaledHeight = fit.Height * zoom;
            float maximumX = Math.Max(0f, (scaledWidth - viewportSize.Width) / 2f);
            float maximumY = Math.Max(0f, (scaledHeight - viewportSize.Height) / 2f);

            return new PointF(
                Math.Max(-maximumX, Math.Min(maximumX, pan.X)),
                Math.Max(-maximumY, Math.Min(maximumY, pan.Y)));
        }

        private static void ValidateSize(SizeF size, string parameterName)
        {
            if (size.Width <= 0f || size.Height <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Width and height must be greater than zero.");
            }
        }
    }
}
