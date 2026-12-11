namespace Ingat.Domain.Entities;

/// <summary>One answer the player can pick for a ticket. Feedback is shown when it is picked.</summary>
public sealed record TicketOption(string Text, bool IsCorrect, string Feedback);

/// <summary>An employee query in the System Tickets tab. Difficulty is 1 (easy) to 3 (hard).</summary>
public sealed record EmployeeTicket(
    string Id,
    string Employee,
    string Subject,
    string Message,
    int Difficulty,
    IReadOnlyList<TicketOption> Options);
