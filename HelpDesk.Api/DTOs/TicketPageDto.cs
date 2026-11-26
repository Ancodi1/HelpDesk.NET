namespace HelpDesk.Api.DTOs;

public record TicketPageDto(IReadOnlyList<TicketResponseDto> Items, int TotalCount, int Page, int PageSize, int TotalPages);
