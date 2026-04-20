using Bunit;
using ESixWebFun.Web.Components.Posts;
using ESixWebFun.Web.Models;
using ESixSharp.Domain.Enums;

namespace ESixWebFun.Web.Tests.Posts;

public sealed class PostMediaTests : TestContext
{
    [Fact]
    public void Render_ImageMedia_ShowsThrobberUntilLoaded()
    {
        var cut = RenderComponent<PostMedia>(parameters => parameters
            .Add(component => component.Post, new PostViewModel
            {
                Id = 10,
                ImageUrl = "https://example.test/10.jpg",
                FileExtension = "jpg",
                MediaKind = MediaKind.Image
            }));

        Assert.NotEmpty(cut.FindAll(".post-media-loading"));

        cut.Find("img").TriggerEvent("onload", EventArgs.Empty);

        Assert.Empty(cut.FindAll(".post-media-loading"));
        Assert.Contains("is-visible", cut.Find("img").GetAttribute("class"));
    }

    [Fact]
    public void Render_DefaultMode_UsesThumbnailInsteadOfOriginalMedia()
    {
        var cut = RenderComponent<PostMedia>(parameters => parameters
            .Add(component => component.Post, new PostViewModel
            {
                Id = 20,
                ImageUrl = "https://example.test/20-preview.jpg",
                OriginalImageUrl = "https://example.test/20-full.png",
                FileExtension = "png",
                MediaKind = MediaKind.Image
            }));

        var image = cut.Find("img");

        Assert.Equal("https://example.test/20-preview.jpg", image.GetAttribute("src"));
        Assert.DoesNotContain("20-full.png", cut.Markup);
    }

    [Fact]
    public void Render_VideoInListMode_UsesThumbnailImageInsteadOfVideoElement()
    {
        var cut = RenderComponent<PostMedia>(parameters => parameters
            .Add(component => component.Post, new PostViewModel
            {
                Id = 30,
                ImageUrl = "https://example.test/30-preview.jpg",
                OriginalImageUrl = "https://example.test/30.webm",
                FileExtension = "webm",
                MediaKind = MediaKind.Video
            }));

        Assert.Empty(cut.FindAll("video"));
        Assert.Equal("https://example.test/30-preview.jpg", cut.Find("img").GetAttribute("src"));
    }

    [Fact]
    public void Render_VideoWithoutThumbnailInListMode_ShowsFallbackInsteadOfOriginalVideo()
    {
        var cut = RenderComponent<PostMedia>(parameters => parameters
            .Add(component => component.Post, new PostViewModel
            {
                Id = 31,
                OriginalImageUrl = "https://example.test/31.webm",
                FileExtension = "webm",
                MediaKind = MediaKind.Video
            }));

        Assert.Empty(cut.FindAll("video"));
        Assert.Contains("No thumbnail preview is available for this video", cut.Markup);
    }

    [Fact]
    public void Render_WebpMedia_UsesImageElement()
    {
        var cut = RenderComponent<PostMedia>(parameters => parameters
            .Add(component => component.Post, new PostViewModel
            {
                Id = 21,
                ImageUrl = "https://example.test/21-preview.webp",
                OriginalImageUrl = "https://example.test/21-full.webp",
                FileExtension = "webp",
                MediaKind = MediaKind.Image
            }));

        var image = cut.Find("img");

        Assert.Equal("https://example.test/21-preview.webp", image.GetAttribute("src"));
    }

    [Fact]
    public void Render_VideoMedia_UsesVideoElement()
    {
        var cut = RenderComponent<PostMedia>(parameters => parameters
            .Add(component => component.Post, new PostViewModel
            {
                Id = 11,
                ImageUrl = "https://example.test/11-preview.jpg",
                OriginalImageUrl = "https://example.test/11.webm",
                FileExtension = "webm",
                MediaKind = MediaKind.Video
            })
            .Add(component => component.UseOriginal, true));

        var video = cut.Find("video");

        Assert.Equal("https://example.test/11.webm", video.GetAttribute("src"));
        Assert.Equal("https://example.test/11-preview.jpg", video.GetAttribute("poster"));
    }

    [Fact]
    public void Render_UnknownMedia_ShowsFallback()
    {
        var cut = RenderComponent<PostMedia>(parameters => parameters
            .Add(component => component.Post, new PostViewModel
            {
                Id = 12,
                OriginalImageUrl = "https://example.test/12.bin",
                FileExtension = "bin",
                MediaKind = MediaKind.Unknown
            }));

        Assert.Contains("Unsupported media", cut.Markup);
        Assert.Contains("Open original media", cut.Markup);
    }
}