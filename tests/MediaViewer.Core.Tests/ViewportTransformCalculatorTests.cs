using System;
using System.Drawing;
using MediaViewer.Core;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class ViewportTransformCalculatorTests
    {
        [Theory]
        [InlineData(800, 600, 1600, 900, 0, 75, 800, 450)]
        [InlineData(800, 600, 900, 1600, 231.25, 0, 337.5, 600)]
        [InlineData(800, 600, 500, 500, 100, 0, 600, 600)]
        public void CalculateFitRectangle_preserves_aspect_ratio(
            float viewportWidth,
            float viewportHeight,
            float imageWidth,
            float imageHeight,
            float expectedX,
            float expectedY,
            float expectedWidth,
            float expectedHeight)
        {
            RectangleF result = ViewportTransformCalculator.CalculateFitRectangle(
                new SizeF(viewportWidth, viewportHeight),
                new SizeF(imageWidth, imageHeight));

            AssertClose(expectedX, result.X);
            AssertClose(expectedY, result.Y);
            AssertClose(expectedWidth, result.Width);
            AssertClose(expectedHeight, result.Height);
        }

        [Fact]
        public void CalculateDrawRectangle_scales_from_fit_rectangle()
        {
            RectangleF result = ViewportTransformCalculator.CalculateDrawRectangle(
                new SizeF(800, 600),
                new SizeF(4000, 3000),
                1.1f,
                PointF.Empty);

            AssertClose(880, result.Width);
            AssertClose(660, result.Height);
            AssertClose(-40, result.X);
            AssertClose(-30, result.Y);
        }

        [Fact]
        public void ClampPan_keeps_zoomed_image_edges_reachable()
        {
            PointF result = ViewportTransformCalculator.ClampPan(
                new SizeF(800, 600),
                new SizeF(4000, 3000),
                2f,
                new PointF(5000, -5000));

            AssertClose(400, result.X);
            AssertClose(-300, result.Y);
        }

        [Fact]
        public void ClampPan_centers_images_that_are_smaller_than_the_viewport()
        {
            PointF result = ViewportTransformCalculator.ClampPan(
                new SizeF(800, 600),
                new SizeF(1600, 900),
                0.5f,
                new PointF(250, -250));

            AssertClose(0, result.X);
            AssertClose(0, result.Y);
        }

        [Fact]
        public void CalculatePanForZoom_keeps_anchor_stable_when_possible()
        {
            PointF result = ViewportTransformCalculator.CalculatePanForZoom(
                new SizeF(800, 600),
                new SizeF(4000, 3000),
                1f,
                2f,
                PointF.Empty,
                new PointF(600, 300));

            AssertClose(-200, result.X);
            AssertClose(0, result.Y);
        }

        [Fact]
        public void Invalid_sizes_and_zoom_are_rejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ViewportTransformCalculator.CalculateFitRectangle(SizeF.Empty, new SizeF(10, 10)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ViewportTransformCalculator.CalculateDrawRectangle(
                    new SizeF(10, 10), new SizeF(10, 10), 0f, PointF.Empty));
        }

        private static void AssertClose(float expected, float actual)
        {
            Assert.InRange(actual, expected - 0.001f, expected + 0.001f);
        }
    }
}
