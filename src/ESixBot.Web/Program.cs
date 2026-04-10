using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixBot.Infrastructure;
using ESixBot.Infrastructure.Options;
using ESixSharp.Application.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddESixBot(
    configureE621: options => builder.Configuration.GetSection(E621Options.SectionName).Bind(options),
    configureWordCloudStorage: options => builder.Configuration.GetSection(WordCloudStorageOptions.SectionName).Bind(options)
);

var app = builder.Build();

app.UseStaticFiles();

// API: Generate word cloud for a given date
app.MapPost("/api/wordcloud/generate", async (WordCloudRequest request, IWordCloudGenerationService service, CancellationToken ct) =>
{
    if (!DateOnly.TryParse(request.Date, out var targetDate))
        return Results.BadRequest("Invalid date format. Use YYYY-MM-DD.");

    var result = await service.GenerateAsync(targetDate, ct);

    return Results.Ok(new WordCloudResponse
    {
        ImageBase64 = Convert.ToBase64String(result.ImageData),
        SvgContent = result.SvgContent,
        TotalTags = result.TotalTags,
        PostsAnalyzed = result.PostsAnalyzed,
        TargetDate = result.TargetDate.ToString("yyyy-MM-dd"),
        Posts = result.Posts.Select(p => new PostDto
        {
            Id = p.Id,
            ImageUrl = p.ImageUrl,
            Tags = p.Tags,
            TagGroups = p.TagGroups.Select(group => new PostTagGroupDto
            {
                CategoryKey = group.CategoryKey,
                CategoryLabel = group.CategoryLabel,
                Tags = group.Tags
            }).ToList()
        }).ToList()
    });
});

// API: Get word cloud image as PNG
app.MapGet("/api/wordcloud/image/{date}", async (string date, IWordCloudGenerationService service, CancellationToken ct) =>
{
    if (!DateOnly.TryParse(date, out var targetDate))
        return Results.BadRequest("Invalid date format. Use YYYY-MM-DD.");

    var result = await service.GenerateAsync(targetDate, ct);
    return Results.File(result.ImageData, "image/png", $"wordcloud-{date}.png");
});

// Serve the main page
app.MapGet("/", () => Results.Content(PageHtml(), "text/html"));

app.Run();

