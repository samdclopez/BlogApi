# Extensión del Contexto para Objetos Avanzados de Base de Datos

## Introducción

Entity Framework Core proporciona excelente soporte para extender el contexto más allá de las operaciones CRUD básicas. Esta documentación explora cómo implementar procedimientos almacenados, vistas, funciones definidas por el usuario y otras características avanzadas de base de datos en tu proyecto BlogApi.

## Estado Actual del BlogDbContext

Tu contexto actual se enfoca en entidades básicas:

```csharp path=C:\Source\Warp\BlogApi\Infrastructure\Data\BlogDbContext.cs start=6
public class BlogDbContext : DbContext
{
    public BlogDbContext(DbContextOptions<BlogDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Post> Posts { get; set; }
    public DbSet<Like> Likes { get; set; }
    public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<PostTag> PostTags { get; set; }
    // ...
}
```

## 1. Procedimientos Almacenados (Stored Procedures)

### Definición de Procedimientos en la Base de Datos

```sql path=null start=null
-- Procedimiento para obtener estadísticas del blog
CREATE PROCEDURE GetBlogStatistics
    @AuthorId INT = NULL,
    @StartDate DATE = NULL,
    @EndDate DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        u.Id AS AuthorId,
        u.Username,
        COUNT(p.Id) AS TotalPosts,
        COUNT(CASE WHEN p.Status = 1 THEN 1 END) AS PublishedPosts,
        COUNT(CASE WHEN p.Status = 0 THEN 1 END) AS DraftPosts,
        SUM(p.ViewCount) AS TotalViews,
        COUNT(l.Id) AS TotalLikes,
        COUNT(s.Id) AS TotalSubscribers
    FROM Users u
    LEFT JOIN Posts p ON u.Id = p.AuthorId 
        AND (@StartDate IS NULL OR p.CreatedAt >= @StartDate)
        AND (@EndDate IS NULL OR p.CreatedAt <= @EndDate)
    LEFT JOIN Likes l ON p.Id = l.PostId
    LEFT JOIN Subscriptions s ON u.Id = s.AuthorId
    WHERE (@AuthorId IS NULL OR u.Id = @AuthorId)
    GROUP BY u.Id, u.Username
    ORDER BY TotalPosts DESC;
END

-- Procedimiento para limpieza de datos
CREATE PROCEDURE CleanupOldData
    @DaysOld INT = 365
AS
BEGIN
    SET NOCOUNT ON;
    
    BEGIN TRANSACTION;
    
    TRY
        -- Eliminar posts no publicados antiguos
        DELETE FROM Posts 
        WHERE Status = 0 -- Draft
        AND CreatedAt < DATEADD(DAY, -@DaysOld, GETDATE());
        
        -- Eliminar likes de posts eliminados
        DELETE l FROM Likes l
        LEFT JOIN Posts p ON l.PostId = p.Id
        WHERE p.Id IS NULL;
        
        -- Eliminar usuarios inactivos sin posts
        DELETE u FROM Users u
        LEFT JOIN Posts p ON u.Id = p.AuthorId
        WHERE u.IsActive = 0
        AND u.LastLoginDate < DATEADD(DAY, -@DaysOld, GETDATE())
        AND p.Id IS NULL;
        
        COMMIT TRANSACTION;
        
        SELECT 'Success' AS Result;
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END

-- Procedimiento para búsqueda full-text avanzada
CREATE PROCEDURE SearchPosts
    @SearchTerm NVARCHAR(255),
    @AuthorId INT = NULL,
    @TagIds NVARCHAR(255) = NULL, -- Comma-separated tag IDs
    @PageNumber INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @Offset INT = (@PageNumber - 1) * @PageSize;
    
    WITH SearchResults AS (
        SELECT DISTINCT
            p.Id,
            p.Title,
            p.Slug,
            p.Excerpt,
            p.CreatedAt,
            p.ViewCount,
            u.Username AS AuthorName,
            COUNT(l.Id) AS LikeCount,
            -- Relevance scoring
            (CASE 
                WHEN p.Title LIKE '%' + @SearchTerm + '%' THEN 10
                WHEN p.Excerpt LIKE '%' + @SearchTerm + '%' THEN 5
                WHEN p.Content LIKE '%' + @SearchTerm + '%' THEN 3
                ELSE 1
            END) AS Relevance
        FROM Posts p
        INNER JOIN Users u ON p.AuthorId = u.Id
        LEFT JOIN Likes l ON p.Id = l.PostId
        LEFT JOIN PostTags pt ON p.Id = pt.PostId
        WHERE p.Status = 1 -- Published
        AND (
            p.Title LIKE '%' + @SearchTerm + '%'
            OR p.Content LIKE '%' + @SearchTerm + '%'
            OR p.Excerpt LIKE '%' + @SearchTerm + '%'
        )
        AND (@AuthorId IS NULL OR p.AuthorId = @AuthorId)
        AND (@TagIds IS NULL OR pt.TagId IN (SELECT value FROM STRING_SPLIT(@TagIds, ',')))
        GROUP BY p.Id, p.Title, p.Slug, p.Excerpt, p.CreatedAt, p.ViewCount, u.Username
    )
    SELECT *
    FROM SearchResults
    ORDER BY Relevance DESC, CreatedAt DESC
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY;
    
    -- Return total count for pagination
    SELECT COUNT(*) AS TotalCount
    FROM SearchResults;
END
```

