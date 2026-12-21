using System.Linq;
using Wv2Overlay.Ui;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class SpanLayoutTests
    {
        [Fact]
        public void Wide_item_then_three_thirds()
        {
            var p = SpanLayout.Place(new[] { 12, 4, 4, 4 });
            Assert.Equal(new[] { 0, 1, 1, 1 }, p.Select(x => x.Row));
            Assert.Equal(new[] { 0, 0, 4, 8 }, p.Select(x => x.Column));
        }

        [Fact]
        public void Four_quarters_wrap_to_a_second_row()
        {
            var spans = new[] { 4, 4, 4, 4 };
            Assert.Equal(2, SpanLayout.RowCount(spans));
            var last = SpanLayout.Place(spans)[3];
            Assert.Equal((1, 0, 4), (last.Row, last.Column, last.Span));
        }

        [Fact]
        public void Two_halves_then_full()
        {
            Assert.Equal(new[] { 0, 0, 1 }, SpanLayout.Place(new[] { 6, 6, 12 }).Select(x => x.Row));
        }

        [Fact]
        public void Spans_are_clamped()
        {
            var p = SpanLayout.Place(new[] { 0, 99 });
            Assert.Equal(new[] { 1, 12 }, p.Select(x => x.Span));
            Assert.Equal(new[] { 0, 1 }, p.Select(x => x.Row));
        }

        [Fact]
        public void Empty_has_no_rows()
        {
            Assert.Equal(0, SpanLayout.RowCount(new int[0]));
            Assert.Empty(SpanLayout.Place(new int[0]));
        }
    }
}
