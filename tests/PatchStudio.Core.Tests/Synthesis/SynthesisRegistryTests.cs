// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Net;
using System.Text.Json;
using PatchStudio.Synthesis;
using Shouldly;

namespace PatchStudio.Core.Tests.Synthesis;

/// <summary>The kept copy of the registry's listing.</summary>
public sealed class SynthesisRegistryTests : IDisposable
{
    private readonly TempTree _tree = new();
    private readonly Answers _answers = new();
    private readonly HttpClient _http;

    public SynthesisRegistryTests() => _http = new(_answers);

    private string Kept => _tree.Path("cache/listing.json");

    public void Dispose()
    {
        _http.Dispose();
        _answers.Dispose();
        _tree.Dispose();
    }

    [Fact]
    public async Task TheListingIsFetchedOnceADay()
    {
        _answers.Next = Listing("One");
        (await Load()).ShouldBe(["One"]);
        _answers.Next = Listing("Two");
        (await Load()).ShouldBe(["One"]);

        Age();

        (await Load()).ShouldBe(["Two"]);
        _answers.Next = null;
        (await Load()).ShouldBe(["Two"]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ \"Repositories\": [ { \"User\": ")]
    [InlineData("{ \"message\": \"moved\" }")]
    [InlineData("[]")]
    public async Task WithoutAGoodAnswerAnOldCopyIsReadAndNothingBadIsKept(string? answer)
    {
        _answers.Next = answer;
        _ = await Should.ThrowAsync<Exception>(Load);
        File.Exists(Kept).ShouldBeFalse();

        _tree.File("cache/listing.json", Listing("Old"));
        Age();
        (await Load()).ShouldBe(["Old"]);

        _answers.Next = Listing("New");
        (await Load()).ShouldBe(["New"]);
    }

    [Fact]
    public async Task ACopyThatDoesNotReadIsFetchedAgain()
    {
        _tree.File("cache/listing.json", "{ \"Repositories\"");
        _answers.Next = Listing("New");

        (await Load()).ShouldBe(["New"]);
    }

    private async Task<string[]> Load() => [.. (await SynthesisRegistry.LoadAsync(Kept, _http, TestContext.Current.CancellationToken).ConfigureAwait(true)).Select(p => p.Name)];

    private void Age() => File.SetLastWriteTimeUtc(Kept, DateTime.UtcNow.AddDays(-2));

    private static string Listing(string name) => JsonSerializer.Serialize(new
    {
        Repositories = new[] { new { User = "someone", Repository = "Patchers", Sha = "abc", Patchers = new[] { new { ProjectPath = $"{name}/{name}.csproj" } } } },
    });

    private sealed class Answers : HttpMessageHandler
    {
        /// <summary>What it answers with; null when it cannot be reached.</summary>
        public string? Next { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Next is null ? throw new HttpRequestException("offline") : Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Next) });
    }
}
