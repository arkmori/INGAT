using Ingat.Application.Interfaces;
using Ingat.Domain.Entities;

namespace Ingat.Infrastructure.Data.Seed;

/// <summary>
/// PLACEHOLDER. Member one replaces this with the real 100+ employee queries (difficulty 1 to 3).
/// These few tickets only exist so the Tickets page and the daily report can be played and tested.
/// </summary>
public sealed class InMemoryTicketSeed : ITicketSeed
{
    public IReadOnlyList<EmployeeTicket> Tickets { get; } = new EmployeeTicket[]
    {
        new("T-001", "Ana (Warehouse)", "Cannot log in to the scanner",
            "My scanner says my password expired. What should I do?", 1, new TicketOption[]
            {
                new("Reset it through the official IT portal and pick a new unique password.", true, "Correct. Resets go through the official portal."),
                new("Tell her to reuse her old password.", false, "Reusing an old password is unsafe."),
                new("Ask her to send her password by chat so you can fix it.", false, "Never ask for or share passwords."),
            }),
        new("T-002", "Ben (Sales)", "Strange attachment",
            "I got a mail with an invoice.exe attached. Should I open it?", 1, new TicketOption[]
            {
                new("Do not open it. Report it as phishing.", true, "Correct. Executable attachments are a red flag."),
                new("Open it in case it is important.", false, "Opening it could install malware."),
                new("Forward it to the whole team.", false, "That spreads the threat."),
            }),
        new("T-003", "Carla (Fleet)", "Shared account request",
            "Can two drivers share one login to save time?", 2, new TicketOption[]
            {
                new("No. Each person gets their own account.", true, "Correct. Shared logins hide who did what."),
                new("Yes, but only on weekends.", false, "Shared logins are never safe."),
                new("Yes, if the password is long.", false, "Length does not fix sharing."),
            }),
        new("T-004", "Dan (Finance)", "Urgent payment mail",
            "The CEO mails me to pay a new supplier today and keep it secret.", 3, new TicketOption[]
            {
                new("Verify with the CEO through a known channel before paying.", true, "Correct. Urgency and secrecy are classic scam signs."),
                new("Pay now, the CEO asked.", false, "This is a typical business email compromise."),
                new("Reply asking for the bank details again.", false, "Replying to the scammer confirms the address works."),
            }),
        new("T-005", "Eli (HR)", "USB stick found",
            "I found a USB stick in the car park. Can I plug it in to see whose it is?", 2, new TicketOption[]
            {
                new("No. Hand it to IT without plugging it in.", true, "Correct. Unknown USB sticks can carry malware."),
                new("Yes, just on a spare laptop.", false, "Still unsafe."),
                new("Yes, check the files for a name.", false, "That is how infections start."),
            }),
        new("T-006", "Fay (Procurement)", "Link in a supplier mail",
            "A supplier mail asks me to log in through a link to see the new price list.", 3, new TicketOption[]
            {
                new("Open the supplier's site from a saved bookmark instead of the link.", true, "Correct. Do not trust login links in mails."),
                new("Click the link, it looks fine.", false, "Lookalike links steal logins."),
                new("Log in with my work password to be quick.", false, "Never type work passwords on linked sites."),
            }),
    };
}
