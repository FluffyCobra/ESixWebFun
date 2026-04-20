using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using ESixSharp.Domain.Enums;
using Microsoft.AspNetCore.Components;

namespace ESixWebFun.Web.Services;

public static partial class CommentDTextRenderer
{
    private static readonly HashSet<string> InlineTags =
    [
        "b",
        "i",
        "u",
        "s",
        "sup",
        "sub",
        "spoiler",
        "quote",
        "code",
        "section"
    ];

    public static MarkupString Render(string? body, ApiSiteVariant apiSiteVariant)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return new MarkupString(string.Empty);
        }

        var normalized = body.Replace("\r\n", "\n").Replace('\r', '\n');
        var html = RenderFragment(normalized, apiSiteVariant, endTag: null, out _);
        return new MarkupString(html);
    }

    private static string RenderFragment(string text, ApiSiteVariant apiSiteVariant, string? endTag, out int consumedLength)
    {
        var html = new StringBuilder();
        var literal = new StringBuilder();
        var index = 0;

        while (index < text.Length)
        {
            if (TryReadClosingTag(text, index, out var closingTag, out var closingLength))
            {
                if (string.Equals(closingTag, endTag, StringComparison.OrdinalIgnoreCase))
                {
                    FlushLiteral(literal, html, apiSiteVariant);
                    consumedLength = index + closingLength;
                    return html.ToString();
                }
            }

            if (TryReadOpeningTag(text, index, out var tagName, out var tagArgument, out var openingLength))
            {
                FlushLiteral(literal, html, apiSiteVariant);

                if (string.Equals(tagName, "code", StringComparison.OrdinalIgnoreCase))
                {
                    if (TryConsumeRawTag(text, index + openingLength, tagName, out var rawInner, out var rawConsumed))
                    {
                        html.Append("<pre class=\"post-comment-code\"><code>");
                        html.Append(WebUtility.HtmlEncode(rawInner));
                        html.Append("</code></pre>");
                        index += openingLength + rawConsumed;
                        continue;
                    }
                }
                else if (TryConsumeFormattedTag(text, index + openingLength, tagName, apiSiteVariant, out var innerHtml, out var formattedConsumed))
                {
                    html.Append(WrapTag(tagName, tagArgument, innerHtml));
                    index += openingLength + formattedConsumed;
                    continue;
                }

                literal.Append(text, index, openingLength);
                index += openingLength;
                continue;
            }

            if (text[index] == '`' && TryConsumeInlineCode(text, index, out var inlineCode, out var inlineCodeLength))
            {
                FlushLiteral(literal, html, apiSiteVariant);
                html.Append("<code class=\"post-comment-inline-code\">");
                html.Append(WebUtility.HtmlEncode(inlineCode));
                html.Append("</code>");
                index += inlineCodeLength;
                continue;
            }

            literal.Append(text[index]);
            index++;
        }

        FlushLiteral(literal, html, apiSiteVariant);
        consumedLength = text.Length;
        return html.ToString();
    }

    private static void FlushLiteral(StringBuilder literal, StringBuilder html, ApiSiteVariant apiSiteVariant)
    {
        if (literal.Length == 0)
        {
            return;
        }

        html.Append(RenderLiteralText(literal.ToString(), apiSiteVariant));
        literal.Clear();
    }

    private static string RenderLiteralText(string text, ApiSiteVariant apiSiteVariant)
    {
        var html = new StringBuilder();
        var lastIndex = 0;

        foreach (Match match in SupportedLinkRegex().Matches(text))
        {
            if (!match.Success)
            {
                continue;
            }

            AppendEncodedText(html, text[lastIndex..match.Index]);

            if (match.Groups["customText"].Success)
            {
                var title = match.Groups["customText"].Value;
                var rawUrl = match.Groups["customBracketUrl"].Success
                    ? match.Groups["customBracketUrl"].Value
                    : match.Groups["customUrl"].Value;

                html.Append(BuildAnchor(rawUrl, title, apiSiteVariant));
            }
            else if (match.Groups["postId"].Success)
            {
                var postId = match.Groups["postId"].Value;
                html.Append(BuildAnchor($"{GetSiteBaseUrl(apiSiteVariant)}/posts/{postId}", $"post #{postId}", apiSiteVariant));
            }
            else if (match.Groups["commentId"].Success)
            {
                var commentId = match.Groups["commentId"].Value;
                html.Append(BuildAnchor($"{GetSiteBaseUrl(apiSiteVariant)}/comments/{commentId}", $"comment #{commentId}", apiSiteVariant));
            }
            else if (match.Groups["topicId"].Success)
            {
                var topicId = match.Groups["topicId"].Value;
                html.Append(BuildAnchor($"{GetSiteBaseUrl(apiSiteVariant)}/forum_topics/{topicId}", $"topic #{topicId}", apiSiteVariant));
            }
            else if (match.Groups["forumPostId"].Success)
            {
                var forumPostId = match.Groups["forumPostId"].Value;
                html.Append(BuildAnchor($"{GetSiteBaseUrl(apiSiteVariant)}/forum_posts/{forumPostId}", $"forum #{forumPostId}", apiSiteVariant));
            }
            else if (match.Groups["wrappedUrlValue"].Success)
            {
                var wrappedUrl = match.Groups["wrappedUrlValue"].Value;
                html.Append(BuildAnchor(wrappedUrl, wrappedUrl, apiSiteVariant));
            }
            else if (match.Groups["autoUrl"].Success)
            {
                var autoUrl = match.Groups["autoUrl"].Value;
                html.Append(BuildAnchor(autoUrl, autoUrl, apiSiteVariant));
            }

            lastIndex = match.Index + match.Length;
        }

        AppendEncodedText(html, text[lastIndex..]);
        return html.ToString();
    }

    private static void AppendEncodedText(StringBuilder html, string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        html.Append(WebUtility.HtmlEncode(text).Replace("\n", "<br />"));
    }

    private static bool TryConsumeFormattedTag(string text, int startIndex, string tagName, ApiSiteVariant apiSiteVariant, out string innerHtml, out int consumedLength)
    {
        innerHtml = RenderFragment(text[startIndex..], apiSiteVariant, tagName, out consumedLength);
        return consumedLength < text[startIndex..].Length || text[startIndex..].Contains($"[/{tagName}]", StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryConsumeRawTag(string text, int startIndex, string tagName, out string rawInner, out int consumedLength)
    {
        var closingTag = $"[/{tagName}]";
        var closingIndex = text.IndexOf(closingTag, startIndex, StringComparison.OrdinalIgnoreCase);
        if (closingIndex < 0)
        {
            rawInner = string.Empty;
            consumedLength = 0;
            return false;
        }

        rawInner = text[startIndex..closingIndex];
        consumedLength = (closingIndex - startIndex) + closingTag.Length;
        return true;
    }

    private static bool TryConsumeInlineCode(string text, int startIndex, out string inlineCode, out int consumedLength)
    {
        var closingIndex = text.IndexOf('`', startIndex + 1);
        if (closingIndex < 0)
        {
            inlineCode = string.Empty;
            consumedLength = 0;
            return false;
        }

        inlineCode = text[(startIndex + 1)..closingIndex];
        consumedLength = (closingIndex - startIndex) + 1;
        return true;
    }

    private static bool TryReadOpeningTag(string text, int startIndex, out string tagName, out string? tagArgument, out int tagLength)
    {
        tagName = string.Empty;
        tagArgument = null;
        tagLength = 0;

        if (text[startIndex] != '[')
        {
            return false;
        }

        var closingBracketIndex = text.IndexOf(']', startIndex + 1);
        if (closingBracketIndex < 0)
        {
            return false;
        }

        var content = text[(startIndex + 1)..closingBracketIndex];
        if (string.IsNullOrWhiteSpace(content) || content[0] == '/')
        {
            return false;
        }

        var delimiterIndex = content.IndexOfAny(['=', ',']);
        tagName = (delimiterIndex >= 0 ? content[..delimiterIndex] : content).Trim();
        if (!InlineTags.Contains(tagName))
        {
            return false;
        }

        if (delimiterIndex >= 0 && delimiterIndex + 1 < content.Length)
        {
            tagArgument = content[(delimiterIndex + 1)..].Trim();
            if (string.Equals(tagName, "section", StringComparison.OrdinalIgnoreCase) && content.StartsWith("section,expanded=", StringComparison.OrdinalIgnoreCase))
            {
                tagArgument = content["section,expanded=".Length..].Trim();
            }
        }

        tagLength = (closingBracketIndex - startIndex) + 1;
        return true;
    }

    private static bool TryReadClosingTag(string text, int startIndex, out string tagName, out int tagLength)
    {
        tagName = string.Empty;
        tagLength = 0;

        if (text[startIndex] != '[' || startIndex + 2 >= text.Length || text[startIndex + 1] != '/')
        {
            return false;
        }

        var closingBracketIndex = text.IndexOf(']', startIndex + 2);
        if (closingBracketIndex < 0)
        {
            return false;
        }

        tagName = text[(startIndex + 2)..closingBracketIndex].Trim();
        tagLength = (closingBracketIndex - startIndex) + 1;
        return InlineTags.Contains(tagName);
    }

    private static string WrapTag(string tagName, string? tagArgument, string innerHtml)
    {
        return tagName switch
        {
            "b" => $"<strong>{innerHtml}</strong>",
            "i" => $"<em>{innerHtml}</em>",
            "u" => $"<u>{innerHtml}</u>",
            "s" => $"<s>{innerHtml}</s>",
            "sup" => $"<sup>{innerHtml}</sup>",
            "sub" => $"<sub>{innerHtml}</sub>",
            "spoiler" => $"<span class=\"post-comment-spoiler\">{innerHtml}</span>",
            "quote" => $"<blockquote class=\"post-comment-quote\">{innerHtml}</blockquote>",
            "section" => BuildSection(innerHtml, tagArgument),
            _ => innerHtml
        };
    }

    private static string BuildSection(string innerHtml, string? tagArgument)
    {
        var title = string.IsNullOrWhiteSpace(tagArgument) ? "Details" : WebUtility.HtmlEncode(tagArgument);
        return $"<details class=\"post-comment-section\"><summary>{title}</summary><div>{innerHtml}</div></details>";
    }

    private static string BuildAnchor(string rawUrl, string displayText, ApiSiteVariant apiSiteVariant)
    {
        if (!TryCreateSupportedUri(rawUrl, apiSiteVariant, out var uri))
        {
            return WebUtility.HtmlEncode(displayText);
        }

        var encodedText = WebUtility.HtmlEncode(displayText);
        var encodedUrl = WebUtility.HtmlEncode(uri.ToString());
        return $"<a href=\"{encodedUrl}\" target=\"_blank\" rel=\"noopener noreferrer\">{encodedText}</a>";
    }

    private static bool TryCreateSupportedUri(string rawUrl, ApiSiteVariant apiSiteVariant, out Uri uri)
    {
        if (Uri.TryCreate(rawUrl, UriKind.Absolute, out var absoluteUri))
        {
            uri = absoluteUri;
            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }

        if (rawUrl.StartsWith("/", StringComparison.Ordinal))
        {
            var baseUri = new Uri(GetSiteBaseUrl(apiSiteVariant), UriKind.Absolute);
            uri = new Uri(baseUri, rawUrl);
            return true;
        }

        uri = new Uri(GetSiteBaseUrl(apiSiteVariant), UriKind.Absolute);
        return false;
    }

    private static string GetSiteBaseUrl(ApiSiteVariant apiSiteVariant)
        => apiSiteVariant == ApiSiteVariant.Safe ? "https://e926.net" : "https://e621.net";

    [GeneratedRegex(@"(?<custom>""(?<customText>[^""]+)"":(?:\[(?<customBracketUrl>(?:https?://|/)[^\]\s]+)\]|(?<customUrl>(?:https?://|/)[^\s]+)))|(?<post>\bpost\s+#(?<postId>\d+)\b)|(?<comment>\bcomment\s+#(?<commentId>\d+)\b)|(?<topic>\btopic\s+#(?<topicId>\d+)\b)|(?<forum>\bforum\s+#(?<forumPostId>\d+)\b)|(?<wrapped>(?:<(?<wrappedUrlValue>https?://[^>\s]+)>))|(?<url>(?<autoUrl>https?://[^\s<]+))", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SupportedLinkRegex();
}