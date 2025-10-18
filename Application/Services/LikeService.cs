using BlogApi.Application.DTOs;
using BlogApi.Domain.Entities;
using BlogApi.Domain.Interfaces;
using BlogApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Application.Services;

public class LikeService : ILikeService
{
    private readonly BlogDbContext _context;
    private readonly ILogger<LikeService> _logger;

    public LikeService(BlogDbContext context, ILogger<LikeService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<LikeDto?> LikePostAsync(int userId, int postId)
    {
        try
        {
            // Check if post exists and is published
            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == postId && p.Status == PostStatus.Published);

            if (post == null)
                return null;

            // Check if already liked
            var existingLike = await _context.Likes
                .FirstOrDefaultAsync(l => l.UserId == userId && l.PostId == postId);

            if (existingLike != null)
                return MapToLikeDto(existingLike, await GetUserAsync(userId));

            // Create new like
            var like = new Like
            {
                UserId = userId,
                PostId = postId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Likes.Add(like);

            // Update post like count
            post.LikeCount++;

            await _context.SaveChangesAsync();

            var user = await GetUserAsync(userId);
            _logger.LogInformation("Post {PostId} liked by user {UserId}", postId, userId);

            return MapToLikeDto(like, user!);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error liking post {PostId} for user {UserId}", postId, userId);
            return null;
        }
    }

    public async Task<bool> UnlikePostAsync(int userId, int postId)
    {
        try
        {
            var like = await _context.Likes
                .FirstOrDefaultAsync(l => l.UserId == userId && l.PostId == postId);

            if (like == null)
                return false;

            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == postId);
            if (post != null && post.LikeCount > 0)
            {
                post.LikeCount--;
            }

            _context.Likes.Remove(like);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Post {PostId} unliked by user {UserId}", postId, userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unliking post {PostId} for user {UserId}", postId, userId);
            return false;
        }
    }

    public async Task<List<LikeDto>> GetPostLikesAsync(int postId)
    {
        try
        {
            var likes = await _context.Likes
                .Include(l => l.User)
                .Where(l => l.PostId == postId)
                .OrderByDescending(l => l.CreatedAt)
                .ToListAsync();

            return likes.Select(l => MapToLikeDto(l, l.User)).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting likes for post {PostId}", postId);
            return new List<LikeDto>();
        }
    }

    public async Task<bool> IsPostLikedByUserAsync(int userId, int postId)
    {
        try
        {
            return await _context.Likes
                .AnyAsync(l => l.UserId == userId && l.PostId == postId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if post {PostId} is liked by user {UserId}", postId, userId);
            return false;
        }
    }

    public async Task<int> GetPostLikeCountAsync(int postId)
    {
        try
        {
            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == postId);

            return post?.LikeCount ?? 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting like count for post {PostId}", postId);
            return 0;
        }
    }

    private async Task<User?> GetUserAsync(int userId)
    {
        return await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId);
    }

    private static LikeDto MapToLikeDto(Like like, User user)
    {
        return new LikeDto
        {
            Id = like.Id,
            UserId = like.UserId,
            PostId = like.PostId,
            CreatedAt = like.CreatedAt,
            User = new UserSummaryDto
            {
                Id = user.Id,
                Username = user.Username,
                FirstName = user.FirstName,
                LastName = user.LastName,
                ProfileImageUrl = user.ProfileImageUrl
            }
        };
    }
}
