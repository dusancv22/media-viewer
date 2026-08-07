using MediaViewer.Core;
using Xunit;

namespace MediaViewer.Core.Tests
{
    public class ImageCatalogTests
    {
        [Fact]
        public void ReplacePaths_filters_duplicates_and_uses_natural_order()
        {
            var catalog = new ImageCatalog();

            catalog.ReplacePaths(new[]
            {
                @"C:\images\image10.jpg",
                @"C:\images\image2.jpg",
                @"C:\images\image1.jpg",
                @"C:\IMAGES\IMAGE2.JPG",
                null,
                " "
            });

            Assert.Equal(3, catalog.Count);
            Assert.EndsWith("image1.jpg", catalog.Paths[0], System.StringComparison.OrdinalIgnoreCase);
            Assert.EndsWith("image2.jpg", catalog.Paths[1], System.StringComparison.OrdinalIgnoreCase);
            Assert.EndsWith("image10.jpg", catalog.Paths[2], System.StringComparison.OrdinalIgnoreCase);
            Assert.Equal(-1, catalog.CurrentIndex);
            Assert.Empty(catalog.CurrentPath);
        }

        [Fact]
        public void Index_is_committed_only_when_valid()
        {
            var catalog = new ImageCatalog();
            catalog.ReplacePaths(new[] { "one.jpg", "two.jpg" });

            Assert.False(catalog.TryCommitIndex(-1));
            Assert.False(catalog.TryCommitIndex(2));
            Assert.True(catalog.TryCommitIndex(0));
            Assert.Equal("one.jpg", catalog.CurrentPath);
        }

        [Fact]
        public void Adjacent_navigation_respects_catalog_boundaries()
        {
            var catalog = new ImageCatalog();
            catalog.ReplacePaths(new[] { "one.jpg", "two.jpg", "three.jpg" });
            catalog.TryCommitIndex(1);

            Assert.True(catalog.TryGetAdjacentIndex(-1, out int previous));
            Assert.Equal(0, previous);
            Assert.True(catalog.TryGetAdjacentIndex(1, out int next));
            Assert.Equal(2, next);

            catalog.TryCommitIndex(0);
            Assert.False(catalog.TryGetAdjacentIndex(-1, out _));

            catalog.TryCommitIndex(2);
            Assert.False(catalog.TryGetAdjacentIndex(1, out _));
        }
    }
}
