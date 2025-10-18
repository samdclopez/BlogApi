# Blog API Automated Testing Script
# PowerShell script to test the main functionality of the Blog API

param(
    [string]$BaseUrl = "https://localhost:7000",
    [switch]$QuickTest,
    [switch]$Verbose
)

# Global variables
$script:AuthToken = $null
$script:AuthorToken = $null
$script:AdminToken = $null
$script:UserId = $null
$script:AuthorId = $null
$script:PostId = $null
$script:TestResults = @()

# Helper functions
function Write-TestResult {
    param(
        [string]$TestName,
        [bool]$Success,
        [string]$Message = "",
        [object]$Response = $null
    )
    
    $result = @{
        TestName = $TestName
        Success = $Success
        Message = $Message
        Timestamp = Get-Date
    }
    
    $script:TestResults += $result
    
    $status = if ($Success) { "✅ PASS" } else { "❌ FAIL" }
    Write-Host "$status - $TestName" -ForegroundColor $(if ($Success) { "Green" } else { "Red" })
    
    if ($Message) {
        Write-Host "   $Message" -ForegroundColor Gray
    }
    
    if ($Verbose -and $Response) {
        Write-Host "   Response: $($Response | ConvertTo-Json -Depth 2)" -ForegroundColor DarkGray
    }
}

function Invoke-ApiCall {
    param(
        [string]$Method = "GET",
        [string]$Endpoint,
        [object]$Body = $null,
        [string]$Token = $null,
        [bool]$ExpectSuccess = $true
    )
    
    $headers = @{
        "Content-Type" = "application/json"
    }
    
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }
    
    $uri = "$BaseUrl$Endpoint"
    
    try {
        $params = @{
            Uri = $uri
            Method = $Method
            Headers = $headers
        }
        
        if ($Body) {
            $params["Body"] = ($Body | ConvertTo-Json -Depth 10)
        }
        
        if ($Verbose) {
            Write-Host "Making $Method request to $uri" -ForegroundColor Cyan
        }
        
        $response = Invoke-RestMethod @params
        return @{ Success = $true; Data = $response; StatusCode = 200 }
    }
    catch {
        $errorDetails = $_.Exception.Response
        $statusCode = if ($errorDetails) { [int]$errorDetails.StatusCode } else { 0 }
        
        return @{ 
            Success = $false; 
            Error = $_.Exception.Message; 
            StatusCode = $statusCode 
        }
    }
}

# Test functions
function Test-HealthCheck {
    Write-Host "`n🔍 Testing Health Checks..." -ForegroundColor Yellow
    
    # Basic health check
    $response = Invoke-ApiCall -Endpoint "/"
    Write-TestResult "Basic Health Check" $response.Success "Root endpoint should return API status"
    
    # Detailed health check
    $response = Invoke-ApiCall -Endpoint "/health"
    Write-TestResult "Detailed Health Check" $response.Success "Health endpoint should return JSON status"
}

function Test-Authentication {
    Write-Host "`n🔐 Testing Authentication..." -ForegroundColor Yellow
    
    # Test user registration
    $registerData = @{
        username = "testuser$(Get-Random -Minimum 100 -Maximum 999)"
        email = "testuser$(Get-Random -Minimum 100 -Maximum 999)@example.com"
        password = "password123"
        firstName = "Test"
        lastName = "User"
    }
    
    $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/auth/register" -Body $registerData
    Write-TestResult "User Registration" $response.Success "Should create new subscriber user"
    
    if ($response.Success) {
        $script:AuthToken = $response.Data.token
        $script:UserId = $response.Data.user.id
    }
    
    # Test login with registered user
    $loginData = @{
        email = $registerData.email
        password = $registerData.password
    }
    
    $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/auth/login" -Body $loginData
    Write-TestResult "User Login" $response.Success "Should login with correct credentials"
    
    if ($response.Success) {
        $script:AuthToken = $response.Data.token
    }
    
    # Test invalid login
    $invalidLoginData = @{
        email = $registerData.email
        password = "wrongpassword"
    }
    
    $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/auth/login" -Body $invalidLoginData
    Write-TestResult "Invalid Login" (!$response.Success) "Should reject invalid credentials"
    
    # Test get current user
    if ($script:AuthToken) {
        $response = Invoke-ApiCall -Endpoint "/api/auth/me" -Token $script:AuthToken
        Write-TestResult "Get Current User" $response.Success "Should return user profile with valid token"
    }
    
    # Test admin login
    $adminLoginData = @{
        email = "admin@blogapi.com"
        password = "admin123"
    }
    
    $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/auth/login" -Body $adminLoginData
    Write-TestResult "Admin Login" $response.Success "Should login admin user"
    
    if ($response.Success) {
        $script:AdminToken = $response.Data.token
    }
}