### Integración en Entity Framework Core

```csharp path=null start=null
// Extender el BlogDbContext para incluir procedimientos almacenados
public partial class BlogDbContext
{
    // Método para mapear resultados de procedimientos almacenados
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // Configurar entidad para resultados de estadísticas
        modelBuilder.Entity<BlogStatistics>(entity =>
        {
            entity.HasNoKey();
        });
        
        // Configurar entidad para resultados de búsqueda
        modelBuilder.Entity<SearchResult>(entity =>
        {
            entity.HasNoKey();
        });
    }
}

// DTOs para resultados de procedimientos almacenados
public class BlogStatistics
{
    public int AuthorId { get; set; }
    public string Username { get; set; } = string.Empty;
    public int TotalPosts { get; set; }
    public int PublishedPosts { get; set; }
    public int DraftPosts { get; set; }
    public int TotalViews { get; set; }
    public int TotalLikes { get; set; }
    public int TotalSubscribers { get; set; }
}

public class SearchResult
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ViewCount { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public int Relevance { get; set; }
}

// Servicio para ejecutar procedimientos almacenados
public interface IDatabaseProcedureService
{
    Task<List<BlogStatistics>> GetBlogStatisticsAsync(int? authorId = null, DateTime? startDate = null, DateTime? endDate = null);
    Task<string> CleanupOldDataAsync(int daysOld = 365);
    Task<(List<SearchResult> Results, int TotalCount)> SearchPostsAsync(string searchTerm, int? authorId = null, string? tagIds = null, int pageNumber = 1, int pageSize = 10);
}

public class DatabaseProcedureService : IDatabaseProcedureService
{
    private readonly BlogDbContext _context;

    public DatabaseProcedureService(BlogDbContext context)
    {
        _context = context;
    }

    public async Task<List<BlogStatistics>> GetBlogStatisticsAsync(int? authorId = null, DateTime? startDate = null, DateTime? endDate = null)
    {
        var parameters = new[]
        {
            new SqlParameter("@AuthorId", (object?)authorId ?? DBNull.Value),
            new SqlParameter("@StartDate", (object?)startDate ?? DBNull.Value),
            new SqlParameter("@EndDate", (object?)endDate ?? DBNull.Value)
        };

        return await _context.Set<BlogStatistics>()
            .FromSqlRaw("EXEC GetBlogStatistics @AuthorId, @StartDate, @EndDate", parameters)
            .ToListAsync();
    }

    public async Task<string> CleanupOldDataAsync(int daysOld = 365)
    {
        var parameter = new SqlParameter("@DaysOld", daysOld);
        
        var result = await _context.Database
            .SqlQueryRaw<string>("EXEC CleanupOldData @DaysOld", parameter)
            .FirstOrDefaultAsync();
            
        return result ?? "Success";
    }

    public async Task<(List<SearchResult> Results, int TotalCount)> SearchPostsAsync(
        string searchTerm, 
        int? authorId = null, 
        string? tagIds = null, 
        int pageNumber = 1, 
        int pageSize = 10)
    {
        var parameters = new[]
        {
            new SqlParameter("@SearchTerm", searchTerm),
            new SqlParameter("@AuthorId", (object?)authorId ?? DBNull.Value),
            new SqlParameter("@TagIds", (object?)tagIds ?? DBNull.Value),
            new SqlParameter("@PageNumber", pageNumber),
            new SqlParameter("@PageSize", pageSize)
        };

        // Ejecutar el procedimiento y obtener múltiples result sets
        using var command = _context.Database.GetDbConnection().CreateCommand();
        command.CommandText = "EXEC SearchPosts @SearchTerm, @AuthorId, @TagIds, @PageNumber, @PageSize";
        command.CommandType = CommandType.StoredProcedure;
        
        foreach (var param in parameters)
        {
            command.Parameters.Add(param);
        }

        await _context.Database.OpenConnectionAsync();
        
        using var reader = await command.ExecuteReaderAsync();
        
        // First result set: search results
        var results = new List<SearchResult>();
        while (await reader.ReadAsync())
        {
            results.Add(new SearchResult
            {
                Id = reader.GetInt32("Id"),
                Title = reader.GetString("Title"),
                Slug = reader.GetString("Slug"),
                Excerpt = reader.IsDBNull("Excerpt") ? null : reader.GetString("Excerpt"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                ViewCount = reader.GetInt32("ViewCount"),
                AuthorName = reader.GetString("AuthorName"),
                LikeCount = reader.GetInt32("LikeCount"),
                Relevance = reader.GetInt32("Relevance")
            });
        }
        
        // Second result set: total count
        await reader.NextResultAsync();
        await reader.ReadAsync();
        var totalCount = reader.GetInt32("TotalCount");

        return (results, totalCount);
    }
}
```

