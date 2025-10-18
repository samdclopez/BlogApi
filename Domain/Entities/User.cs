using System.ComponentModel.DataAnnotations;

namespace BlogApi.Domain.Entities;

public class User
{
    public int Id { get; set; }
    
    [Required]
    [StringLength(50)]
    public string Username { get; set; } = string.Empty;
    
    [Required]
    [EmailAddress]
    [StringLength(100)]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [StringLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    
    [StringLength(100)]
    public string? FirstName { get; set; }
    
    [StringLength(100)]
    public string? LastName { get; set; }
    
    [StringLength(500)]
    public string? Bio { get; set; }
    
    public string? ProfileImageUrl { get; set; }
    
    public UserRole Role { get; set; } = UserRole.Subscriber;
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<Post> Posts { get; set; } = new List<Post>();
    public ICollection<Like> Likes { get; set; } = new List<Like>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>(); // Users this user follows
    public ICollection<Subscription> Subscribers { get; set; } = new List<Subscription>(); // Users following this user
}

public enum UserRole
{
    Admin = 1,
    Author = 2,
    Subscriber = 3
}
