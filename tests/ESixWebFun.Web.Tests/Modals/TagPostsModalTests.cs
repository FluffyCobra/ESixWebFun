using AngleSharp.Dom;
using Bunit;
using ESixWebFun.Web.Components.Modals;
using ESixWebFun.Web.Models;
using ESixSharp.Domain.Enums;

namespace ESixWebFun.Web.Tests.Modals;

public sealed class TagPostsModalTests : TestContext
{
    [Fact]
    public void Render_OpenTagPostsModal_RendersDialogDescriptionAndSelectedCardState()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var posts = new[]
        {
            new PostViewModel
            {
                Id = 42,
                Rating = Rating.Safe,
                Tags = ["wolf", "night"],
                TagGroups = []
            }
        };

        var cut = RenderComponent<TagPostsModal>(parameters => parameters
            .Add(component => component.IsOpen, true)
            .Add(component => component.SelectedTag, "wolf")
            .Add(component => component.Posts, posts)
            .Add(component => component.SelectedPostId, 42));

        var dialog = cut.Find("[role='dialog']");
        var describedById = dialog.GetAttribute("aria-describedby");
        var body = cut.Find(".modal-body");

        Assert.False(string.IsNullOrWhiteSpace(describedById));
        Assert.Contains("Review the posts related to the selected tag", cut.Markup);
        Assert.Contains("tag-posts-layout", body.GetAttribute("class") ?? string.Empty);

        var postCard = cut.Find("button.post-card");
        Assert.Equal("true", postCard.GetAttribute("aria-pressed"));
        Assert.Contains("selected", postCard.GetAttribute("class") ?? string.Empty);
        Assert.Contains("Press Enter to reopen the post details dialog", postCard.GetAttribute("aria-label"));
        Assert.Contains("1 post(s) shown in this selection.", cut.Markup);
        Assert.NotEmpty(cut.FindAll(".post-media-shell"));
        Assert.NotNull(cut.Find(".tag-posts-panel"));
        Assert.NotNull(cut.Find(".tag-posts-sticky-header"));
    }

    [Fact]
    public void Render_ClosedTagPostsModal_DoesNotRenderDialog()
    {
        var module = JSInterop.SetupModule("./js/components/modals/modalAccessibility.js");
        module.SetupVoid("activate", _ => true);
        module.SetupVoid("deactivate", _ => true);

        var cut = RenderComponent<TagPostsModal>(parameters => parameters
            .Add(component => component.IsOpen, false)
            .Add(component => component.SelectedTag, "wolf"));

        Assert.Empty(cut.FindAll("[role='dialog']"));
    }
}