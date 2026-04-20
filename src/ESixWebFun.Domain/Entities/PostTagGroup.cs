namespace ESixWebFun.Domain.Entities;

public class PostTagGroup
{
    public string CategoryKey { get; set; } = string.Empty;
    public string CategoryLabel { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = [];
}