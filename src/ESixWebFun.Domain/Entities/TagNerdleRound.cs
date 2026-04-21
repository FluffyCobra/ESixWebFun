using ESixSharp.Domain.Entities;

namespace ESixWebFun.Domain.Entities;

public class TagNerdleRound
{
    public Tag Tag1 { get; set; } = new();
    public Tag Tag2 { get; set; } = new();
    public Post? SamplePost1 { get; set; }
    public Post? SamplePost2 { get; set; }
}
