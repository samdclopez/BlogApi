using BlogApi.Application.DTOs;
using BlogApi.Application.Extensions;
using BlogApi.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BlogApi.Presentation.Endpoints;

public static class BlogInteractionEndpoints
{
    public static void MapBlogInteractionEndpoints(this IEndpointRouteBuilder routes)
    {
        MapLikeEndpoints(routes);
        MapSubscriptionEndpoints(routes);
        MapFeedEndpoints(routes);
    }

    private static void MapLikeEndpoints(IEndpointRouteBuilder routes)
    {
        var likeGroup = routes.MapGroup("/api/likes")
            .WithTags("Likes")
            .RequireAuthorization();

        // POST /api/likes - Like a post
        likeGroup.MapPost("/", async (
            [FromBody] LikeRequest request,
            ClaimsPrincipal user,
            ILikeService likeService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var like = await likeService.LikePostAsync(userId.Value, request.PostId);
            
            if (like == null)
                return Results.BadRequest(new { message = "Unable to like post. Post may not exist or not be published." });
            
            return Results.Ok(new { 
                message = "Post liked successfully", 
                data = like 
            });
        })
        .WithSummary("Like a post")
        .WithDescription("Likes a published post")
        .Produces<LikeDto>(200)
        .Produces(400)
        .Produces(401);

        // DELETE /api/likes/{postId} - Unlike a post
        likeGroup.MapDelete("/{postId:int}", async (
            int postId,
            ClaimsPrincipal user,
            ILikeService likeService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var success = await likeService.UnlikePostAsync(userId.Value, postId);
            
            if (!success)
                return Results.NotFound(new { message = "Like not found" });
            
            return Results.Ok(new { message = "Post unliked successfully" });
        })
        .WithSummary("Unlike a post")
        .WithDescription("Removes like from a post")
        .Produces(200)
        .Produces(401)
        .Produces(404);

        // GET /api/likes/post/{postId} - Get likes for a post
        likeGroup.MapGet("/post/{postId:int}", async (
            int postId,
            ILikeService likeService) =>
        {
            var likes = await likeService.GetPostLikesAsync(postId);
            
            return Results.Ok(new { 
                message = "Post likes retrieved successfully", 
                data = likes,
                count = likes.Count
            });
        })
        .WithSummary("Get post likes")
        .WithDescription("Gets all likes for a specific post")
        .Produces<List<LikeDto>>(200)
        .Produces(401);
    }

    private static void MapSubscriptionEndpoints(IEndpointRouteBuilder routes)
    {
        var subscriptionGroup = routes.MapGroup("/api/subscriptions")
            .WithTags("Subscriptions")
            .RequireAuthorization();

        // POST /api/subscriptions - Subscribe to an author
        subscriptionGroup.MapPost("/", async (
            [FromBody] SubscribeRequest request,
            ClaimsPrincipal user,
            ISubscriptionService subscriptionService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var subscription = await subscriptionService.SubscribeAsync(userId.Value, request.AuthorId);
            
            if (subscription == null)
                return Results.BadRequest(new { message = "Unable to subscribe. Author may not exist, not have author role, or you can't subscribe to yourself." });
            
            return Results.Ok(new { 
                message = "Subscribed successfully", 
                data = subscription 
            });
        })
        .WithSummary("Subscribe to author")
        .WithDescription("Subscribes to an author's posts")
        .Produces<SubscriptionDto>(200)
        .Produces(400)
        .Produces(401);

        // DELETE /api/subscriptions/{authorId} - Unsubscribe from author
        subscriptionGroup.MapDelete("/{authorId:int}", async (
            int authorId,
            ClaimsPrincipal user,
            ISubscriptionService subscriptionService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var success = await subscriptionService.UnsubscribeAsync(userId.Value, authorId);
            
            if (!success)
                return Results.NotFound(new { message = "Subscription not found" });
            
            return Results.Ok(new { message = "Unsubscribed successfully" });
        })
        .WithSummary("Unsubscribe from author")
        .WithDescription("Unsubscribes from an author")
        .Produces(200)
        .Produces(401)
        .Produces(404);

        // GET /api/subscriptions/my-subscriptions - Get user's subscriptions
        subscriptionGroup.MapGet("/my-subscriptions", async (
            ClaimsPrincipal user,
            ISubscriptionService subscriptionService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var subscriptions = await subscriptionService.GetSubscriptionsAsync(userId.Value);
            
            return Results.Ok(new { 
                message = "Subscriptions retrieved successfully", 
                data = subscriptions,
                count = subscriptions.Count
            });
        })
        .WithSummary("Get my subscriptions")
        .WithDescription("Gets list of authors the current user is subscribed to")
        .Produces<List<UserSummaryDto>>(200)
        .Produces(401);

        // GET /api/subscriptions/my-subscribers - Get user's subscribers
        subscriptionGroup.MapGet("/my-subscribers", async (
            ClaimsPrincipal user,
            ISubscriptionService subscriptionService) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var subscribers = await subscriptionService.GetSubscribersAsync(userId.Value);
            
            return Results.Ok(new { 
                message = "Subscribers retrieved successfully", 
                data = subscribers,
                count = subscribers.Count
            });
        })
        .WithSummary("Get my subscribers")
        .WithDescription("Gets list of users subscribed to the current user")
        .Produces<List<UserSummaryDto>>(200)
        .Produces(401);
    }

    private static void MapFeedEndpoints(IEndpointRouteBuilder routes)
    {
        var feedGroup = routes.MapGroup("/api/feed")
            .WithTags("Feed")
            .RequireAuthorization();

        // GET /api/feed - Get personalized feed (subscribed authors)
        feedGroup.MapGet("/", async (
            ClaimsPrincipal user,
            ISubscriptionService subscriptionService,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10) =>
        {
            var userId = user.GetCurrentUserId();
            if (!userId.HasValue)
                return Results.Unauthorized();

            var pagination = new PaginationRequest { Page = page, PageSize = pageSize };
            var feed = await subscriptionService.GetSubscribedPostsAsync(userId.Value, pagination);
            
            return Results.Ok(new { 
                message = "Personalized feed retrieved successfully", 
                data = feed 
            });
        })
        .WithSummary("Get personalized feed")
        .WithDescription("Gets posts from subscribed authors (personalized feed)")
        .Produces<FeedDto>(200)
        .Produces(401);
    }
}
