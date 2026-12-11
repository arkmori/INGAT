namespace Ingat.Application.DTOs;

public sealed record TicketDto(
    string Id,
    string Employee,
    string Subject,
    string Message,
    IReadOnlyList<string> Options,
    int Attempts,
    int AttemptsLeft,
    bool IsResolved,
    bool IsCorrect,
    int Points,
    string? LastFeedback)
{
    public bool IsOpen => !IsResolved;
}

public sealed record TicketAnswerDto(bool IsCorrect, bool IsResolved, int Points, string Feedback);
