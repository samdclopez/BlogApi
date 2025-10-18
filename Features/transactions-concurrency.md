# Manejo de Transacciones, Atomicidad y Concurrencia

## Introducción

El manejo adecuado de transacciones y concurrencia es crucial para la integridad de datos y el rendimiento de tu aplicación BlogApi. Esta documentación explora estrategias para manejar atomicidad, transacciones, problemas de concurrencia y optimización de latencia.

## Estado Actual del Proyecto

Tu proyecto BlogApi actualmente maneja operaciones básicas sin transacciones explícitas, lo que puede causar problemas de consistencia en operaciones complejas.

## 1. Atomicidad y Transacciones

### ¿Cuándo usar Transacciones?

```csharp path=null start=null
// Ejemplo de operación NO atómica (problemática)
public async Task<PostDto?> CreatePostWithTagsBadAsync(CreatePostRequest request, int authorId)
{
    // ❌ Problema: Si falla en cualquier punto, queda en estado inconsistente
    var post = new Post
    {
        Title = request.Title,
        Content = request.Content,
        AuthorId = authorId,
        CreatedAt = DateTime.UtcNow
    };
    
    _context.Posts.Add(post);
    await _context.SaveChangesAsync(); // Primera transacción
    
    // Si falla aquí, el post se crea pero sin tags
    foreach (var tagName in request.Tags)
    {
        var tag = await GetOrCreateTagAsync(tagName); // Puede fallar
        _context.PostTags.Add(new PostTag { PostId = post.Id, TagId = tag.Id });
    }
    
    await _context.SaveChangesAsync(); // Segunda transacción - puede fallar
    
    return _mapper.Map<PostDto>(post);
}

// ✅ Solución: Operación atómica con transacción
public async Task<PostDto?> CreatePostWithTagsAsync(CreatePostRequest request, int authorId)
{
    using var transaction = await _context.Database.BeginTransactionAsync();
    
    try
    {
        // Crear el post
        var post = new Post
        {
            Title = request.Title,
            Content = request.Content,
            AuthorId = authorId,
            Slug = GenerateSlug(request.Title),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        
        _context.Posts.Add(post);
        await _context.SaveChangesAsync();
        
        // Crear o asociar tags
        foreach (var tagName in request.Tags)
        {
            var tag = await GetOrCreateTagAsync(tagName);
            _context.PostTags.Add(new PostTag 
            { 
                PostId = post.Id, 
                TagId = tag.Id 
            });
        }
        
        await _context.SaveChangesAsync();
        
        // Si llegamos aquí, todo fue exitoso
        await transaction.CommitAsync();
        
        return _mapper.Map<PostDto>(post);
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
```

### Niveles de Aislamiento de Transacciones

```csharp path=null start=null
public class TransactionService
{
    private readonly BlogDbContext _context;

    public TransactionService(BlogDbContext context)
    {
        _context = context;
    }

    // Read Uncommitted - Más rápido pero permite lecturas sucias
    public async Task<List<PostDto>> GetPostsReadUncommittedAsync()
    {
        using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadUncommitted);
        
        var posts = await _context.Posts
            .Where(p => p.Status == PostStatus.Published)
            .ToListAsync();
        
        await transaction.CommitAsync();
        return _mapper.Map<List<PostDto>>(posts);
    }

    // Read Committed - Evita lecturas sucias (por defecto en SQL Server)
    public async Task<List<PostDto>> GetPostsReadCommittedAsync()
    {
        using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted);
        
        var posts = await _context.Posts
            .Where(p => p.Status == PostStatus.Published)
            .ToListAsync();
        
        await transaction.CommitAsync();
        return _mapper.Map<List<PostDto>>(posts);
    }

    // Repeatable Read - Evita lecturas no repetibles
    public async Task<PostStatistics> GetConsistentPostStatisticsAsync(int postId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        
        try
        {
            // Primera lectura
            var post = await _context.Posts
                .Include(p => p.Likes)
                .FirstOrDefaultAsync(p => p.Id == postId);
                
            if (post == null) throw new NotFoundException("Post not found");
            
            // Simular procesamiento
            await Task.Delay(100);
            
            // Segunda lectura - garantiza que sea igual a la primera
            var postRecheck = await _context.Posts
                .Include(p => p.Likes)
                .FirstOrDefaultAsync(p => p.Id == postId);
            
            await transaction.CommitAsync();
            
            return new PostStatistics
            {
                Id = post.Id,
                Title = post.Title,
                ViewCount = post.ViewCount,
                LikeCount = post.Likes.Count,
                ReadTimestamp = DateTime.UtcNow
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Serializable - Nivel más alto de aislamiento
    public async Task<bool> TransferLikesSerializableAsync(int fromPostId, int toPostId, int userId)
    {
        using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        
        try
        {
            // Verificar que el usuario tenga like en el post origen
            var fromLike = await _context.Likes
                .FirstOrDefaultAsync(l => l.PostId == fromPostId && l.UserId == userId);
                
            if (fromLike == null) return false;
            
            // Verificar que no tenga like en el post destino
            var toLikeExists = await _context.Likes
                .AnyAsync(l => l.PostId == toPostId && l.UserId == userId);
                
            if (toLikeExists) return false;
            
            // Transferir el like
            fromLike.PostId = toPostId;
            fromLike.CreatedAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

public class PostStatistics
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int ViewCount { get; set; }
    public int LikeCount { get; set; }
    public DateTime ReadTimestamp { get; set; }
}
```

