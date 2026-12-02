namespace EfPractices.Tests;

using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using EfPractices.Web.Auth;
using EfPractices.Web.Endpoints;

public class ApiTests(WebAppFactory factory) : IClassFixture<WebAppFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private async Task<TokenPair> LoginAsync(HttpClient client)
    {
        var res = await client.PostAsJsonAsync("/api/auth/token", new LoginRequest("admin@demo.local", "Pass@word1"));
        res.EnsureSuccessStatusCode();
        return (await res.Content.ReadFromJsonAsync<TokenPair>(Json))!;
    }

    [Fact]
    public async Task Health_and_public_book_list_work()
    {
        var client = factory.CreateClient();
        Assert.Equal("Healthy", await client.GetStringAsync("/health"));

        var page = await client.GetFromJsonAsync<PagedResult<BookDto>>("/api/books?search=CLEAN", Json);
        Assert.Equal(2, page!.Total);     // LIKE is case-insensitive
    }

    [Fact]
    public async Task Writes_require_an_admin_jwt()
    {
        var client = factory.CreateClient();
        var dto = new { title = "Refactoring", isbn = "9780134757599", price = 47.5m, genre = "Programming", stock = 3, authorId = 2 };

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/books", dto)).StatusCode);

        var tokens = await LoginAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var created = await client.PostAsJsonAsync("/api/books", dto);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var invalid = await client.PostAsJsonAsync("/api/books", new { title = "", isbn = "1", price = -1, authorId = 2 });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
    }

    [Fact]
    public async Task Stale_version_returns_409_conflict()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await LoginAsync(client)).AccessToken);
        var book = await client.GetFromJsonAsync<BookDto>("/api/books/1", Json);

        var update = new { book!.Title, book.Isbn, price = 1m, genre = book.Genre, stock = 1, authorId = 1, version = book.Version };
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync("/api/books/1", update)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PutAsJsonAsync("/api/books/1", update)).StatusCode);  // same old version
    }

    [Fact]
    public async Task Refresh_token_rotates_and_reuse_revokes_the_family()
    {
        var client = factory.CreateClient();
        var first = await LoginAsync(client);

        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(first.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var second = (await rotated.Content.ReadFromJsonAsync<TokenPair>(Json))!;

        // Re-using the old token = theft signal => everything is revoked, including the new one.
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(first.RefreshToken))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(second.RefreshToken))).StatusCode);
    }

    [Fact]
    public async Task Me_endpoint_requires_bearer_token()
    {
        var client = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", (await LoginAsync(client)).AccessToken);
        Assert.Contains("admin@demo.local", await client.GetStringAsync("/api/auth/me"));
    }
}
