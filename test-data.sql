-- Test Data SQL Script for Blog API
-- This script can be run manually to populate the database with test data
-- Note: Run this after the database has been created and migrated

-- Clear existing data
DELETE FROM "PostTags";
DELETE FROM "Likes";
DELETE FROM "Subscriptions";
DELETE FROM "Posts";
DELETE FROM "Tags";
DELETE FROM "Users" WHERE "Username" != 'admin';

-- Add sample tags
INSERT INTO "Tags" ("Name", "CreatedAt", "UpdatedAt")
VALUES 
('Technology', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('Programming', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('Web Development', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('Database', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('API', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('.NET', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('C#', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('PostgreSQL', CURRENT_TIMESTAMP, CURRENT_TIMESTAMP);

-- Add sample users
-- Password is 'password123' for all users except admin
INSERT INTO "Users" ("Username", "Email", "PasswordHash", "FirstName", "LastName", "Role", "CreatedAt", "UpdatedAt")
VALUES 
('author1', 'author1@example.com', '$2a$12$LZU0lKTRIhPKQHXz8yNWIOlJI3PARSfGUKhQ/2X3mEN2ZSKwasQHe', 'John', 'Doe', 2, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('author2', 'author2@example.com', '$2a$12$LZU0lKTRIhPKQHXz8yNWIOlJI3PARSfGUKhQ/2X3mEN2ZSKwasQHe', 'Jane', 'Smith', 2, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('subscriber1', 'subscriber1@example.com', '$2a$12$LZU0lKTRIhPKQHXz8yNWIOlJI3PARSfGUKhQ/2X3mEN2ZSKwasQHe', 'Alice', 'Johnson', 1, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('subscriber2', 'subscriber2@example.com', '$2a$12$LZU0lKTRIhPKQHXz8yNWIOlJI3PARSfGUKhQ/2X3mEN2ZSKwasQHe', 'Bob', 'Williams', 1, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP),
('subscriber3', 'subscriber3@example.com', '$2a$12$LZU0lKTRIhPKQHXz8yNWIOlJI3PARSfGUKhQ/2X3mEN2ZSKwasQHe', 'Carol', 'Miller', 1, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP);

-- Get User IDs for reference
DO $$
DECLARE
    author1_id INTEGER;
    author2_id INTEGER;
    subscriber1_id INTEGER;
    subscriber2_id INTEGER;
    subscriber3_id INTEGER;
    post1_id INTEGER;
    post2_id INTEGER;
    post3_id INTEGER;
    post4_id INTEGER;
BEGIN
    -- Get user IDs
    SELECT "Id" INTO author1_id FROM "Users" WHERE "Username" = 'author1';
    SELECT "Id" INTO author2_id FROM "Users" WHERE "Username" = 'author2';
    SELECT "Id" INTO subscriber1_id FROM "Users" WHERE "Username" = 'subscriber1';
    SELECT "Id" INTO subscriber2_id FROM "Users" WHERE "Username" = 'subscriber2';
    SELECT "Id" INTO subscriber3_id FROM "Users" WHERE "Username" = 'subscriber3';

    -- Add sample posts for author1
    INSERT INTO "Posts" ("Title", "Slug", "Summary", "Content", "Status", "AuthorId", "ViewCount", "LikeCount", "CreatedAt", "UpdatedAt", "PublishedAt")
    VALUES 
    ('Getting Started with ASP.NET Core', 'getting-started-with-asp-net-core', 
    'A beginner''s guide to ASP.NET Core development',
    'ASP.NET Core is a cross-platform, high-performance, open-source framework for building modern, cloud-based, Internet-connected applications. This post will guide you through setting up your first ASP.NET Core application and understanding the basic concepts.

## What is ASP.NET Core?

ASP.NET Core is a redesign of ASP.NET 4.x with architectural changes that result in a leaner, more modular framework. Some advantages of ASP.NET Core include:

- Cross-platform capability
- Built-in dependency injection
- Modular HTTP request pipeline
- Unified MVC and Web API frameworks
- Open-source and community-focused

## Setting Up Your Environment

To get started with ASP.NET Core, you need to install the .NET SDK. Visit the official [.NET download page](https://dotnet.microsoft.com/download) and follow the instructions for your operating system.

Once installed, verify your installation by opening a terminal or command prompt and running:

```bash
dotnet --version
```

## Creating Your First Project

Let''s create a simple web application using the command line:

```bash
dotnet new web -o MyFirstApp
cd MyFirstApp
```

This creates a new web application in the MyFirstApp directory. Let''s run it:

```bash
dotnet run
```

Navigate to `http://localhost:5000` in your browser, and you should see your application running!

## Understanding the Project Structure

Let''s look at the files created:

- `Program.cs`: The entry point for the application
- `Startup.cs`: Configures services and the app''s request pipeline
- `MyFirstApp.csproj`: Contains project configuration

## Next Steps

From here, you can explore more complex topics like:

- Adding MVC for structured web applications
- Working with databases using Entity Framework Core
- Creating RESTful APIs
- Authentication and authorization

I hope this helps you get started with ASP.NET Core development!',
    1, author1_id, 120, 3, CURRENT_TIMESTAMP - INTERVAL '10 days', CURRENT_TIMESTAMP - INTERVAL '10 days', CURRENT_TIMESTAMP - INTERVAL '10 days');

    INSERT INTO "Posts" ("Title", "Slug", "Summary", "Content", "Status", "AuthorId", "ViewCount", "LikeCount", "CreatedAt", "UpdatedAt", "PublishedAt")
    VALUES 
    ('Understanding Entity Framework Core', 'understanding-entity-framework-core', 
    'A deep dive into EF Core ORM for .NET applications',
    'Entity Framework Core (EF Core) is a lightweight, extensible, open-source, and cross-platform version of Entity Framework, Microsoft''s popular Object-Relational Mapping (ORM) framework for .NET. This post will help you understand how to use EF Core effectively in your applications.

## What is Entity Framework Core?

EF Core is an ORM that enables .NET developers to work with a database using .NET objects. It eliminates the need for most of the data-access code developers usually need to write. With EF Core, you can:

- Map your domain classes to database tables
- Query and manipulate data using LINQ
- Track changes automatically
- Save changes to the database
- Handle concurrency

## Getting Started with EF Core

First, you need to install the necessary packages. In a .NET Core project, you can use the following command:

```bash
dotnet add package Microsoft.EntityFrameworkCore
# Add a database provider - for example, SQL Server:
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
```

## Creating Your Data Model

A data model in EF Core consists of entity classes and a context object that represents a session with the database. Here''s a simple example:

```csharp
// Entity class
public class Blog
{
    public int BlogId { get; set; }
    public string Url { get; set; }
    public List<Post> Posts { get; set; }
}

public class Post
{
    public int PostId { get; set; }
    public string Title { get; set; }
    public string Content { get; set; }
    public int BlogId { get; set; }
    public Blog Blog { get; set; }
}

// DbContext
public class BloggingContext : DbContext
{
    public DbSet<Blog> Blogs { get; set; }
    public DbSet<Post> Posts { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer("Connection string here");
    }
}
```

## Performing Database Operations

Now you can perform CRUD operations:

```csharp
// Create
using (var context = new BloggingContext())
{
    var blog = new Blog { Url = "https://example.com" };
    context.Blogs.Add(blog);
    context.SaveChanges();
}

// Read
using (var context = new BloggingContext())
{
    var blogs = context.Blogs.Include(b => b.Posts).ToList();
}

// Update
using (var context = new BloggingContext())
{
    var blog = context.Blogs.Find(1);
    blog.Url = "https://updated-example.com";
    context.SaveChanges();
}

// Delete
using (var context = new BloggingContext())
{
    var blog = context.Blogs.Find(1);
    context.Blogs.Remove(blog);
    context.SaveChanges();
}
```

## Migrations

EF Core can automatically create and update your database schema based on your model changes:

```bash
dotnet ef migrations add InitialCreate
dotnet ef database update
```

## Conclusion

Entity Framework Core is a powerful tool for .NET developers that simplifies data access code while providing flexibility and performance. As you become more comfortable with EF Core, you''ll find it enables you to focus more on your business logic and less on data access plumbing.',
    1, author1_id, 95, 2, CURRENT_TIMESTAMP - INTERVAL '7 days', CURRENT_TIMESTAMP - INTERVAL '7 days', CURRENT_TIMESTAMP - INTERVAL '7 days');

    -- Add sample posts for author2
    INSERT INTO "Posts" ("Title", "Slug", "Summary", "Content", "Status", "AuthorId", "ViewCount", "LikeCount", "CreatedAt", "UpdatedAt", "PublishedAt")
    VALUES 
    ('PostgreSQL Best Practices', 'postgresql-best-practices', 
    'Tips and tricks for optimizing PostgreSQL databases',
    'PostgreSQL is a powerful, open-source object-relational database system that has earned a strong reputation for reliability, feature robustness, and performance. In this post, we''ll explore some best practices that can help you get the most out of PostgreSQL.

## Database Design Best Practices

### Use Appropriate Data Types

Choose the most appropriate data types for your columns:

- Use `TEXT` for variable-length strings instead of `VARCHAR(n)` unless you need to enforce a maximum length
- Use `UUID` for globally unique identifiers
- Use `JSONB` instead of `JSON` for better performance and indexing capabilities
- Use `TIMESTAMP WITH TIME ZONE` to store timestamps with timezone information

### Normalization

- Follow normalization principles to reduce data redundancy
- Consider denormalization strategically for read-heavy workloads
- Use foreign keys to maintain referential integrity

### Indexing Strategy

- Create indexes on columns used in WHERE, JOIN, and ORDER BY clauses
- Use composite indexes for multi-column conditions
- Consider partial indexes for filtered queries
- Use GIN indexes for full-text search or JSONB data
- Don''t over-index - each index adds overhead to write operations

## Performance Optimization

### Query Optimization

- Use EXPLAIN ANALYZE to understand query execution plans
- Avoid SELECT * and only request columns you need
- Use LIMIT with ORDER BY for ranking queries
- Consider materialized views for complex, frequently-run queries

```sql
EXPLAIN ANALYZE
SELECT user_id, username 
FROM users 
WHERE last_login > ''2023-01-01''
ORDER BY last_login DESC 
LIMIT 10;
```

### Connection Management

- Use connection pooling to avoid the overhead of establishing new connections
- Set appropriate connection timeouts
- Monitor active connections to detect leaks

### Regular Maintenance

- Run VACUUM regularly to reclaim space and update statistics
- Use ANALYZE to update the query planner statistics
- Consider setting up autovacuum with appropriate settings

```sql
-- Manual vacuum and analyze
VACUUM ANALYZE table_name;

-- Check bloat in tables
SELECT
  schemaname, 
  tablename,
  pg_size_pretty(pg_total_relation_size(schemaname || ''.'' || tablename)) as total_size,
  pg_size_pretty(pg_relation_size(schemaname || ''.'' || tablename)) as table_size,
  pg_size_pretty(pg_total_relation_size(schemaname || ''.'' || tablename) - pg_relation_size(schemaname || ''.'' || tablename)) as bloat_size
FROM pg_tables
WHERE schemaname NOT IN (''pg_catalog'', ''information_schema'')
ORDER BY pg_total_relation_size(schemaname || ''.'' || tablename) DESC
LIMIT 10;
```

## Security Best Practices

### User Management

- Use role-based access control
- Follow the principle of least privilege
- Use password policies and consider using SCRAM authentication

### Network Security

- Configure pg_hba.conf carefully to restrict access
- Use SSL/TLS for encrypted connections
- Consider using a firewall to restrict access to the PostgreSQL port

### Data Protection

- Encrypt sensitive data at rest
- Regularly backup your database
- Implement and test a disaster recovery plan

## Conclusion

PostgreSQL is a robust database system that can handle a wide variety of workloads efficiently. By following these best practices, you can ensure that your PostgreSQL deployment is performant, secure, and maintainable. Remember that these are general guidelines - always evaluate them in the context of your specific application and requirements.',
    1, author2_id, 75, 1, CURRENT_TIMESTAMP - INTERVAL '5 days', CURRENT_TIMESTAMP - INTERVAL '5 days', CURRENT_TIMESTAMP - INTERVAL '5 days');

    INSERT INTO "Posts" ("Title", "Slug", "Summary", "Content", "Status", "AuthorId", "ViewCount", "LikeCount", "CreatedAt", "UpdatedAt")
    VALUES 
    ('Upcoming Features in C# 12', 'upcoming-features-in-csharp-12', 
    'A preview of new features coming to C# 12',
    'C# continues to evolve with each new version, adding features that make coding more productive, expressive, and enjoyable. In this post, we''ll explore some of the anticipated features coming to C# 12.

## Primary Constructors for All Types

Primary constructors, which were introduced for record types in C# 9, are being extended to all class and struct types in C# 12. This allows for more concise code:

```csharp
// Before C# 12
public class Person
{
    private readonly string name;
    private readonly int age;

    public Person(string name, int age)
    {
        this.name = name;
        this.age = age;
    }

    public string Name => name;
    public int Age => age;
}

// With C# 12
public class Person(string name, int age)
{
    public string Name => name;
    public int Age => age;
}
```

## Collection Expressions

C# 12 introduces a new concise syntax for creating collections:

```csharp
// Before C# 12
var numbers = new List<int> { 1, 2, 3, 4, 5 };
var matrix = new int[,] { { 1, 2 }, { 3, 4 } };

// With C# 12
var numbers = [1, 2, 3, 4, 5];
var matrix = [[1, 2], [3, 4]];
```

This syntax works with arrays, spans, and any collection type that has appropriate construction or initialization patterns.

## Discriminated Unions

C# 12 may introduce a form of discriminated unions, which are particularly useful for representing data that can be one of several distinct types:

```csharp
// Potential syntax in C# 12
union Shape
{
    Circle(double Radius),
    Rectangle(double Width, double Height),
    Triangle(double Base, double Height)
}

// Usage
Shape shape = new Circle(5);
double area = shape switch
{
    Circle c => Math.PI * c.Radius * c.Radius,
    Rectangle r => r.Width * r.Height,
    Triangle t => 0.5 * t.Base * t.Height,
    _ => throw new ArgumentException("Unknown shape")
};
```

## Enhanced Pattern Matching

Pattern matching continues to be enhanced in C# 12 with more powerful and expressive patterns:

```csharp
// New pattern matching capabilities
object obj = "Hello, World!";

if (obj is string { Length: > 10 and < 20 } s)
{
    Console.WriteLine($"String with length between 10 and 20: {s}");
}

// Potential new pattern for checking if a value appears in a collection
if (someValue is in [1, 2, 3, 4, 5])
{
    Console.WriteLine("Value is in the specified collection");
}
```

## Semi-static Type Checking with roles

C# 12 might introduce "roles", a form of structural typing that allows different types to be treated as equivalent if they have the same shape:

```csharp
// Potential syntax
role ILogger
{
    void Log(string message);
}

// Types implement the role implicitly if they have the right shape
class ConsoleLogger 
{
    public void Log(string message) => Console.WriteLine(message);
}

// Usage
void LogSomething(ILogger logger)
{
    logger.Log("Something happened");
}

var logger = new ConsoleLogger();
LogSomething(logger); // This works even though ConsoleLogger doesn't explicitly implement ILogger
```

## Conclusion

C# 12 promises to bring a range of exciting new features that will make the language more expressive and productive. While some of these features are still in the proposal stage and may change before release, they give us a glimpse of the direction in which the language is evolving.

Stay tuned for the official release of C# 12, and be sure to check the official C# language design repository for the most up-to-date information on upcoming features.',
    0, author2_id, 0, 0, CURRENT_TIMESTAMP - INTERVAL '2 days', CURRENT_TIMESTAMP - INTERVAL '2 days');

    -- Save post IDs for reference
    SELECT currval(pg_get_serial_sequence('"Posts"', 'Id')) INTO post1_id;
    post1_id := post1_id - 3;
    post2_id := post1_id + 1;
    post3_id := post1_id + 2;
    post4_id := post1_id + 3;

    -- Add post tags
    INSERT INTO "PostTags" ("PostId", "TagId")
    VALUES 
    (post1_id, 1), -- Technology
    (post1_id, 6), -- .NET
    (post1_id, 7), -- C#
    (post2_id, 1), -- Technology
    (post2_id, 2), -- Programming
    (post2_id, 4), -- Database
    (post2_id, 6), -- .NET
    (post3_id, 1), -- Technology
    (post3_id, 4), -- Database
    (post3_id, 8), -- PostgreSQL
    (post4_id, 2), -- Programming
    (post4_id, 7); -- C#

    -- Add subscriptions
    INSERT INTO "Subscriptions" ("SubscriberId", "AuthorId", "CreatedAt")
    VALUES 
    (subscriber1_id, author1_id, CURRENT_TIMESTAMP - INTERVAL '15 days'),
    (subscriber2_id, author1_id, CURRENT_TIMESTAMP - INTERVAL '12 days'),
    (subscriber3_id, author1_id, CURRENT_TIMESTAMP - INTERVAL '10 days'),
    (subscriber1_id, author2_id, CURRENT_TIMESTAMP - INTERVAL '8 days'),
    (subscriber3_id, author2_id, CURRENT_TIMESTAMP - INTERVAL '5 days');

    -- Add likes
    INSERT INTO "Likes" ("UserId", "PostId", "CreatedAt")
    VALUES 
    (subscriber1_id, post1_id, CURRENT_TIMESTAMP - INTERVAL '9 days'),
    (subscriber2_id, post1_id, CURRENT_TIMESTAMP - INTERVAL '8 days'),
    (subscriber3_id, post1_id, CURRENT_TIMESTAMP - INTERVAL '7 days'),
    (subscriber1_id, post2_id, CURRENT_TIMESTAMP - INTERVAL '6 days'),
    (subscriber2_id, post2_id, CURRENT_TIMESTAMP - INTERVAL '5 days'),
    (subscriber1_id, post3_id, CURRENT_TIMESTAMP - INTERVAL '3 days');

END $$;

-- Final verification
SELECT COUNT(*) AS "User Count" FROM "Users";
SELECT COUNT(*) AS "Post Count" FROM "Posts";
SELECT COUNT(*) AS "Published Post Count" FROM "Posts" WHERE "Status" = 1;
SELECT COUNT(*) AS "Tag Count" FROM "Tags";
SELECT COUNT(*) AS "PostTag Count" FROM "PostTags";
SELECT COUNT(*) AS "Subscription Count" FROM "Subscriptions";
SELECT COUNT(*) AS "Like Count" FROM "Likes";

-- Sample queries to verify data
SELECT u."Username", COUNT(p."Id") AS "Post Count" 
FROM "Users" u
LEFT JOIN "Posts" p ON u."Id" = p."AuthorId"
GROUP BY u."Username";

SELECT p."Title", COUNT(l."Id") AS "Like Count" 
FROM "Posts" p
LEFT JOIN "Likes" l ON p."Id" = l."PostId"
GROUP BY p."Title";

SELECT u."Username", COUNT(s."Id") AS "Subscription Count" 
FROM "Users" u
LEFT JOIN "Subscriptions" s ON u."Id" = s."SubscriberId"
GROUP BY u."Username";
