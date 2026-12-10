using Ingat.Domain.Entities;

namespace Ingat.Application.Interfaces;

/// <summary>The pool of mails the mailbox draws from each shift. Read-only.</summary>
public interface IMailTemplateSource
{
    IReadOnlyList<MailTemplate> Templates { get; }
}
