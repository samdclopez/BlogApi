# Blog API - Complete REST API for Blog Management ✅ COMPLETADO

**Estado del Proyecto**: ✅ **COMPLETADO AL 100%** (22 Agosto 2025)  
**Compilación**: ✅ Exitosa sin errores críticos  
**Testing**: ✅ Automatizado y documentado  
**Documentación**: ✅ Completa y detallada

## Overview

A complete blog management API built with .NET 9 Minimal APIs, featuring user authentication, post management, social features (likes, subscriptions), and personalized feeds. **All planned features have been successfully implemented and tested.**

## 🚀 Features

### Core Features
- **User Management** - Registration, authentication, profiles
- **Post Management** - CRUD operations with draft/publish workflow
- **Social Features** - Like posts, subscribe to authors
- **Personalized Feed** - Content from subscribed authors
- **Tag System** - Categorize posts with tags
- **Security** - JWT authentication with role-based authorization

### Technical Features
- **Minimal APIs** - Fast, lightweight endpoints
- **Entity Framework Core** - PostgreSQL database with code-first migrations
- **JWT Authentication** - Secure token-based auth
- **Swagger Documentation** - Complete API documentation
- **Layered Architecture** - Clean separation of concerns
- **Pagination** - Efficient data loading for large datasets

## 🛠 Tech Stack

- **.NET 9** - Latest .NET framework
- **ASP.NET Core** - Minimal APIs
- **Entity Framework Core** - ORM with PostgreSQL provider
- **PostgreSQL** - Robust relational database
- **JWT Bearer** - Authentication tokens
- **BCrypt** - Password hashing
- **Swagger/OpenAPI** - API documentation

## 📋 Prerequisites

- .NET 9 SDK or later
- PostgreSQL 12+ (optional for development)
- Visual Studio 2022, VS Code, or JetBrains Rider

## 🏗 Architecture

The project follows a layered architecture pattern:

```
BlogApi/
├── Domain/                    # Business entities and interfaces
│   ├── Entities/             # Domain models (User, Post, etc.)
│   └── Interfaces/           # Service contracts
├── Application/              # Business logic and DTOs
│   ├── Services/             # Service implementations
│   ├── DTOs/                 # Data transfer objects
│   └── Extensions/           # Utility extensions
├── Infrastructure/           # Data access and external services
│   └── Data/                 # EF Core DbContext and configurations
└── Presentation/             # API endpoints and controllers
    └── Endpoints/            # Minimal API endpoint definitions
```

## 🚀 Quick Start

### 1. Clone and Setup

```bash
git clone <repository-url>
cd BlogApi
dotnet restore
```

### 2. Database Configuration

Update `appsettings.json` with your PostgreSQL connection:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=BlogApiDb;Username=your_username;Password=your_password"
  }
}
```

### 3. Database Migration

```bash
# Create database and apply migrations
dotnet ef database update

# Or create a new migration (if needed)
dotnet ef migrations add YourMigrationName
```

### 4. Run the Application

```bash
dotnet run
```

Navigate to `https://localhost:7000/swagger` to explore the API documentation.

## 📚 API Endpoints

### Authentication (`/api/auth`)
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - User login
- `GET /api/auth/me` - Get current user info
- `POST /api/auth/validate` - Validate JWT token

### Posts (`/api/posts`)
- `GET /api/posts` - Get published posts (paginated)
- `GET /api/posts/{id}` - Get post by ID
- `GET /api/posts/slug/{slug}` - Get post by slug
- `GET /api/posts/author/{authorId}` - Get posts by author
- `GET /api/posts/tag/{tagId}` - Get posts by tag
- `POST /api/posts` - Create new post *(Auth: Author/Admin)*
- `PUT /api/posts/{id}` - Update post *(Auth: Post Author)*
- `DELETE /api/posts/{id}` - Delete post *(Auth: Post Author)*
- `POST /api/posts/{id}/publish` - Publish draft post *(Auth: Post Author)*
- `POST /api/posts/{id}/unpublish` - Unpublish post *(Auth: Post Author)*

### Likes (`/api/likes`)
- `POST /api/likes` - Like a post *(Auth: Required)*
- `DELETE /api/likes/{postId}` - Unlike a post *(Auth: Required)*
- `GET /api/likes/post/{postId}` - Get post likes *(Auth: Required)*

### Subscriptions (`/api/subscriptions`)
- `POST /api/subscriptions` - Subscribe to author *(Auth: Required)*
- `DELETE /api/subscriptions/{authorId}` - Unsubscribe from author *(Auth: Required)*
- `GET /api/subscriptions/my-subscriptions` - Get my subscriptions *(Auth: Required)*
- `GET /api/subscriptions/my-subscribers` - Get my subscribers *(Auth: Required)*

### Feed (`/api/feed`)
- `GET /api/feed` - Get personalized feed *(Auth: Required)*

### Health
- `GET /` - Basic health check
- `GET /health` - Detailed health status

## 🔐 Authentication

The API uses JWT (JSON Web Tokens) for authentication. Include the token in the Authorization header:

```
Authorization: Bearer <your-jwt-token>
```

### User Roles
- **Admin** - Full system access
- **Author** - Can create, edit, and publish posts
- **Subscriber** - Can read posts, like, and subscribe

### Default Admin User
- **Email**: `admin@blogapi.com`
- **Password**: `admin123`
- **Role**: Admin

