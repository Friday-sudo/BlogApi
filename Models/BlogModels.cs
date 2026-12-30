using System.Text.RegularExpressions;

namespace BlogApi.Models;

public enum PostStatus
{
    Draft,
    Published,
    Archived
}

public sealed class CategoryEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }

    public ICollection<BlogPostEntity> Posts { get; set; } = [];
}

public sealed class BlogPostEntity
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public Guid? CategoryId { get; set; }
    public CategoryEntity? Category { get; set; }
    public string TagsCsv { get; set; } = string.Empty;
    public PostStatus Status { get; set; } = PostStatus.Draft;
    public int ViewsCount { get; set; }
    public int LikesCount { get; set; }
    public int SharesCount { get; set; }
    public int SavesCount { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? PublishedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public ICollection<CommentEntity> Comments { get; set; } = [];
}

public sealed class CommentEntity
{
    public Guid Id { get; set; }
    public Guid PostId { get; set; }
    public BlogPostEntity? Post { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string? AuthorEmail { get; set; }
    public string Content { get; set; } = string.Empty;
    public int LikesCount { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? UpdatedAtUtc { get; set; }
}

// Response DTOs
public sealed record CategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    DateTimeOffset CreatedAtUtc);

public sealed record CommentDto(
    Guid Id,
    Guid PostId,
    string AuthorName,
    string? AuthorEmail,
    string Content,
    int LikesCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record BlogPostDto(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string Content,
    string AuthorName,
    Guid? CategoryId,
    IReadOnlyList<string> Tags,
    PostStatus Status,
    int ViewsCount,
    int LikesCount,
    int SharesCount,
    int SavesCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? PublishedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

// Request DTOs
public sealed record CreateCategoryRequest(string Name, string? Description = null);
public sealed record UpdateCategoryRequest(string Name, string? Description = null);

public sealed record CreatePostRequest(
    string Title,
    string Summary,
    string Content,
    string AuthorName,
    Guid? CategoryId = null,
    IReadOnlyList<string>? Tags = null,
    bool PublishImmediately = false);

public sealed record UpdatePostRequest(
    string Title,
    string Summary,
    string Content,
    Guid? CategoryId = null,
    IReadOnlyList<string>? Tags = null,
    PostStatus? Status = null);

public sealed record PatchPostRequest(
    string? Title = null,
    string? Summary = null,
    string? Content = null,
    Guid? CategoryId = null,
    IReadOnlyList<string>? Tags = null,
    PostStatus? Status = null);

public sealed record CreateCommentRequest(string AuthorName, string Content, string? AuthorEmail = null);
public sealed record UpdateCommentRequest(string Content);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize);

public sealed record PostStatsDto(
    Guid PostId,
    string Title,
    int Views,
    int Likes,
    int Comments,
    int Shares,
    int Saves,
    int TotalEngagement,
    double EngagementRatePercent);

public sealed record TagSummaryDto(string Tag, int PostCount);

public static partial class BlogMapping
{
    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlugRegex();

    public static string ToSlug(string text)
        => NonSlugRegex().Replace(text.Trim().ToLowerInvariant(), "-").Trim('-');

    public static string ToTagsCsv(IReadOnlyList<string>? tags)
    {
        if (tags is null || tags.Count == 0)
            return string.Empty;

        return string.Join(',', tags
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim().ToLowerInvariant())
            .Distinct());
    }

    public static IReadOnlyList<string> ParseTags(string? tagsCsv)
        => string.IsNullOrWhiteSpace(tagsCsv)
            ? []
            : tagsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public static BlogPostDto ToDto(this BlogPostEntity p) => new(
        p.Id, p.Title, p.Slug, p.Summary, p.Content, p.AuthorName,
        p.CategoryId, ParseTags(p.TagsCsv), p.Status,
        p.ViewsCount, p.LikesCount, p.SharesCount, p.SavesCount,
        p.CreatedAtUtc, p.PublishedAtUtc, p.UpdatedAtUtc);

    public static CommentDto ToDto(this CommentEntity c) => new(
        c.Id, c.PostId, c.AuthorName, c.AuthorEmail, c.Content,
        c.LikesCount, c.CreatedAtUtc, c.UpdatedAtUtc);

    public static CategoryDto ToDto(this CategoryEntity c) => new(
        c.Id, c.Name, c.Slug, c.Description, c.CreatedAtUtc);
}
