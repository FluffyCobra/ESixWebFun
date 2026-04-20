using Bunit;
using ESixWebFun.Web.Components.WordCloud;
using ESixWebFun.Web.Models;
using ESixSharp.Domain.Enums;
using Microsoft.AspNetCore.Components;

namespace ESixWebFun.Web.Tests.WordCloud;

public sealed class WordCloudControlPanelTests : TestContext
{
    [Fact]
    public void Render_DefaultsToSafeToggleAsActive()
    {
        var cut = RenderComponent<WordCloudControlPanel>(parameters => parameters
            .Add(component => component.SelectedMode, WordCloudMode.Popular)
            .Add(component => component.SelectedApiSiteVariant, ApiSiteVariant.Safe)
            .Add(component => component.SelectedDate, "2026-04-15"));

        var buttons = cut.FindAll(".mode-switch")[0].GetElementsByTagName("button");

        Assert.Contains("active", buttons[0].ClassName);
        Assert.DoesNotContain("active", buttons[1].ClassName);
        Assert.Equal("SAFE", buttons[0].TextContent.Trim());
        Assert.Equal("UNSAFE/NSFW", buttons[1].TextContent.Trim());
    }

    [Fact]
    public void ClickUnsafeToggle_InvokesVariantChangedCallback()
    {
        ApiSiteVariant? selectedVariant = null;

        var cut = RenderComponent<WordCloudControlPanel>(parameters => parameters
            .Add(component => component.SelectedMode, WordCloudMode.Popular)
            .Add(component => component.SelectedApiSiteVariant, ApiSiteVariant.Safe)
            .Add(component => component.SelectedDate, "2026-04-15")
            .Add(component => component.OnApiSiteVariantChanged, EventCallback.Factory.Create<ApiSiteVariant>(this, variant => selectedVariant = variant)));

        var unsafeButton = cut.FindAll(".mode-switch")[0].GetElementsByTagName("button")[1];
        unsafeButton.Click();

        Assert.Equal(ApiSiteVariant.UnsafeNsfw, selectedVariant);
    }

    [Fact]
    public void Render_WithUnsafeSelected_MarksUnsafeToggleActive()
    {
        var cut = RenderComponent<WordCloudControlPanel>(parameters => parameters
            .Add(component => component.SelectedMode, WordCloudMode.Date)
            .Add(component => component.SelectedApiSiteVariant, ApiSiteVariant.UnsafeNsfw)
            .Add(component => component.SelectedDate, "2026-04-15"));

        var buttons = cut.FindAll(".mode-switch")[0].GetElementsByTagName("button");

        Assert.DoesNotContain("active", buttons[0].ClassName);
        Assert.Contains("active", buttons[1].ClassName);
    }

    [Fact]
    public void Render_WhenLoading_ShowsGeneratingStatus()
    {
        var cut = RenderComponent<WordCloudControlPanel>(parameters => parameters
            .Add(component => component.SelectedMode, WordCloudMode.Popular)
            .Add(component => component.SelectedApiSiteVariant, ApiSiteVariant.Safe)
            .Add(component => component.SelectedDate, "2026-04-15")
            .Add(component => component.IsLoading, true));

        Assert.Contains("Generating word cloud...", cut.Markup);
    }
}