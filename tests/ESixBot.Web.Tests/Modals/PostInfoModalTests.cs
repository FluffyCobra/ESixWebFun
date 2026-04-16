using Bunit;
using ESixBot.Web.Components.Modals;
using ESixBot.Web.Models;
using ESixSharp.Domain.Enums;

namespace ESixBot.Web.Tests.Modals;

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
        Assert.Contains("Post tags", cut.Markup);
    }
}