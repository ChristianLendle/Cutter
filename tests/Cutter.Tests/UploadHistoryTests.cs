using System;
using System.Linq;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class UploadHistoryTests : IDisposable
    {
        readonly TestDataDir dir = new();
        public void Dispose() => dir.Dispose();

        [Fact]
        public void Add_puts_the_newest_entry_first()
        {
            UploadHistory.Add(new UploadRecord { Url = "a" });
            UploadHistory.Add(new UploadRecord { Url = "b" });
            Assert.Equal(new[] { "b", "a" }, UploadHistory.Load().Select(r => r.Url));
        }

        [Fact]
        public void Add_keeps_at_most_500_entries()
        {
            UploadHistory.Save(Enumerable.Range(0, 500).Select(i => new UploadRecord { Url = $"u{i}" }).ToList());
            UploadHistory.Add(new UploadRecord { Url = "neu" });
            var l = UploadHistory.Load();
            Assert.Equal(500, l.Count);
            Assert.Equal("neu", l[0].Url);
            Assert.Equal("u498", l[^1].Url);
        }

        [Fact]
        public void Load_without_file_is_empty() => Assert.Empty(UploadHistory.Load());
    }
}