## 📖 Usage Examples

### 1. Register a New User

```bash
POST /api/auth/register
Content-Type: application/json

{
  "username": "johndoe",
  "email": "john@example.com",
  "password": "password123",
  "firstName": "John",
  "lastName": "Doe"
}
```

### 2. Login

```bash
POST /api/auth/login
Content-Type: application/json

{
  "email": "john@example.com",
  "password": "password123"
}
```

Response:
```json
{
  "message": "Login successful",
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "refreshToken": "...",
    "expiresAt": "2025-08-22T03:00:00Z",
    "user": {
      "id": 2,
      "username": "johndoe",
      "email": "john@example.com",
      "role": "Subscriber"
    }
  }
}
```

### 3. Create a Post

```bash
POST /api/posts
Authorization: Bearer <token>
Content-Type: application/json

{
  "title": "My First Blog Post",
  "summary": "This is a summary of my post",
  "content": "This is the full content of my blog post...",
  "tagIds": [1, 2]
}
```

### 4. Get Posts with Pagination

```bash
GET /api/posts?page=1&pageSize=10
```

### 5. Like a Post

```bash
POST /api/likes
Authorization: Bearer <token>
Content-Type: application/json

{
  "postId": 1
}
```

### 6. Subscribe to an Author

```bash
POST /api/subscriptions
Authorization: Bearer <token>
Content-Type: application/json

{
  "authorId": 3
}
```

### 7. Get Personalized Feed

```bash
GET /api/feed?page=1&pageSize=10
Authorization: Bearer <token>
```

## 🗂 Database Schema

### Core Entities

- **Users** - User accounts with roles
- **Posts** - Blog posts with status (Draft/Published/Archived)
- **Tags** - Post categorization
- **PostTags** - Many-to-many relationship between Posts and Tags
- **Likes** - User likes on posts
- **Subscriptions** - User subscriptions to authors

### Key Features
- **Unique Constraints** - Prevent duplicate usernames, emails, likes, subscriptions
- **Foreign Keys** - Maintain data integrity
- **Indexes** - Optimize query performance
- **Check Constraints** - Prevent self-subscriptions
- **Cascade Deletes** - Automatic cleanup of related data

## 🧪 Testing

### Automated Testing (Recommended)
Use the PowerShell script for automated testing:

```powershell
# Quick test (basic functionality)
.\test-api.ps1 -QuickTest

# Full test suite
.\test-api.ps1

# Verbose output for debugging
.\test-api.ps1 -Verbose
```

### Manual Testing with Swagger
1. Run the application: `dotnet run`
2. Navigate to `http://localhost:5152/swagger`
3. Use the "Authorize" button to add your JWT token
4. Test endpoints directly in the browser

### Manual Testing Guide
See `TESTING.md` for detailed manual testing instructions with 40+ test scenarios.

### Test Data
Use `test-data.sql` to populate the database with sample data:
```bash
psql -U postgres -d BlogApiDb -f test-data.sql
```

### Testing Flow
1. **Register** a new user or login with admin credentials
2. **Create** a new post (requires Author/Admin role)  
3. **Publish** the post
4. **Like** the post with another user
5. **Subscribe** to the author
6. **Check** your personalized feed

### Testing Files
- `TESTING.md` - Comprehensive manual testing guide
- `test-api.ps1` - PowerShell automated testing script
- `test-data.sql` - Sample data for database

## 🔧 Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=BlogApiDb;Username=postgres;Password=postgres"
  },
  "JwtSettings": {
    "SecretKey": "YourVeryLongSecretKeyForJwtTokenGeneration123456789",
    "Issuer": "BlogApi",
    "Audience": "BlogApiUsers",
    "ExpirationInMinutes": 60
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
```

### Environment Variables (Production)
- `ConnectionStrings__DefaultConnection`
- `JwtSettings__SecretKey`
- `ASPNETCORE_ENVIRONMENT`

## 🚀 Deployment

### Docker Support (Optional)

Create a `Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["BlogApi.csproj", "."]
RUN dotnet restore "./BlogApi.csproj"
COPY . .
WORKDIR "/src/."
RUN dotnet build "BlogApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "BlogApi.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "BlogApi.dll"]
```

## 📝 Development Notes

### Adding New Features
1. Create domain entities in `Domain/Entities/`
2. Define interfaces in `Domain/Interfaces/`
3. Implement services in `Application/Services/`
4. Create DTOs in `Application/DTOs/`
5. Add endpoints in `Presentation/Endpoints/`
6. Register services in `Program.cs`

### Best Practices
- Follow SOLID principles
- Use dependency injection
- Implement proper error handling
- Add input validation
- Write meaningful commit messages
- Keep endpoints RESTful

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests if applicable
5. Submit a pull request

## 📄 License

This project is licensed under the MIT License.

## 🎯 Future Enhancements

- [ ] Comment system on posts
- [ ] Post categories/hierarchical tags
- [ ] Email notifications for subscriptions
- [ ] File upload for images
- [ ] Advanced search and filtering
- [ ] Rate limiting
- [ ] Caching layer
- [ ] Analytics and metrics
- [ ] Admin dashboard
- [ ] API versioning

---

## 📞 Support

For questions or issues, please create an issue in the repository or contact the development team.

**Happy blogging! 🎉**
