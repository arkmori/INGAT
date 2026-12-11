using Ingat.Domain.Enums;

namespace Ingat.Application.DTOs;

/// <summary>A delivered mail. Category is kept for tests and later features and must not be shown to the player.</summary>
public sealed record MailDto(
    string Id,
    MailCategory Category,
    string Folder,
    string Sender,
    string SenderAddress,
    string Subject,
    string SentText,        // "Tue 09:12"
    int Shift,
    int MinuteOfDay,
    IReadOnlyList<string> Body,
    string? Attachment,
    MailAction Action = MailAction.None,
    bool LinkClicked = false,
    int Points = 0);
