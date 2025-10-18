using System.ComponentModel.DataAnnotations;

namespace BlogApi.Application.DTOs;

public class CreatePostRequest
{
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
    
    public int[]? TagIds { get; set; }
}

public class UpdatePostRequest
{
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
    
    public int[]? TagIds { get; set; }
}

public class PostDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string Content { get; set; } = string.Empty;
    public string? Slug { get; set; }
    public string? FeaturedImageUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    
    // Author info
    public UserSummaryDto Author { get; set; } = null!;
    
    // Tags
    public List<TagDto> Tags { get; set; } = new();
    
    // User interaction info (if authenticated)
    public bool IsLiked { get; set; }
}

public class PostSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? Slug { get; set; }
    public string? FeaturedImageUrl { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    
    public UserSummaryDto Author { get; set; } = null!;
    public List<TagDto> Tags { get; set; } = new();
    public bool IsLiked { get; set; }
}

public class UserSummaryDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? ProfileImageUrl { get; set; }
}

public class TagDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class PublishPostRequest
{
    public DateTime? PublishAt { get; set; } // Si es null, se publica inmediatamente
}