## 2. Vistas de Base de Datos (Database Views)

### Definición de Vistas

```sql path=null start=null
-- Vista para posts con información completa
CREATE VIEW vw_PostsWithDetails AS
SELECT 
    p.Id,
    p.Title,
    p.Slug,
    p.Content,
    p.Excerpt,
    p.Status,
    p.CreatedAt,
    p.PublishedAt,
    p.ViewCount,
    u.Id AS AuthorId,
    u.Username AS AuthorUsername,
    u.FirstName + ' ' + u.LastName AS AuthorFullName,
    u.Email AS AuthorEmail,
    COUNT(DISTINCT l.Id) AS LikeCount,
    COUNT(DISTINCT c.Id) AS CommentCount,
    STRING_AGG(t.Name, ', ') AS Tags
FROM Posts p
INNER JOIN Users u ON p.AuthorId = u.Id
LEFT JOIN Likes l ON p.Id = l.PostId
LEFT JOIN Comments c ON p.Id = c.PostId  -- Assuming you add comments later
LEFT JOIN PostTags pt ON p.Id = pt.PostId
LEFT JOIN Tags t ON pt.TagId = t.Id
GROUP BY 
    p.Id, p.Title, p.Slug, p.Content, p.Excerpt, p.Status, 
    p.CreatedAt, p.PublishedAt, p.ViewCount,
    u.Id, u.Username, u.FirstName, u.LastName, u.Email;

-- Vista para estadísticas de usuarios
CREATE VIEW vw_UserStatistics AS
SELECT 
    u.Id,
    u.Username,
    u.FirstName + ' ' + u.LastName AS FullName,
    u.CreatedAt AS JoinedAt,
    COUNT(DISTINCT p.Id) AS TotalPosts,
    COUNT(DISTINCT CASE WHEN p.Status = 1 THEN p.Id END) AS PublishedPosts,
    COALESCE(SUM(p.ViewCount), 0) AS TotalViews,
    COUNT(DISTINCT l.Id) AS TotalLikesReceived,
    COUNT(DISTINCT s.Id) AS TotalSubscribers,
    COUNT(DISTINCT sub.Id) AS TotalSubscriptions,
    MAX(p.CreatedAt) AS LastPostDate
FROM Users u
LEFT JOIN Posts p ON u.Id = p.AuthorId
LEFT JOIN Likes l ON p.Id = l.PostId
LEFT JOIN Subscriptions s ON u.Id = s.AuthorId
LEFT JOIN Subscriptions sub ON u.Id = sub.SubscriberId
GROUP BY 
    u.Id, u.Username, u.FirstName, u.LastName, u.CreatedAt;

-- Vista para posts populares
CREATE VIEW vw_PopularPosts AS
SELECT TOP 100
    p.Id,
    p.Title,
    p.Slug,
    p.Excerpt,
    p.CreatedAt,
    p.PublishedAt,
    p.ViewCount,
    u.Username AS AuthorUsername,
    COUNT(l.Id) AS LikeCount,
    -- Popularity score calculation
    (p.ViewCount * 0.6 + COUNT(l.Id) * 2.0 + 
     CASE WHEN p.PublishedAt > DATEADD(DAY, -7, GETDATE()) THEN 10 ELSE 0 END) AS PopularityScore
FROM Posts p
INNER JOIN Users u ON p.AuthorId = u.Id
LEFT JOIN Likes l ON p.Id = l.PostId
WHERE p.Status = 1 -- Published only
GROUP BY 
    p.Id, p.Title, p.Slug, p.Excerpt, p.CreatedAt, p.PublishedAt, 
    p.ViewCount, u.Username
ORDER BY PopularityScore DESC;
```

