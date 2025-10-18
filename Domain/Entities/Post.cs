using System.ComponentModel.DataAnnotations;

namespace BlogApi.Domain.Entities;

public class Post
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(200)]
    public string Title { get; set; } = string.Empty;
    
    [StringLength(500)]
    public string? Summary { get; set; }
    
    [Required]
    public string Content { get; set; } = string.Empty;
    
    [StringLength(200)]
    public string? Slug { get; set; }
    
    public string? FeaturedImageUrl { get; set; }
    
    public PostStatus Status { get; set; } = PostStatus.Draft;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PublishedAt { get; set; }
    
    public int ViewCount { get; set; } = 0;
    public int LikeCount { get; set; } = 0;
    
    // Foreign Keys
    public int AuthorId { get; set; }
    
    // Navigation properties
    public User Author { get; set; } = null!;
    public ICollection<Like> Likes { get; set; } = new List<Like>();
    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}

public enum PostStatus
{
    Draft = 1,
    Published = 2,
    Archived = 3
}
