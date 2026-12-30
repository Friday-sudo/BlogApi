using BlogApi.Data;
using BlogApi.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Controllers;

[ApiController]
[Route("api/posts/{postId:guid}/comments")]
public sealed class CommentsController : ControllerBase
{
    private readonly BlogDbContext _db;

    public CommentsController(BlogDbContext db) => _db = db;

    // GET /api/posts/{postId}/comments
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CommentDto>>> GetByPost(Guid postId, CancellationToken ct)
    {
        if (!await _db.Posts.AnyAsync(p => p.Id == postId, ct))
            return NotFound(new { error = $"Post '{postId}' not found." });

        var comments = await _db.Comments.AsNoTracking()
            .Where(c => c.PostId == postId)
            .OrderByDescending(c => c.CreatedAtUtc)
            .ToListAsync(ct);

        return Ok(comments.Select(c => c.ToDto()));
    }

    // POST /api/posts/{postId}/comments
    [Authorize]
    [HttpPost]
    public async Task<ActionResult<CommentDto>> Create(Guid postId, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        if (!await _db.Posts.AnyAsync(p => p.Id == postId, ct))
            return NotFound(new { error = $"Post '{postId}' not found." });

        if (string.IsNullOrWhiteSpace(request.AuthorName) || string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "AuthorName and Content are required." });

        var comment = new CommentEntity
        {
            Id = Guid.NewGuid(),
            PostId = postId,
            AuthorName = request.AuthorName.Trim(),
            AuthorEmail = request.AuthorEmail?.Trim(),
            Content = request.Content.Trim(),
            LikesCount = 0,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        _db.Comments.Add(comment);
        await _db.SaveChangesAsync(ct);

        return Created($"/api/posts/{postId}/comments/{comment.Id}", comment.ToDto());
    }

    // PUT /api/posts/{postId}/comments/{commentId}
    [Authorize]
    [HttpPut("{commentId:guid}")]
    public async Task<ActionResult<CommentDto>> Update(Guid postId, Guid commentId, [FromBody] UpdateCommentRequest request, CancellationToken ct)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId, ct);
        if (comment is null)
            return NotFound(new { error = $"Comment '{commentId}' not found on post '{postId}'." });

        if (string.IsNullOrWhiteSpace(request.Content))
            return BadRequest(new { error = "Content is required." });

        comment.Content = request.Content.Trim();
        comment.UpdatedAtUtc = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync(ct);
        return Ok(comment.ToDto());
    }

    // DELETE /api/posts/{postId}/comments/{commentId}
    [Authorize]
    [HttpDelete("{commentId:guid}")]
    public async Task<IActionResult> Delete(Guid postId, Guid commentId, CancellationToken ct)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId, ct);
        if (comment is null)
            return NotFound(new { error = $"Comment '{commentId}' not found on post '{postId}'." });

        _db.Comments.Remove(comment);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    // POST /api/posts/{postId}/comments/{commentId}/like
    [HttpPost("{commentId:guid}/like")]
    public async Task<ActionResult<CommentDto>> Like(Guid postId, Guid commentId, CancellationToken ct)
    {
        var comment = await _db.Comments.FirstOrDefaultAsync(c => c.Id == commentId && c.PostId == postId, ct);
        if (comment is null)
            return NotFound(new { error = $"Comment '{commentId}' not found on post '{postId}'." });

        comment.LikesCount++;
        await _db.SaveChangesAsync(ct);
        return Ok(comment.ToDto());
    }
}
