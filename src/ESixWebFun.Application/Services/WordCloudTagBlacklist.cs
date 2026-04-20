namespace ESixWebFun.Application.Services;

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
        "genital_fluids",
        "simple_background",
        "solo",
        "clothing",
        "digital_media_(artwork)",
        "digital_drawing_(artwork)",
        "2026",
        "2025",
        "2024",
        "absurd_res",
        "fur",
        "breasts"
    };

    public static bool Contains(string tagName) => Tags.Contains(tagName);
}