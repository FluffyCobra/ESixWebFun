using ESixWebFun.Web.Models;
using ESixWebFun.Web.Services;
using ESixSharp.Domain.Enums;

namespace ESixWebFun.Web.Tests.Services;

public sealed class WordCloudUiStateTests
{
    [Fact]
    public void SetResult_SelectTagAndPost_TracksSelectionAndDerivedProperties()
    {
        var state = new WordCloudUiState();
        var result = new WordCloudPageResult
        {
            Mode = WordCloudMode.Popular,
            TotalTags = 10,
            PostsAnalyzed = 4,
            Posts =
            [
                new PostViewModel
                {
                    Id = 1,
                    Tags = ["wolf", "night"],
                    TagGroups = []
                },
                new PostViewModel
                {
                    Id = 2,
                    Tags = ["fox"],
                    TagGroups = []
                }
            ]
        };

        state.SetResult(result);
        state.SelectTag("wolf");
        state.SelectPost(1);

        Assert.True(state.IsTagModalOpen);
        Assert.True(state.IsPostInfoModalOpen);
        Assert.Equal("wolf", state.SelectedTag);
        Assert.Single(state.SelectedTagPosts);
        Assert.Equal(1, state.SelectedPost?.Id);
        Assert.Equal("Mode: Popular | Posts analyzed: 4 | Unique tags: 10", state.StatsText);
    }

    [Fact]
    public void CloseTagModal_ClearsTagAndPostSelection()
    {
        var state = new WordCloudUiState();
        state.SetResult(new WordCloudPageResult
        {
            Posts =
            [
                new PostViewModel
                {
                    Id = 1,
                    Tags = ["wolf"],
                    TagGroups = []
                }
            ]
        });

        state.SelectTag("wolf");
        state.SelectPost(1);
        state.StartPostDetailsLoading();
        state.SetPostDetails(new PostDetailsViewModel
        {
            Comments = [new PostCommentViewModel { Id = 4, Body = "loaded" }]
        });
        state.CloseTagModal();

        Assert.False(state.IsTagModalOpen);
        Assert.False(state.IsPostInfoModalOpen);
        Assert.Null(state.SelectedTag);
        Assert.Null(state.SelectedPostId);
        Assert.Null(state.SelectedPostDetails);
    }

    [Fact]
    public void StartLoading_RaisesChangedAndResetsTransientState()
    {
        var state = new WordCloudUiState();
        var changedCalls = 0;
        state.Changed += () => changedCalls++;

        state.SetError("previous error");
        state.StartLoading();

        Assert.True(state.IsLoading);
        Assert.Null(state.ErrorMessage);
        Assert.Null(state.Result);
        Assert.True(changedCalls >= 2);
    }

    [Fact]
    public void StartPostDetailsLoading_TracksLifecycleAndStoresDetails()
    {
        var state = new WordCloudUiState();
        state.SetResult(new WordCloudPageResult
        {
            Posts =
            [
                new PostViewModel
                {
                    Id = 2,
                    Tags = ["fox"],
                    TagGroups = []
                }
            ]
        });

        state.SelectPost(2);
        state.StartPostDetailsLoading();

        Assert.True(state.IsPostDetailsLoading);
        Assert.Null(state.SelectedPostDetails);

        state.SetPostDetails(new PostDetailsViewModel
        {
            Comments = [new PostCommentViewModel { Id = 8, Body = "hello" }]
        });

        Assert.False(state.IsPostDetailsLoading);
        Assert.NotNull(state.SelectedPostDetails);
        Assert.Single(state.SelectedPostDetails!.Comments);
    }

    [Fact]
    public void SetPostDetailsError_ClearsLoadedDetails()
    {
        var state = new WordCloudUiState();
        state.SetResult(new WordCloudPageResult
        {
            Posts =
            [
                new PostViewModel
                {
                    Id = 3,
                    Tags = ["fox"],
                    TagGroups = []
                }
            ]
        });

        state.SelectPost(3);
        state.SetPostDetails(new PostDetailsViewModel
        {
            Comments = [new PostCommentViewModel { Id = 9, Body = "before error" }]
        });

        state.SetPostDetailsError("boom");

        Assert.False(state.IsPostDetailsLoading);
        Assert.Null(state.SelectedPostDetails);
        Assert.Equal("boom", state.PostDetailsErrorMessage);
    }

    [Fact]
    public void DefaultsToSafeApiSiteVariant_AndAllowsSwitching()
    {
        var state = new WordCloudUiState();

        Assert.Equal(ApiSiteVariant.Safe, state.SelectedApiSiteVariant);

        state.SetApiSiteVariant(ApiSiteVariant.UnsafeNsfw);

        Assert.Equal(ApiSiteVariant.UnsafeNsfw, state.SelectedApiSiteVariant);
    }
}