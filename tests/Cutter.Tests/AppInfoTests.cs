using System;
using System.IO;
using Cutter.Tests.TestSupport;
using SnipSnip;
using Xunit;

namespace Cutter.Tests
{
    public class AppInfoTests
    {
        static string Folder(Environment.SpecialFolder f) => Environment.GetFolderPath(f);

        [Fact]
        public void TestMode_puts_all_folders_under_the_test_root()
        {
            using var t = new TestDataDir();
            Assert.True(AppInfo.IsTestMode);
            Assert.Equal(Path.Combine(t.Root, "roaming"), AppInfo.DataDir);
            Assert.Equal(Path.Combine(t.Root, "local"), AppInfo.LocalDataDir);
            Assert.Equal(Path.Combine(t.Root, "pictures"), AppInfo.DefaultPicturesDir);
            Assert.Equal(Path.Combine(t.Root, "videos"), AppInfo.DefaultVideosDir);
            Assert.Equal(Path.Combine(t.Root, "legacy"), AppInfo.LegacyDataDir);
            Assert.Equal(Path.Combine(t.Root, "legacy-pictures"), AppInfo.LegacyDefaultPicturesDir);
            Assert.Equal(Path.Combine(t.Root, "legacy-videos"), AppInfo.LegacyDefaultVideosDir);
            Assert.Equal(Path.Combine(t.Root, "crash.log"), AppInfo.CrashLogPath);
            Assert.Equal(Path.Combine(t.Root, "ready.txt"), AppInfo.ReadyMarkerPath);
        }

        [Fact]
        public void NormalMode_uses_the_user_folders_with_the_product_name()
        {
            using var n = new NormalMode();
            Assert.False(AppInfo.IsTestMode);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), AppInfo.Name), AppInfo.DataDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.LocalApplicationData), AppInfo.Name), AppInfo.LocalDataDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.MyPictures), AppInfo.Name), AppInfo.DefaultPicturesDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.MyVideos), AppInfo.Name), AppInfo.DefaultVideosDir);
            Assert.Equal(Path.Combine(Folder(Environment.SpecialFolder.ApplicationData), AppInfo.LegacyName), AppInfo.LegacyDataDir);
            Assert.Equal(Path.Combine(Path.GetTempPath(), AppInfo.Name), AppInfo.TempDir);
        }

        [Fact]
        public void Settings_and_ffmpeg_defaults_follow_AppInfo()
        {
            using var t = new TestDataDir();
            var s = new AppSettings();
            Assert.Equal(AppInfo.DefaultPicturesDir, s.SaveFolder);
            Assert.Equal(AppInfo.DefaultVideosDir, s.VideoFolder);
            Assert.Equal(AppInfo.DataDir, AppSettings.DataDir);
            Assert.Equal(Path.Combine(t.Root, "local", "ffmpeg"), FFmpeg.ManagedDir);
        }

        [Fact]
        public void Default_file_name_starts_with_the_product_name()
            => Assert.StartsWith(AppInfo.Name + "_", ImageUtil.DefaultFileName("png"));

        [Fact]
        public void Instance_names_are_plain_in_normal_mode()
        {
            using var n = new NormalMode();
            Assert.Equal(AppInfo.Name + ".SingleInstance.v1", AppInfo.MutexName);
            Assert.Equal(AppInfo.Name + ".Signal.v1", AppInfo.SignalName);
            Assert.Equal("", AppInfo.InstanceTag);
        }

        [Fact]
        public void Instance_names_differ_per_test_root()
        {
            string a, b;
            using (new TestDataDir()) a = AppInfo.MutexName;
            using (new TestDataDir()) b = AppInfo.MutexName;
            Assert.StartsWith(AppInfo.Name + ".SingleInstance.v1.", a);
            Assert.NotEqual(a, b);
        }
    }
}