### Integración de Vistas en EF Core

```csharp path=null start=null
// Entidades para las vistas
public class PostWithDetails
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public PostStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int ViewCount { get; set; }
    public int AuthorId { get; set; }
    public string AuthorUsername { get; set; } = string.Empty;
    public string AuthorFullName { get; set; } = string.Empty;
    public string AuthorEmail { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public int CommentCount { get; set; }
    public string? Tags { get; set; }
}

public class UserStatistics
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public int TotalPosts { get; set; }
    public int PublishedPosts { get; set; }
    public int TotalViews { get; set; }
    public int TotalLikesReceived { get; set; }
    public int TotalSubscribers { get; set; }
    public int TotalSubscriptions { get; set; }
    public DateTime? LastPostDate { get; set; }
}

public class PopularPost
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int ViewCount { get; set; }
    public string AuthorUsername { get; set; } = string.Empty;
    public int LikeCount { get; set; }
    public double PopularityScore { get; set; }
}

// Extender el DbContext
public partial class BlogDbContext
{
    public DbSet<PostWithDetails> PostsWithDetails { get; set; }
    public DbSet<UserStatistics> UserStatistics { get; set; }
    public DbSet<PopularPost> PopularPosts { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configurar vistas
        modelBuilder.Entity<PostWithDetails>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vw_PostsWithDetails");
        });

        modelBuilder.Entity<UserStatistics>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vw_UserStatistics");
        });

        modelBuilder.Entity<PopularPost>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("vw_PopularPosts");
        });
    }
}

// Servicio para consultar vistas
public interface IDatabaseViewService
{
    Task<List<PostWithDetails>> GetPostsWithDetailsAsync(int? authorId = null, int? limit = null);
    Task<List<UserStatistics>> GetUserStatisticsAsync();
    Task<List<PopularPost>> GetPopularPostsAsync(int limit = 10);
    Task<UserStatistics?> GetUserStatisticsAsync(int userId);
}

public class DatabaseViewService : IDatabaseViewService
{
    private readonly BlogDbContext _context;

    public DatabaseViewService(BlogDbContext context)
    {
        _context = context;
    }

    public async Task<List<PostWithDetails>> GetPostsWithDetailsAsync(int? authorId = null, int? limit = null)
    {
        var query = _context.PostsWithDetails.AsQueryable();

        if (authorId.HasValue)
        {
            query = query.Where(p => p.AuthorId == authorId.Value);
        }

        if (limit.HasValue)
        {
            query = query.Take(limit.Value);
        }

        return await query
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<UserStatistics>> GetUserStatisticsAsync()
    {
        return await _context.UserStatistics
            .OrderByDescending(u => u.TotalPosts)
            .ToListAsync();
    }

    public async Task<List<PopularPost>> GetPopularPostsAsync(int limit = 10)
    {
        return await _context.PopularPosts
            .Take(limit)
            .ToListAsync();
    }

    public async Task<UserStatistics?> GetUserStatisticsAsync(int userId)
    {
        return await _context.UserStatistics
            .FirstOrDefaultAsync(u => u.Id == userId);
    }
}
```

