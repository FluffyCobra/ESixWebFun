namespace ESixBot.Application.Services;

internal static class WordCloudTagBlacklist
{
    private static readonly HashSet<string> Tags = new(StringComparer.OrdinalIgnoreCase)
    {
        "hi_res",
        "anthro",
        "mammal",
        "male",
        "female",
        "genitals",
        "bodily_fluids",
        "solo",
        "clothing",
        "digital_media_(artwork)",
        "2026",
        "2025",
        "2024",
    };

    public static bool Contains(string tagName) => Tags.Contains(tagName);
}