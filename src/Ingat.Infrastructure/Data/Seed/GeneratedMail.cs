using Ingat.Domain.Entities;
using Ingat.Domain.Enums;

namespace Ingat.Infrastructure.Data.Seed;

// 24 mails per category, built from short parts
internal static class GeneratedMail
{
    private record Kind(MailCategory Category, string Sender, string Local, string Domain, string Subject, string Body);

    private static readonly string[] Topics = { "Dock 1", "Dock 4", "Aisle B", "Aisle F", "the cold room", "the loading bay" };
    private static readonly string[] Days = { "Monday", "Tuesday", "Thursday", "Friday" };

    private static readonly Kind[] Kinds =
    {
        new(MailCategory.NonMalicious, "Facilities Desk", "facilities", "ingatmail.com", "Maintenance at {t} on {d}", "Maintenance at {t} is set for {d}. Please keep the area clear."),
        new(MailCategory.Newsletter, "Dock Digest", "editor", "dockdigest.example", "Dock Digest: {t} tips for {d}", "This issue covers safer routines around {t}. Manage your subscription on our website."),
        new(MailCategory.Advertisement, "RackMart Supplies", "offers", "rackmart.example", "{d} sale: gear for {t}", "Discounted shelving and signs for {t}. Offer ends {d}."),
        new(MailCategory.Spam, "Prize Center", "winner", "lucky-draws.example", "You won! Claim before {d} ({t})", "Congratulations! Reply with your name and number before {d} to claim your prize."),
        new(MailCategory.Phishing, "IT Helpdesk", "helpdesk", "{p}", "Access to {t} expires {d}", "Your badge access for {t} expires {d}. Sign in to keep it: http://{p}/verify"),
    };

    public static IEnumerable<MailTemplate> Build()
    {
        foreach (var k in Kinds)
            for (int i = 0; i < Topics.Length * Days.Length; i++)
            {
                string domain = PhishingDomains.All[i];
                string Fill(string s) => s.Replace("{t}", Topics[i / Days.Length]).Replace("{d}", Days[i % Days.Length]).Replace("{p}", domain);
                var folder = k.Category is MailCategory.NonMalicious or MailCategory.Newsletter || i % 3 == 0 ? MailFolder.Inbox : MailFolder.Spam;
                yield return new MailTemplate($"GEN-{k.Category}-{i + 1:00}", k.Category, folder, k.Sender,
                    $"{k.Local}@{Fill(k.Domain)}", Fill(k.Subject), new[] { Fill(k.Body) });
            }
    }
}