## 2. Manejo de Concurrencia

### Optimistic Concurrency Control

```csharp path=null start=null
// Configurar Optimistic Concurrency en el modelo
public partial class BlogDbContext
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Usar Timestamp/RowVersion para concurrencia optimista
        modelBuilder.Entity<Post>(entity =>
        {
            entity.Property(e => e.RowVersion)
                  .IsRowVersion(); // SQL Server: rowversion/timestamp
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.RowVersion)
                  .IsRowVersion();
        });

        // Alternativa: usar UpdatedAt para concurrencia
        modelBuilder.Entity<Like>(entity =>
        {
            entity.Property(e => e.UpdatedAt)
                  .IsConcurrencyToken(); // Usar UpdatedAt como token de concurrencia
        });
    }
}

// Actualizar entidades para incluir RowVersion
public class Post
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    // ... otras propiedades
    
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    // ... otras propiedades
    
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

// Servicio que maneja concurrencia optimista
public class OptimisticConcurrencyService
{
    private readonly BlogDbContext _context;
    private readonly ILogger<OptimisticConcurrencyService> _logger;

    public OptimisticConcurrencyService(BlogDbContext context, ILogger<OptimisticConcurrencyService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PostDto?> UpdatePostWithRetryAsync(int id, UpdatePostRequest request, int authorId, int maxRetries = 3)
    {
        var retryCount = 0;
        
        while (retryCount < maxRetries)
        {
            try
            {
                var post = await _context.Posts
                    .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == authorId);
                    
                if (post == null) return null;
                
                // Actualizar propiedades
                post.Title = request.Title;
                post.Content = request.Content;
                post.Excerpt = request.Excerpt;
                post.UpdatedAt = DateTime.UtcNow;
                
                await _context.SaveChangesAsync();
                
                _logger.LogInformation("Post {PostId} updated successfully on attempt {Attempt}", id, retryCount + 1);
                return _mapper.Map<PostDto>(post);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                retryCount++;
                
                _logger.LogWarning("Concurrency conflict updating post {PostId}, attempt {Attempt}/{MaxAttempts}", 
                    id, retryCount, maxRetries);
                
                if (retryCount >= maxRetries)
                {
                    _logger.LogError(ex, "Max retry attempts reached for post {PostId}", id);
                    throw new ConcurrencyException($"Unable to update post after {maxRetries} attempts due to concurrent modifications");
                }
                
                // Refresh the entity to get the latest values
                foreach (var entry in ex.Entries)
                {
                    await entry.ReloadAsync();
                }
                
                // Wait before retrying (exponential backoff)
                await Task.Delay(100 * retryCount);
            }
        }
        
        return null;
    }

    public async Task<bool> IncrementViewCountSafeAsync(int postId, int maxRetries = 5)
    {
        var retryCount = 0;
        
        while (retryCount < maxRetries)
        {
            try
            {
                var post = await _context.Posts.FindAsync(postId);
                if (post == null) return false;
                
                post.ViewCount++;
                post.UpdatedAt = DateTime.UtcNow;
                
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                retryCount++;
                
                if (retryCount >= maxRetries)
                {
                    _logger.LogWarning("Failed to increment view count for post {PostId} after {MaxRetries} attempts", 
                        postId, maxRetries);
                    return false;
                }
                
                // Refresh and retry
                _context.ChangeTracker.Clear();
                await Task.Delay(50 * retryCount);
            }
        }
        
        return false;
    }
}

public class ConcurrencyException : Exception
{
    public ConcurrencyException(string message) : base(message) { }
    public ConcurrencyException(string message, Exception innerException) : base(message, innerException) { }
}
```

