namespace ESixWebFun.Domain.Entities;

public sealed class TagWordleAttempt
{
    public string GuessedText { get; init; } = string.Empty;
    public IReadOnlyList<LetterResult> LetterResults { get; init; } = [];
}
