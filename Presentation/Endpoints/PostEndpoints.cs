using BlogApi.Application.DTOs;
using BlogApi.Application.Extensions;
using BlogApi.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BlogApi.Presentation.Endpoints;

public static class PostEndpoints
{
    public static void MapPostEndpoints(this IEndpointRouteBuilder routes)
    {
        var postGroup = routes.MapGroup("/api/posts")
            .WithTags("Posts");

        #region Public Endpoints

        // GET /api/posts - Get all published posts (paginated)
        postGroup.MapGet("/", async (
            ClaimsPrincipal user,
            IPostService postService,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10) =>
        {
            var pagination = new PaginationRequest { Page = page, PageSize = pageSize };
            var currentUserId = user.GetCurrentUserId();
            
            var feed = await postService.GetPostsAsync(pagination, currentUserId);
            
            return Results.Ok(new { 
                message = "Posts retrieved successfully", 
                data = feed 
            });
        })
        .WithSummary("Get all published posts")
        .WithDescription("Gets paginated list of all published posts")
        .Produces<FeedDto>(200);

        // GET /api/posts/{id} - Get post by ID
        postGroup.MapGet("/{id:int}", async (
            int id,
            ClaimsPrincipal user,
            IPostService postService) =>
        {
            var currentUserId = user.GetCurrentUserId();
            var post = await postService.GetPostByIdAsync(id, currentUserId);
            
            if (post == null)
                return Results.NotFound(new { message = "Post not found" });
            
            // Increment view count for published posts
            if (post.Status == "Published")
            {
                await postService.IncrementViewCountAsync(id);
            }
            
            return Results.Ok(new { 
                message = "Post retrieved successfully", 
                data = post 
            });
        })
        .WithSummary("Get post by ID")
        .WithDescription("Gets a single post by its ID")
        .Produces<PostDto>(200)
        .Produces(404);

        // GET /api/posts/slug/{slug} - Get post by slug
        postGroup.MapGet("/slug/{slug}", async (
            string slug,
            ClaimsPrincipal user,
            IPostService postService) =>
        {
            var currentUserId = user.GetCurrentUserId();
            var post = await postService.GetPostBySlugAsync(slug, currentUserId);
            
            if (post == null)
                return Results.NotFound(new { message = "Post not found" });
            
            // Increment view count for published posts
            if (post.Status == "Published")
            {
                await postService.IncrementViewCountAsync(post.Id);
            }
            
            return Results.Ok(new { 
                message = "Post retrieved successfully", 
                data = post 
            });
        })
        .WithSummary("Get post by slug")
        .WithDescription("Gets a single post by its slug")
        .Produces<PostDto>(200)
        .Produces(404);

        // GET /api/posts/author/{authorId} - Get posts by author
        postGroup.MapGet("/author/{authorId:int}", async (
            int authorId,
            ClaimsPrincipal user,
            IPostService postService,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10) =>
        {
            var pagination = new PaginationRequest { Page = page, PageSize = pageSize };
            var currentUserId = user.GetCurrentUserId();
            
            var feed = await postService.GetPostsByAuthorAsync(authorId, pagination, currentUserId);
            
            return Results.Ok(new { 
                message = "Author posts retrieved successfully", 
                data = feed 
            });
        })
        .WithSummary("Get posts by author")
        .WithDescription("Gets paginated list of posts by a specific author")
        .Produces<FeedDto>(200);

        // GET /api/posts/tag/{tagId} - Get posts by tag
        postGroup.MapGet("/tag/{tagId:int}", async (
            int tagId,
            ClaimsPrincipal user,
            IPostService postService,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10) =>
        {
            var pagination = new PaginationRequest { Page = page, PageSize = pageSize };
            var currentUserId = user.GetCurrentUserId();
            
            var feed = await postService.GetPostsByTagAsync(tagId, pagination, currentUserId);
            
            return Results.Ok(new { 
                message = "Tag posts retrieved successfully", 
                data = feed 
            });
        })
        .WithSummary("Get posts by tag")
        .WithDescription("Gets paginated list of posts with a specific tag")
        .Produces<FeedDto>(200);

        #endregion

        #region Protected Endpoints (Require Authentication)

        // POST /api/posts - Create new post (Authors only)
        postGroup.MapPost("/", async (
            [FromBody] CreatePostRequest request,
            ClaimsPrincipal user,
            IPostService postService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();
            
            var userRole = user.GetCurrentUserRole();
            if (userRole != "Author" && userRole != "Admin")
                return Results.Forbid();

            if (!IsValidCreateRequest(request))
                return Results.BadRequest(new { message = "Invalid post data" });

            var post = await postService.CreatePostAsync(request, userId.Value);
            
            if (post == null)
                return Results.BadRequest(new { message = "Failed to create post" });
            
            return Results.Created($"/api/posts/{post.Id}", new { 
                message = "Post created successfully", 
                data = post 
            });
        })
        .RequireAuthorization()
        .WithSummary("Create new post")
        .WithDescription("Creates a new blog post (Authors and Admins only)")
        .Produces<PostDto>(201)
        .Produces(400)
        .Produces(401)
        .Produces(403);

        // PUT /api/posts/{id} - Update post (Author only)
        postGroup.MapPut("/{id:int}", async (
            int id,
            [FromBody] UpdatePostRequest request,
            ClaimsPrincipal user,
            IPostService postService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            if (!IsValidUpdateRequest(request))
                return Results.BadRequest(new { message = "Invalid post data" });

            var post = await postService.UpdatePostAsync(id, request, userId.Value);
            
            if (post == null)
                return Results.NotFound(new { message = "Post not found or you don't have permission to update it" });
            
            return Results.Ok(new { 
                message = "Post updated successfully", 
                data = post 
            });
        })
        .RequireAuthorization()
        .WithSummary("Update post")
        .WithDescription("Updates an existing post (only by the author)")
        .Produces<PostDto>(200)
        .Produces(400)
        .Produces(401)
        .Produces(404);

        // DELETE /api/posts/{id} - Delete post (Author only)
        postGroup.MapDelete("/{id:int}", async (
            int id,
            ClaimsPrincipal user,
            IPostService postService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var success = await postService.DeletePostAsync(id, userId.Value);
            
            if (!success)
                return Results.NotFound(new { message = "Post not found or you don't have permission to delete it" });
            
            return Results.Ok(new { message = "Post deleted successfully" });
        })
        .RequireAuthorization()
        .WithSummary("Delete post")
        .WithDescription("Deletes a post (only by the author)")
        .Produces(200)
        .Produces(401)
        .Produces(404);

        // POST /api/posts/{id}/publish - Publish post (Author only)
        postGroup.MapPost("/{id:int}/publish", async (
            int id,
            [FromBody] PublishPostRequest? request,
            ClaimsPrincipal user,
            IPostService postService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var post = await postService.PublishPostAsync(id, userId.Value, request?.PublishAt);
            
            if (post == null)
                return Results.NotFound(new { message = "Post not found or you don't have permission to publish it" });
            
            return Results.Ok(new { 
                message = "Post published successfully", 
                data = post 
            });
        })
        .RequireAuthorization()
        .WithSummary("Publish post")
        .WithDescription("Publishes a draft post (only by the author)")
        .Produces<PostDto>(200)
        .Produces(401)
        .Produces(404);

        // POST /api/posts/{id}/unpublish - Unpublish post (Author only)
        postGroup.MapPost("/{id:int}/unpublish", async (
            int id,
            ClaimsPrincipal user,
            IPostService postService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var post = await postService.UnpublishPostAsync(id, userId.Value);
            
            if (post == null)
                return Results.NotFound(new { message = "Post not found or you don't have permission to unpublish it" });
            
            return Results.Ok(new { 
                message = "Post unpublished successfully", 
                data = post 
            });
        })
        .RequireAuthorization()
        .WithSummary("Unpublish post")
        .WithDescription("Unpublishes a published post (only by the author)")
        .Produces<PostDto>(200)
        .Produces(401)
        .Produces(404);

        #endregion
    }

    private static bool IsValidCreateRequest(CreatePostRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.Title) &&
               !string.IsNullOrWhiteSpace(request.Content);
    }

    private static bool IsValidUpdateRequest(UpdatePostRequest request)
    {
        return !string.IsNullOrWhiteSpace(request.Title) &&
               !string.IsNullOrWhiteSpace(request.Content);
    }
}