### Pessimistic Concurrency Control

```csharp path=null start=null
public class PessimisticConcurrencyService
{
    private readonly BlogDbContext _context;

    public PessimisticConcurrencyService(BlogDbContext context)
    {
        _context = context;
    }

    // Lock explícito con SQL Server
    public async Task<bool> ProcessPostExclusiveAsync(int postId, Func<Post, Task> processor)
    {
        using var transaction = await _context.Database.BeginTransactionAsync();
        
        try
        {
            // Obtener lock exclusivo en el post
            var post = await _context.Posts
                .FromSqlRaw("SELECT * FROM Posts WITH (UPDLOCK, HOLDLOCK) WHERE Id = {0}", postId)
                .FirstOrDefaultAsync();
                
            if (post == null) return false;
            
            // Procesar el post (nadie más puede modificarlo)
            await processor(post);
            
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            
            return true;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // Implementar distributed locking para múltiples instancias
    public async Task<T?> ExecuteWithDistributedLockAsync<T>(string lockKey, TimeSpan timeout, Func<Task<T>> operation)
    {
        var lockId = Guid.NewGuid().ToString();
        var acquired = false;
        
        try
        {
            acquired = await AcquireDistributedLockAsync(lockKey, lockId, timeout);
            
            if (!acquired)
            {
                throw new TimeoutException($"Could not acquire lock for key: {lockKey}");
            }
            
            return await operation();
        }
        finally
        {
            if (acquired)
            {
                await ReleaseDistributedLockAsync(lockKey, lockId);
            }
        }
    }

    private async Task<bool> AcquireDistributedLockAsync(string lockKey, string lockId, TimeSpan timeout)
    {
        var expiry = DateTime.UtcNow.Add(timeout);
        
        // Implementar usando tabla de locks en la base de datos
        try
        {
            await _context.Database.ExecuteSqlRawAsync(@"
                INSERT INTO DistributedLocks (LockKey, LockId, AcquiredAt, ExpiresAt) 
                VALUES ({0}, {1}, {2}, {3})", 
                lockKey, lockId, DateTime.UtcNow, expiry);
                
            return true;
        }
        catch (SqlException ex) when (ex.Number == 2627) // Primary key violation
        {
            // Lock ya existe, verificar si ha expirado
            var existingLock = await _context.Set<DistributedLock>()
                .FirstOrDefaultAsync(l => l.LockKey == lockKey);
                
            if (existingLock?.ExpiresAt < DateTime.UtcNow)
            {
                // Lock expirado, intentar eliminarlo y adquirir nuevo
                _context.Set<DistributedLock>().Remove(existingLock);
                await _context.SaveChangesAsync();
                
                return await AcquireDistributedLockAsync(lockKey, lockId, timeout);
            }
            
            return false;
        }
    }

    private async Task ReleaseDistributedLockAsync(string lockKey, string lockId)
    {
        await _context.Database.ExecuteSqlRawAsync(
            "DELETE FROM DistributedLocks WHERE LockKey = {0} AND LockId = {1}", 
            lockKey, lockId);
    }
}

// Entidad para distributed locking
public class DistributedLock
{
    public string LockKey { get; set; } = string.Empty;
    public string LockId { get; set; } = string.Empty;
    public DateTime AcquiredAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
```

## 3. Optimización de Rendimiento y Latencia

### Connection Pooling y Configuración

