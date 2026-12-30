using BlogApi.Data;
using BlogApi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/tags")]
public sealed class TagsController : ControllerBase
{
    private readonly BlogDbContext _db;

    public TagsController(BlogDbContext db) => _db = db;

    // GET /api/tags
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TagSummaryDto>>> GetAll(CancellationToken ct)
    {
        var tagLists = await _db.Posts.AsNoTracking()
            .Where(p => p.TagsCsv != "")
            .Select(p => p.TagsCsv)
            .ToListAsync(ct);

        var tags = tagLists
            .SelectMany(BlogMapping.ParseTags)
            .GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
            .Select(g => new TagSummaryDto(g.Key.ToLowerInvariant(), g.Count()))
            .OrderByDescending(x => x.PostCount)
            .ThenBy(x => x.Tag)
            .ToList();

        return Ok(tags);
    }

    // GET /api/tags/{tag}/posts
    [HttpGet("{tag}/posts")]
    public async Task<ActionResult<IEnumerable<BlogPostDto>>> GetPostsByTag(string tag, CancellationToken ct)
    {
        var normalized = tag.Trim().ToLowerInvariant();
        var posts = await _db.Posts.AsNoTracking()
            .Where(p => p.TagsCsv.Contains(normalized))
            .OrderByDescending(p => p.CreatedAtUtc)
            .ToListAsync(ct);

        var exact = posts
            .Where(p => BlogMapping.ParseTags(p.TagsCsv).Any(t => string.Equals(t, normalized, StringComparison.OrdinalIgnoreCase)))
            .Select(p => p.ToDto())
            .ToList();

        return Ok(exact);
    }
}
