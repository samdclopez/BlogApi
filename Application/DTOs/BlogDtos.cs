namespace BlogApi.Application.DTOs;

// Subscription DTOs
public class SubscriptionDto
{
    public int Id { get; set; }
    public int SubscriberId { get; set; }
    public int AuthorId { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    
    public UserSummaryDto Subscriber { get; set; } = null!;
    public UserSummaryDto Author { get; set; } = null!;
}

public class SubscribeRequest
{
    public int AuthorId { get; set; }
}

// Like DTOs
public class LikeDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int PostId { get; set; }
    public DateTime CreatedAt { get; set; }
    
    public UserSummaryDto User { get; set; } = null!;
}

public class LikeRequest
{
    public int PostId { get; set; }
}

// Feed DTOs
public class FeedDto
{
    public List<PostSummaryDto> Posts { get; set; } = new();
    public int TotalCount { get; set; }
    public int CurrentPage { get; set; }
    public int PageSize { get; set; }
    public bool HasNextPage { get; set; }
    public bool HasPreviousPage { get; set; }
}

// User Management DTOs
public class UpdateUserRequest
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }
}

public class UserProfileDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Bio { get; set; }
    public string? ProfileImageUrl { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsActive { get; set; }
    
    // Statistics
    public int PostsCount { get; set; }
    public int SubscribersCount { get; set; }
    public int SubscriptionsCount { get; set; }
    public bool IsSubscribed { get; set; } // If current user is subscribed to this user
}

// Pagination helper
public class PaginationRequest
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    
    public int Skip => (Page - 1) * PageSize;
    public int Take => PageSize;
}