```csharp path=null start=null
// Program.cs - Configuración optimizada
builder.Services.AddDbContext<BlogDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        // Connection pooling settings
        sqlOptions.CommandTimeout(30); // 30 segundos timeout
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(30),
            errorNumbersToAdd: null);
        
        // Performance optimizations
        sqlOptions.EnableServiceProviderCaching();
        sqlOptions.EnableSensitiveDataLogging(builder.Environment.IsDevelopment());
    });
    
    // EF Core optimizations
    options.EnableSensitiveDataLogging(builder.Environment.IsDevelopment());
    options.EnableDetailedErrors(builder.Environment.IsDevelopment());
    
    // Query optimizations
    options.ConfigureWarnings(warnings =>
    {
        warnings.Ignore(CoreEventId.RowLimitingOperationWithoutOrderByWarning);
    });
});

// Configurar connection pool size
builder.Services.AddDbContextPool<BlogDbContext>(options =>
{
    options.UseSqlServer(connectionString);
}, poolSize: 128); // Pool size basado en carga esperada
```

### Batch Operations para Mejor Rendimiento

```csharp path=null start=null
public class BatchOperationService
{
    private readonly BlogDbContext _context;

    public BatchOperationService(BlogDbContext context)
    {
        _context = context;
    }

    // Batch insert para múltiples posts
    public async Task<List<int>> CreatePostsBatchAsync(List<CreatePostRequest> requests, int authorId)
    {
        var posts = requests.Select(req => new Post
        {
            Title = req.Title,
            Content = req.Content,
            AuthorId = authorId,
            Slug = GenerateSlug(req.Title),
            Status = PostStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        }).ToList();

        _context.Posts.AddRange(posts); // Más eficiente que múltiples Add()
        await _context.SaveChangesAsync();

        return posts.Select(p => p.Id).ToList();
    }

    // Batch update usando raw SQL para mejor rendimiento
    public async Task<int> UpdatePostStatusBatchAsync(List<int> postIds, PostStatus newStatus, int authorId)
    {
        var postIdParams = string.Join(",", postIds);
        
        var rowsAffected = await _context.Database.ExecuteSqlRawAsync($@"
            UPDATE Posts 
            SET Status = {(int)newStatus}, UpdatedAt = GETDATE()
            WHERE Id IN ({postIdParams}) 
            AND AuthorId = {authorId}");
            
        return rowsAffected;
    }

    // Batch delete con optimización
    public async Task<int> DeleteOldDraftsBatchAsync(int daysOld = 30)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-daysOld);
        
        // Eliminar en lotes para evitar locks largos
        int totalDeleted = 0;
        int batchSize = 1000;
        int deleted;
        
        do
        {
            deleted = await _context.Database.ExecuteSqlRawAsync($@"
                DELETE TOP ({batchSize}) FROM Posts 
                WHERE Status = {(int)PostStatus.Draft}
                AND CreatedAt < {cutoffDate:yyyy-MM-dd}");
                
            totalDeleted += deleted;
            
            // Pequeña pausa para permitir otras operaciones
            if (deleted == batchSize)
            {
                await Task.Delay(100);
            }
            
        } while (deleted == batchSize);
        
        return totalDeleted;
    }
}
```

### Caching para Reducir Latencia

