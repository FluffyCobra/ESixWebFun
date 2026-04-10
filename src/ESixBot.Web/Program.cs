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
        TargetDate = result.TargetDate.ToString("yyyy-MM-dd")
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
        .container { max-width: 1200px; margin: 2rem auto; padding: 0 1rem; }
        .controls { display: flex; gap: 1rem; align-items: center; justify-content: center; margin-bottom: 2rem; flex-wrap: wrap; }
        input[type="date"] { padding: 0.5rem 1rem; border: 1px solid #0f3460; border-radius: 6px; background: #16213e; color: #e0e0e0; font-size: 1rem; }
        button { padding: 0.5rem 1.5rem; border: none; border-radius: 6px; background: #0f3460; color: #00d4ff; font-size: 1rem; cursor: pointer; transition: background 0.2s; }
        button:hover { background: #1a4a8a; }
        button:disabled { opacity: 0.5; cursor: not-allowed; }
        .result { text-align: center; }
        .stats { margin: 1rem 0; color: #aaa; }
        .cloud-container { background: #fff; border-radius: 8px; overflow: hidden; display: inline-block; margin-top: 1rem; }
        .cloud-container img { max-width: 100%; height: auto; }
        #svgView { background: #fff; border-radius: 8px; overflow: hidden; display: inline-block; margin-top: 1rem; }
        #svgView svg { display: block; max-width: 100%; height: auto; }
        .loading { display: none; color: #00d4ff; margin: 1rem 0; }
        .error { color: #ff4444; margin: 1rem 0; display: none; }
        .tabs { display: flex; gap: 0.5rem; justify-content: center; margin: 1rem 0; }
        .tab { padding: 0.3rem 1rem; border: 1px solid #0f3460; border-radius: 4px; cursor: pointer; background: transparent; color: #aaa; }
        .tab.active { background: #0f3460; color: #00d4ff; }
    </style>
</head>
<body>
    <header>
        <h1>ESixBot - E621 Tag Word Cloud</h1>
    </header>
    <div class="container">
        <div class="controls">
            <input type="date" id="dateInput" />
            <button id="generateBtn" onclick="generate()">Generate Word Cloud</button>
        </div>
        <div class="loading" id="loading">Generating word cloud... This may take a moment.</div>
        <div class="error" id="error"></div>
        <div class="result" id="result" style="display:none;">
            <div class="stats" id="stats"></div>
            <div class="tabs">
                <div class="tab active" onclick="showTab('png')">PNG</div>
                <div class="tab" onclick="showTab('svg')">HTML/SVG</div>
            </div>
            <div class="cloud-container" id="pngView"></div>
            <div id="svgView" style="display:none;"></div>
        </div>
    </div>
    <script>
        // Default to yesterday
        const yesterday = new Date();
        yesterday.setDate(yesterday.getDate() - 1);
        document.getElementById('dateInput').value = yesterday.toISOString().split('T')[0];

        async function generate() {
            const date = document.getElementById('dateInput').value;
            if (!date) return;

            const btn = document.getElementById('generateBtn');
            const loading = document.getElementById('loading');
            const error = document.getElementById('error');
            const result = document.getElementById('result');

            btn.disabled = true;
            loading.style.display = 'block';
            error.style.display = 'none';
            result.style.display = 'none';

            try {
                const res = await fetch('/api/wordcloud/generate', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ date: date })
                });

                if (!res.ok) {
                    const text = await res.text();
                    throw new Error(text || 'Request failed');
                }

                const data = await res.json();
                document.getElementById('stats').textContent =
                    `Date: ${data.targetDate} | Posts analyzed: ${data.postsAnalyzed} | Unique tags: ${data.totalTags}`;

                document.getElementById('pngView').innerHTML =
                    `<img src="data:image/png;base64,${data.imageBase64}" alt="Word Cloud" />`;

                document.getElementById('svgView').innerHTML = data.svgContent;
                result.style.display = 'block';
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
            } else {
                document.getElementById('pngView').style.display = 'none';
                document.getElementById('svgView').style.display = 'inline-block';
                document.querySelectorAll('.tab')[1].classList.add('active');
            }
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
}