## 3. Funciones Definidas por el Usuario (User-Defined Functions)

### Funciones Escalares

```sql path=null start=null
-- Función para calcular score de popularidad
CREATE FUNCTION fn_CalculatePopularityScore(
    @ViewCount INT,
    @LikeCount INT,
    @PublishedDate DATETIME,
    @CommentCount INT = 0
)
RETURNS FLOAT
AS
BEGIN
    DECLARE @Score FLOAT = 0;
    DECLARE @DaysOld INT = DATEDIFF(DAY, @PublishedDate, GETDATE());
    DECLARE @FreshnessBonus FLOAT = 0;
    
    -- Base score from engagement
    SET @Score = (@ViewCount * 0.1) + (@LikeCount * 2.0) + (@CommentCount * 1.5);
    
    -- Freshness bonus (higher score for recent posts)
    IF @DaysOld <= 7
        SET @FreshnessBonus = 20.0;
    ELSE IF @DaysOld <= 30
        SET @FreshnessBonus = 10.0;
    ELSE IF @DaysOld <= 90
        SET @FreshnessBonus = 5.0;
    
    SET @Score = @Score + @FreshnessBonus;
    
    -- Apply decay for very old posts
    IF @DaysOld > 365
        SET @Score = @Score * 0.8;
    
    RETURN @Score;
END

-- Función para limpiar y normalizar slugs
CREATE FUNCTION fn_NormalizeSlug(@Input NVARCHAR(255))
RETURNS NVARCHAR(255)
AS
BEGIN
    DECLARE @Result NVARCHAR(255);
    
    -- Convert to lowercase
    SET @Result = LOWER(@Input);
    
    -- Replace spaces and special characters with hyphens
    SET @Result = REPLACE(@Result, ' ', '-');
    SET @Result = REPLACE(@Result, '_', '-');
    SET @Result = REPLACE(@Result, '.', '-');
    SET @Result = REPLACE(@Result, ',', '');
    SET @Result = REPLACE(@Result, ':', '');
    SET @Result = REPLACE(@Result, ';', '');
    SET @Result = REPLACE(@Result, '!', '');
    SET @Result = REPLACE(@Result, '?', '');
    SET @Result = REPLACE(@Result, '''', '');
    SET @Result = REPLACE(@Result, '"', '');
    
    -- Remove multiple consecutive hyphens
    WHILE CHARINDEX('--', @Result) > 0
    BEGIN
        SET @Result = REPLACE(@Result, '--', '-');
    END
    
    -- Remove leading and trailing hyphens
    SET @Result = LTRIM(RTRIM(@Result));
    WHILE LEFT(@Result, 1) = '-'
        SET @Result = SUBSTRING(@Result, 2, LEN(@Result) - 1);
    WHILE RIGHT(@Result, 1) = '-'
        SET @Result = SUBSTRING(@Result, 1, LEN(@Result) - 1);
    
    RETURN @Result;
END

-- Función para extraer texto plano de HTML
CREATE FUNCTION fn_ExtractTextFromHtml(@HtmlContent NVARCHAR(MAX))
RETURNS NVARCHAR(MAX)
AS
BEGIN
    DECLARE @Result NVARCHAR(MAX) = @HtmlContent;
    
    -- Remove HTML tags
    WHILE CHARINDEX('<', @Result) > 0 AND CHARINDEX('>', @Result, CHARINDEX('<', @Result)) > CHARINDEX('<', @Result)
    BEGIN
        SET @Result = STUFF(@Result, CHARINDEX('<', @Result), CHARINDEX('>', @Result, CHARINDEX('<', @Result)) - CHARINDEX('<', @Result) + 1, '');
    END
    
    -- Decode common HTML entities
    SET @Result = REPLACE(@Result, '&amp;', '&');
    SET @Result = REPLACE(@Result, '&lt;', '<');
    SET @Result = REPLACE(@Result, '&gt;', '>');
    SET @Result = REPLACE(@Result, '&quot;', '"');
    SET @Result = REPLACE(@Result, '&#39;', '''');
    SET @Result = REPLACE(@Result, '&nbsp;', ' ');
    
    -- Clean up extra whitespace
    SET @Result = LTRIM(RTRIM(@Result));
    
    RETURN @Result;
END
```

