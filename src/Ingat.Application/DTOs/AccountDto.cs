namespace Ingat.Application.DTOs;

/// <summary>What the UI is allowed to know about an account.</summary>
public sealed record AccountDto(Guid Id, string Username, bool HasCompletedLoginPhishingTutorial);