function Test-AuthorSetup {
    Write-Host "`n👤 Setting up Author User..." -ForegroundColor Yellow
    
    # Register author user
    $authorData = @{
        username = "author$(Get-Random -Minimum 100 -Maximum 999)"
        email = "author$(Get-Random -Minimum 100 -Maximum 999)@example.com"
        password = "password123"
        firstName = "Author"
        lastName = "User"
    }
    
    $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/auth/register" -Body $authorData
    Write-TestResult "Author Registration" $response.Success "Should create author user account"
    
    if ($response.Success) {
        $script:AuthorId = $response.Data.user.id
        
        # Login as author
        $loginData = @{
            email = $authorData.email
            password = $authorData.password
        }
        
        $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/auth/login" -Body $loginData
        if ($response.Success) {
            $script:AuthorToken = $response.Data.token
        }
        
        Write-Host "   Note: In a real scenario, you would need to update the user role to 'Author' in the database" -ForegroundColor Yellow
        Write-Host "   SQL: UPDATE `"Users`" SET `"Role`" = 2 WHERE `"Id`" = $($script:AuthorId);" -ForegroundColor Yellow
    }
}

function Test-PostManagement {
    Write-Host "`n📝 Testing Post Management..." -ForegroundColor Yellow
    
    # Test create post as subscriber (should fail)
    $postData = @{
        title = "Test Post"
        content = "This is test content"
    }
    
    $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/posts" -Body $postData -Token $script:AuthToken
    Write-TestResult "Create Post as Subscriber" (!$response.Success) "Subscribers should not be able to create posts"
    
    # Test create post as author (will work if role is updated)
    if ($script:AuthorToken) {
        $authorPostData = @{
            title = "My First Blog Post"
            summary = "A summary of my first post"
            content = "This is the full content of my first blog post. It contains detailed information about various topics."
            tagIds = @(1, 2)
        }
        
        $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/posts" -Body $authorPostData -Token $script:AuthorToken
        Write-TestResult "Create Post as Author" $response.Success "Authors should be able to create posts"
        
        if ($response.Success) {
            $script:PostId = $response.Data.id
        }
    }
    
    # Test get all posts (should be empty if posts are drafts)
    $response = Invoke-ApiCall -Endpoint "/api/posts"
    Write-TestResult "Get All Posts (Drafts Hidden)" $response.Success "Should return posts (empty if drafts only)"
    
    # Test publish post
    if ($script:PostId -and $script:AuthorToken) {
        $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/posts/$($script:PostId)/publish" -Token $script:AuthorToken
        Write-TestResult "Publish Post" $response.Success "Should publish the draft post"
        
        # Test get all posts again (should show published post)
        $response = Invoke-ApiCall -Endpoint "/api/posts"
        $hasPublishedPost = $response.Success -and $response.Data.posts.Count -gt 0
        Write-TestResult "Get All Posts (After Publish)" $hasPublishedPost "Should show published posts"
    }
    
    # Test get post by ID
    if ($script:PostId) {
        $response = Invoke-ApiCall -Endpoint "/api/posts/$($script:PostId)"
        Write-TestResult "Get Post by ID" $response.Success "Should retrieve specific post"
    }
}

function Test-SocialFeatures {
    Write-Host "`n❤️ Testing Social Features..." -ForegroundColor Yellow
    
    if ($script:PostId -and $script:AuthToken) {
        # Test like post
        $likeData = @{
            postId = $script:PostId
        }
        
        $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/likes" -Body $likeData -Token $script:AuthToken
        Write-TestResult "Like Post" $response.Success "Should be able to like a post"
        
        # Test like same post again (should return existing)
        $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/likes" -Body $likeData -Token $script:AuthToken
        Write-TestResult "Duplicate Like" $response.Success "Should handle duplicate likes gracefully"
        
        # Test get post likes
        $response = Invoke-ApiCall -Endpoint "/api/likes/post/$($script:PostId)" -Token $script:AuthToken
        Write-TestResult "Get Post Likes" $response.Success "Should retrieve post likes"
        
        # Test unlike post
        $response = Invoke-ApiCall -Method "DELETE" -Endpoint "/api/likes/$($script:PostId)" -Token $script:AuthToken
        Write-TestResult "Unlike Post" $response.Success "Should be able to unlike a post"
    }
    
    # Test subscriptions
    if ($script:AuthorId -and $script:AuthToken) {
        # Test subscribe to author
        $subscribeData = @{
            authorId = $script:AuthorId
        }
        
        $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/subscriptions" -Body $subscribeData -Token $script:AuthToken
        Write-TestResult "Subscribe to Author" $response.Success "Should be able to subscribe to author"
        
        # Test get my subscriptions
        $response = Invoke-ApiCall -Endpoint "/api/subscriptions/my-subscriptions" -Token $script:AuthToken
        Write-TestResult "Get My Subscriptions" $response.Success "Should retrieve user subscriptions"
        
        # Test get my subscribers (as author)
        if ($script:AuthorToken) {
            $response = Invoke-ApiCall -Endpoint "/api/subscriptions/my-subscribers" -Token $script:AuthorToken
            Write-TestResult "Get My Subscribers" $response.Success "Should retrieve author subscribers"
        }
        
        # Test unsubscribe
        $response = Invoke-ApiCall -Method "DELETE" -Endpoint "/api/subscriptions/$($script:AuthorId)" -Token $script:AuthToken
        Write-TestResult "Unsubscribe" $response.Success "Should be able to unsubscribe"
    }
}

