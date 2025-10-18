using BlogApi.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Infrastructure.Data;

public class BlogDbContext : DbContext
{
    public BlogDbContext(DbContextOptions<BlogDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Post> Posts { get; set; }
    public DbSet<Like> Likes { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<PostTag> PostTags { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // User configuration
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            
            entity.Property(e => e.Role)
                  .HasConversion<int>();
        });

        // Post configuration
        modelBuilder.Entity<Post>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Slug).IsUnique();
            
            entity.Property(e => e.Status)
                  .HasConversion<int>();

            entity.HasOne(e => e.Author)
                  .WithMany(e => e.Posts)
                  .HasForeignKey(e => e.AuthorId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Like configuration
        modelBuilder.Entity<Like>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            // Unique constraint: one user can like a post only once
            entity.HasIndex(e => new { e.UserId, e.PostId }).IsUnique();

            entity.HasOne(e => e.User)
                  .WithMany(e => e.Likes)
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Post)
                  .WithMany(e => e.Likes)
                  .HasForeignKey(e => e.PostId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Subscription configuration
        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            // Unique constraint: one user can subscribe to another user only once
            entity.HasIndex(e => new { e.SubscriberId, e.AuthorId }).IsUnique();
            
            // Prevent self-subscription using ToTable
            entity.ToTable(t => t.HasCheckConstraint("CK_Subscription_NoSelfSubscription", 
                                                   "\"SubscriberId\" <> \"AuthorId\""));

            entity.HasOne(e => e.Subscriber)
                  .WithMany(e => e.Subscriptions)
                  .HasForeignKey(e => e.SubscriberId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Author)
                  .WithMany(e => e.Subscribers)
                  .HasForeignKey(e => e.AuthorId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Tag configuration
        modelBuilder.Entity<Tag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Name).IsUnique();
        });

        // PostTag configuration (Many-to-Many)
        modelBuilder.Entity<PostTag>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            // Unique constraint: one post can have a tag only once
            entity.HasIndex(e => new { e.PostId, e.TagId }).IsUnique();

            entity.HasOne(e => e.Post)
                  .WithMany(e => e.PostTags)
                  .HasForeignKey(e => e.PostId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Tag)
                  .WithMany(e => e.PostTags)
                  .HasForeignKey(e => e.TagId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Seed initial data
        SeedData(modelBuilder);
    }

    private static void SeedData(ModelBuilder modelBuilder)
    {
        // Seed Admin user
        modelBuilder.Entity<User>().HasData(
            new User
            {
                Id = 1,
                Username = "admin",
                Email = "admin@blogapi.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("admin123"), // Password: admin123
                FirstName = "System",
                LastName = "Administrator",
                Role = UserRole.Admin,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsActive = true
            }
        );

        // Seed some tags
        modelBuilder.Entity<Tag>().HasData(
            new Tag { Id = 1, Name = "Technology", Description = "Posts about technology", CreatedAt = DateTime.UtcNow },
            new Tag { Id = 2, Name = "Programming", Description = "Programming related content", CreatedAt = DateTime.UtcNow },
            new Tag { Id = 3, Name = "Web Development", Description = "Web development topics", CreatedAt = DateTime.UtcNow },
            new Tag { Id = 4, Name = ".NET", Description = ".NET framework and related technologies", CreatedAt = DateTime.UtcNow }
        );
    }
}