### Funciones con Valores de Tabla

```sql path=null start=null
-- Función que retorna posts relacionados basados en tags
CREATE FUNCTION fn_GetRelatedPosts(
    @PostId INT,
    @Limit INT = 5
)
RETURNS TABLE
AS
RETURN
(
    WITH PostTags AS (
        SELECT TagId 
        FROM PostTags 
        WHERE PostId = @PostId
    ),
    RelatedPosts AS (
        SELECT 
            p.Id,
            p.Title,
            p.Slug,
            p.Excerpt,
            p.CreatedAt,
            p.ViewCount,
            u.Username AS AuthorUsername,
            COUNT(pt.TagId) AS CommonTags,
            ROW_NUMBER() OVER (ORDER BY COUNT(pt.TagId) DESC, p.ViewCount DESC) AS Rank
        FROM Posts p
        INNER JOIN Users u ON p.AuthorId = u.Id
        INNER JOIN PostTags pt ON p.Id = pt.PostId
        INNER JOIN PostTags ON pt.TagId = PostTags.TagId
        WHERE p.Id != @PostId 
        AND p.Status = 1 -- Published
        GROUP BY p.Id, p.Title, p.Slug, p.Excerpt, p.CreatedAt, p.ViewCount, u.Username
        HAVING COUNT(pt.TagId) > 0
    )
    SELECT Id, Title, Slug, Excerpt, CreatedAt, ViewCount, AuthorUsername, CommonTags
    FROM RelatedPosts
    WHERE Rank <= @Limit
);

-- Función para obtener trending tags
CREATE FUNCTION fn_GetTrendingTags(
    @DaysBack INT = 30,
    @Limit INT = 10
)
RETURNS TABLE
AS
RETURN
(
    SELECT TOP (@Limit)
        t.Id,
        t.Name,
        t.Description,
        COUNT(pt.PostId) AS PostCount,
        COUNT(DISTINCT p.AuthorId) AS AuthorCount,
        AVG(CAST(p.ViewCount AS FLOAT)) AS AvgViews
    FROM Tags t
    INNER JOIN PostTags pt ON t.Id = pt.TagId
    INNER JOIN Posts p ON pt.PostId = p.Id
    WHERE p.Status = 1 -- Published
    AND p.CreatedAt >= DATEADD(DAY, -@DaysBack, GETDATE())
    GROUP BY t.Id, t.Name, t.Description
    ORDER BY PostCount DESC, AvgViews DESC
);
```

