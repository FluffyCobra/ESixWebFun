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

// API: Generate word cloud
app.MapPost("/api/wordcloud/generate", async (WordCloudRequest request, IWordCloudGenerationService service, CancellationToken ct) =>
{
    var mode = (request.Mode ?? "popular").Trim().ToLowerInvariant();

    WordCloudResult result;
    if (mode == "popular")
    {
        result = await service.GeneratePopularAsync(ct);
    }
    else if (mode == "date")
    {
        if (!DateOnly.TryParse(request.Date, out var targetDate))
            return Results.BadRequest("Invalid date format. Use YYYY-MM-DD.");

        result = await service.GenerateForDateAsync(targetDate, ct);
    }
    else
    {
        return Results.BadRequest("Invalid mode. Use 'popular' or 'date'.");
    }

    return Results.Ok(new WordCloudResponse
    {
        ImageBase64 = Convert.ToBase64String(result.ImageData),
        SvgContent = result.SvgContent,
        TotalTags = result.TotalTags,
        PostsAnalyzed = result.PostsAnalyzed,
        TargetDate = result.TargetDate.ToString("yyyy-MM-dd"),
        Mode = mode,
        Posts = result.Posts.Select(p => new PostDto
        {
            Id = p.Id,
            ImageUrl = p.ImageUrl,
            OriginalImageUrl = p.OriginalImageUrl,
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

    var result = await service.GenerateForDateAsync(targetDate, ct);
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
            --panel-height: 540px;
        }
        body { font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif; background: #1a1a2e; color: #e0e0e0; min-height: 100vh; }
        header { background: #16213e; padding: 1.5rem; text-align: center; border-bottom: 2px solid #0f3460; }
        h1 { color: #00d4ff; font-size: 1.8rem; }
        .top-controls { max-width: 1440px; margin: 2rem auto 1rem; padding: 0 1rem; text-align: center; }
        .controls { display: flex; gap: 1rem; align-items: center; justify-content: center; margin-bottom: 1rem; flex-wrap: wrap; }
        .mode-switch { display: inline-flex; border: 1px solid #0f3460; border-radius: 8px; overflow: hidden; }
        .mode-btn {
            border: none;
            border-right: 1px solid #0f3460;
            border-radius: 0;
            background: transparent;
            color: #9fb6d6;
            padding: 0.5rem 0.9rem;
            cursor: pointer;
        }
        .mode-btn:last-child { border-right: none; }
        .mode-btn.active { background: #0f3460; color: #00d4ff; }
        .date-wrap { display: none; }
        .date-wrap.is-visible { display: block; }
        input[type="date"] { padding: 0.5rem 1rem; border: 1px solid #0f3460; border-radius: 6px; background: #16213e; color: #e0e0e0; font-size: 1rem; }
        button { padding: 0.5rem 1.5rem; border: none; border-radius: 6px; background: #0f3460; color: #00d4ff; font-size: 1rem; cursor: pointer; transition: background 0.2s; }
        button:hover { background: #1a4a8a; }
        button:disabled { opacity: 0.5; cursor: not-allowed; }
        .stats { margin: 0.5rem 0; color: #aaa; }
        .loading { display: none; color: #00d4ff; margin: 1rem 0; }
        .error { color: #ff4444; margin: 1rem 0; display: none; }

        .main-layout { max-width: 1100px; margin: 0 auto; padding: 0 1rem 2rem; }
        .cloud-area { width: 100%; max-width: var(--cloud-panel-width); margin: 0 auto; }

        .panel-border { border: 2px solid #0f3460; border-radius: 8px; background: transparent; }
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
        .svg-hint {
            display: none;
            margin-top: 0.6rem;
            color: #9fb6d6;
            font-size: 0.86rem;
            text-align: center;
        }
        .svg-hint.is-visible { display: block; }

        .modal-overlay {
            position: fixed;
            inset: 0;
            display: none;
            align-items: center;
            justify-content: center;
            background: rgba(6, 10, 22, 0.78);
            z-index: 1000;
            padding: 1rem;
        }
        .modal-overlay.top-layer {
            z-index: 1100;
        }
        .modal-overlay.is-open { display: flex; }
        .modal-content {
            width: min(1160px, 100%);
            max-height: 88vh;
            overflow: hidden;
            border: 2px solid #0f3460;
            border-radius: 12px;
            background: #111a34;
            box-shadow: 0 20px 50px rgba(0, 0, 0, 0.45);
            display: flex;
            flex-direction: column;
        }
        .post-info-modal-content {
            width: min(1420px, 98vw);
        }
        .modal-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 1px solid rgba(15, 52, 96, 0.9);
            padding: 0.8rem 1rem;
            gap: 0.8rem;
        }
        .modal-header h3 { color: #00d4ff; font-size: 0.95rem; word-break: break-all; }
        .modal-close {
            padding: 0.35rem 0.55rem;
            border: 1px solid #0f3460;
            border-radius: 6px;
            background: transparent;
            color: #9fb6d6;
            cursor: pointer;
            font-size: 1rem;
        }
        .modal-close:hover { color: #e6f4ff; border-color: #00d4ff; }
        .modal-body {
            padding: 0.9rem;
            max-height: calc(88vh - 70px);
            overflow: hidden;
            flex: 1;
            min-height: 0;
        }
        .modal-body.post-info-layout {
            display: grid;
            grid-template-columns: 3fr 1fr;
            gap: 0.9rem;
            align-items: stretch;
        }
        .post-info-main-panel {
            display: flex;
            flex-direction: column;
            overflow: hidden;
        }
        .modal-panel {
            border: 2px solid #0f3460;
            border-radius: 8px;
            padding: 0.75rem;
            overflow-y: auto;
            max-height: 100%;
            min-height: 0;
        }
        .modal-panel h4 {
            color: #00d4ff;
            font-size: 0.86rem;
            margin-bottom: 0.55rem;
            word-break: break-all;
        }
        .post-info-meta {
            color: #9fb6d6;
            font-size: 0.82rem;
            margin-bottom: 0.7rem;
            display: flex;
            gap: 0.9rem;
            flex-wrap: wrap;
        }
        .post-info-thumb {
            width: 100%;
            flex: 1;
            min-height: 0;
            border: 2px solid #0f3460;
            border-radius: 8px;
            overflow: hidden;
            background: rgba(8, 18, 40, 0.3);
            display: flex;
            align-items: center;
            justify-content: center;
        }
        .post-info-thumb img {
            width: 100%;
            height: 100%;
            object-fit: contain;
            display: block;
        }
        .panel-empty { color: #93a2c4; font-size: 0.82rem; line-height: 1.45; }
        .post-list { display: grid; gap: 0.6rem; grid-template-columns: repeat(auto-fill, minmax(120px, 1fr)); }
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

        @media (max-width: 840px) {
            #svgView { height: auto; }
            #svgView svg { height: auto; }
            .post-list { grid-template-columns: repeat(auto-fill, minmax(110px, 1fr)); }
            .modal-body.post-info-layout { grid-template-columns: 1fr; }
        }
    </style>
</head>
<body>
    <header>
        <h1>ESixBot - E621 Tag Word Cloud</h1>
    </header>
    <div class="top-controls">
        <div class="controls">
            <div class="mode-switch" role="group" aria-label="Word cloud mode">
                <button type="button" class="mode-btn active" id="modePopularBtn" onclick="setMode('popular')">Popular</button>
                <button type="button" class="mode-btn" id="modeDateBtn" onclick="setMode('date')">By Date</button>
            </div>
            <div class="date-wrap" id="dateWrap">
                <input type="date" id="dateInput" />
            </div>
            <button id="generateBtn" onclick="generate()">Generate Word Cloud</button>
        </div>
        <div class="loading" id="loading">Generating word cloud... This may take a moment.</div>
        <div class="error" id="error"></div>
        <div class="stats" id="stats" style="display:none;"></div>
    </div>
    <div class="main-layout" id="mainLayout" style="display:none;">
        <div class="cloud-area">
            <div id="svgView" class="panel-border"></div>
            <div class="svg-hint" id="svgHint">Click a tag for more details.</div>
        </div>
    </div>

    <div class="modal-overlay" id="detailsModal" aria-hidden="true">
        <div class="modal-content" role="dialog" aria-modal="true" aria-labelledby="modalTitle">
            <div class="modal-header">
                <h3 id="modalTitle"></h3>
                <button type="button" class="modal-close" id="modalCloseBtn" aria-label="Close">X</button>
            </div>
            <div class="modal-body">
                <section class="modal-panel" id="modalPostsPanel">
                    <h4 id="modalPostsTitle">Posts</h4>
                    <div class="post-list" id="postList"></div>
                </section>
            </div>
        </div>
    </div>

    <div class="modal-overlay top-layer" id="postInfoModal" aria-hidden="true">
        <div class="modal-content post-info-modal-content" role="dialog" aria-modal="true" aria-labelledby="postInfoTitle">
            <div class="modal-header">
                <h3 id="postInfoTitle"></h3>
                <button type="button" class="modal-close" id="postInfoCloseBtn" aria-label="Close">X</button>
            </div>
            <div class="modal-body post-info-layout">
                <section class="modal-panel post-info-main-panel">
                    <div class="post-info-meta" id="postInfoMeta"></div>
                    <div class="post-info-thumb" id="postInfoThumb"></div>
                </section>
                <section class="modal-panel">
                    <h4>Post tags</h4>
                    <div class="tag-list" id="postInfoTagList"></div>
                </section>
            </div>
        </div>
    </div>
    <script>
        let allPosts = [];
        let selectedTag = null;
        let selectedPostId = null;
        let selectedTagPosts = [];
        let selectedMode = 'popular';

        const yesterday = new Date();
        yesterday.setDate(yesterday.getDate() - 1);
        document.getElementById('dateInput').value = yesterday.toISOString().split('T')[0];
        document.getElementById('postList').addEventListener('click', onPostListClick);
        document.getElementById('modalCloseBtn').addEventListener('click', closeModal);
        document.getElementById('postInfoCloseBtn').addEventListener('click', closePostInfoModal);
        document.getElementById('detailsModal').addEventListener('click', (e) => {
            if (e.target.id === 'detailsModal') closeModal();
        });
        document.getElementById('postInfoModal').addEventListener('click', (e) => {
            if (e.target.id === 'postInfoModal') closePostInfoModal();
        });
        document.addEventListener('keydown', (e) => {
            if (e.key !== 'Escape') return;

            const postInfoModal = document.getElementById('postInfoModal');
            if (postInfoModal.classList.contains('is-open')) {
                closePostInfoModal();
                return;
            }

            closeModal();
        });

        function setMode(mode) {
            selectedMode = mode;
            document.getElementById('modePopularBtn').classList.toggle('active', mode === 'popular');
            document.getElementById('modeDateBtn').classList.toggle('active', mode === 'date');
            document.getElementById('dateWrap').classList.toggle('is-visible', mode === 'date');
        }

        async function generate() {
            const date = document.getElementById('dateInput').value;
            if (selectedMode === 'date' && !date) return;

            const btn = document.getElementById('generateBtn');
            const loading = document.getElementById('loading');
            const error = document.getElementById('error');

            btn.disabled = true;
            loading.style.display = 'block';
            error.style.display = 'none';
            document.getElementById('mainLayout').style.display = 'none';
            document.getElementById('stats').style.display = 'none';
            document.getElementById('svgHint').classList.remove('is-visible');
            closeModal();
            closePostInfoModal();

            try {
                const payload = selectedMode === 'date'
                    ? { mode: 'date', date }
                    : { mode: 'popular' };

                const res = await fetch('/api/wordcloud/generate', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify(payload)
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
                    `${data.mode === 'date' ? `Date: ${data.targetDate}` : 'Mode: Popular'} | Posts analyzed: ${data.postsAnalyzed} | Unique tags: ${data.totalTags}`;
                document.getElementById('stats').style.display = 'block';

                document.getElementById('svgView').innerHTML = data.svgContent;
                attachSvgClickHandler();

                document.getElementById('mainLayout').style.display = 'block';
                document.getElementById('svgHint').classList.add('is-visible');
            } catch (e) {
                error.textContent = 'Error: ' + e.message;
                error.style.display = 'block';
            } finally {
                btn.disabled = false;
                loading.style.display = 'none';
            }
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
                selectedTagPosts = matching;
                selectedPostId = null;
            }

            selectedTag = tag;
            highlightSelectedTag(textEl);

            document.getElementById('modalTitle').innerHTML =
                `Posts with tag: <span class="selected-tag-label">${escapeHtml(tag)}</span>`;
            document.getElementById('modalPostsTitle').textContent = 'Posts';

            const listEl = document.getElementById('postList');
            if (selectedTagPosts.length === 0) {
                listEl.innerHTML = '<div class="panel-empty">No posts found for this tag in the in-memory pool.</div>';
            } else {
                listEl.innerHTML = selectedTagPosts.map((p) =>
                    `<button type="button" class="post-card${p.id === selectedPostId ? ' selected' : ''}" data-post-id="${p.id}">` +
                        `<div class="post-thumb">${renderPostThumbnail(p)}</div>` +
                        `<div class="post-card-meta"><span>Post #${p.id}</span><span>${p.tags.length} tags</span></div>` +
                    `</button>`
                ).join('');
            }

            closePostInfoModal();
            openModal();
        }

        function onPostListClick(e) {
            const postCard = e.target.closest('.post-card[data-post-id]');
            if (!postCard) return;

            showPostInfo(Number(postCard.dataset.postId));
        }

        function showPostInfo(postId) {
            const post = allPosts.find(p => p.id === postId);
            if (!post) return;

            selectedPostId = postId;

            document.querySelectorAll('.post-card').forEach(c => c.classList.remove('selected'));
            document.querySelector(`.post-card[data-post-id="${postId}"]`)?.classList.add('selected');

            document.getElementById('postInfoTitle').textContent = `Post #${postId}`;
            document.getElementById('postInfoMeta').innerHTML =
                `<span>${post.tags.length} tags</span><span>From tag: ${escapeHtml(selectedTag || '')}</span>`;
            document.getElementById('postInfoThumb').innerHTML = renderPostOriginal(post);
            document.getElementById('postInfoTagList').innerHTML =
                renderTagGroups(post.tagGroups || []);

            openPostInfoModal();
        }

        function renderPostThumbnail(post) {
            if (post.imageUrl) {
                return `<img src="${escapeAttribute(post.imageUrl)}" alt="Post ${post.id}" loading="lazy" referrerpolicy="no-referrer" />`;
            }

            return `<div class="post-thumb-fallback"><strong>Preview unavailable</strong>Post #${post.id}<small>This usually means the app is not authenticated with e621. Configure E621 username and API key via user secrets for local development to load restricted previews.</small></div>`;
        }

        function renderPostOriginal(post) {
            const imageUrl = post.originalImageUrl || post.imageUrl;
            if (imageUrl) {
                return `<img src="${escapeAttribute(imageUrl)}" alt="Post ${post.id} original" loading="eager" referrerpolicy="no-referrer" />`;
            }

            return `<div class="post-thumb-fallback"><strong>Original image unavailable</strong>Post #${post.id}<small>This post may be inaccessible without authenticated e621 credentials, or the original file URL may not be available.</small></div>`;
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

        function openModal() {
            const modal = document.getElementById('detailsModal');
            modal.classList.add('is-open');
            modal.setAttribute('aria-hidden', 'false');
        }

        function closeModal() {
            const modal = document.getElementById('detailsModal');
            if (!modal.classList.contains('is-open')) return;

            modal.classList.remove('is-open');
            modal.setAttribute('aria-hidden', 'true');
            selectedPostId = null;
            closePostInfoModal();
            clearSelectedTagHighlight();
        }

        function openPostInfoModal() {
            const modal = document.getElementById('postInfoModal');
            modal.classList.add('is-open');
            modal.setAttribute('aria-hidden', 'false');
        }

        function closePostInfoModal() {
            const modal = document.getElementById('postInfoModal');
            if (!modal.classList.contains('is-open')) return;

            modal.classList.remove('is-open');
            modal.setAttribute('aria-hidden', 'true');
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

record WordCloudRequest(string? Date = null, string Mode = "popular");

record WordCloudResponse
{
    public string ImageBase64 { get; init; } = "";
    public string SvgContent { get; init; } = "";
    public int TotalTags { get; init; }
    public int PostsAnalyzed { get; init; }
    public string TargetDate { get; init; } = "";
    public string Mode { get; init; } = "popular";
    public List<PostDto> Posts { get; init; } = [];
}

record PostDto
{
    public int Id { get; init; }
    public string ImageUrl { get; init; } = "";
    public string OriginalImageUrl { get; init; } = "";
    public List<string> Tags { get; init; } = [];
    public List<PostTagGroupDto> TagGroups { get; init; } = [];
}

record PostTagGroupDto
{
    public string CategoryKey { get; init; } = "";
    public string CategoryLabel { get; init; } = "";
    public List<string> Tags { get; init; } = [];
}
