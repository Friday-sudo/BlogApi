using BlogApi.Data;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/posts")]
public sealed class PostsController : ControllerBase
{
    private readonly BlogDbContext _db;

    public PostsController(BlogDbContext db) => _db = db;

    // GET /api/posts?search=&categoryId=&tag=&status=&sort=newest|popular|liked|oldest&page=1&pageSize=10
    [HttpGet]
    public async Task<ActionResult<PagedResponse<BlogPostDto>>> GetAll(
        [FromQuery] string? search = null,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] string? tag = null,
        [FromQuery] PostStatus? status = null,
        [FromQuery] string sort = "newest",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Posts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title.Contains(search) || p.Summary.Contains(search) || p.Content.Contains(search));

        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(tag))
            query = query.Where(p => p.TagsCsv.Contains(tag.Trim().ToLower()));

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        query = sort.ToLowerInvariant() switch
        {
            "popular" => query.OrderByDescending(p => p.ViewsCount).ThenByDescending(p => p.LikesCount),
            "liked" => query.OrderByDescending(p => p.LikesCount),
            "oldest" => query.OrderBy(p => p.CreatedAtUtc),
            _ => query.OrderByDescending(p => p.CreatedAtUtc)
        };

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

        return Ok(new PagedResponse<BlogPostDto>(items.Select(p => p.ToDto()).ToList(), total, page, pageSize));
    }

    // GET /api/posts/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BlogPostDto>> GetById(Guid id, CancellationToken ct)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null)
            return NotFound(new { error = $"Post '{id}' not found." });

        post.ViewsCount++;
        await _db.SaveChangesAsync(ct);

        return Ok(post.ToDto());
    }

    // GET /api/posts/slug/{slug}
    [HttpGet("slug/{slug}")]
    public async Task<ActionResult<BlogPostDto>> GetBySlug(string slug, CancellationToken ct)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Slug == slug, ct);
        if (post is null)
            return NotFound(new { error = $"Post with slug '{slug}' not found." });

        post.ViewsCount++;
        await _db.SaveChangesAsync(ct);

        return Ok(post.ToDto());
    }

    // POST /api/posts
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<BlogPostDto>> Create([FromBody] CreatePostRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "Title and Content are required." });

        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
            return BadRequest(new { error = $"Category '{request.CategoryId}' does not exist." });

        var now = DateTimeOffset.UtcNow;
        var id = Guid.NewGuid();
        var baseSlug = BlogMapping.ToSlug(request.Title);
        var slugExists = await _db.Posts.AnyAsync(p => p.Slug == baseSlug, ct);
        var slug = slugExists ? $"{baseSlug}-{id.ToString("N")[..6]}" : baseSlug;

        var post = new BlogPostEntity
        {
            Id = id,
            Title = request.Title.Trim(),
            Slug = slug,
            Summary = request.Summary?.Trim() ?? string.Empty,
            Content = request.Content.Trim(),
            AuthorName = string.IsNullOrWhiteSpace(request.AuthorName) ? "Anonymous" : request.AuthorName.Trim(),
            CategoryId = request.CategoryId,
            TagsCsv = BlogMapping.ToTagsCsv(request.Tags),
            Status = request.PublishImmediately ? PostStatus.Published : PostStatus.Draft,
            CreatedAtUtc = now,
            PublishedAtUtc = request.PublishImmediately ? now : null
        };

        _db.Posts.Add(post);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = post.Id }, post.ToDto());
    }

    // PUT /api/posts/{id}
    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BlogPostDto>> Replace(Guid id, [FromBody] UpdatePostRequest request, CancellationToken ct)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null)
            return NotFound(new { error = $"Post '{id}' not found." });

        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
            return BadRequest(new { error = $"Category '{request.CategoryId}' does not exist." });

        var now = DateTimeOffset.UtcNow;
        post.Title = request.Title.Trim();
        post.Summary = request.Summary?.Trim() ?? string.Empty;
        post.Content = request.Content.Trim();
        post.CategoryId = request.CategoryId;
        post.TagsCsv = BlogMapping.ToTagsCsv(request.Tags);
        if (request.Status.HasValue)
        {
            post.Status = request.Status.Value;
            if (post.Status == PostStatus.Published)
                post.PublishedAtUtc ??= now;
        }
        post.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);
        return Ok(post.ToDto());
    }

    // PATCH /api/posts/{id}
    [Authorize]
    [HttpPatch("{id:guid}")]
    public async Task<ActionResult<BlogPostDto>> Patch(Guid id, [FromBody] PatchPostRequest request, CancellationToken ct)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null)
            return NotFound(new { error = $"Post '{id}' not found." });

        if (request.CategoryId.HasValue && !await _db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
            return BadRequest(new { error = $"Category '{request.CategoryId}' does not exist." });

        var now = DateTimeOffset.UtcNow;
        if (request.Title is not null) post.Title = request.Title.Trim();
        if (request.Summary is not null) post.Summary = request.Summary.Trim();
        if (request.Content is not null) post.Content = request.Content.Trim();
        if (request.CategoryId.HasValue) post.CategoryId = request.CategoryId;
        if (request.Tags is not null) post.TagsCsv = BlogMapping.ToTagsCsv(request.Tags);
        if (request.Status.HasValue)
        {
            post.Status = request.Status.Value;
            if (post.Status == PostStatus.Published)
                post.PublishedAtUtc ??= now;
        }
        post.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);
        return Ok(post.ToDto());
    }

    // DELETE /api/posts/{id}
    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null)
            return NotFound(new { error = $"Post '{id}' not found." });

        _db.Posts.Remove(post);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // POST /api/posts/{id}/publish
    [Authorize]
    [HttpPost("{id:guid}/publish")]
    public async Task<ActionResult<BlogPostDto>> Publish(Guid id, CancellationToken ct)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null)
            return NotFound(new { error = $"Post '{id}' not found." });

        var now = DateTimeOffset.UtcNow;
        post.Status = PostStatus.Published;
        post.PublishedAtUtc ??= now;
        post.UpdatedAtUtc = now;

        await _db.SaveChangesAsync(ct);
        return Ok(post.ToDto());
    }

    // POST /api/posts/{id}/like
    [HttpPost("{id:guid}/like")]
    public Task<ActionResult<PostStatsDto>> Like(Guid id, CancellationToken ct)
        => UpdateCounterAsync(id, p => p.LikesCount++, ct);

    // DELETE /api/posts/{id}/like
    [HttpDelete("{id:guid}/like")]
    public Task<ActionResult<PostStatsDto>> Unlike(Guid id, CancellationToken ct)
        => UpdateCounterAsync(id, p => p.LikesCount = Math.Max(0, p.LikesCount - 1), ct);

    // POST /api/posts/{id}/share
    [HttpPost("{id:guid}/share")]
    public Task<ActionResult<PostStatsDto>> Share(Guid id, CancellationToken ct)
        => UpdateCounterAsync(id, p => p.SharesCount++, ct);

    // POST /api/posts/{id}/save
    [HttpPost("{id:guid}/save")]
    public Task<ActionResult<PostStatsDto>> Save(Guid id, CancellationToken ct)
        => UpdateCounterAsync(id, p => p.SavesCount++, ct);

    // GET /api/posts/{id}/stats
    [HttpGet("{id:guid}/stats")]
    public async Task<ActionResult<PostStatsDto>> GetStats(Guid id, CancellationToken ct)
    {
        var post = await _db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null)
            return NotFound(new { error = $"Post '{id}' not found." });

        return Ok(await BuildStatsAsync(post, ct));
    }

    private async Task<ActionResult<PostStatsDto>> UpdateCounterAsync(Guid id, Action<BlogPostEntity> mutate, CancellationToken ct)
    {
        var post = await _db.Posts.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (post is null)
            return NotFound(new { error = $"Post '{id}' not found." });

        mutate(post);
        await _db.SaveChangesAsync(ct);
        return Ok(await BuildStatsAsync(post, ct));
    }

    private async Task<PostStatsDto> BuildStatsAsync(BlogPostEntity post, CancellationToken ct)
    {
        var comments = await _db.Comments.CountAsync(c => c.PostId == post.Id, ct);
        var engagement = post.LikesCount + comments + post.SharesCount + post.SavesCount;
        var rate = post.ViewsCount > 0
            ? Math.Round((double)engagement / post.ViewsCount * 100d, 2)
            : 0d;

        return new PostStatsDto(
            post.Id,
            post.Title,
            post.ViewsCount,
            post.LikesCount,
            comments,
            post.SharesCount,
            post.SavesCount,
            engagement,
            rate);
    }
}