### Integración de Funciones en EF Core

```csharp path=null start=null
// Extender DbContext para funciones
public partial class BlogDbContext
{
    // Funciones escalares
    public static float CalculatePopularityScore(int viewCount, int likeCount, DateTime publishedDate, int commentCount = 0)
        => throw new NotSupportedException("This method is for use in LINQ to Entities queries only.");
    
    public static string NormalizeSlug(string input)
        => throw new NotSupportedException("This method is for use in LINQ to Entities queries only.");
    
    public static string ExtractTextFromHtml(string htmlContent)
        => throw new NotSupportedException("This method is for use in LINQ to Entities queries only.");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configurar funciones escalares
        modelBuilder.HasDbFunction(typeof(BlogDbContext).GetMethod(nameof(CalculatePopularityScore), new[] { typeof(int), typeof(int), typeof(DateTime), typeof(int) }))
            .HasName("fn_CalculatePopularityScore");
            
        modelBuilder.HasDbFunction(typeof(BlogDbContext).GetMethod(nameof(NormalizeSlug), new[] { typeof(string) }))
            .HasName("fn_NormalizeSlug");
            
        modelBuilder.HasDbFunction(typeof(BlogDbContext).GetMethod(nameof(ExtractTextFromHtml), new[] { typeof(string) }))
            .HasName("fn_ExtractTextFromHtml");

        // Configurar entidades para funciones con valores de tabla
        modelBuilder.Entity<RelatedPost>(entity =>
        {
            entity.HasNoKey();
        });
        
        modelBuilder.Entity<TrendingTag>(entity =>
        {
            entity.HasNoKey();
        });
    }
}

// DTOs para funciones con valores de tabla
public class RelatedPost
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ViewCount { get; set; }
    public string AuthorUsername { get; set; } = string.Empty;
    public int CommonTags { get; set; }
}

public class TrendingTag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int PostCount { get; set; }
    public int AuthorCount { get; set; }
    public double AvgViews { get; set; }
}

// Servicio para usar funciones
public interface IDatabaseFunctionService
{
    Task<List<PostDto>> GetPostsWithPopularityScoreAsync();
    Task<List<RelatedPost>> GetRelatedPostsAsync(int postId, int limit = 5);
    Task<List<TrendingTag>> GetTrendingTagsAsync(int daysBack = 30, int limit = 10);
    Task<string> GenerateSlugAsync(string title);
}

public class DatabaseFunctionService : IDatabaseFunctionService
{
    private readonly BlogDbContext _context;
    private readonly IMapper _mapper;

    public DatabaseFunctionService(BlogDbContext context, IMapper mapper)
    {
        _context = context;
        _mapper = mapper;
    }

    public async Task<List<PostDto>> GetPostsWithPopularityScoreAsync()
    {
        var posts = await _context.Posts
            .Include(p => p.Author)
            .Include(p => p.Likes)
            .Where(p => p.Status == PostStatus.Published)
            .Select(p => new 
            {
                Post = p,
                PopularityScore = BlogDbContext.CalculatePopularityScore(
                    p.ViewCount, 
                    p.Likes.Count, 
                    p.PublishedAt ?? p.CreatedAt, 
                    0) // CommentCount placeholder
            })
            .OrderByDescending(x => x.PopularityScore)
            .Take(20)
            .ToListAsync();

        return posts.Select(x => _mapper.Map<PostDto>(x.Post)).ToList();
    }

    public async Task<List<RelatedPost>> GetRelatedPostsAsync(int postId, int limit = 5)
    {
        return await _context.Set<RelatedPost>()
            .FromSqlRaw("SELECT * FROM fn_GetRelatedPosts({0}, {1})", postId, limit)
            .ToListAsync();
    }

    public async Task<List<TrendingTag>> GetTrendingTagsAsync(int daysBack = 30, int limit = 10)
    {
        return await _context.Set<TrendingTag>()
            .FromSqlRaw("SELECT * FROM fn_GetTrendingTags({0}, {1})", daysBack, limit)
            .ToListAsync();
    }

    public async Task<string> GenerateSlugAsync(string title)
    {
        var baseSlug = await _context.Posts
            .Select(p => BlogDbContext.NormalizeSlug(title))
            .FirstAsync();

        // Check for uniqueness and append number if needed
        var existingCount = await _context.Posts
            .CountAsync(p => p.Slug.StartsWith(baseSlug));

        return existingCount > 0 ? $"{baseSlug}-{existingCount + 1}" : baseSlug;
    }
}
```