```csharp path=null start=null
public class CachedPostService : IPostService
{
    private readonly IPostService _baseService;
    private readonly IMemoryCache _cache;
    private readonly ILogger<CachedPostService> _logger;
    
    private static readonly MemoryCacheEntryOptions DefaultCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
        SlidingExpiration = TimeSpan.FromMinutes(5),
        Priority = CacheItemPriority.Normal
    };

    public CachedPostService(
        IPostService baseService,
        IMemoryCache cache,
        ILogger<CachedPostService> logger)
    {
        _baseService = baseService;
        _cache = cache;
        _logger = logger;
    }

    public async Task<PostDto?> GetPostByIdAsync(int id, int? currentUserId = null)
    {
        var cacheKey = $"post:{id}:user:{currentUserId ?? 0}";
        
        if (_cache.TryGetValue(cacheKey, out PostDto? cachedPost))
        {
            _logger.LogDebug("Cache hit for post {PostId}", id);
            return cachedPost;
        }

        _logger.LogDebug("Cache miss for post {PostId}", id);
        var post = await _baseService.GetPostByIdAsync(id, currentUserId);
        
        if (post != null)
        {
            _cache.Set(cacheKey, post, DefaultCacheOptions);
        }

        return post;
    }

    public async Task<FeedDto> GetPostsAsync(PaginationRequest pagination, int? currentUserId = null)
    {
        var cacheKey = $"posts:page:{pagination.Page}:size:{pagination.PageSize}:user:{currentUserId ?? 0}";
        
        if (_cache.TryGetValue(cacheKey, out FeedDto? cachedFeed))
        {
            return cachedFeed;
        }

        var feed = await _baseService.GetPostsAsync(pagination, currentUserId);
        
        // Cache por menos tiempo para listas que cambian frecuentemente
        var listCacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
            Priority = CacheItemPriority.Low
        };
        
        _cache.Set(cacheKey, feed, listCacheOptions);
        return feed;
    }

    public async Task<PostDto?> CreatePostAsync(CreatePostRequest request, int authorId)
    {
        var post = await _baseService.CreatePostAsync(request, authorId);
        
        if (post != null)
        {
            // Invalidar caches relacionados
            InvalidatePostCaches(post.Id, authorId);
        }

        return post;
    }

    public async Task<PostDto?> UpdatePostAsync(int id, UpdatePostRequest request, int authorId)
    {
        var post = await _baseService.UpdatePostAsync(id, request, authorId);
        
        if (post != null)
        {
            InvalidatePostCaches(id, authorId);
        }

        return post;
    }

    private void InvalidatePostCaches(int postId, int authorId)
    {
        // Invalidar cache del post específico
        var keysToRemove = new List<string>();
        
        // En una implementación real, mantendrías un índice de keys
        // Por simplicidad, aquí se muestra el concepto
        
        _logger.LogDebug("Invalidating caches for post {PostId}", postId);
        
        // Implementar patrón más sofisticado para invalidación en producción
        // como usar Redis con tags o implementar cache invalidation service
    }
}

// Implementar Distributed Cache para múltiples instancias
public class DistributedCachePostService : IPostService
{
    private readonly IPostService _baseService;
    private readonly IDistributedCache _distributedCache;
    private readonly ILogger<DistributedCachePostService> _logger;
    
    private static readonly DistributedCacheEntryOptions DefaultCacheOptions = new()
    {
        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15),
        SlidingExpiration = TimeSpan.FromMinutes(5)
    };

    public DistributedCachePostService(
        IPostService baseService,
        IDistributedCache distributedCache,
        ILogger<DistributedCachePostService> logger)
    {
        _baseService = baseService;
        _distributedCache = distributedCache;
        _logger = logger;
    }

    public async Task<PostDto?> GetPostByIdAsync(int id, int? currentUserId = null)
    {
        var cacheKey = $"post:{id}:user:{currentUserId ?? 0}";
        
        var cachedData = await _distributedCache.GetStringAsync(cacheKey);
        if (cachedData != null)
        {
            _logger.LogDebug("Distributed cache hit for post {PostId}", id);
            return JsonSerializer.Deserialize<PostDto>(cachedData);
        }

        _logger.LogDebug("Distributed cache miss for post {PostId}", id);
        var post = await _baseService.GetPostByIdAsync(id, currentUserId);
        
        if (post != null)
        {
            var serializedPost = JsonSerializer.Serialize(post);
            await _distributedCache.SetStringAsync(cacheKey, serializedPost, DefaultCacheOptions);
        }

        return post;
    }
}
```

## 4. Monitoreo de Rendimiento

