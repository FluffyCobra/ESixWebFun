namespace ESixWebFun.Infrastructure.Options;

public class WordCloudStorageOptions
{
    public const string SectionName = "WordCloudStorage";

    public string DatabasePath { get; set; } = Path.Combine("App_Data", "wordcloud.db");
    public int SchemaVersion { get; set; } = 1;
}