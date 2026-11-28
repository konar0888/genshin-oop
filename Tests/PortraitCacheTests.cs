using Core.Models;
using Data.Models;
using Infra;

namespace Tests;

public class PortraitCacheTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "oop-portraits-" + Guid.NewGuid());

    [Fact]
    public async Task ExistingFile_IsReturnedWithoutNetwork()
    {
        var cache = new PortraitCache(_dir);
        var file = Path.Combine(_dir, "amber.png");
        await File.WriteAllBytesAsync(file, new byte[] { 1, 2, 3 });

        var path = await cache.GetOrDownloadAsync("Amber", "http://invalid.local/x.png");

        Assert.Equal(file, path);
    }

    [Fact]
    public async Task NoFileAndNoUrl_ReturnsNull()
    {
        var cache = new PortraitCache(_dir);

        var path = await cache.GetOrDownloadAsync("Hu Tao", null);

        Assert.Null(path);
    }

    [Fact]
    public void NameWithSpaces_MatchesApiId()
    {
        var cache = new PortraitCache(_dir);
        var file = Path.Combine(_dir, "hu-tao.png");
        File.WriteAllBytes(file, new byte[] { 1 });

        Assert.Equal(file, cache.FindLocal("Hu Tao"));
        Assert.Equal(file, cache.FindLocal("hu-tao"));
    }

    [Fact]
    public void Mapper_KeepsLocalImagePath()
    {
        var character = new Character { Name = "Amber", LocalImagePath = "C:/cache/amber.png" };

        var data = RepositoryMapper.ToData(new List<Character> { character }, new List<Item>(), new List<Document>());
        var (restored, _, _) = RepositoryMapper.FromData(data);

        Assert.Equal("C:/cache/amber.png", data.Characters[0].LocalImagePath);
        Assert.Equal("C:/cache/amber.png", restored[0].LocalImagePath);
    }

    [Fact]
    public void DisplayImage_PrefersLocalFile()
    {
        var withFile = new Character { ImageUrl = "https://x/amber", LocalImagePath = "C:/cache/amber.png" };
        var withoutFile = new Character { ImageUrl = "https://x/amber" };

        Assert.Equal("C:/cache/amber.png", withFile.DisplayImage);
        Assert.Equal("https://x/amber", withoutFile.DisplayImage);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
    }
}
