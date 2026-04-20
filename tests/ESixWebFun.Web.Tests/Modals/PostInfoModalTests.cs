using Bunit;
using ESixWebFun.Web.Components.Modals;
using ESixWebFun.Web.Models;
using ESixSharp.Domain.Enums;

namespace ESixWebFun.Web.Tests.Modals;

public sealed class PostInfoModalTests : TestContext
{
    [Fact]
    public void Render_OpenPostInfoModal_RendersAccessibleDialogMetadata()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var post = new PostViewModel
        {
            Id = 99,
            ImageUrl = "https://example.test/99-preview.jpg",
            OriginalImageUrl = "https://example.test/99.gif",
            FileExtension = "gif",
            MediaKind = MediaKind.AnimatedImage,
            Rating = Rating.Questionable,
            Tags = ["fox", "forest"],
            TagGroups =
            [
                new PostTagGroupViewModel
                {
                    CategoryKey = "general",
                    CategoryLabel = "General",
                    Tags = ["fox", "forest"]
                }
            ]
        };

        var cut = RenderComponent<PostInfoModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.Post, post)
            .Add(component => component.SelectedTag, "fox"));

        var dialog = cut.Find("[role='dialog']");

        Assert.Equal("true", dialog.GetAttribute("aria-modal"));
        Assert.False(string.IsNullOrWhiteSpace(dialog.GetAttribute("aria-describedby")));
        Assert.Contains("Inspect the selected post preview", cut.Markup);
        Assert.Contains("Post #99", cut.Markup);
        Assert.Contains("Rating: Questionable", cut.Markup);
        Assert.Contains("From tag: fox", cut.Markup);
        Assert.Contains("Media: AnimatedImage (gif)", cut.Markup);
        Assert.Contains("Post tags", cut.Markup);
        Assert.Contains("No comments found for this post.", cut.Markup);
    }

    [Fact]
    public void Render_WhenDetailsLoading_ShowsCommentsLoadingState()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var cut = RenderComponent<PostInfoModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.Post, new PostViewModel
            {
                Id = 50,
                ImageUrl = "https://example.test/50.jpg",
                FileExtension = "jpg",
                MediaKind = MediaKind.Image,
                Tags = ["wolf"],
                TagGroups = []
            })
            .Add(component => component.IsDetailsLoading, true));

        Assert.Contains("Loading comments...", cut.Markup);
    }

    [Fact]
    public void Render_WhenCommentsLoaded_ShowsCommentsList()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var cut = RenderComponent<PostInfoModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.Post, new PostViewModel
            {
                Id = 51,
                ImageUrl = "https://example.test/51.jpg",
                FileExtension = "jpg",
                MediaKind = MediaKind.Image,
                Tags = ["wolf"],
                TagGroups = []
            })
            .Add(component => component.Details, new PostDetailsViewModel
            {
                Comments =
                [
                    new PostCommentViewModel
                    {
                        Id = 700,
                        Body = "nice post",
                        CreatorName = "tester",
                        CreatedAt = new DateTime(2026, 4, 16, 10, 0, 0, DateTimeKind.Utc),
                        Score = 3
                    }
                ]
            }));

        Assert.Contains("nice post", cut.Markup);
        Assert.Contains("tester", cut.Markup);
        Assert.Contains("Score: 3", cut.Markup);
    }

    [Fact]
    public void Render_WhenCommentUsesCommonDText_RendersRichTextMarkup()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var cut = RenderComponent<PostInfoModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.ApiSiteVariant, ApiSiteVariant.Safe)
            .Add(component => component.Post, new PostViewModel
            {
                Id = 53,
                ImageUrl = "https://example.test/53.jpg",
                FileExtension = "jpg",
                MediaKind = MediaKind.Image,
                Tags = ["wolf"],
                TagGroups = []
            })
            .Add(component => component.Details, new PostDetailsViewModel
            {
                Comments =
                [
                    new PostCommentViewModel
                    {
                        Id = 701,
                        Body = "[quote]quoted[/quote]\n[spoiler]hidden[/spoiler] [b]bold[/b] [sup]up[/sup] [sub]down[/sub] `code` post #1234 <https://example.com/path_(ok)>",
                        CreatorName = "tester",
                        CreatedAt = new DateTime(2026, 4, 16, 10, 0, 0, DateTimeKind.Utc),
                        Score = 5
                    }
                ]
            }));

        Assert.Contains("post-comment-quote", cut.Markup);
        Assert.Contains("post-comment-spoiler", cut.Markup);
        Assert.Contains("<strong>bold</strong>", cut.Markup);
        Assert.Contains("<sup>up</sup>", cut.Markup);
        Assert.Contains("<sub>down</sub>", cut.Markup);
        Assert.Contains("post-comment-inline-code", cut.Markup);
        Assert.Contains("https://e926.net/posts/1234", cut.Markup);
        Assert.Contains("https://example.com/path_(ok)", cut.Markup);
    }

    [Fact]
    public void Render_WhenCommentUsesRelativeUserQuoteLink_RendersUserAnchorAndKeepsJarjarLiteral()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var cut = RenderComponent<PostInfoModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.ApiSiteVariant, ApiSiteVariant.Safe)
            .Add(component => component.Post, new PostViewModel
            {
                Id = 55,
                ImageUrl = "https://example.test/55.jpg",
                FileExtension = "jpg",
                MediaKind = MediaKind.Image,
                Tags = ["wolf"],
                TagGroups = []
            })
            .Add(component => component.Details, new PostDetailsViewModel
            {
                Comments =
                [
                    new PostCommentViewModel
                    {
                        Id = 703,
                        Body = "\"butdoesitrunlinux\":/users/301083 said:\n<jarjar>How wude!</jarjar>",
                        CreatorName = "tester",
                        CreatedAt = new DateTime(2026, 4, 16, 10, 0, 0, DateTimeKind.Utc),
                        Score = 1
                    }
                ]
            }));

        Assert.Contains("href=\"https://e926.net/users/301083\"", cut.Markup);
        Assert.Contains(">butdoesitrunlinux<", cut.Markup);
        Assert.Contains("said:", cut.Markup);
        Assert.Contains("&lt;jarjar&gt;How wude!&lt;/jarjar&gt;", cut.Markup);
    }

    [Fact]
    public void Render_WhenCommentContainsHtml_EscapesUnsafeMarkup()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var cut = RenderComponent<PostInfoModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.Post, new PostViewModel
            {
                Id = 54,
                ImageUrl = "https://example.test/54.jpg",
                FileExtension = "jpg",
                MediaKind = MediaKind.Image,
                Tags = ["wolf"],
                TagGroups = []
            })
            .Add(component => component.Details, new PostDetailsViewModel
            {
                Comments =
                [
                    new PostCommentViewModel
                    {
                        Id = 702,
                        Body = "<script>alert('x')</script>",
                        CreatorName = "tester",
                        CreatedAt = new DateTime(2026, 4, 16, 10, 0, 0, DateTimeKind.Utc),
                        Score = 0
                    }
                ]
            }));

        Assert.DoesNotContain("<script>", cut.Markup);
        Assert.Contains("&lt;script&gt;alert(&#39;x&#39;)&lt;/script&gt;", cut.Markup);
    }

    [Fact]
    public void Render_WhenDetailsFail_ShowsErrorState()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var cut = RenderComponent<PostInfoModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.Post, new PostViewModel
            {
                Id = 52,
                ImageUrl = "https://example.test/52.jpg",
                FileExtension = "jpg",
                MediaKind = MediaKind.Image,
                Tags = ["wolf"],
                TagGroups = []
            })
            .Add(component => component.DetailsErrorMessage, "Error loading comments: unavailable"));

        Assert.Contains("Error loading comments: unavailable", cut.Markup);
    }
}