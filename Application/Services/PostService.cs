using BlogApi.Application.DTOs;
using BlogApi.Domain.Entities;
using BlogApi.Domain.Interfaces;
using BlogApi.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BlogApi.Application.Services;

public class PostService : IPostService
{
    private readonly BlogDbContext _context;
    private readonly ILogger<PostService> _logger;

    public PostService(BlogDbContext context, ILogger<PostService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PostDto?> GetPostByIdAsync(int id, int? currentUserId = null)
    {
        try
        {
            var post = await _context.Posts
                .Include(p => p.Author)
                .Include(p => p.PostTags)
                    .ThenInclude(pt => pt.Tag)
                .Include(p => p.Likes)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (post == null)
                return null;

            return await MapToPostDtoAsync(post, currentUserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting post by ID: {PostId}", id);
            return null;
        }
    }

    public async Task<PostDto?> GetPostBySlugAsync(string slug, int? currentUserId = null)
    {
        try
        {
            var post = await _context.Posts
                .Include(p => p.Author)
                .Include(p => p.PostTags)
                    .ThenInclude(pt => pt.Tag)
                .Include(p => p.Likes)
                .FirstOrDefaultAsync(p => p.Slug == slug);

            if (post == null)
                return null;

            return await MapToPostDtoAsync(post, currentUserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting post by slug: {Slug}", slug);
            return null;
        }
    }

    public async Task<FeedDto> GetPostsAsync(PaginationRequest pagination, int? currentUserId = null)
    {
        try
        {
            var query = _context.Posts
                .Include(p => p.Author)
                .Include(p => p.PostTags)
                    .ThenInclude(pt => pt.Tag)
                .Include(p => p.Likes)
                .Where(p => p.Status == PostStatus.Published)
                .OrderByDescending(p => p.PublishedAt ?? p.CreatedAt);

            var totalCount = await query.CountAsync();
            
            var posts = await query
                .Skip(pagination.Skip)
                .Take(pagination.Take)
                .ToListAsync();

            var postDtos = new List<PostSummaryDto>();
            foreach (var post in posts)
            {
                var postDto = await MapToPostSummaryDtoAsync(post, currentUserId);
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
            _logger.LogError(ex, "Error getting posts");
            return new FeedDto();
        }
    }

    public async Task<FeedDto> GetPostsByAuthorAsync(int authorId, PaginationRequest pagination, int? currentUserId = null)
    {
        try
        {
            var query = _context.Posts
                .Include(p => p.Author)
                .Include(p => p.PostTags)
                    .ThenInclude(pt => pt.Tag)
                .Include(p => p.Likes)
                .Where(p => p.AuthorId == authorId);

            // If not the author themselves, only show published posts
            if (currentUserId != authorId)
            {
                query = query.Where(p => p.Status == PostStatus.Published);
            }

            query = query.OrderByDescending(p => p.PublishedAt ?? p.CreatedAt);

            var totalCount = await query.CountAsync();
            
            var posts = await query
                .Skip(pagination.Skip)
                .Take(pagination.Take)
                .ToListAsync();

            var postDtos = new List<PostSummaryDto>();
            foreach (var post in posts)
            {
                var postDto = await MapToPostSummaryDtoAsync(post, currentUserId);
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
            _logger.LogError(ex, "Error getting posts by author: {AuthorId}", authorId);
            return new FeedDto();
        }
    }

    public async Task<FeedDto> GetPostsByTagAsync(int tagId, PaginationRequest pagination, int? currentUserId = null)
    {
        try
        {
            var query = _context.Posts
                .Include(p => p.Author)
                .Include(p => p.PostTags)
                    .ThenInclude(pt => pt.Tag)
                .Include(p => p.Likes)
                .Where(p => p.PostTags.Any(pt => pt.TagId == tagId) && 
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
                var postDto = await MapToPostSummaryDtoAsync(post, currentUserId);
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
            _logger.LogError(ex, "Error getting posts by tag: {TagId}", tagId);
            return new FeedDto();
        }
    }

    public async Task<PostDto?> CreatePostAsync(CreatePostRequest request, int authorId)
    {
        try
        {
            var post = new Post
            {
                Title = request.Title,
                Summary = request.Summary,
                Content = request.Content,
                Slug = await GenerateUniqueSlugAsync(request.Slug ?? request.Title),
                FeaturedImageUrl = request.FeaturedImageUrl,
                AuthorId = authorId,
                Status = PostStatus.Draft,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            // Add tags if provided
            if (request.TagIds?.Length > 0)
            {
                await AddTagsToPostAsync(post.Id, request.TagIds);
            }

            return await GetPostByIdAsync(post.Id, authorId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating post for author: {AuthorId}", authorId);
            return null;
        }
    }

    public async Task<PostDto?> UpdatePostAsync(int id, UpdatePostRequest request, int authorId)
    {
        try
        {
            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == authorId);

            if (post == null)
                return null;

            post.Title = request.Title;
            post.Summary = request.Summary;
            post.Content = request.Content;
            post.FeaturedImageUrl = request.FeaturedImageUrl;
            post.UpdatedAt = DateTime.UtcNow;

            // Update slug if provided and different
            if (!string.IsNullOrWhiteSpace(request.Slug) && request.Slug != post.Slug)
            {
                post.Slug = await GenerateUniqueSlugAsync(request.Slug, id);
            }

            // Update tags
            if (request.TagIds != null)
            {
                await UpdatePostTagsAsync(id, request.TagIds);
            }

            await _context.SaveChangesAsync();

            return await GetPostByIdAsync(id, authorId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating post: {PostId}", id);
            return null;
        }
    }

    public async Task<bool> DeletePostAsync(int id, int authorId)
    {
        try
        {
            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == authorId);

            if (post == null)
                return false;

            _context.Posts.Remove(post);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Post deleted: {PostId} by author: {AuthorId}", id, authorId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting post: {PostId}", id);
            return false;
        }
    }

    public async Task<PostDto?> PublishPostAsync(int id, int authorId, DateTime? publishAt = null)
    {
        try
        {
            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == authorId);

            if (post == null)
                return null;

            post.Status = PostStatus.Published;
            post.PublishedAt = publishAt ?? DateTime.UtcNow;
            post.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Post published: {PostId} by author: {AuthorId}", id, authorId);
            return await GetPostByIdAsync(id, authorId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing post: {PostId}", id);
            return null;
        }
    }

    public async Task<PostDto?> UnpublishPostAsync(int id, int authorId)
    {
        try
        {
            var post = await _context.Posts
                .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == authorId);

            if (post == null)
                return null;

            post.Status = PostStatus.Draft;
            post.PublishedAt = null;
            post.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Post unpublished: {PostId} by author: {AuthorId}", id, authorId);
            return await GetPostByIdAsync(id, authorId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error unpublishing post: {PostId}", id);
            return null;
        }
    }

    public async Task<bool> IncrementViewCountAsync(int id)
    {
        try
        {
            var post = await _context.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if (post == null)
                return false;

            post.ViewCount++;
            await _context.SaveChangesAsync();

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error incrementing view count for post: {PostId}", id);
            return false;
        }
    }

    #region Private Helper Methods

    private async Task<PostDto> MapToPostDtoAsync(Post post, int? currentUserId)
    {
        var isLiked = currentUserId.HasValue && 
                     post.Likes.Any(l => l.UserId == currentUserId.Value);

        return new PostDto
        {
            Id = post.Id,
            Title = post.Title,
            Summary = post.Summary,
            Content = post.Content,
            Slug = post.Slug,
            FeaturedImageUrl = post.FeaturedImageUrl,
            Status = post.Status.ToString(),
            CreatedAt = post.CreatedAt,
            UpdatedAt = post.UpdatedAt,
            PublishedAt = post.PublishedAt,
            ViewCount = post.ViewCount,
            LikeCount = post.LikeCount,
            Author = MapToUserSummaryDto(post.Author),
            Tags = post.PostTags.Select(pt => MapToTagDto(pt.Tag)).ToList(),
            IsLiked = isLiked
        };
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
            Tags = post.PostTags.Select(pt => MapToTagDto(pt.Tag)).ToList(),
            IsLiked = isLiked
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

    private static TagDto MapToTagDto(Tag tag)
    {
        return new TagDto
        {
            Id = tag.Id,
            Name = tag.Name,
            Description = tag.Description
        };
    }

    private async Task<string> GenerateUniqueSlugAsync(string baseSlug, int? excludePostId = null)
    {
        var slug = GenerateSlug(baseSlug);
        var originalSlug = slug;
        var counter = 1;

        while (await SlugExistsAsync(slug, excludePostId))
        {
            slug = $"{originalSlug}-{counter}";
            counter++;
        }

        return slug;
    }

    private static string GenerateSlug(string input)
    {
        return input.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace(".", "")
            .Replace(",", "")
            .Replace("!", "")
            .Replace("?", "")
            .Replace(":", "")
            .Replace(";", "");
    }

    private async Task<bool> SlugExistsAsync(string slug, int? excludePostId = null)
    {
        var query = _context.Posts.Where(p => p.Slug == slug);
        
        if (excludePostId.HasValue)
        {
            query = query.Where(p => p.Id != excludePostId.Value);
        }

        return await query.AnyAsync();
    }

    private async Task AddTagsToPostAsync(int postId, int[] tagIds)
    {
        var postTags = tagIds.Select(tagId => new PostTag
        {
            PostId = postId,
            TagId = tagId
        }).ToList();

        _context.PostTags.AddRange(postTags);
        await _context.SaveChangesAsync();
    }

    private async Task UpdatePostTagsAsync(int postId, int[] tagIds)
    {
        // Remove existing tags
        var existingTags = await _context.PostTags
            .Where(pt => pt.PostId == postId)
            .ToListAsync();

        _context.PostTags.RemoveRange(existingTags);

        // Add new tags
        if (tagIds.Length > 0)
        {
            await AddTagsToPostAsync(postId, tagIds);
        }
    }

    #endregion
}
