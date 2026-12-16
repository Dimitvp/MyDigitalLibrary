using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using MyDigitalLibrary.Api.IntegrationTests.Fixtures;

namespace MyDigitalLibrary.Api.IntegrationTests.Wishlist;

public sealed class WishlistEndpointsTests(ApiWebApplicationFactory factory) : IClassFixture<ApiWebApplicationFactory>
{
    [Fact]
    public async Task Create_is_blocked_when_an_owned_copy_matches_title_language_and_format()
    {
        var client = await AuthenticatedClientAsync("wishlist-owned-exact-match@test.local");
        await CreateOwnedPhysicalBookAsync(client, "Nexus", ["Yuval Noah Harari"], "en");

        var response = await client.PostJsonAsync("/api/v1/wishlist", new
        {
            work = new { title = "Nexus", authorNames = new[] { "Yuval Noah Harari" } },
            desiredFormat = "Physical",
            priority = 3,
            language = "en",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errorCode").GetString().Should().Be("wishlist_entry.already_owned");
    }

    [Fact]
    public async Task Create_is_allowed_when_the_owned_copy_is_a_different_format_even_in_the_same_language()
    {
        var client = await AuthenticatedClientAsync("wishlist-different-format@test.local");
        await CreateOwnedPhysicalBookAsync(client, "Sapiens", ["Yuval Noah Harari"], "en");

        // Owns it as Physical (en) — wanting the Ebook (en) is a legitimate separate want, not a duplicate.
        var response = await client.PostJsonAsync("/api/v1/wishlist", new
        {
            work = new { title = "Sapiens", authorNames = new[] { "Yuval Noah Harari" } },
            desiredFormat = "Ebook",
            priority = 3,
            language = "en",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_is_allowed_when_the_owned_copy_is_a_different_language_even_in_the_same_format()
    {
        var client = await AuthenticatedClientAsync("wishlist-different-language@test.local");
        await CreateOwnedPhysicalBookAsync(client, "Homo Deus", ["Yuval Noah Harari"], "bg");

        // Owns the Bulgarian physical edition — wanting the English physical original is a separate want.
        var response = await client.PostJsonAsync("/api/v1/wishlist", new
        {
            work = new { title = "Homo Deus", authorNames = new[] { "Yuval Noah Harari" } },
            desiredFormat = "Physical",
            priority = 3,
            language = "en",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_with_optional_edition_details_and_genres_persists_them()
    {
        var client = await AuthenticatedClientAsync("wishlist-edition-details@test.local");

        var response = await client.PostJsonAsync("/api/v1/wishlist", new
        {
            work = new { title = "Dune", authorNames = new[] { "Frank Herbert" }, genreNames = new[] { "Fantasy" } },
            desiredFormat = "Physical",
            priority = 3,
            publisher = "Bard",
            pageCount = 688,
            coverType = "Hardcover",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var entry = await response.Content.ReadFromJsonAsync<JsonElement>();
        entry.GetProperty("genreNames").EnumerateArray().Select(g => g.GetString()).Should().Contain("Fantasy");
        entry.GetProperty("coverType").GetString().Should().Be("Hardcover");
        entry.GetProperty("publisher").GetString().Should().Be("Bard");

        var editionId = entry.GetProperty("preferredEditionId").GetString();
        editionId.Should().NotBeNull();
        var edition = await client.GetFromJsonAsync<JsonElement>($"/api/v1/editions/{editionId}");
        edition.GetProperty("publisher").GetString().Should().Be("Bard");
        edition.GetProperty("pageCount").GetInt32().Should().Be(688);
    }

    [Fact]
    public async Task Create_without_edition_details_does_not_create_an_edition()
    {
        var client = await AuthenticatedClientAsync("wishlist-no-edition-details@test.local");

        var response = await client.PostJsonAsync("/api/v1/wishlist", new
        {
            work = new { title = "Children of Time", authorNames = new[] { "Adrian Tchaikovsky" } },
            desiredFormat = "Physical",
            priority = 3,
            coverType = "Unknown",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var entry = await response.Content.ReadFromJsonAsync<JsonElement>();
        entry.GetProperty("preferredEditionId").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Update_is_blocked_when_switching_the_format_to_one_already_owned()
    {
        var client = await AuthenticatedClientAsync("wishlist-update-format-owned@test.local");
        await CreateOwnedPhysicalBookAsync(client, "Project Hail Mary", ["Andy Weir"], "en");
        var entry = await CreateWishAsync(client, "Project Hail Mary", ["Andy Weir"], "Ebook");

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetString()}", new
        {
            desiredFormat = "Physical",
            priority = 3,
            preferredEditionId = (string?)null,
            isOutOfStock = false,
        });

        await ShouldBeAlreadyOwnedAsync(response);
    }

    [Fact]
    public async Task Update_that_does_not_change_what_the_wish_points_at_is_never_blocked()
    {
        var client = await AuthenticatedClientAsync("wishlist-update-priority-only@test.local");
        var entry = await CreateWishAsync(client, "The Martian", ["Andy Weir"], "Physical");
        // Bought after wishing for it — the old wish must stay editable.
        await CreateOwnedPhysicalBookAsync(client, "The Martian", ["Andy Weir"], "en");

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetString()}", new
        {
            desiredFormat = "Physical",
            priority = 5,
            preferredEditionId = (string?)null,
            note = "still want a signed copy",
            isOutOfStock = false,
        });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Saving_edition_details_on_a_bare_wish_creates_and_links_the_edition()
    {
        var client = await AuthenticatedClientAsync("wishlist-save-edition-bare@test.local");
        var entry = await CreateWishAsync(client, "Artemis", ["Andy Weir"], "Physical");

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetString()}/edition", EditionPayload("en", publisher: "Crown"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await response.Content.ReadFromJsonAsync<JsonElement>();
        saved.GetProperty("preferredEditionId").ValueKind.Should().Be(JsonValueKind.String);
        saved.GetProperty("language").GetString().Should().Be("en");
        saved.GetProperty("publisher").GetString().Should().Be("Crown");
    }

    [Fact]
    public async Task Saving_edition_details_is_blocked_when_the_new_language_makes_it_an_owned_book()
    {
        var client = await AuthenticatedClientAsync("wishlist-save-edition-owned@test.local");
        await CreateOwnedPhysicalBookAsync(client, "Hyperion", ["Dan Simmons"], "bg");
        var entry = await CreateWishAsync(client, "Hyperion", ["Dan Simmons"], "Physical", language: "en");
        var id = entry.GetProperty("id").GetString();

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{id}/edition", EditionPayload("bg"));

        await ShouldBeAlreadyOwnedAsync(response);
        var unchanged = await client.GetFromJsonAsync<JsonElement>($"/api/v1/wishlist/{id}");
        unchanged.GetProperty("language").GetString().Should().Be("en");
    }

    private static object EditionPayload(string language, string? publisher = null) => new
    {
        isbn13 = (string?)null,
        publisher,
        language,
        translator = (string?)null,
        publicationYear = (int?)null,
        pageCount = (int?)null,
        coverType = "Unknown",
        narrator = (string?)null,
        durationMinutes = (int?)null,
    };

    private static async Task<JsonElement> CreateWishAsync(HttpClient client, string title, string[] authorNames, string desiredFormat, string? language = null)
    {
        var response = await client.PostJsonAsync("/api/v1/wishlist", new
        {
            work = new { title, authorNames },
            desiredFormat,
            priority = 3,
            language,
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task ShouldBeAlreadyOwnedAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errorCode").GetString().Should().Be("wishlist_entry.already_owned");
    }

    private async Task<HttpClient> AuthenticatedClientAsync(string email)
    {
        await AuthenticatedClientExtensions.CreateUserAsync(factory.Services, email);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await client.LoginAsync(email);
        return client;
    }

    private static async Task CreateOwnedPhysicalBookAsync(HttpClient client, string title, string[] authorNames, string language)
    {
        var response = await client.PostJsonAsync("/api/v1/library-items", new
        {
            work = new { title, authorNames },
            edition = new { language },
            format = "Physical",
            acquisition = new { acquiredOn = "2026-01-01", method = "Bought" },
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }
}
