using BlogApi.Data;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly BlogDbContext _db;

    public CategoriesController(BlogDbContext db) => _db = db;

    // GET /api/categories
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetAll(CancellationToken ct)
    {
        var items = await _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(ct);
        return Ok(items.Select(c => c.ToDto()));
    }

    // GET /api/categories/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryDto>> GetById(Guid id, CancellationToken ct)
    {
        var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null)
            return NotFound(new { error = $"Category '{id}' not found." });

        return Ok(category.ToDto());
    }

    // POST /api/categories
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CreateCategoryRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "Name is required." });

        var slug = BlogMapping.ToSlug(request.Name);
        if (await _db.Categories.AnyAsync(c => c.Slug == slug, ct))
            return Conflict(new { error = $"Category '{request.Name}' already exists." });

        var category = new CategoryEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description?.Trim(),
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category.ToDto());
    }

    // PUT /api/categories/{id}
    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<CategoryDto>> Update(Guid id, [FromBody] UpdateCategoryRequest request, CancellationToken ct)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null)
            return NotFound(new { error = $"Category '{id}' not found." });

        if (string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { error = "Name is required." });

        category.Name = request.Name.Trim();
        category.Slug = BlogMapping.ToSlug(request.Name);
        category.Description = request.Description?.Trim();

        await _db.SaveChangesAsync(ct);
        return Ok(category.ToDto());
    }

    // DELETE /api/categories/{id}
    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (category is null)
            return NotFound(new { error = $"Category '{id}' not found." });

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }
}
