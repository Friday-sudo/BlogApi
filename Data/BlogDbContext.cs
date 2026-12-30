using BlogApi.Models;
using Microsoft.EntityFrameworkCore;
using CentralAnalytics.SDK.Extensions;

namespace BlogApi.Data;

public sealed class BlogDbContext : DbContext
{
    public BlogDbContext(DbContextOptions<BlogDbContext> options) : base(options)
    {
    }

    public DbSet<CategoryEntity> Categories => Set<CategoryEntity>();
    public DbSet<BlogPostEntity> Posts => Set<BlogPostEntity>();
    public DbSet<CommentEntity> Comments => Set<CommentEntity>();
    public DbSet<UserEntity> Users => Set<UserEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<UserEntity>(e =>
        {
            e.ToTable("Users", "dbo");
            e.HasKey(x => x.Id);
            e.Property(x => x.Username).HasMaxLength(100).IsRequired();
            e.Property(x => x.NormalizedUsername).HasMaxLength(100).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            e.Property(x => x.Role).HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.NormalizedUsername).IsUnique();
        });

        modelBuilder.Entity<CategoryEntity>(e =>
        {
            e.ToTable("Categories", "dbo");
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(150).IsRequired();
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => x.Slug).IsUnique();
        });

        modelBuilder.Entity<BlogPostEntity>(e =>
        {
            e.ToTable("BlogPosts", "dbo");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(250).IsRequired();
            e.Property(x => x.Slug).HasMaxLength(300).IsRequired();
            e.Property(x => x.Summary).HasMaxLength(1000);
            e.Property(x => x.Content).IsRequired();
            e.Property(x => x.AuthorName).HasMaxLength(150).IsRequired();
            e.Property(x => x.TagsCsv).HasMaxLength(500);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
            e.HasIndex(x => x.Slug).IsUnique();
            e.HasIndex(x => new { x.Status, x.CreatedAt });

            e.HasOne(x => x.Category)
                .WithMany(c => c.Posts)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<CommentEntity>(e =>
        {
            e.ToTable("Comments", "dbo");
            e.HasKey(x => x.Id);
            e.Property(x => x.AuthorName).HasMaxLength(150).IsRequired();
            e.Property(x => x.AuthorEmail).HasMaxLength(256);
            e.Property(x => x.Content).HasMaxLength(4000).IsRequired();
            e.HasIndex(x => new { x.PostId, x.CreatedAt });

            e.HasOne(x => x.Post)
                .WithMany(p => p.Comments)
                .HasForeignKey(x => x.PostId)
                .OnDelete(DeleteBehavior.Cascade);
        });

         modelBuilder.ApplyCentralAnalyticsModel("analytics");
    }
}
