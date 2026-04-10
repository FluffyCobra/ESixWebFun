using ESixBot.Domain.Entities;
using ESixBot.Domain.Interfaces;
using ESixBot.Infrastructure;
using ESixSharp.Application.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddESixBot(
    configureE621: options => builder.Configuration.GetSection(E621Options.SectionName).Bind(options)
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
        Posts = result.Posts.Select(p => new PostDto { Id = p.Id, Tags = p.Tags }).ToList()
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
        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background: #1a1a2e; color: #e0e0e0; min-height: 100vh; }
        header { background: #16213e; padding: 1.5rem; text-align: center; border-bottom: 2px solid #0f3460; }
        h1 { color: #00d4ff; font-size: 1.8rem; }
        .top-controls { max-width: 1400px; margin: 2rem auto 1rem; padding: 0 1rem; text-align: center; }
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

        .main-layout { display: flex; gap: 1.5rem; max-width: 1400px; margin: 0 auto; padding: 0 1rem; align-items: flex-start; }
        .cloud-area { flex: 1; min-width: 0; }
        .side-panels { width: 340px; flex-shrink: 0; display: none; flex-direction: column; gap: 1rem; }

        .panel-border { border: 2px solid #0f3460; border-radius: 8px; background: transparent; }
        .cloud-container { overflow: hidden; display: inline-block; }
        .cloud-container img { max-width: 100%; height: auto; }
        #svgView { overflow: hidden; display: inline-block; }
        #svgView svg { display: block; max-width: 100%; height: auto; }

        .side-panel { padding: 1rem; max-height: 50vh; overflow-y: auto; }
        .side-panel h3 { color: #00d4ff; font-size: 0.95rem; margin-bottom: 0.75rem; word-break: break-all; }
        .post-card { border: 2px solid #0f3460; border-radius: 6px; background: transparent; padding: 0.6rem 0.8rem; margin-bottom: 0.5rem; cursor: pointer; color: #e0e0e0; transition: border-color 0.2s; }
        .post-card:hover { border-color: #00d4ff; }
        .post-card.selected { border-color: #00d4ff; background: rgba(0, 212, 255, 0.08); }
        .tag-item { display: inline-block; background: rgba(15, 52, 96, 0.5); border: 1px solid #0f3460; border-radius: 4px; padding: 0.2rem 0.5rem; margin: 0.15rem; font-size: 0.8rem; color: #e0e0e0; }
        .selected-tag-label { color: #ff7f0e; font-weight: bold; }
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
            <div class="side-panel panel-border" id="postPanel" style="display:none;">
                <h3 id="postPanelTitle"></h3>
                <div id="postList"></div>
            </div>
            <div class="side-panel panel-border" id="tagPanel" style="display:none;">
                <h3 id="tagPanelTitle"></h3>
                <div id="tagList"></div>
            </div>
        </div>
    </div>
    <script>
        let allPosts = [];

        const yesterday = new Date();
        yesterday.setDate(yesterday.getDate() - 1);
        document.getElementById('dateInput').value = yesterday.toISOString().split('T')[0];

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
            } else {
                document.getElementById('pngView').style.display = 'none';
                document.getElementById('svgView').style.display = 'inline-block';
                document.querySelectorAll('.tab')[1].classList.add('active');
            }
        }

        function hideSidePanels() {
            document.getElementById('sidePanels').style.display = 'none';
            document.getElementById('postPanel').style.display = 'none';
            document.getElementById('tagPanel').style.display = 'none';
        }

        function attachSvgClickHandler() {
            const svgView = document.getElementById('svgView');
            svgView.addEventListener('click', (e) => {
                const textEl = e.target.closest('text[data-tag]');
                if (!textEl) return;
                const tag = textEl.getAttribute('data-tag');
                showPostsForTag(tag);
            });
        }

        function showPostsForTag(tag) {
            const matching = allPosts.filter(p => p.tags.includes(tag));
            const sampled = fisherYatesSample(matching, 10);

            document.getElementById('postPanelTitle').innerHTML =
                `Posts with tag: <span class="selected-tag-label">${escapeHtml(tag)}</span>`;

            const listEl = document.getElementById('postList');
            if (sampled.length === 0) {
                listEl.innerHTML = '<div style="color:#aaa;">No posts found for this tag.</div>';
            } else {
                listEl.innerHTML = sampled.map(p =>
                    `<div class="post-card" data-post-id="${p.id}" onclick="showTagsForPost(${p.id})">Post #${p.id}</div>`
                ).join('');
            }

            document.getElementById('postPanel').style.display = 'block';
            document.getElementById('tagPanel').style.display = 'none';
            document.getElementById('sidePanels').style.display = 'flex';
        }

        function showTagsForPost(postId) {
            const post = allPosts.find(p => p.id === postId);
            if (!post) return;

            document.querySelectorAll('.post-card').forEach(c => c.classList.remove('selected'));
            document.querySelector(`.post-card[data-post-id="${postId}"]`)?.classList.add('selected');

            document.getElementById('tagPanelTitle').textContent = `Tags for Post #${postId}`;
            document.getElementById('tagList').innerHTML =
                post.tags.map(t => `<span class="tag-item">${escapeHtml(t)}</span>`).join('');

            document.getElementById('tagPanel').style.display = 'block';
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

        function escapeHtml(text) {
            const d = document.createElement('div');
            d.textContent = text;
            return d.innerHTML;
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
    public List<string> Tags { get; init; } = [];
}