```csharp path=null start=null
// Middleware para monitorear performance de operaciones DB
public class DatabasePerformanceMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<DatabasePerformanceMiddleware> _logger;

    public DatabasePerformanceMiddleware(RequestDelegate next, ILogger<DatabasePerformanceMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var initialDbCommands = GetDbCommandCount(context);
        
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var finalDbCommands = GetDbCommandCount(context);
            var dbCommandCount = finalDbCommands - initialDbCommands;
            
            if (stopwatch.ElapsedMilliseconds > 1000 || dbCommandCount > 10)
            {
                _logger.LogWarning(
                    "Slow request: {Method} {Path} took {ElapsedMs}ms with {CommandCount} DB commands",
                    context.Request.Method,
                    context.Request.Path,
                    stopwatch.ElapsedMilliseconds,
                    dbCommandCount);
            }
        }
    }

    private static int GetDbCommandCount(HttpContext context)
    {
        // Implementar conteo de comandos DB usando DiagnosticListener
        // o herramientas de monitoreo como Application Insights
        return 0; // Placeholder
    }
}

// Service para detectar queries N+1
public class QueryAnalysisService
{
    private readonly ILogger<QueryAnalysisService> _logger;

    public QueryAnalysisService(ILogger<QueryAnalysisService> logger)
    {
        _logger = logger;
    }

    public async Task<List<PostDto>> GetPostsWithAuthorsAsync(int limit = 10)
    {
        var stopwatch = Stopwatch.StartNew();
        var commandCount = 0;
        
        // ❌ Query N+1 problem
        var posts = await _context.Posts
            .Take(limit)
            .ToListAsync();
        commandCount++; // 1 query para posts

        var postDtos = new List<PostDto>();
        foreach (var post in posts)
        {
            // ❌ N queries adicionales para authors
            var author = await _context.Users.FindAsync(post.AuthorId);
            commandCount++; // +N queries
            
            postDtos.Add(new PostDto
            {
                Id = post.Id,
                Title = post.Title,
                AuthorName = author?.Username ?? "Unknown"
            });
        }
        
        stopwatch.Stop();
        
        if (commandCount > 2)
        {
            _logger.LogWarning(
                "Potential N+1 query detected: {CommandCount} commands in {ElapsedMs}ms",
                commandCount, stopwatch.ElapsedMilliseconds);
        }
        
        return postDtos;
    }

    // ✅ Solución optimizada
    public async Task<List<PostDto>> GetPostsWithAuthorsOptimizedAsync(int limit = 10)
    {
        var stopwatch = Stopwatch.StartNew();
        
        // 1 sola query con JOIN
        var posts = await _context.Posts
            .Include(p => p.Author)
            .Take(limit)
            .Select(p => new PostDto
            {
                Id = p.Id,
                Title = p.Title,
                AuthorName = p.Author.Username
            })
            .ToListAsync();
        
        stopwatch.Stop();
        
        _logger.LogDebug(
            "Optimized query executed: 1 command in {ElapsedMs}ms for {PostCount} posts",
            stopwatch.ElapsedMilliseconds, posts.Count);
        
        return posts;
    }
}
```

## 5. Configuración de Dependency Injection

```csharp path=null start=null
// Program.cs - Registro de servicios
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<OptimisticConcurrencyService>();
builder.Services.AddScoped<PessimisticConcurrencyService>();
builder.Services.AddScoped<BatchOperationService>();
builder.Services.AddScoped<QueryAnalysisService>();

// Configurar caching
builder.Services.AddMemoryCache();
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
});

// Decorar servicios con caching
builder.Services.Decorate<IPostService, CachedPostService>();
// O usar distributed cache
// builder.Services.Decorate<IPostService, DistributedCachePostService>();

// Configurar middleware de performance
app.UseMiddleware<DatabasePerformanceMiddleware>();
```

## Conclusión y Recomendaciones

Para tu proyecto BlogApi:

### Implementar Gradualmente

1. **Inmediatamente**:
   - Agregar RowVersion a entidades críticas
   - Implementar transacciones para operaciones complejas
   - Configurar connection pooling optimizado

2. **A Corto Plazo**:
   - Implementar caching en memoria para datos frecuentemente leídos
   - Agregar monitoreo de performance básico
   - Optimizar queries más costosas

3. **A Mediano Plazo**:
   - Implementar distributed caching (Redis)
   - Agregar distributed locking si necesitas múltiples instancias
   - Implementar batch operations para operaciones masivas

4. **Considerar Solo Si Necesario**:
   - Pessimistic locking (para casos muy específicos)
   - Serializable isolation (alto costo en performance)
   - Sharding de base de datos (para escala muy alta)

### Métricas Importantes

- **Tiempo de respuesta**: < 200ms para operaciones simples
- **Concurrencia**: Manejar hasta 100 usuarios simultáneos
- **Throughput**: 1000+ operaciones por segundo
- **Disponibilidad**: 99.9% uptime

La clave está en implementar estas optimizaciones de forma incremental, midiendo el impacto en cada paso.
