// AuthTests.cs
using System.Net;
using System.Net.Http.Json;
using DigitalProject.Tests.Helpers;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace DigitalProject.Tests.Auth
{
    [Collection("Integration Tests")]
    public class AuthTests
    {
        private readonly HttpClient _client;
        private readonly CustomWebApplicationFactory _factory;

        public AuthTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
            // ← 改用帶 Cookie 的 Client
            _client = factory.CreateClientWithCookies();

            // 建立測試帳號
            _client.PostAsJsonAsync("/api/auth/register", new
            {
                email = "test@test.com",
                password = "Test1234",
                displayName = "測試用戶"
            }).Wait();
        }

        [Fact]
        public async Task Login_WithValidCredentials_ReturnsOk()
        {
            var request = new { email = "test@test.com", password = "Test1234" };
            var response = await _client.PostAsJsonAsync("/api/auth/login", request);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Login_WithWrongPassword_Returns401()
        {
            var request = new { email = "test@test.com", password = "wrongpassword" };
            var response = await _client.PostAsJsonAsync("/api/auth/login", request);
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Login_WithNonExistentEmail_Returns401()
        {
            var request = new { email = "notexist@test.com", password = "Test1234" };
            var response = await _client.PostAsJsonAsync("/api/auth/login", request);
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Register_WithNewEmail_ReturnsOk()
        {
            // 用不同的 Email 避免跟建構子衝突
            var request = new
            {
                email = "newuser123@test.com",
                password = "Test1234",
                displayName = "新用戶"
            };
            var response = await _client.PostAsJsonAsync("/api/auth/register", request);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Register_WithExistingEmail_Returns400()
        {
            // test@test.com 已在建構子建立
            var request = new
            {
                email = "test@test.com",
                password = "Test1234",
                displayName = "重複用戶"
            };
            var response = await _client.PostAsJsonAsync("/api/auth/register", request);
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task Logout_WithValidToken_ReturnsOk()
        {
            // 先登入
            var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", new
            {
                email = "test@test.com",
                password = "Test1234"
            });

            // 印出登入結果和 Cookie
            var loginStatus = loginResponse.StatusCode;
            var cookies = loginResponse.Headers.ToString();
            Console.WriteLine($"Login Status: {loginStatus}");
            Console.WriteLine($"Response Headers: {cookies}");

            // 登出
            var response = await _client.PostAsJsonAsync("/api/auth/logout", new { });
            Console.WriteLine($"Logout Status: {response.StatusCode}");

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // ── Refresh Token ───────────────────────────────────────

        [Fact]
        public async Task Refresh_WithCookieAndNoBody_ReturnsOk()
        {
            // 前端 axiosInstance 是 api.post("/auth/refresh") 不帶 body，
            // refresh_token 只存在 HttpOnly Cookie 裡
            await _client.PostAsJsonAsync("/api/auth/login", new
            {
                email = "test@test.com",
                password = "Test1234"
            });

            var response = await _client.PostAsync("/api/auth/refresh", null);

            response.StatusCode.Should().Be(HttpStatusCode.OK);

            // 舊 access token 已進黑名單，還能打需要登入的 API 代表新 Cookie 有寫回來
            var me = await _client.GetAsync("/api/review/my");
            me.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task Refresh_WithoutCookie_Returns401()
        {
            var anonClient = _factory.CreateClientWithCookies();

            var response = await anonClient.PostAsync("/api/auth/refresh", null);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Logout_ThenReuseOldAccessToken_Returns401()
        {
            // 不自動處理 Cookie，手動保留登入時拿到的 access_token
            var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
            {
                HandleCookies = false
            });

            var login = await client.PostAsJsonAsync("/api/auth/login", new
            {
                email = "test@test.com",
                password = "Test1234"
            });
            login.StatusCode.Should().Be(HttpStatusCode.OK);

            var accessCookie = login.Headers.GetValues("Set-Cookie")
                .First(c => c.StartsWith("access_token="))
                .Split(';')[0];   // "access_token=xxx"

            var logout = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
            logout.Headers.Add("Cookie", accessCookie);
            (await client.SendAsync(logout)).StatusCode.Should().Be(HttpStatusCode.OK);

            // 登出後拿舊 Token 再打 → 應被黑名單擋下
            var reuse = new HttpRequestMessage(HttpMethod.Get, "/api/review/my");
            reuse.Headers.Add("Cookie", accessCookie);
            var response = await client.SendAsync(reuse);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }
    }
}