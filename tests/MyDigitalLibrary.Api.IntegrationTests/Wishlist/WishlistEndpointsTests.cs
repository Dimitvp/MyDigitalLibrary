using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using MyDigitalLibrary.Api.IntegrationTests.Fixtures;
using MyDigitalLibrary.Application.Abstractions;
using MyDigitalLibrary.Application.Import.Enrichment;
using MyDigitalLibrary.Domain.Catalog;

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
    public async Task Update_is_blocked_when_linking_the_edition_already_owned()
    {
        var client = await AuthenticatedClientAsync("wishlist-update-owned-edition@test.local");
        var ownedEditionId = await CreateOwnedPhysicalBookAsync(client, "Project Hail Mary", ["Andy Weir"], "en", isbn13: "9780593135204");
        var entry = await CreateWishAsync(client, "Project Hail Mary (signed)", ["Andy Weir"], "Physical");

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetGuid()}",
            UpdateBody(entry, desiredFormat: "Physical", preferredEditionId: ownedEditionId));

        await AssertAlreadyOwnedAsync(response);
    }

    [Fact]
    public async Task Update_is_blocked_when_changing_the_format_to_the_one_already_owned()
    {
        var client = await AuthenticatedClientAsync("wishlist-update-owned-format@test.local");
        await CreateOwnedPhysicalBookAsync(client, "The Martian", ["Andy Weir"], "en");
        var entry = await CreateWishAsync(client, "The Martian", ["Andy Weir"], "Ebook");

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetGuid()}",
            UpdateBody(entry, desiredFormat: "Physical", preferredEditionId: null));

        await AssertAlreadyOwnedAsync(response);
    }

    [Fact]
    public async Task Update_that_keeps_format_and_edition_is_not_rechecked()
    {
        var client = await AuthenticatedClientAsync("wishlist-update-note-only@test.local");
        var entry = await CreateWishAsync(client, "Artemis", ["Andy Weir"], "Physical");
        // Bought after it was wished for: editing the wish's note must still work.
        await CreateOwnedPhysicalBookAsync(client, "Artemis", ["Andy Weir"], "en");

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetGuid()}",
            UpdateBody(entry, desiredFormat: "Physical", preferredEditionId: null, note: "gift for a friend"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Saving_edition_details_on_a_bare_wish_creates_and_links_an_edition()
    {
        var client = await AuthenticatedClientAsync("wishlist-save-edition-bare@test.local");
        var entry = await CreateWishAsync(client, "Artemis", ["Andy Weir"], "Physical");

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetString()}/edition", EditionBody("en", publisher: "Crown"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await response.Content.ReadFromJsonAsync<JsonElement>();
        saved.GetProperty("preferredEditionId").ValueKind.Should().Be(JsonValueKind.String);
        saved.GetProperty("language").GetString().Should().Be("en");
        saved.GetProperty("publisher").GetString().Should().Be("Crown");
    }

    [Fact]
    public async Task Saving_edition_details_updates_the_wishs_existing_edition()
    {
        var client = await AuthenticatedClientAsync("wishlist-save-edition-existing@test.local");
        var entry = await CreateWishAsync(client, "The Martian", ["Andy Weir"], "Physical", language: "en");
        var editionId = entry.GetProperty("preferredEditionId").GetString();

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{entry.GetProperty("id").GetString()}/edition", EditionBody("en", publisher: "Crown"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await response.Content.ReadFromJsonAsync<JsonElement>();
        saved.GetProperty("preferredEditionId").GetString().Should().Be(editionId);
        saved.GetProperty("publisher").GetString().Should().Be("Crown");
    }

    [Fact]
    public async Task Saving_edition_details_is_blocked_when_the_new_language_makes_it_an_owned_book()
    {
        var client = await AuthenticatedClientAsync("wishlist-save-edition-owned@test.local");
        await CreateOwnedPhysicalBookAsync(client, "Hyperion", ["Dan Simmons"], "bg");
        var entry = await CreateWishAsync(client, "Hyperion", ["Dan Simmons"], "Physical", language: "en");
        var id = entry.GetProperty("id").GetString();

        var response = await client.PutJsonAsync($"/api/v1/wishlist/{id}/edition", EditionBody("bg"));

        await AssertAlreadyOwnedAsync(response);
        var unchanged = await client.GetFromJsonAsync<JsonElement>($"/api/v1/wishlist/{id}");
        unchanged.GetProperty("language").GetString().Should().Be("en");
    }

    private static object EditionBody(string language, string? publisher = null) => new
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

    private static async Task AssertAlreadyOwnedAsync(HttpResponseMessage response)
    {
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("errorCode").GetString().Should().Be("wishlist_entry.already_owned");
    }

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

    private static object UpdateBody(JsonElement entry, string desiredFormat, Guid? preferredEditionId, string? note = null) => new
    {
        desiredFormat,
        priority = entry.GetProperty("priority").GetInt32(),
        preferredEditionId,
        maxPrice = (object?)null,
        note,
        isOutOfStock = false,
    };

    [Fact]
    public async Task Create_for_a_new_work_gets_its_genres_from_the_enrichment_step()
    {
        var client = await AuthenticatedClientAsync("wishlist-enrichment@test.local");
        var genre = await AddGenreAsync("Wishlist Enrichment Test Genre");
        var enrichment = factory.Services.GetRequiredService<StubBookEnrichmentService>();
        enrichment.Result = new BookEnrichment(CoverUrl: null, [new GenreMatch(genre.Id, genre.Name)]);

        HttpResponseMessage response;
        try
        {
            response = await client.PostJsonAsync("/api/v1/wishlist", new
            {
                work = new { title = "Enriched Wish", authorNames = new[] { "Some Author" } },
                desiredFormat = "Physical",
                priority = 3,
            });
        }
        finally
        {
            enrichment.Result = BookEnrichment.None;
        }

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var entry = await response.Content.ReadFromJsonAsync<JsonElement>();
        entry.GetProperty("genreNames").EnumerateArray().Select(g => g.GetString()).Should().Equal(genre.Name);
    }

    private async Task<Genre> AddGenreAsync(string name)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var genre = new Genre(name);
        db.Genres.Add(genre);
        await db.SaveChangesAsync(CancellationToken.None);
        return genre;
    }

    private async Task<HttpClient> AuthenticatedClientAsync(string email)
    {
        await AuthenticatedClientExtensions.CreateUserAsync(factory.Services, email);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await client.LoginAsync(email);
        return client;
    }

    private static async Task<Guid> CreateOwnedPhysicalBookAsync(HttpClient client, string title, string[] authorNames, string language, string? isbn13 = null)
    {
        var response = await client.PostJsonAsync("/api/v1/library-items", new
        {
            work = new { title, authorNames },
            edition = new { language, isbn13 },
            format = "Physical",
            acquisition = new { acquiredOn = "2026-01-01", method = "Bought" },
        });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var item = await response.Content.ReadFromJsonAsync<JsonElement>();
        return item.GetProperty("editionId").GetGuid();
    }
}
