# Blog API - Guía de Desarrollo

Esta guía documenta todo el proceso de desarrollo del Blog API, desde la configuración inicial hasta las pruebas finales.

---

## 📋 Tabla de Contenidos

- [Overview del Proyecto](#overview-del-proyecto)
- [Arquitectura](#arquitectura)
- [Tecnologías Utilizadas](#tecnologías-utilizadas)
- [Stages de Desarrollo](#stages-de-desarrollo)
- [Configuración del Entorno](#configuración-del-entorno)
- [Comandos Útiles](#comandos-útiles)
- [Testing](#testing)
- [Notas de Desarrollo](#notas-de-desarrollo)

---

## 🎯 Overview del Proyecto

Blog API es una aplicación web RESTful construida con ASP.NET Core 8 que implementa un sistema completo de blog con:

- **Gestión de usuarios** con roles (Admin, Author, Subscriber)
- **Autenticación JWT** segura
- **Sistema de posts** con borradores y publicación
- **Funciones sociales** (likes, suscripciones)
- **Feed personalizado** para usuarios
- **Sistema de etiquetas** para categorización
- **Base de datos PostgreSQL** con Entity Framework Core

---

## 🏗️ Arquitectura

El proyecto sigue los principios de **Clean Architecture** con separación clara de responsabilidades:

```
BlogApi/
├── Domain/              # Entidades del negocio
│   ├── Entities/        # Models principales
│   └── Enums/           # Enumeraciones
├── Application/         # Lógica de aplicación
│   ├── DTOs/            # Data Transfer Objects
│   ├── Interfaces/      # Contratos de servicios
│   └── Services/        # Implementaciones de servicios
├── Infrastructure/      # Acceso a datos y servicios externos
│   ├── Data/            # Entity Framework Context
│   └── Services/        # Servicios de infraestructura
└── Presentation/        # Capa de presentación
    └── Endpoints/       # Minimal API endpoints
```

---

## 🛠️ Tecnologías Utilizadas

### Backend
- **ASP.NET Core 8** - Framework web
- **Entity Framework Core** - ORM
- **PostgreSQL** - Base de datos
- **Npgsql** - Driver de PostgreSQL
- **BCrypt** - Hash de contraseñas
- **JWT (JsonWebToken)** - Autenticación
- **Swashbuckle** - Documentación API (Swagger)

### Desarrollo y Testing
- **PowerShell** - Scripts de testing automatizado
- **Swagger UI** - Testing interactivo de API
- **SQL Scripts** - Datos de prueba

---

## 📈 Stages de Desarrollo

### 🚀 Stage 1: Setup Inicial (COMPLETADO)

#### Configuración del Proyecto
- ✅ Proyecto ASP.NET Core 8 Web API creado
- ✅ Estructura de carpetas Clean Architecture implementada
- ✅ Paquetes NuGet instalados:
  - `Microsoft.EntityFrameworkCore`
  - `Microsoft.EntityFrameworkCore.Tools`
  - `Npgsql.EntityFrameworkCore.PostgreSQL`
  - `Microsoft.AspNetCore.Authentication.JwtBearer`
  - `BCrypt.Net-Next`
  - `Swashbuckle.AspNetCore`

#### Archivos de Configuración
- ✅ `appsettings.json` configurado con connection string PostgreSQL
- ✅ `Program.cs` configurado con servicios básicos

---

### 🗄️ Stage 2: Entity Framework y Modelos (COMPLETADO)

#### Entidades del Dominio
- ✅ `User` - Usuario del sistema con roles
- ✅ `Post` - Artículos del blog con estados
- ✅ `Tag` - Etiquetas para categorización
- ✅ `PostTag` - Relación many-to-many posts-tags
- ✅ `Like` - Sistema de likes
- ✅ `Subscription` - Suscripciones entre usuarios

#### Configuración de Base de Datos
- ✅ `BlogDbContext` implementado con configuraciones
- ✅ Seed data configurado (usuario admin)
- ✅ Migraciones y base de datos creadas

#### Enums y Tipos
```csharp
public enum UserRole { Subscriber = 1, Author = 2, Admin = 3 }
public enum PostStatus { Draft = 0, Published = 1 }
```

---

### 🔐 Stage 3: Autenticación JWT (COMPLETADO)

#### Servicios de Autenticación
- ✅ `IAuthService` - Interface del servicio
- ✅ `AuthService` - Implementación con BCrypt y JWT
- ✅ Registro de usuarios con validación
- ✅ Login con generación de tokens JWT
- ✅ Validación de tokens y obtención de usuario actual

#### Configuración JWT
```json
{
  "JwtSettings": {
    "SecretKey": "super-secret-key-for-blog-api-authentication-and-authorization-system",
    "Issuer": "BlogApi",
    "Audience": "BlogApiUsers",
    "ExpirationHours": 1
  }
}
```

#### Endpoints de Auth
- `POST /api/auth/register` - Registro de usuarios
- `POST /api/auth/login` - Login y obtención de token
- `GET /api/auth/me` - Perfil del usuario autenticado

---

### 🏗️ Stage 4: Servicios y Endpoints REST (COMPLETADO)

#### DTOs Implementados
- ✅ `PostDto`, `CreatePostDto`, `UpdatePostDto` - Posts
- ✅ `UserProfileDto` - Perfiles de usuario
- ✅ `LikeDto`, `CreateLikeDto` - Sistema de likes
- ✅ `SubscriptionDto`, `CreateSubscriptionDto` - Suscripciones
- ✅ `PaginatedResponse<T>` - Respuestas paginadas

#### Servicios de Aplicación
- ✅ `PostService` - CRUD completo de posts, publicación/despublicación
- ✅ `LikeService` - Gestión de likes/unlikes con contadores
- ✅ `SubscriptionService` - Suscripciones con validaciones

#### Endpoints REST Implementados

##### Posts API (`/api/posts`)
- `GET /api/posts` - Lista posts publicados (paginado)
- `GET /api/posts/{id}` - Post por ID (incrementa views)
- `GET /api/posts/slug/{slug}` - Post por slug
- `POST /api/posts` - Crear post (requiere rol Author)
- `PUT /api/posts/{id}` - Actualizar post (solo autor)
- `DELETE /api/posts/{id}` - Eliminar post (solo autor)
- `POST /api/posts/{id}/publish` - Publicar post
- `POST /api/posts/{id}/unpublish` - Despublicar post
- `GET /api/posts/author/{authorId}` - Posts por autor
- `GET /api/posts/tag/{tagId}` - Posts por etiqueta

##### Likes API (`/api/likes`)
- `POST /api/likes` - Dar like a un post
- `DELETE /api/likes/{postId}` - Quitar like
- `GET /api/likes/post/{postId}` - Likes de un post

##### Subscriptions API (`/api/subscriptions`)
- `POST /api/subscriptions` - Suscribirse a autor
- `DELETE /api/subscriptions/{authorId}` - Desuscribirse
- `GET /api/subscriptions/my-subscriptions` - Mis suscripciones
- `GET /api/subscriptions/my-subscribers` - Mis suscriptores

##### Feed API (`/api/feed`)
- `GET /api/feed` - Feed personalizado del usuario (posts de autores suscritos)

#### Características de Seguridad
- ✅ Autenticación JWT requerida en endpoints protegidos
- ✅ Autorización por roles (Author para crear posts)
- ✅ Validación de propiedad (solo autor puede editar sus posts)
- ✅ Manejo seguro de errores (no revelar información sensible)

---

### 🧪 Stage 5: Testing y Documentación (COMPLETADO)

#### Archivos de Testing Creados

1. **TESTING.md** - Guía completa de testing manual
   - Más de 40 escenarios de prueba estructurados
   - Checklist paso a paso para cada funcionalidad
   - Ejemplos de JSON para todas las APIs
   - Casos de error y validación de seguridad

2. **test-api.ps1** - Script automatizado de pruebas
   - Script PowerShell para pruebas automatizadas
   - Soporte para quick test mode (`-QuickTest`)
   - Modo verbose para debugging (`-Verbose`)
   - Reporte automático de resultados

3. **test-data.sql** - Datos de prueba para la base de datos
   - Script SQL para poblar la BD con datos de ejemplo
   - 5 usuarios de prueba (2 autores, 3 suscriptores)
   - 4 posts de ejemplo con contenido real
   - 8 tags temáticos
   - Suscripciones y likes de ejemplo

#### Categorías de Testing Implementadas

✅ **Health Checks**
- Endpoint básico de salud
- Endpoint detallado de salud

✅ **Autenticación y Autorización**
- Registro de usuarios
- Login con credenciales válidas/inválidas
- Validación de JWT tokens
- Acceso a endpoints protegidos
- Roles y permisos

✅ **Gestión de Posts**
- Creación de posts (solo autores)
- Publicación/despublicación
- Actualización (solo propietario)
- Consulta por ID, slug, autor, tag
- Control de acceso y seguridad

✅ **Funciones Sociales**
- Sistema de likes/unlikes
- Suscripciones a autores
- Manejo de duplicados
- Contadores automáticos

✅ **Sistema de Feed**
- Feed personalizado por suscripciones
- Paginación del feed
- Feed vacío sin suscripciones

✅ **Manejo de Errores**
- Tokens JWT inválidos
- Endpoints inexistentes
- Payloads malformados
- Códigos de status HTTP correctos

---

## ⚙️ Configuración del Entorno

### Requisitos
- .NET 8 SDK
- PostgreSQL 12+
- Editor/IDE (Visual Studio, VS Code, Rider)

### Setup Inicial
```bash
# 1. Clonar/crear el proyecto
# 2. Restaurar paquetes
dotnet restore

# 3. Configurar base de datos PostgreSQL
# Actualizar connection string en appsettings.json

# 4. Ejecutar migraciones
dotnet ef database update

# 5. Ejecutar la aplicación
dotnet run
```

### Configuración appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Database=BlogApiDb;Username=postgres;Password=tu_password"
  },
  "JwtSettings": {
    "SecretKey": "super-secret-key-for-blog-api-authentication-and-authorization-system",
    "Issuer": "BlogApi",
    "Audience": "BlogApiUsers",
    "ExpirationHours": 1
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

---

## 🚀 Comandos Útiles para Desarrollo

```bash
# Compilar el proyecto
dotnet build

# Ejecutar la aplicación
dotnet run

# Crear migración de base de datos
dotnet ef migrations add <NombreMigracion>

# Aplicar migraciones
dotnet ef database update

# Ver swagger UI
# Navegar a: https://localhost:7000/swagger
```

---

## 🧪 Testing

### Testing Manual con Swagger
```bash
# 1. Ejecutar la aplicación
dotnet run

# 2. Abrir Swagger UI
# Navegar a: https://localhost:7000/swagger

# 3. Seguir la guía en TESTING.md
```

### Testing Automatizado
```powershell
# Prueba rápida (solo auth y health checks)
.\test-api.ps1 -QuickTest

# Prueba completa
.\test-api.ps1

# Prueba con output detallado
.\test-api.ps1 -Verbose

# Personalizar URL base
.\test-api.ps1 -BaseUrl "http://localhost:5000"
```

### Poblar Base de Datos con Datos de Prueba
```bash
# Conectar a PostgreSQL y ejecutar:
psql -U postgres -d BlogApiDb -f test-data.sql
```

---

## 📝 Notas de Desarrollo

### Configuración General
- La aplicación utiliza Entity Framework Core con PostgreSQL
- JWT tokens expiran en 1 hora
- Solo usuarios con role "Author" pueden crear posts
- Los posts empiezan como "Draft" y deben ser publicados
- Swagger UI está configurado con autenticación JWT
- Hay un usuario admin pre-configurado (admin@blogapi.com / admin123)

### Endpoints de Salud
- `GET /` - Mensaje básico "Blog API is running!"
- `GET /health` - JSON con estado detallado y timestamp

### Arquitectura de Seguridad
- Contraseñas hasheadas con BCrypt (factor 12)
- JWT con claims de usuario y rol
- Autorización basada en roles y políticas
- Validación de propiedad de recursos

### Base de Datos
- PostgreSQL con nombres quoted ("Users", "Posts", etc.)
- Migraciones automáticas de Entity Framework
- Seed data con usuario administrativo
- Índices automáticos en claves foráneas y campos frecuentes

---

## 🎉 Proyecto Completado

El proyecto Blog API ha sido completamente implementado siguiendo el plan original. Todos los stages han sido completados:

1. ✅ **Stage 1**: Setup inicial y configuración del proyecto
2. ✅ **Stage 2**: Configuración de Entity Framework y modelos
3. ✅ **Stage 3**: Implementación de autenticación JWT
4. ✅ **Stage 4**: Implementación de servicios y endpoints REST
5. ✅ **Stage 5**: Testing y documentación

### Estado Final del Proyecto

- **Arquitectura**: Clean Architecture con separación por capas
- **Base de Datos**: PostgreSQL con Entity Framework Core
- **Autenticación**: JWT con roles (Admin, Author, Subscriber)
- **API**: RESTful con documentación Swagger/OpenAPI
- **Testing**: Scripts automatizados y guías manuales
- **Documentación**: Completa y detallada

### Próximos Pasos Sugeridos

1. **Deployment**: Configurar para producción (Docker, Azure, AWS, etc.)
2. **CI/CD**: Pipeline de integración y deployment continuo
3. **Monitoring**: Logging avanzado y métricas de performance
4. **Cache**: Implementar Redis para mejorar performance
5. **Testing**: Unit tests y integration tests con xUnit
6. **Seguridad**: Rate limiting, CORS avanzado, auditoría

**¡El proyecto está listo para uso y desarrollo adicional!** 🚀
