using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class ProductNameTests
    {
        [Fact] public void Product_is_called_Cutter() => Assert.Equal("Cutter", AppInfo.Name);
        [Fact] public void Exe_is_called_Cutter() => Assert.Equal("Cutter", typeof(App).Assembly.GetName().Name);

        [Fact]
        public void Mutex_name_uses_Cutter()
        {
            using var n = new NormalMode();
            Assert.Equal("Cutter.SingleInstance.v1", AppInfo.MutexName);
        }
    }
}
