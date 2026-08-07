using System;
using System.Drawing;
using MediaViewer.Core;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class WindowBoundsCalculatorTests
    {
        [Fact]
        public void FitInsideWorkingArea_MovesAnOffscreenWindowIntoView()
        {
            Rectangle result = WindowBoundsCalculator.FitInsideWorkingArea(
                new Rectangle(2500, -400, 400, 225),
                new Rectangle(0, 0, 1920, 1040));

            Assert.Equal(new Rectangle(1520, 0, 400, 225), result);
        }

        [Fact]
        public void FitInsideWorkingArea_ScalesOversizedWindowWithoutChangingAspectRatio()
        {
            Rectangle result = WindowBoundsCalculator.FitInsideWorkingArea(
                new Rectangle(-100, -100, 2400, 1200),
                new Rectangle(0, 0, 1200, 800));

            Assert.Equal(new Rectangle(0, 0, 1200, 600), result);
        }

        [Theory]
        [InlineData(16f / 9f, 400, 225)]
        [InlineData(0.5f, 200, 400)]
        public void CalculateAspectSize_PreservesLandscapeAndPortraitRatios(
            float aspectRatio,
            int expectedWidth,
            int expectedHeight)
        {
            Size result = WindowBoundsCalculator.CalculateAspectSize(
                aspectRatio,
                new Size(1920, 1040),
                400);

            Assert.Equal(new Size(expectedWidth, expectedHeight), result);
        }

        [Fact]
        public void CalculateAspectSize_RejectsInvalidRatios()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                WindowBoundsCalculator.CalculateAspectSize(0f, new Size(100, 100), 400));
        }
    }
}
