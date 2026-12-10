using Ingat.Domain.Enums;

namespace Ingat.Domain.Entities;

/// <summary>
/// One mail the game can deliver. Everything is fictional: sender names, domains (".example") and links are made up,
/// and links and attachments are display text only.
/// </summary>
public sealed record MailTemplate(
    string Id,
    MailCategory Category,
    MailFolder Folder,
    string SenderName,
    string SenderAddress,
    string Subject,
    IReadOnlyList<string> Body,
    string? Attachment = null);
