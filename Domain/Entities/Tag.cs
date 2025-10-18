using System.ComponentModel.DataAnnotations;

namespace BlogApi.Domain.Entities;

public class Tag
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(50)]
    public string Name { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string? Description { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public ICollection<PostTag> PostTags { get; set; } = new List<PostTag>();
}

// Junction table for Many-to-Many relationship between Posts and Tags
public class PostTag
{
    public int Id { get; set; }
    
    // Foreign Keys
    public int PostId { get; set; }
    public int TagId { get; set; }
    
    // Navigation properties
    public Post Post { get; set; } = null!;
    public Tag Tag { get; set; } = null!;
}
