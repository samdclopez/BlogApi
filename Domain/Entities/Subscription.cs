namespace BlogApi.Domain.Entities;

public class Subscription
{
    public int Id { get; set; }
    
    // Foreign Keys
    public int SubscriberId { get; set; } // User who is subscribing
    public int AuthorId { get; set; }     // User being subscribed to
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public User Subscriber { get; set; } = null!;
    public User Author { get; set; } = null!;
}
