namespace BlogApi.Extensions;

public static class ApiInfoEndpoints
{
    public static readonly string[] Endpoints =
    [
        "GET    /health",
        "POST   /api/auth/login",
        "GET    /api/auth/me (auth)",
        "GET    /api/posts?search=&categoryId=&tag=&status=&sort=newest|popular|liked|oldest&page=1&pageSize=10",
        "GET    /api/posts/{id}",
        "GET    /api/posts/slug/{slug}",
        "POST   /api/posts (auth)",
        "PUT    /api/posts/{id} (auth)",
        "PATCH  /api/posts/{id} (auth)",
        "DELETE /api/posts/{id} (auth)",
        "POST   /api/posts/{id}/publish (auth)",
        "POST   /api/posts/{id}/like",
        "DELETE /api/posts/{id}/like",
        "POST   /api/posts/{id}/share",
        "POST   /api/posts/{id}/save",
        "GET    /api/posts/{id}/stats",
        "GET    /api/posts/{postId}/comments",
        "POST   /api/posts/{postId}/comments (auth)",
        "PUT    /api/posts/{postId}/comments/{commentId} (auth)",
        "DELETE /api/posts/{postId}/comments/{commentId} (auth)",
        "POST   /api/posts/{postId}/comments/{commentId}/like",
        "GET    /api/categories",
        "GET    /api/categories/{id}",
        "POST   /api/categories (auth)",
        "PUT    /api/categories/{id} (auth)",
        "DELETE /api/categories/{id} (auth)",
        "GET    /api/tags",
        "GET    /api/tags/{tag}/posts"
    ];

    public static IEndpointRouteBuilder MapApiInfo(this IEndpointRouteBuilder app)
    {
        app.MapGet("/", () => Results.Ok(new
        {
            service = "BlogApi",
            storage = "EF Core SQL Server",
            version = "1.0.0",
            endpoints = Endpoints
        }));

        return app;
    }
}
