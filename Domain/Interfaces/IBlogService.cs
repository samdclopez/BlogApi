using BlogApi.Application.DTOs;

namespace BlogApi.Domain.Interfaces;

public interface IPostService
{
    Task<PostDto?> GetPostByIdAsync(int id, int? currentUserId = null);
    Task<PostDto?> GetPostBySlugAsync(string slug, int? currentUserId = null);
    Task<FeedDto> GetPostsAsync(PaginationRequest pagination, int? currentUserId = null);
    Task<FeedDto> GetPostsByAuthorAsync(int authorId, PaginationRequest pagination, int? currentUserId = null);
    Task<FeedDto> GetPostsByTagAsync(int tagId, PaginationRequest pagination, int? currentUserId = null);
    Task<PostDto?> CreatePostAsync(CreatePostRequest request, int authorId);
    Task<PostDto?> UpdatePostAsync(int id, UpdatePostRequest request, int authorId);
    Task<bool> DeletePostAsync(int id, int authorId);
    Task<PostDto?> PublishPostAsync(int id, int authorId, DateTime? publishAt = null);
    Task<PostDto?> UnpublishPostAsync(int id, int authorId);
    Task<bool> IncrementViewCountAsync(int id);
}

public interface ISubscriptionService
{
    Task<SubscriptionDto?> SubscribeAsync(int subscriberId, int authorId);
    Task<bool> UnsubscribeAsync(int subscriberId, int authorId);
    Task<FeedDto> GetSubscribedPostsAsync(int userId, PaginationRequest pagination);
    Task<List<UserSummaryDto>> GetSubscribersAsync(int authorId);
    Task<List<UserSummaryDto>> GetSubscriptionsAsync(int subscriberId);
    Task<bool> IsSubscribedAsync(int subscriberId, int authorId);
}

public interface ILikeService
{
    Task<LikeDto?> LikePostAsync(int userId, int postId);
    Task<bool> UnlikePostAsync(int userId, int postId);
    Task<List<LikeDto>> GetPostLikesAsync(int postId);
    Task<bool> IsPostLikedByUserAsync(int userId, int postId);
    Task<int> GetPostLikeCountAsync(int postId);
}

public interface IUserService
{
    Task<UserProfileDto?> GetUserProfileAsync(int id, int? currentUserId = null);
    Task<UserProfileDto?> GetUserProfileByUsernameAsync(string username, int? currentUserId = null);
    Task<UserDto?> UpdateUserProfileAsync(int id, UpdateUserRequest request);
    Task<List<UserSummaryDto>> SearchUsersAsync(string searchTerm, int limit = 10);
}

public interface ITagService
{
    Task<List<TagDto>> GetAllTagsAsync();
    Task<TagDto?> GetTagByIdAsync(int id);
    Task<TagDto?> GetTagByNameAsync(string name);
    Task<TagDto?> CreateTagAsync(string name, string? description = null);
}