function Test-Feed {
    Write-Host "`n📰 Testing Feed..." -ForegroundColor Yellow
    
    if ($script:AuthToken) {
        # Test get feed (should be empty without subscriptions)
        $response = Invoke-ApiCall -Endpoint "/api/feed" -Token $script:AuthToken
        Write-TestResult "Get Feed" $response.Success "Should retrieve user feed"
        
        # Test feed pagination
        $response = Invoke-ApiCall -Endpoint "/api/feed?page=1&pageSize=5" -Token $script:AuthToken
        Write-TestResult "Feed Pagination" $response.Success "Should support pagination in feed"
    }
}

function Test-ErrorHandling {
    Write-Host "`n⚠️ Testing Error Handling..." -ForegroundColor Yellow
    
    # Test invalid JWT token
    $response = Invoke-ApiCall -Endpoint "/api/auth/me" -Token "invalid-token"
    Write-TestResult "Invalid JWT Token" (!$response.Success) "Should reject invalid JWT tokens"
    
    # Test missing authorization
    $response = Invoke-ApiCall -Method "POST" -Endpoint "/api/posts" -Body @{title = "Test"}
    Write-TestResult "Missing Authorization" (!$response.Success) "Should require authorization for protected endpoints"
    
    # Test non-existent post
    $response = Invoke-ApiCall -Endpoint "/api/posts/99999"
    Write-TestResult "Non-existent Post" (!$response.Success) "Should return 404 for non-existent posts"
}

function Show-TestSummary {
    Write-Host "`n📊 Test Summary" -ForegroundColor Cyan
    Write-Host "=" * 50
    
    $totalTests = $script:TestResults.Count
    $passedTests = ($script:TestResults | Where-Object { $_.Success }).Count
    $failedTests = $totalTests - $passedTests
    
    Write-Host "Total Tests: $totalTests" -ForegroundColor White
    Write-Host "Passed: $passedTests" -ForegroundColor Green
    Write-Host "Failed: $failedTests" -ForegroundColor Red
    Write-Host "Success Rate: $([math]::Round(($passedTests / $totalTests) * 100, 2))%" -ForegroundColor Yellow
    
    if ($failedTests -gt 0) {
        Write-Host "`nFailed Tests:" -ForegroundColor Red
        $script:TestResults | Where-Object { !$_.Success } | ForEach-Object {
            Write-Host "  - $($_.TestName): $($_.Message)" -ForegroundColor Red
        }
    }
    
    Write-Host "`n💡 Notes:" -ForegroundColor Cyan
    Write-Host "  - Some tests may fail if the database is not connected" -ForegroundColor Gray
    Write-Host "  - Author role tests require manual database update" -ForegroundColor Gray
    Write-Host "  - Use Swagger UI at $BaseUrl/swagger for interactive testing" -ForegroundColor Gray
}

# Main execution
function Start-ApiTests {
    Write-Host "🚀 Starting Blog API Tests..." -ForegroundColor Green
    Write-Host "Base URL: $BaseUrl" -ForegroundColor Cyan
    Write-Host "Quick Test Mode: $(if ($QuickTest) { 'Enabled' } else { 'Disabled' })" -ForegroundColor Cyan
    Write-Host "Verbose Mode: $(if ($Verbose) { 'Enabled' } else { 'Disabled' })" -ForegroundColor Cyan
    
    # Check if API is running
    try {
        $response = Invoke-RestMethod -Uri "$BaseUrl/health" -Method GET -TimeoutSec 5
        Write-Host "✅ API is running!" -ForegroundColor Green
    }
    catch {
        Write-Host "❌ API is not responding. Make sure it's running with 'dotnet run'" -ForegroundColor Red
        Write-Host "Error: $($_.Exception.Message)" -ForegroundColor Red
        return
    }
    
    # Run tests
    Test-HealthCheck
    Test-Authentication
    
    if (!$QuickTest) {
        Test-AuthorSetup
        Test-PostManagement
        Test-SocialFeatures
        Test-Feed
        Test-ErrorHandling
    }
    
    Show-TestSummary
    
    Write-Host "`n🎉 Testing complete!" -ForegroundColor Green
    Write-Host "Check the results above and use Swagger UI for further testing." -ForegroundColor Cyan
}

# Run the tests
Start-ApiTests
