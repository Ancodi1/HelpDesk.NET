using HelpDesk.Api.Models;

namespace HelpDesk.Api.DTOs;

public record TicketResponseDto(
    int Id, int? CreatedByUserId, int? AssignedToUserId, string Title, string Description,
    DateTime CreatedAt, TicketStatus Status, TicketPriority Priority, TicketCategory Category)
{
    public static TicketResponseDto FromTicket(Ticket ticket) => new(
        ticket.Id, ticket.CreatedByUserId, ticket.AssignedToUserId, ticket.Title, ticket.Description,
        ticket.CreatedAt, ticket.Status, ticket.Priority, ticket.Category);
}
