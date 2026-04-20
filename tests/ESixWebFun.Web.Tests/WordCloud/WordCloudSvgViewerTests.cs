using Bunit;
using Microsoft.AspNetCore.Components;
using ESixWebFun.Web.Components.WordCloud;

namespace ESixWebFun.Web.Tests.WordCloud;

public sealed class WordCloudSvgViewerTests : TestContext
{
    [Fact]
    public void Render_RendersAccessibleViewerAndInitializesJsModule()
    {
        var module = JSInterop.SetupModule("./js/components/wordcloud/wordCloudSvgViewer.js");
        var initialize = module.SetupVoid("initialize", _ => true);
        module.SetupVoid("highlightTag", _ => true);
        module.SetupVoid("clearSelection", _ => true);
        module.SetupVoid("dispose", _ => true);

        var cut = RenderComponent<WordCloudSvgViewer>(parameters => parameters
            .Add(component => component.SvgContent, "<svg><text data-tag='wolf'>wolf</text></svg>"));

        var viewer = cut.Find(".svg-view");
        var describedBy = viewer.GetAttribute("aria-describedby");

        Assert.Equal("group", viewer.GetAttribute("role"));
        Assert.Equal("Interactive word cloud", viewer.GetAttribute("aria-label"));
        Assert.False(string.IsNullOrWhiteSpace(describedBy));
        Assert.Contains("Use Tab to focus a tag in the cloud", cut.Markup);
        Assert.Contains("No tag selected from the word cloud.", cut.Markup);
        Assert.Single(initialize.Invocations);
    }

    [Fact]
    public void Render_WithSelectedTag_AnnouncesSelectionAndHighlightsViaJsInterop()
    {
        var module = JSInterop.SetupModule("./js/components/wordcloud/wordCloudSvgViewer.js");
        module.SetupVoid("initialize", _ => true);
        module.SetupVoid("highlightTag", _ => true);
        module.SetupVoid("clearSelection", _ => true);
        module.SetupVoid("dispose", _ => true);

        var cut = RenderComponent<WordCloudSvgViewer>(parameters => parameters
            .Add(component => component.SvgContent, "<svg><text data-tag='wolf'>wolf</text></svg>")
            .Add(component => component.SelectedTag, "wolf"));

        Assert.Contains("Selected tag wolf. Related posts dialog opened.", cut.Markup);
        Assert.Contains("aria-live=\"polite\"", cut.Markup);
    }

    [Fact]
    public void SetParameters_WhenTagBecomesEmpty_UpdatesLiveRegionAnnouncement()
    {
        var module = JSInterop.SetupModule("./js/components/wordcloud/wordCloudSvgViewer.js");
        module.SetupVoid("initialize", _ => true);
        module.SetupVoid("highlightTag", _ => true);
        module.SetupVoid("clearSelection", _ => true);
        module.SetupVoid("dispose", _ => true);

        var cut = RenderComponent<WordCloudSvgViewer>(parameters => parameters
            .Add(component => component.SvgContent, "<svg><text data-tag='wolf'>wolf</text></svg>")
            .Add(component => component.SelectedTag, "wolf"));

        cut.SetParametersAndRender(parameters => parameters
            .Add(component => component.SvgContent, "<svg><text data-tag='wolf'>wolf</text></svg>")
            .Add(component => component.SelectedTag, (string?)null));

        Assert.Contains("No tag selected from the word cloud.", cut.Markup);
    }

    [Fact]
    public async Task NotifyTagSelected_InvokesEventCallback()
    {
        var module = JSInterop.SetupModule("./js/components/wordcloud/wordCloudSvgViewer.js");
        module.SetupVoid("initialize", _ => true);
        module.SetupVoid("highlightTag", _ => true);
        module.SetupVoid("clearSelection", _ => true);
        module.SetupVoid("dispose", _ => true);

        string? selectedTag = null;
        var cut = RenderComponent<WordCloudSvgViewer>(parameters => parameters
            .Add(component => component.SvgContent, "<svg></svg>")
            .Add(component => component.OnTagSelected, EventCallback.Factory.Create<string>(this, tag => selectedTag = tag)));

        await cut.Instance.NotifyTagSelected("fox");

        Assert.Equal("fox", selectedTag);
    }
}