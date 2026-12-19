using System;
using Wv2Overlay;
using Xunit;

namespace Wv2Overlay.Tests
{
    public class SingleInstanceTests
    {
        private static string Name() => "Local\\Wv2Overlay.Tests." + Guid.NewGuid().ToString("N");

        [Fact]
        public void Second_acquire_fails_until_first_is_released()
        {
            string name = Name();
            Assert.True(SingleInstance.TryAcquire(name, out var first));
            Assert.False(SingleInstance.TryAcquire(name, out var second));
            Assert.Null(second);
            first!.Dispose();
            Assert.True(SingleInstance.TryAcquire(name, out var third));
            third!.Dispose();
        }
    }
}
