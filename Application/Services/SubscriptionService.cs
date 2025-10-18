using BlogApi.Application.DTOs;
using BlogApi.Domain.Entities;
using BlogApi.Domain.Interfaces;
using BlogApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Application.Services;

public class SubscriptionService : ISubscriptionService
{
    private readonly BlogDbContext _context;
    private readonly ILogger<SubscriptionService> _logger;

    public SubscriptionService(BlogDbContext context, ILogger<SubscriptionService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<SubscriptionDto?> SubscribeAsync(int subscriberId, int authorId)
    {
        try
        {
            // Can't subscribe to yourself
            if (subscriberId == authorId)
                return null;

            // Check if author exists and has Author role
            var author = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == authorId && u.IsActive && 
                                         (u.Role == UserRole.Author || u.Role == UserRole.Admin));

            if (author == null)
                return null;

            // Check if already subscribed
            var existingSubscription = await _context.Subscriptions
                .Include(s => s.Subscriber)
                .Include(s => s.Author)
                .FirstOrDefaultAsync(s => s.SubscriberId == subscriberId && s.AuthorId == authorId);

            if (existingSubscription != null)
            {
                if (!existingSubscription.IsActive)
                {
                    existingSubscription.IsActive = true;
                    await _context.SaveChangesAsync();
                }
                return MapToSubscriptionDto(existingSubscription);
            }

            // Create new subscription
            var subscription = new Subscription
            {
                SubscriberId = subscriberId,
                AuthorId = authorId,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            _context.Subscriptions.Add(subscription);
            await _context.SaveChangesAsync();

            // Load navigation properties
            subscription = await _context.Subscriptions
                .Include(s => s.Subscriber)
                .Include(s => s.Author)
                .FirstAsync(s => s.Id == subscription.Id);

            _logger.LogInformation("User {SubscriberId} subscribed to author {AuthorId}", subscriberId, authorId);
            return MapToSubscriptionDto(subscription);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error subscribing user {SubscriberId} to author {AuthorId}", subscriberId, authorId);
            return null;
        }
    }

    public async Task<bool> UnsubscribeAsync(int subscriberId, int authorId)
    {
        try
        {
            var subscription = await _context.Subscriptions
                .FirstOrDefaultAsync(s => s.SubscriberId == subscriberId && s.AuthorId == authorId && s.IsActive);

            if (subscription == null)
                return false;

            subscription.IsActive = false;
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {SubscriberId} unsubscribed from author {AuthorId}", subscriberId, authorId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unsubscribing user {SubscriberId} from author {AuthorId}", subscriberId, authorId);
            return false;
        }
    }

    public async Task<FeedDto> GetSubscribedPostsAsync(int userId, PaginationRequest pagination)
    {
        try
        {
            var subscribedAuthorIds = await _context.Subscriptions
                .Where(s => s.SubscriberId == userId && s.IsActive)
                .Select(s => s.AuthorId)
                .ToListAsync();

            if (!subscribedAuthorIds.Any())
            {
                return new FeedDto
                {
                    Posts = new List<PostSummaryDto>(),
                    TotalCount = 0,
                    CurrentPage = pagination.Page,
                    PageSize = pagination.PageSize,
                    HasNextPage = false,
                    HasPreviousPage = false
                };
            }

            var query = _context.Posts
                .Include(p => p.Author)
                .Include(p => p.PostTags)
                    .ThenInclude(pt => pt.Tag)
                .Include(p => p.Likes)
                .Where(p => subscribedAuthorIds.Contains(p.AuthorId) && 
                           p.Status == PostStatus.Published)
                .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt);

            var totalCount = await query.CountAsync();
            
            var posts = await query
                .Skip(pagination.Skip)
                .Take(pagination.Take)
                .ToListAsync();

            var postDtos = new List<PostSummaryDto>();
            foreach (var post in posts)
            {
                var postDto = await MapToPostSummaryDtoAsync(post, userId);
                postDtos.Add(postDto);
            }

            return new FeedDto
            {
                Posts = postDtos,
                TotalCount = totalCount,
                CurrentPage = pagination.Page,
                PageSize = pagination.PageSize,
                HasNextPage = pagination.Skip + pagination.Take < totalCount,
                HasPreviousPage = pagination.Page > 1
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting subscribed posts for user {UserId}", userId);
            return new FeedDto();
        }
    }

    public async Task<List<UserSummaryDto>> GetSubscribersAsync(int authorId)
    {
        try
        {
            var subscribers = await _context.Subscriptions
                .Include(s => s.Subscriber)
                .Where(s => s.AuthorId == authorId && s.IsActive)
                .Select(s => s.Subscriber)
                .ToListAsync();

            return subscribers.Select(MapToUserSummaryDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting subscribers for author {AuthorId}", authorId);
            return new List<UserSummaryDto>();
        }
    }

    public async Task<List<UserSummaryDto>> GetSubscriptionsAsync(int subscriberId)
    {
        try
        {
            var authors = await _context.Subscriptions
                .Include(s => s.Author)
                .Where(s => s.SubscriberId == subscriberId && s.IsActive)
                .Select(s => s.Author)
                .ToListAsync();

            return authors.Select(MapToUserSummaryDto).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting subscriptions for user {SubscriberId}", subscriberId);
            return new List<UserSummaryDto>();
        }
    }

    public async Task<bool> IsSubscribedAsync(int subscriberId, int authorId)
    {
        try
        {
            return await _context.Subscriptions
                .AnyAsync(s => s.SubscriberId == subscriberId && s.AuthorId == authorId && s.IsActive);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking subscription status for user {SubscriberId} and author {AuthorId}", subscriberId, authorId);
            return false;
        }
    }

    private async Task<PostSummaryDto> MapToPostSummaryDtoAsync(Post post, int? currentUserId)
    {
        var isLiked = currentUserId.HasValue && 
                     post.Likes.Any(l => l.UserId == currentUserId.Value);

        return new PostSummaryDto
        {
            Id = post.Id,
            Title = post.Title,
            Summary = post.Summary,
            Slug = post.Slug,
            FeaturedImageUrl = post.FeaturedImageUrl,
            Status = post.Status.ToString(),
            CreatedAt = post.CreatedAt,
            PublishedAt = post.PublishedAt,
            ViewCount = post.ViewCount,
            LikeCount = post.LikeCount,
            Author = MapToUserSummaryDto(post.Author),
            Tags = post.PostTags.Select(pt => new TagDto
            {
                Id = pt.Tag.Id,
                Name = pt.Tag.Name,
                Description = pt.Tag.Description
            }).ToList(),
            IsLiked = isLiked
        };
    }

    private static SubscriptionDto MapToSubscriptionDto(Subscription subscription)
    {
        return new SubscriptionDto
        {
            Id = subscription.Id,
            SubscriberId = subscription.SubscriberId,
            AuthorId = subscription.AuthorId,
            CreatedAt = subscription.CreatedAt,
            IsActive = subscription.IsActive,
            Subscriber = MapToUserSummaryDto(subscription.Subscriber),
            Author = MapToUserSummaryDto(subscription.Author)
        };
    }

    private static UserSummaryDto MapToUserSummaryDto(User user)
    {
        return new UserSummaryDto
        {
            Id = user.Id,
            Username = user.Username,
            FirstName = user.FirstName,
            LastName = user.LastName,
            ProfileImageUrl = user.ProfileImageUrl
        };
    }
}
