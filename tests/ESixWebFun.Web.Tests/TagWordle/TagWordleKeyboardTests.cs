using Bunit;
using ESixWebFun.Domain.Entities;
using ESixWebFun.Web.Components.TagWordle;

namespace ESixWebFun.Web.Tests.TagWordle;

public sealed class TagWordleKeyboardTests : TestContext
{
    [Fact]
    public void Click_LetterKey_InvokesLetterCallback()
    {
        var pressed = '\0';

        var cut = RenderComponent<TagWordleKeyboard>(parameters => parameters
            .Add(component => component.LetterStates, new Dictionary<char, LetterResult?>())
            .Add(component => component.OnLetterPressed, (char value) => pressed = value));

        cut.Find("button[aria-label='A']").Click();

        Assert.Equal('A', pressed);
    }

    [Fact]
    public void Click_EnterAndBackspace_InvokesCallbacks()
    {
        var enterPressed = false;
        var backspacePressed = false;

        var cut = RenderComponent<TagWordleKeyboard>(parameters => parameters
            .Add(component => component.LetterStates, new Dictionary<char, LetterResult?>())
            .Add(component => component.OnEnterPressed, () => enterPressed = true)
            .Add(component => component.OnBackspacePressed, () => backspacePressed = true));

        cut.Find("button[aria-label='Enter']").Click();
        cut.Find("button[aria-label='Backspace']").Click();

        Assert.True(enterPressed);
        Assert.True(backspacePressed);
    }

    [Fact]
    public void Render_LetterStateClasses_AppliesExpectedClassPerKey()
    {
        var cut = RenderComponent<TagWordleKeyboard>(parameters => parameters
            .Add(component => component.LetterStates, new Dictionary<char, LetterResult?>
            {
                ['A'] = LetterResult.Correct,
                ['B'] = LetterResult.WrongPosition,
                ['C'] = LetterResult.NotInTag
            }));

        Assert.Contains("tag-wordle-key--correct", cut.Find("button[aria-label='A']").ClassName);
        Assert.Contains("tag-wordle-key--wrong-position", cut.Find("button[aria-label='B']").ClassName);
        Assert.Contains("tag-wordle-key--not-in-tag", cut.Find("button[aria-label='C']").ClassName);
    }
}