static string PageHtml() => """
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title>ESixBot - Word Cloud Generator</title>
    <style>
        * { box-sizing: border-box; margin: 0; padding: 0; }
        :root {
            --cloud-panel-width: 960px;
            --side-panel-column-width: 200px;
            --side-panel-gap: 0.8rem;
            --panel-height: 540px;
        }
        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background: #1a1a2e; color: #e0e0e0; min-height: 100vh; }
        header { background: #16213e; padding: 1.5rem; text-align: center; border-bottom: 2px solid #0f3460; }
        h1 { color: #00d4ff; font-size: 1.8rem; }
        .top-controls { max-width: 1440px; margin: 2rem auto 1rem; padding: 0 1rem; text-align: center; }
        .controls { display: flex; gap: 1rem; align-items: center; justify-content: center; margin-bottom: 1rem; flex-wrap: wrap; }
        input[type="date"] { padding: 0.5rem 1rem; border: 1px solid #0f3460; border-radius: 6px; background: #16213e; color: #e0e0e0; font-size: 1rem; }
        button { padding: 0.5rem 1.5rem; border: none; border-radius: 6px; background: #0f3460; color: #00d4ff; font-size: 1rem; cursor: pointer; transition: background 0.2s; }
        button:hover { background: #1a4a8a; }
        button:disabled { opacity: 0.5; cursor: not-allowed; }
        .stats { margin: 0.5rem 0; color: #aaa; }
        .loading { display: none; color: #00d4ff; margin: 1rem 0; }
        .error { color: #ff4444; margin: 1rem 0; display: none; }
        .tabs { display: flex; gap: 0.5rem; justify-content: center; margin: 1rem 0; }
        .tab { padding: 0.3rem 1rem; border: 1px solid #0f3460; border-radius: 4px; cursor: pointer; background: transparent; color: #aaa; }
        .tab.active { background: #0f3460; color: #00d4ff; }

        .main-layout { display: flex; gap: 1rem; max-width: 1440px; margin: 0 auto; padding: 0 1rem 2rem; align-items: stretch; }
        .cloud-area { flex: 0 0 var(--cloud-panel-width); min-width: 0; max-width: var(--cloud-panel-width); }
        .side-panels {
            width: calc(var(--side-panel-column-width) * 2 + var(--side-panel-gap));
            flex: 0 0 calc(var(--side-panel-column-width) * 2 + var(--side-panel-gap));
            display: none;
            grid-template-columns: minmax(var(--side-panel-column-width), 1fr) minmax(var(--side-panel-column-width), 1fr);
            gap: var(--side-panel-gap);
            opacity: 0;
            transform: translateY(16px);
            transition: opacity 0.28s ease, transform 0.28s ease;
        }
        .side-panels.is-visible { opacity: 1; transform: translateY(0); }

        .panel-border { border: 2px solid #0f3460; border-radius: 8px; background: transparent; }
        .cloud-container { overflow: hidden; display: block; width: 100%; height: var(--panel-height); transition: box-shadow 0.25s ease, border-color 0.25s ease; }
        .cloud-container img { width: 100%; height: 100%; max-width: 100%; display: block; object-fit: contain; }
        #svgView { overflow: hidden; display: block; width: 100%; height: var(--panel-height); transition: box-shadow 0.25s ease, border-color 0.25s ease; }
        #svgView svg { display: block; width: 100%; height: 100%; }
        #svgView text[data-tag] { transition: opacity 0.2s ease, transform 0.2s ease, filter 0.2s ease; transform-origin: center; }
        #svgView text[data-tag]:hover { opacity: 0.9; filter: drop-shadow(0 0 6px rgba(0, 212, 255, 0.55)); }
        #svgView text.is-selected-tag {
            paint-order: stroke fill;
            stroke: #9df6ff;
            stroke-width: 1.1px;
            filter: drop-shadow(0 0 8px rgba(0, 212, 255, 0.8));
            transform: translateY(-1px);
        }

        .side-panel {
            padding: 0.8rem;
            height: var(--panel-height);
            min-height: var(--panel-height);
            max-height: var(--panel-height);
            overflow-y: auto;
            opacity: 0;
            transform: translateY(12px);
            transition: opacity 0.26s ease, transform 0.26s ease, border-color 0.2s ease;
        }
        .side-panel.is-visible { opacity: 1; transform: translateY(0); }
        .side-panel h3 { color: #00d4ff; font-size: 0.88rem; margin-bottom: 0.6rem; word-break: break-all; }
        .panel-empty { color: #93a2c4; font-size: 0.82rem; line-height: 1.45; }
        .post-list { display: grid; gap: 0.6rem; }
        .post-card {
            border: 2px solid #0f3460;
            border-radius: 8px;
            background: rgba(8, 18, 40, 0.18);
            padding: 0.45rem;
            cursor: pointer;
            color: #e0e0e0;
            transition: border-color 0.22s ease, transform 0.22s ease, box-shadow 0.22s ease;
            animation: card-reveal 0.36s ease both;
            animation-delay: calc(var(--stagger, 0) * 40ms);
        }
        .post-card:hover { border-color: #00d4ff; transform: translateY(-2px); box-shadow: 0 12px 26px rgba(0, 0, 0, 0.24); }
        .post-card.selected { border-color: #9df6ff; box-shadow: 0 0 0 1px rgba(157, 246, 255, 0.55), 0 12px 26px rgba(0, 0, 0, 0.28); background: rgba(0, 212, 255, 0.08); }
        .post-thumb {
            width: 100%;
            aspect-ratio: 1 / 1;
            border-radius: 6px;
            overflow: hidden;
            border: 2px solid #0f3460;
            background: linear-gradient(145deg, rgba(22, 33, 62, 0.95), rgba(8, 18, 40, 0.95));
            display: flex;
            align-items: center;
            justify-content: center;
        }
        .post-thumb img { width: 100%; height: 100%; object-fit: cover; display: block; }
        .post-thumb-fallback {
            padding: 0.85rem;
            text-align: center;
            color: #9fb6d6;
            font-size: 0.8rem;
            line-height: 1.4;
        }
        .post-thumb-fallback strong { color: #d9ecff; display: block; margin-bottom: 0.35rem; }
        .post-thumb-fallback small { color: #7f96b7; display: block; margin-top: 0.45rem; line-height: 1.45; }
        .post-card-meta { margin-top: 0.45rem; font-size: 0.72rem; color: #9fb6d6; display: flex; justify-content: space-between; gap: 0.45rem; }
        .tag-list { display: flex; flex-direction: column; gap: 0.7rem; min-height: 1rem; }
        .tag-group { display: flex; flex-direction: column; gap: 0.28rem; border-left: 3px solid #0f3460; padding-left: 0.65rem; }
        .tag-group-title { color: #8fd8ff; font-size: 0.72rem; text-transform: uppercase; letter-spacing: 0.08em; }
        .tag-group-items { display: flex; flex-wrap: wrap; gap: 0.28rem; }
        .tag-item { display: inline-block; background: rgba(15, 52, 96, 0.5); border: 1px solid #0f3460; border-radius: 4px; padding: 0.16rem 0.42rem; margin: 0.1rem; font-size: 0.72rem; color: #e0e0e0; }
        .selected-tag-label { color: #ff7f0e; font-weight: bold; }

        .tag-group--artist { border-left-color: #f2ac08; }
        .tag-group--copyright { border-left-color: #d0d; }
        .tag-group--character { border-left-color: #0a0; }
        .tag-group--species { border-left-color: #ed5d1f; }
        .tag-group--general { border-left-color: #b4c7d9; }
        .tag-group--meta { border-left-color: #fff; }
        .tag-group--lore { border-left-color: #282; }
        .tag-group--invalid { border-left-color: #ff3d3d; }

        .tag-group--artist .tag-group-title, .tag-item--artist { color: #f2ac08; }
        .tag-group--copyright .tag-group-title, .tag-item--copyright { color: #d0d; }
        .tag-group--character .tag-group-title, .tag-item--character { color: #0a0; }
        .tag-group--species .tag-group-title, .tag-item--species { color: #ed5d1f; }
        .tag-group--general .tag-group-title, .tag-item--general { color: #b4c7d9; }
        .tag-group--meta .tag-group-title, .tag-item--meta { color: #fff; }
        .tag-group--lore .tag-group-title, .tag-item--lore { color: #282; }
        .tag-group--invalid .tag-group-title, .tag-item--invalid { color: #ff3d3d; }

        .tag-item--artist { border-color: rgba(242, 172, 8, 0.35); background: rgba(242, 172, 8, 0.08); }
        .tag-item--copyright { border-color: rgba(221, 0, 221, 0.35); background: rgba(221, 0, 221, 0.08); }
        .tag-item--character { border-color: rgba(0, 170, 0, 0.35); background: rgba(0, 170, 0, 0.08); }
        .tag-item--species { border-color: rgba(237, 93, 31, 0.35); background: rgba(237, 93, 31, 0.08); }
        .tag-item--general { border-color: rgba(180, 199, 217, 0.28); background: rgba(180, 199, 217, 0.08); }
        .tag-item--meta { border-color: rgba(255, 255, 255, 0.28); background: rgba(255, 255, 255, 0.08); }
        .tag-item--lore { border-color: rgba(34, 136, 34, 0.35); background: rgba(34, 136, 34, 0.08); }
        .tag-item--invalid { border-color: rgba(255, 61, 61, 0.35); background: rgba(255, 61, 61, 0.08); }

        @keyframes card-reveal {
            from { opacity: 0; transform: translateY(10px) scale(0.98); }
            to { opacity: 1; transform: translateY(0) scale(1); }
        }

        @media (max-width: 1220px) {
            .main-layout { flex-direction: column; }
            .cloud-area { width: 100%; max-width: var(--cloud-panel-width); flex: 1 1 auto; }
            .side-panels { width: 100%; flex: 1 1 auto; grid-template-columns: 1fr 1fr; }
            .side-panel { height: 320px; min-height: 320px; max-height: 320px; }
        }

        @media (max-width: 840px) {
            .side-panels { grid-template-columns: 1fr; }
            .cloud-container, #svgView { height: auto; }
            .cloud-container img, #svgView svg { height: auto; }
            .side-panel { height: auto; min-height: 0; max-height: none; }
        }
    </style>
</head>
<body>
    <header>
        <h1>ESixBot - E621 Tag Word Cloud</h1>
    </header>
    <div class="top-controls">
        <div class="controls">
            <input type="date" id="dateInput" />
            <button id="generateBtn" onclick="generate()">Generate Word Cloud</button>
        </div>
        <div class="loading" id="loading">Generating word cloud... This may take a moment.</div>
        <div class="error" id="error"></div>
        <div class="stats" id="stats" style="display:none;"></div>
        <div class="tabs" id="tabs" style="display:none;">
            <div class="tab active" onclick="showTab('png')">PNG</div>
            <div class="tab" onclick="showTab('svg')">HTML/SVG</div>
        </div>
    </div>
    <div class="main-layout" id="mainLayout" style="display:none;">
        <div class="cloud-area">
            <div class="cloud-container panel-border" id="pngView"></div>
            <div id="svgView" class="panel-border" style="display:none;"></div>
        </div>
        <div class="side-panels" id="sidePanels">
            <div class="side-panel panel-border" id="postPanel">
                <h3 id="postPanelTitle"></h3>
                <div class="post-list" id="postList"></div>
            </div>
            <div class="side-panel panel-border" id="tagPanel">
                <h3 id="tagPanelTitle"></h3>
                <div class="tag-list" id="tagList"></div>
            </div>
        </div>
    </div>
    <script>
        let allPosts = [];
        let selectedTag = null;
        let selectedPostId = null;
        let selectedTagPosts = [];

        const yesterday = new Date();
        yesterday.setDate(yesterday.getDate() - 1);
        document.getElementById('dateInput').value = yesterday.toISOString().split('T')[0];
        document.getElementById('postList').addEventListener('click', onPostListClick);

        async function generate() {
            const date = document.getElementById('dateInput').value;
            if (!date) return;

            const btn = document.getElementById('generateBtn');
            const loading = document.getElementById('loading');
            const error = document.getElementById('error');

            btn.disabled = true;
            loading.style.display = 'block';
            error.style.display = 'none';
            document.getElementById('mainLayout').style.display = 'none';
            document.getElementById('stats').style.display = 'none';
            document.getElementById('tabs').style.display = 'none';
            hideSidePanels();

            try {
                const res = await fetch('/api/wordcloud/generate', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ date })
                });

                if (!res.ok) {
                    const text = await res.text();
                    throw new Error(text || 'Request failed');
                }

                const data = await res.json();
                allPosts = data.posts || [];
                selectedTag = null;
                selectedPostId = null;
                selectedTagPosts = [];

                document.getElementById('stats').textContent =
                    `Date: ${data.targetDate} | Posts analyzed: ${data.postsAnalyzed} | Unique tags: ${data.totalTags}`;
                document.getElementById('stats').style.display = 'block';

                document.getElementById('pngView').innerHTML =
                    `<img src="data:image/png;base64,${data.imageBase64}" alt="Word Cloud" />`;

                document.getElementById('svgView').innerHTML = data.svgContent;
                attachSvgClickHandler();

                document.getElementById('tabs').style.display = 'flex';
                document.getElementById('mainLayout').style.display = 'flex';
                showTab('png');
            } catch (e) {
                error.textContent = 'Error: ' + e.message;
                error.style.display = 'block';
            } finally {
                btn.disabled = false;
                loading.style.display = 'none';
            }
        }

        function showTab(tab) {
            document.querySelectorAll('.tab').forEach(t => t.classList.remove('active'));
            if (tab === 'png') {
                document.getElementById('pngView').style.display = 'inline-block';
                document.getElementById('svgView').style.display = 'none';
                document.querySelectorAll('.tab')[0].classList.add('active');
                hideSidePanels();
                clearSelectedTagHighlight();
            } else {
                document.getElementById('pngView').style.display = 'none';
                document.getElementById('svgView').style.display = 'inline-block';
                document.querySelectorAll('.tab')[1].classList.add('active');
                if (selectedTag) {
                    showSidePanels();
                }
            }
        }

        function hideSidePanels() {
            const sidePanels = document.getElementById('sidePanels');
            sidePanels.classList.remove('is-visible');
            document.getElementById('postPanel').classList.remove('is-visible');
            document.getElementById('tagPanel').classList.remove('is-visible');
            sidePanels.style.display = 'none';
        }

        function attachSvgClickHandler() {
            const svgView = document.getElementById('svgView');
            svgView.onclick = (e) => {
                const textEl = e.target.closest('text[data-tag]');
                if (!textEl) return;
                const tag = textEl.getAttribute('data-tag');
                showPostsForTag(tag, textEl);
            };
        }

        function showPostsForTag(tag, textEl) {
            if (!tag) return;

            if (selectedTag !== tag) {
                const matching = allPosts.filter(p => p.tags.includes(tag));
                selectedTagPosts = fisherYatesSample(matching, 10);
                selectedPostId = null;
            }

            selectedTag = tag;
            highlightSelectedTag(textEl);

            document.getElementById('postPanelTitle').innerHTML =
                `Posts with tag: <span class="selected-tag-label">${escapeHtml(tag)}</span>`;

            const listEl = document.getElementById('postList');
            if (selectedTagPosts.length === 0) {
                listEl.innerHTML = '<div class="panel-empty">No posts found for this tag in the in-memory pool.</div>';
            } else {
                listEl.innerHTML = selectedTagPosts.map((p, index) =>
                    `<button type="button" class="post-card${p.id === selectedPostId ? ' selected' : ''}" data-post-id="${p.id}" style="--stagger:${index}">` +
                        `<div class="post-thumb">${renderPostThumbnail(p)}</div>` +
                        `<div class="post-card-meta"><span>Post #${p.id}</span><span>${p.tags.length} tags</span></div>` +
                    `</button>`
                ).join('');
            }

            document.getElementById('tagPanelTitle').textContent = 'Post tags';
            document.getElementById('tagList').innerHTML = '<div class="panel-empty">Select one of the posts on the left to inspect its tags.</div>';
            document.getElementById('postPanel').classList.add('is-visible');
            document.getElementById('tagPanel').classList.add('is-visible');
            showSidePanels();
        }

        function onPostListClick(e) {
            const postCard = e.target.closest('.post-card[data-post-id]');
            if (!postCard) return;

            showTagsForPost(Number(postCard.dataset.postId));
        }

        function showTagsForPost(postId) {
            const post = allPosts.find(p => p.id === postId);
            if (!post) return;

            selectedPostId = postId;

            document.querySelectorAll('.post-card').forEach(c => c.classList.remove('selected'));
            document.querySelector(`.post-card[data-post-id="${postId}"]`)?.classList.add('selected');

            document.getElementById('tagPanelTitle').textContent = `Tags for Post #${postId}`;
            document.getElementById('tagList').innerHTML =
                renderTagGroups(post.tagGroups || []);
            document.getElementById('tagPanel').classList.add('is-visible');
            showSidePanels();
        }

        function fisherYatesSample(arr, n) {
            const copy = [...arr];
            const len = copy.length;
            const count = Math.min(n, len);
            for (let i = len - 1; i > len - count - 1 && i > 0; i--) {
                const j = Math.floor(Math.random() * (i + 1));
                [copy[i], copy[j]] = [copy[j], copy[i]];
            }
            return copy.slice(Math.max(0, len - count));
        }

        function renderPostThumbnail(post) {
            if (post.imageUrl) {
                return `<img src="${escapeAttribute(post.imageUrl)}" alt="Post ${post.id}" loading="lazy" referrerpolicy="no-referrer" />`;
            }

            return `<div class="post-thumb-fallback"><strong>Preview unavailable</strong>Post #${post.id}<small>This usually means the app is not authenticated with e621. Configure E621 username and API key via user secrets for local development to load restricted previews.</small></div>`;
        }

        function renderTagGroups(tagGroups) {
            if (!tagGroups.length) {
                return '<div class="panel-empty">This post has no tags available.</div>';
            }

            return tagGroups.map(group =>
                `<section class="tag-group tag-group--${escapeClassName(group.categoryKey)}">` +
                    `<div class="tag-group-title">${escapeHtml(group.categoryLabel)}</div>` +
                    `<div class="tag-group-items">` +
                        group.tags.map(tag => `<span class="tag-item tag-item--${escapeClassName(group.categoryKey)}">${escapeHtml(tag)}</span>`).join('') +
                    `</div>` +
                `</section>`
            ).join('');
        }

        function highlightSelectedTag(textEl) {
            clearSelectedTagHighlight();
            textEl.classList.add('is-selected-tag');
        }

        function clearSelectedTagHighlight() {
            document.querySelectorAll('#svgView text.is-selected-tag').forEach(t => t.classList.remove('is-selected-tag'));
        }

        function showSidePanels() {
            const sidePanels = document.getElementById('sidePanels');
            sidePanels.style.display = 'grid';
            requestAnimationFrame(() => sidePanels.classList.add('is-visible'));
        }

        function escapeHtml(text) {
            const d = document.createElement('div');
            d.textContent = text;
            return d.innerHTML;
        }

        function escapeAttribute(text) {
            return escapeHtml(text).replace(/"/g, '&quot;');
        }

        function escapeClassName(text) {
            return String(text || '').replace(/[^a-z0-9_-]/gi, '').toLowerCase();
        }
    </script>
</body>
</html>
""";

record WordCloudRequest(string Date);

record WordCloudResponse
{
    public string ImageBase64 { get; init; } = "";
    public string SvgContent { get; init; } = "";
    public int TotalTags { get; init; }
    public int PostsAnalyzed { get; init; }
    public string TargetDate { get; init; } = "";
    public List<PostDto> Posts { get; init; } = [];
}

record PostDto
{
    public int Id { get; init; }
    public string ImageUrl { get; init; } = "";
    public List<string> Tags { get; init; } = [];
    public List<PostTagGroupDto> TagGroups { get; init; } = [];
}

record PostTagGroupDto
{
    public string CategoryKey { get; init; } = "";
    public string CategoryLabel { get; init; } = "";
    public List<string> Tags { get; init; } = [];
}
