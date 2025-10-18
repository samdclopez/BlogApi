# Testing Guide - Blog API

## Manual Testing Checklist

This guide provides step-by-step instructions for testing all major functionality of the Blog API.

### Prerequisites
1. Application is running: `dotnet run`
2. Swagger UI is accessible: `https://localhost:7000/swagger`
3. Database is connected (optional for basic testing)

---

## 🧪 Test Scenarios

### 1. Health Check Tests

#### ✅ Basic Health Check
- **Endpoint**: `GET /`
- **Expected**: `"Blog API is running!"`
- **Test**: Open browser to `https://localhost:7000`

#### ✅ Detailed Health Check
- **Endpoint**: `GET /health`
- **Expected**: JSON with status and timestamp
- **Test**: Check `https://localhost:7000/health`

---

### 2. Authentication Flow Tests

#### ✅ Test 2.1: User Registration
```bash
POST /api/auth/register
Content-Type: application/json

{
  "username": "testuser1",
  "email": "test1@example.com",
  "password": "password123",
  "firstName": "Test",
  "lastName": "User"
}
```

**Expected Response**: 
- Status: 200 OK
- Contains JWT token and user data
- User role is "Subscriber"

#### ✅ Test 2.2: User Login
```bash
POST /api/auth/login
Content-Type: application/json

{
  "email": "test1@example.com",
  "password": "password123"
}
```

**Expected Response**:
- Status: 200 OK
- Contains JWT token
- Token expires in 1 hour

#### ✅ Test 2.3: Invalid Login
```bash
POST /api/auth/login
Content-Type: application/json

{
  "email": "test1@example.com",
  "password": "wrongpassword"
}
```

**Expected Response**:
- Status: 401 Unauthorized

#### ✅ Test 2.4: Get Current User
```bash
GET /api/auth/me
Authorization: Bearer <token-from-login>
```

**Expected Response**:
- Status: 200 OK
- Contains user profile data

#### ✅ Test 2.5: Admin Login
```bash
POST /api/auth/login
Content-Type: application/json

{
  "email": "admin@blogapi.com",
  "password": "admin123"
}
```

**Expected Response**:
- Status: 200 OK
- User role is "Admin"

---

### 3. Post Management Tests

#### ✅ Test 3.1: Create Post (Subscriber - Should Fail)
```bash
POST /api/posts
Authorization: Bearer <subscriber-token>
Content-Type: application/json

{
  "title": "Test Post",
  "content": "This is test content"
}
```

