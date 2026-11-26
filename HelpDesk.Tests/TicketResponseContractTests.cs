using System.Text.Json;
using System.Text.Json.Serialization;
using HelpDesk.Api.DTOs;
using HelpDesk.Api.Models;

namespace HelpDesk.Tests;

public class TicketResponseContractTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData(4, 7)]
    public void ResponseJsonMatchesExistingEntityContract(int? creator, int? assignee)
    {
        var ticket = new Ticket
        {
            Id = 12, CreatedByUserId = creator, AssignedToUserId = assignee,
            CreatedByUser = new User { Name = "hidden" }, AssignedToUser = new User { Name = "hidden" },
            Title = "Título", Description = "Descripción", CreatedAt = DateTime.UnixEpoch,
            Status = TicketStatus.InProgress, Priority = TicketPriority.High, Category = TicketCategory.Access
        };
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        var oldJson = JsonSerializer.SerializeToElement(ticket, options);
        var newJson = JsonSerializer.SerializeToElement(TicketResponseDto.FromTicket(ticket), options);
        Assert.True(JsonElement.DeepEquals(oldJson, newJson));
        Assert.Equal(new[] { "assignedToUserId", "category", "createdAt", "createdByUserId", "description", "id", "priority", "status", "title" },
            newJson.EnumerateObject().Select(p => p.Name).OrderBy(n => n));
    }
}
