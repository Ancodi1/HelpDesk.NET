using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace HelpDesk.Tests.Integration;

public partial class TicketEndpointsTests
{
    [Fact]
    public async Task TicketEndpoints_ReturnOnlyTheExistingTicketProperties()
    {
        using var client = await CreateAdminClientAsync();
        using var created = await client.PostAsJsonAsync("/api/tickets", new { title, description = Description });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var createdJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        AssertTicketShape(createdJson.RootElement);
        var id = createdJson.RootElement.GetProperty("id").GetInt32();

        using var detail = await client.GetAsync($"/api/tickets/{id}");
        Assert.Equal(HttpStatusCode.OK, detail.StatusCode);
        using var detailJson = JsonDocument.Parse(await detail.Content.ReadAsStringAsync());
        AssertTicketShape(detailJson.RootElement);

        using var list = await client.GetAsync($"/api/tickets?search={title}");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        using var listJson = JsonDocument.Parse(await list.Content.ReadAsStringAsync());
        AssertTicketShape(Assert.Single(listJson.RootElement.GetProperty("items").EnumerateArray()));

        using var update = await client.PutAsJsonAsync($"/api/tickets/{id}", new { title, description = Description });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
        using var updateJson = JsonDocument.Parse(await update.Content.ReadAsStringAsync());
        AssertTicketShape(updateJson.RootElement);

        foreach (var (path, body) in new (string, object)[]
        {
            ("status", new { status = "InProgress" }),
            ("priority", new { priority = "High" }),
            ("category", new { category = "Access" }),
            ("assignment", new { assignedToUserId = (int?)null })
        })
        {
            using var response = await client.PatchAsJsonAsync($"/api/tickets/{id}/{path}", body);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            AssertTicketShape(json.RootElement);
        }
    }

    private static void AssertTicketShape(JsonElement ticket)
    {
        Assert.Equal(new[] { "assignedToUserId", "category", "createdAt", "createdByUserId", "description", "id", "priority", "status", "title" },
            ticket.EnumerateObject().Select(p => p.Name).OrderBy(n => n));
        Assert.Equal(JsonValueKind.Number, ticket.GetProperty("id").ValueKind);
        Assert.Contains(ticket.GetProperty("createdByUserId").ValueKind, new[] { JsonValueKind.Number, JsonValueKind.Null });
        Assert.Contains(ticket.GetProperty("assignedToUserId").ValueKind, new[] { JsonValueKind.Number, JsonValueKind.Null });
        foreach (var name in new[] { "title", "description", "createdAt", "status", "priority", "category" })
            Assert.Equal(JsonValueKind.String, ticket.GetProperty(name).ValueKind);
    }
}