**Expected Response**:
- Status: 403 Forbidden (Subscriber can't create posts)

#### ✅ Test 3.2: Register Author User
```bash
POST /api/auth/register
Content-Type: application/json

{
  "username": "author1",
  "email": "author@example.com",
  "password": "password123"
}
```

**Manual Step**: Update user role to "Author" in database (for testing)
```sql
UPDATE "Users" SET "Role" = 2 WHERE "Email" = 'author@example.com';
```

#### ✅ Test 3.3: Create Post (Author - Should Work)
```bash
POST /api/posts
Authorization: Bearer <author-token>
Content-Type: application/json

{
  "title": "My First Blog Post",
  "summary": "A summary of my first post",
  "content": "This is the full content of my first blog post. It contains detailed information about various topics.",
  "tagIds": [1, 2]
}
```

**Expected Response**:
- Status: 201 Created
- Post is created with status "Draft"
- Contains post ID and slug

#### ✅ Test 3.4: Get All Posts (Should be Empty)
```bash
GET /api/posts
```

**Expected Response**:
- Status: 200 OK
- Empty posts array (draft posts not shown publicly)

#### ✅ Test 3.5: Publish Post
```bash
POST /api/posts/{post-id}/publish
Authorization: Bearer <author-token>
Content-Type: application/json

{}
```

**Expected Response**:
- Status: 200 OK
- Post status changed to "Published"

#### ✅ Test 3.6: Get All Posts (Should Show Published Post)
```bash
GET /api/posts
```

**Expected Response**:
- Status: 200 OK
- Contains the published post
- Includes author info and tags

#### ✅ Test 3.7: Get Post by ID
```bash
GET /api/posts/{post-id}
```

**Expected Response**:
- Status: 200 OK
- Contains full post details
- View count incremented

#### ✅ Test 3.8: Get Post by Slug
```bash
GET /api/posts/slug/{post-slug}
```

**Expected Response**:
- Status: 200 OK
- Same post data as by ID

#### ✅ Test 3.9: Update Post (Author Only)
```bash
PUT /api/posts/{post-id}
Authorization: Bearer <author-token>
Content-Type: application/json

{
  "title": "Updated Blog Post Title",
  "summary": "Updated summary",
  "content": "This is the updated content of my blog post.",
  "tagIds": [1, 3]
}
```

**Expected Response**:
- Status: 200 OK
- Post details updated
- UpdatedAt timestamp changed

#### ✅ Test 3.10: Update Post (Different User - Should Fail)
```bash
PUT /api/posts/{post-id}
Authorization: Bearer <different-user-token>
Content-Type: application/json

{
  "title": "Trying to update someone else's post"
}
```

**Expected Response**:
- Status: 404 Not Found (security - don't reveal existence)

---

### 4. Social Features Tests

#### ✅ Test 4.1: Like a Post
```bash
POST /api/likes
Authorization: Bearer <subscriber-token>
Content-Type: application/json

{
  "postId": {post-id}
}
```

**Expected Response**:
- Status: 200 OK
- Like created successfully
- Post like count incremented

#### ✅ Test 4.2: Like Same Post Again (Should Return Existing)
```bash
POST /api/likes
Authorization: Bearer <subscriber-token>
Content-Type: application/json

{
  "postId": {post-id}
}
```

**Expected Response**:
- Status: 200 OK
- Returns existing like (no duplicate)

#### ✅ Test 4.3: Get Post Likes
```bash
GET /api/likes/post/{post-id}
Authorization: Bearer <any-token>
```

**Expected Response**:
- Status: 200 OK
- Array of likes with user info

#### ✅ Test 4.4: Unlike Post
```bash
DELETE /api/likes/{post-id}
Authorization: Bearer <subscriber-token>
```

**Expected Response**:
- Status: 200 OK
- Like removed
- Post like count decremented

---

### 5. Subscription Tests

#### ✅ Test 5.1: Subscribe to Author
```bash
POST /api/subscriptions
Authorization: Bearer <subscriber-token>
Content-Type: application/json

{
  "authorId": {author-user-id}
}
```

**Expected Response**:
- Status: 200 OK
- Subscription created

#### ✅ Test 5.2: Subscribe to Self (Should Fail)
```bash
POST /api/subscriptions
Authorization: Bearer <author-token>
Content-Type: application/json

{
  "authorId": {same-author-user-id}
}
```

**Expected Response**:
- Status: 400 Bad Request (can't subscribe to yourself)

#### ✅ Test 5.3: Get My Subscriptions
```bash
GET /api/subscriptions/my-subscriptions
Authorization: Bearer <subscriber-token>
```

**Expected Response**:
- Status: 200 OK
- Array containing subscribed authors

#### ✅ Test 5.4: Get My Subscribers
```bash
GET /api/subscriptions/my-subscribers
Authorization: Bearer <author-token>
```

**Expected Response**:
- Status: 200 OK
- Array containing users subscribed to this author

#### ✅ Test 5.5: Unsubscribe
```bash
DELETE /api/subscriptions/{author-id}
Authorization: Bearer <subscriber-token>
```

**Expected Response**:
- Status: 200 OK
- Subscription removed

---

### 6. Feed Tests

#### ✅ Test 6.1: Get Empty Feed
```bash
GET /api/feed
Authorization: Bearer <subscriber-token>
```

**Expected Response**:
- Status: 200 OK
- Empty posts array (no subscriptions)

#### ✅ Test 6.2: Subscribe and Get Feed
1. First subscribe to author (Test 5.1)
2. Then get feed:

```bash
GET /api/feed
Authorization: Bearer <subscriber-token>
```

**Expected Response**:
- Status: 200 OK
- Contains posts from subscribed authors
- Pagination info included

#### ✅ Test 6.3: Feed Pagination
```bash
GET /api/feed?page=1&pageSize=5
Authorization: Bearer <subscriber-token>
```

**Expected Response**:
- Status: 200 OK
- Maximum 5 posts returned
- Pagination metadata correct

---

### 7. Author-Specific Tests

#### ✅ Test 7.1: Get Posts by Author
```bash
GET /api/posts/author/{author-id}
```

**Expected Response**:
- Status: 200 OK
- Only published posts by that author

#### ✅ Test 7.2: Get Own Posts (Including Drafts)
```bash
GET /api/posts/author/{author-id}
Authorization: Bearer <same-author-token>
```

**Expected Response**:
- Status: 200 OK
- All posts by author (including drafts)

---

### 8. Tag Tests

#### ✅ Test 8.1: Get Posts by Tag
```bash
GET /api/posts/tag/1
```

**Expected Response**:
- Status: 200 OK
- Posts containing tag ID 1

#### ✅ Test 8.2: Get Posts by Non-existent Tag
```bash
GET /api/posts/tag/999
```

**Expected Response**:
- Status: 200 OK
- Empty posts array

---

### 9. Error Handling Tests

#### ✅ Test 9.1: Invalid JWT Token
```bash
GET /api/auth/me
Authorization: Bearer invalid-token
```

**Expected Response**:
- Status: 401 Unauthorized

#### ✅ Test 9.2: Missing Authorization Header
```bash
POST /api/posts
Content-Type: application/json

{
  "title": "Test"
}
```

**Expected Response**:
- Status: 401 Unauthorized

#### ✅ Test 9.3: Invalid JSON Body
```bash
POST /api/auth/register
Content-Type: application/json

{
  "invalid": "json",
  "missing": "required fields"
}
```

**Expected Response**:
- Status: 400 Bad Request

#### ✅ Test 9.4: Non-existent Post
```bash
GET /api/posts/99999
```

**Expected Response**:
- Status: 404 Not Found

---

### 10. Pagination Tests

#### ✅ Test 10.1: First Page
```bash
GET /api/posts?page=1&pageSize=2
```

#### ✅ Test 10.2: Second Page
```bash
GET /api/posts?page=2&pageSize=2
```

#### ✅ Test 10.3: Invalid Page Numbers
```bash
GET /api/posts?page=0&pageSize=10
GET /api/posts?page=1&pageSize=0
```

**Expected Behavior**:
- Should handle gracefully with default values

---

## 🎯 Testing Checklist Summary

### Authentication ✅
- [ ] User registration works
- [ ] User login works  
- [ ] Invalid login rejected
- [ ] JWT token validation works
- [ ] Protected endpoints require auth
- [ ] Admin user can login

### Post Management ✅
- [ ] Authors can create posts
- [ ] Subscribers cannot create posts
- [ ] Posts start as drafts
- [ ] Posts can be published/unpublished
- [ ] Only author can edit their posts
- [ ] Public endpoints show only published posts
- [ ] View counts increment correctly

### Social Features ✅
- [ ] Users can like posts
- [ ] Users can subscribe to authors
- [ ] Cannot subscribe to self
- [ ] Duplicate actions handled correctly
- [ ] Like counts update properly

### Feed System ✅
- [ ] Feed shows subscribed author posts
- [ ] Empty feed when no subscriptions
- [ ] Pagination works in feed
- [ ] Feed updates when new posts published

### Security ✅
- [ ] Role-based access control works
- [ ] Users can only edit own content
- [ ] Invalid tokens rejected
- [ ] Proper HTTP status codes returned

### Performance ✅
- [ ] Pagination prevents large responses
- [ ] Database queries are efficient
- [ ] API responses are fast

---

## 📊 Expected Results Summary

After running all tests, you should have:

1. **Multiple user accounts** with different roles
2. **Published blog posts** with tags
3. **Working social interactions** (likes, subscriptions)
4. **Functional personalized feed**
5. **Proper security** enforcement
6. **Correct error handling** for edge cases

## 🚀 Quick Test Run

For a quick verification of basic functionality:

1. **Health Check**: Visit `https://localhost:7000/health`
2. **Swagger UI**: Open `https://localhost:7000/swagger`
3. **Register User**: Use Swagger to register a new user
4. **Login**: Login and copy the JWT token
5. **Authorize**: Click "Authorize" in Swagger and add the token
6. **Test Endpoints**: Try creating a post, liking it, etc.

---

**✨ Happy Testing!**
