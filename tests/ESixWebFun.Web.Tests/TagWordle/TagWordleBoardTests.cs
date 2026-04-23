using Bunit;
using ESixWebFun.Domain.Entities;
using ESixWebFun.Web.Components.TagWordle;

namespace ESixWebFun.Web.Tests.TagWordle;

public sealed class TagWordleBoardTests : TestContext
{
    [Fact]
    public void Render_EmptyBoard_RendersAllCellsIncludingUnderscoreSlots()
    {
        var cut = RenderComponent<TagWordleBoard>(parameters => parameters
            .Add(component => component.AnswerTag, "ab_cd")
            .Add(component => component.Attempts, Array.Empty<TagWordleAttempt>())
            .Add(component => component.MaxAttempts, 5));

        Assert.Equal(5, cut.FindAll(".tag-wordle-row").Count);
        Assert.Equal(25, cut.FindAll(".tag-wordle-cell").Count);
    }

    [Fact]
    public void Render_CurrentInput_ShowsUnderscoreCharacter()
    {
        var cut = RenderComponent<TagWordleBoard>(parameters => parameters
            .Add(component => component.AnswerTag, "ab_cd")
            .Add(component => component.Attempts, Array.Empty<TagWordleAttempt>())
            .Add(component => component.MaxAttempts, 5)
            .Add(component => component.CurrentInput, "ab_cd"));

        Assert.Contains("_", cut.Markup);
    }

    [Fact]
    public void Render_AttemptedRow_AppliesResultClasses()
    {
        var cut = RenderComponent<TagWordleBoard>(parameters => parameters
            .Add(component => component.AnswerTag, "ab_cd")
            .Add(component => component.Attempts,
            [
                new TagWordleAttempt
                {
                    GuessedText = "ac_bd",
                    LetterResults =
                    [
                        LetterResult.Correct,
                        LetterResult.WrongPosition,
                        LetterResult.Correct,
                        LetterResult.WrongPosition,
                        LetterResult.Correct
                    ]
                }
            ])
            .Add(component => component.MaxAttempts, 5));

        var firstRow = cut.FindAll(".tag-wordle-row")[0];

        Assert.Contains("tag-wordle-cell--correct", firstRow.InnerHtml);
        Assert.Contains("tag-wordle-cell--wrong-position", firstRow.InnerHtml);
    }
}
