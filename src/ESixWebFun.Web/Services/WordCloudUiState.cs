using ESixWebFun.Web.Models;
using ESixSharp.Domain.Enums;

namespace ESixWebFun.Web.Services;

public sealed class WordCloudUiState
{
    public event Action? Changed;

    public WordCloudMode SelectedMode { get; private set; } = WordCloudMode.Popular;
    public ApiSiteVariant SelectedApiSiteVariant { get; private set; } = ApiSiteVariant.Safe;
    public string SelectedDate { get; private set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)).ToString("yyyy-MM-dd");
    public bool IsGeneratingWordCloud { get; private set; }
    public bool IsLoading => IsGeneratingWordCloud;
    public bool IsPostDetailsLoading { get; private set; }
    public string? ErrorMessage { get; private set; }
    public string? PostDetailsErrorMessage { get; private set; }
    public WordCloudPageResult? Result { get; private set; }
    public string? SelectedTag { get; private set; }
    public int? SelectedPostId { get; private set; }
    public PostDetailsViewModel? SelectedPostDetails { get; private set; }

    public bool IsTagModalOpen => !string.IsNullOrWhiteSpace(SelectedTag);
    public bool IsPostInfoModalOpen => SelectedPostId.HasValue;

    public string? StatsText => Result is null
        ? null
        : Result.Mode == WordCloudMode.Date
            ? $"Date: {Result.TargetDate} | Posts analyzed: {Result.PostsAnalyzed} | Unique tags: {Result.TotalTags}"
            : $"Mode: Popular | Posts analyzed: {Result.PostsAnalyzed} | Unique tags: {Result.TotalTags}";

    public IReadOnlyList<PostViewModel> SelectedTagPosts =>
        Result?.Posts.Where(post => !string.IsNullOrWhiteSpace(SelectedTag) && post.Tags.Contains(SelectedTag!)).ToArray() ?? [];

    public PostViewModel? SelectedPost =>
        Result?.Posts.FirstOrDefault(post => post.Id == SelectedPostId);

    public void SetMode(WordCloudMode mode)
    {
        if (SelectedMode == mode)
        {
            return;
        }

        SelectedMode = mode;
        NotifyChanged();
    }

    public void SetApiSiteVariant(ApiSiteVariant apiSiteVariant)
    {
        if (SelectedApiSiteVariant == apiSiteVariant)
        {
            return;
        }

        SelectedApiSiteVariant = apiSiteVariant;
        NotifyChanged();
    }

    public void SetDate(string value)
    {
        SelectedDate = value;
        NotifyChanged();
    }

    public void StartLoading()
    {
        IsGeneratingWordCloud = true;
        ErrorMessage = null;
        Result = null;
        ClearSelection();
        NotifyChanged();
    }

    public void SetError(string message)
    {
        IsGeneratingWordCloud = false;
        ErrorMessage = message;
        Result = null;
        ClearSelection();
        NotifyChanged();
    }

    public void SetResult(WordCloudPageResult result)
    {
        IsGeneratingWordCloud = false;
        ErrorMessage = null;
        Result = result;
        ClearSelection();
        NotifyChanged();
    }

    public void SelectTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag) || Result is null)
        {
            return;
        }

        SelectedTag = tag;
        SelectedPostId = null;
        NotifyChanged();
    }

    public void SelectPost(int postId)
    {
        if (Result is null)
        {
            return;
        }

        SelectedPostId = postId;
        ClearPostDetailsState();
        NotifyChanged();
    }

    public void StartPostDetailsLoading()
    {
        if (!SelectedPostId.HasValue)
        {
            return;
        }

        IsPostDetailsLoading = true;
        PostDetailsErrorMessage = null;
        SelectedPostDetails = null;
        NotifyChanged();
    }

    public void SetPostDetails(PostDetailsViewModel details)
    {
        IsPostDetailsLoading = false;
        PostDetailsErrorMessage = null;
        SelectedPostDetails = details;
        NotifyChanged();
    }

    public void SetPostDetailsError(string message)
    {
        IsPostDetailsLoading = false;
        PostDetailsErrorMessage = message;
        SelectedPostDetails = null;
        NotifyChanged();
    }

    public void CloseTagModal()
    {
        ClearSelection();
        NotifyChanged();
    }

    public void ClosePostInfoModal()
    {
        SelectedPostId = null;
        ClearPostDetailsState();
        NotifyChanged();
    }

    private void ClearSelection()
    {
        SelectedTag = null;
        SelectedPostId = null;
        ClearPostDetailsState();
    }

    private void ClearPostDetailsState()
    {
        IsPostDetailsLoading = false;
        PostDetailsErrorMessage = null;
        SelectedPostDetails = null;
    }

    private void NotifyChanged()
    {
        Changed?.Invoke();
    }
}