## 4. Triggers y Eventos

### Definición de Triggers

```sql path=null start=null
-- Trigger para actualizar contadores automáticamente
CREATE TRIGGER tr_Posts_UpdateCounters
ON Posts
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Update user post counts
    UPDATE u SET 
        u.PostCount = (SELECT COUNT(*) FROM Posts WHERE AuthorId = u.Id),
        u.PublishedPostCount = (SELECT COUNT(*) FROM Posts WHERE AuthorId = u.Id AND Status = 1)
    FROM Users u
    INNER JOIN (
        SELECT DISTINCT AuthorId FROM inserted
        UNION
        SELECT DISTINCT AuthorId FROM deleted
    ) affected ON u.Id = affected.AuthorId;
END

-- Trigger para auditoría
CREATE TRIGGER tr_Posts_Audit
ON Posts
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Insert audit record for insertions
    INSERT INTO AuditLog (TableName, Operation, RecordId, UserId, Timestamp, OldValues, NewValues)
    SELECT 
        'Posts',
        'INSERT',
        i.Id,
        i.AuthorId,
        GETDATE(),
        NULL,
        (SELECT * FROM inserted i2 WHERE i2.Id = i.Id FOR JSON PATH)
    FROM inserted i;
    
    -- Insert audit record for updates
    INSERT INTO AuditLog (TableName, Operation, RecordId, UserId, Timestamp, OldValues, NewValues)
    SELECT 
        'Posts',
        'UPDATE',
        i.Id,
        i.AuthorId,
        GETDATE(),
        (SELECT * FROM deleted d WHERE d.Id = i.Id FOR JSON PATH),
        (SELECT * FROM inserted i2 WHERE i2.Id = i.Id FOR JSON PATH)
    FROM inserted i;
    
    -- Insert audit record for deletions
    INSERT INTO AuditLog (TableName, Operation, RecordId, UserId, Timestamp, OldValues, NewValues)
    SELECT 
        'Posts',
        'DELETE',
        d.Id,
        d.AuthorId,
        GETDATE(),
        (SELECT * FROM deleted d2 WHERE d2.Id = d.Id FOR JSON PATH),
        NULL
    FROM deleted d;
END
```

## 5. Configuración y Registro

```csharp path=null start=null
// Program.cs - Registro de servicios
builder.Services.AddScoped<IDatabaseProcedureService, DatabaseProcedureService>();
builder.Services.AddScoped<IDatabaseViewService, DatabaseViewService>();
builder.Services.AddScoped<IDatabaseFunctionService, DatabaseFunctionService>();

// Configuración de timeout para operaciones largas
builder.Services.AddDbContext<BlogDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.CommandTimeout(300); // 5 minutos para operaciones complejas
        sqlOptions.EnableRetryOnFailure(3, TimeSpan.FromSeconds(30), null);
    });
});
```

## Conclusión

La extensión del contexto de Entity Framework Core para objetos avanzados de base de datos proporciona:

1. **Procedimientos Almacenados**: Para operaciones complejas y optimizadas
2. **Vistas**: Para consultas complejas reutilizables y optimizadas
3. **Funciones**: Para lógica de negocio en la base de datos
4. **Triggers**: Para automatización y auditoría

Esta aproximación permite aprovechar al máximo las capacidades de la base de datos mientras mantienes la flexibilidad de Entity Framework Core para el desarrollo de aplicaciones.
