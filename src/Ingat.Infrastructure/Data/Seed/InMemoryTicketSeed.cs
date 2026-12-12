using Ingat.Application.Interfaces;
using Ingat.Domain.Entities;

namespace Ingat.Infrastructure.Data.Seed;

// 120 ticket instances: 30 question prompts (5 tiers x 6 scenarios), each assigned to 4 employees.
public sealed class InMemoryTicketSeed : ITicketSeed
{
    private static readonly string[] Staff = { "Ana (Warehouse)", "Ben (Sales)", "Carla (Fleet)", "Dan (Finance)" };

    // Tier | subject | message | correct | wrong | wrong ({p} = phishing domain)
    private const string Data = """
1|Expired password|My scanner says my password expired. What now?|Reset it on the official IT portal.|Reuse your old password.|Send me your password and I will fix it.
1|Program attachment|I received invoice.exe by mail. Open it?|Do not open it; report it.|Open it in case it is urgent.|Forward it to your team.
1|Prize message|A mail says I won a phone and asks for my details.|Report it and share nothing.|Send only your phone number.|Click the link to check.
1|Password on a note|Can I keep my password on a sticky note?|No, use an approved password manager.|Yes, under the keyboard.|Yes, if the note is small.
1|Unlocked screen|I am stepping out for lunch. Leave my PC on?|Lock the screen before leaving.|Leave it, you will be quick.|Just turn off the monitor.
1|Found USB stick|I found a USB stick outside. Plug it in?|Hand it to IT unplugged.|Check it on a spare laptop.|Open its files to find the owner.
2|Odd sender|A mail from helpdesk@{p} asks me to verify my account.|Report it; the domain is not ingatmail.com.|Verify since it says helpdesk.|Reply asking if it is real.
2|Login link|A mail links to http://{p}/login for my payslip.|Open the portal from your bookmark.|Click and check the page design.|Log in with a wrong password first.
2|Short link|A chat message has a shortened link to a delivery form.|Confirm with the sender another way first.|Open it on your phone.|Share it to ask others.
2|Padlock page|The page at {p} has a padlock, so is it safe?|No, a padlock does not prove who owns it.|Yes, padlocks mean trusted.|Yes, if it loads fast.
2|Update pop-up|A website says my browser is outdated and offers a download.|Close it and let IT update the browser.|Download it quickly.|Run it, then scan afterwards.
2|QR poster|A new poster has a QR code asking for my work login.|Do not log in; report the poster.|Scan it using mobile data.|Enter only your username.
3|Changed bank account|A supplier mails new bank details for today's payment.|Call the supplier on the number on file.|Reply to confirm by mail.|Pay a small amount first.
3|Boss asks for gift cards|A mail from the director asks for gift cards, secretly.|Verify with the director in a known channel.|Buy one to test.|Keep it secret as asked.
3|Courier text|A text says a parcel is held until I pay at {p}.|Check on the courier's official site.|Pay since the fee is small.|Reply STOP to the text.
3|Real notice or not|HR on ingatmail.com says to check the notice board.|Treat it as normal and check the board.|Report every HR mail.|Delete it unread.
3|Chat from a coworker|A coworker's new chat account asks for the dock code.|Confirm in person before sharing anything.|Send half the code.|Send it, the photo matches.
3|Unexpected shared file|A file share I did not expect asks me to sign in at {p}.|Ask the owner and do not sign in.|Sign in to preview it.|Download it without signing in.
4|MFA prompts|My phone keeps asking me to approve a sign-in I did not start.|Deny, change your password and tell IT.|Approve once to stop it.|Ignore it and do nothing.
4|Code request|Someone from IT calls and asks for my one-time code.|Refuse and call IT on the official number.|Read it out, it expires soon.|Send it by chat instead.
4|Reused password|My work password is also my shopping password, which was leaked.|Change both to unique passwords.|Change only the shopping one.|Add a 1 to the work password.
4|Staff list request|A caller wants the drivers' phone numbers for a survey.|Decline and refer them to HR.|Give only first names and numbers.|Email the list later.
4|Badge photo|I want to post a selfie showing my badge and screen.|Do not post it with the badge or screen visible.|Post it to friends only.|Post it and delete tomorrow.
4|Shared fleet login|Can two drivers share one account to save time?|No, each person needs an account.|Yes, if the password is long.|Yes, for night shifts only.
5|Macro invoice|A real-looking supplier thread has a new file asking to enable macros.|Do not enable; verify by phone and report.|Enable since the thread is real.|Open it on another work PC.
5|Double extension|The attachment is named manifest.pdf.exe from a known contact.|Report it; the contact may be compromised.|Open it, you know them.|Rename it to .pdf and open.
5|Reset plus file|A reset mail from {p} attaches a "security tool".|Report both and run nothing.|Run the tool, skip the link.|Reset first, then run it.
5|Release fee|Customs asks for an urgent fee with a correct shipment number.|Check the shipment with your known broker.|Pay because the number matches.|Open the linked form to see more.
5|Already clicked|I entered my password on {p} an hour ago.|Tell IT now and change the password.|Wait to see if anything happens.|Delete the mail and move on.
5|Software from vendor|A vendor sends a download link for a required dock app update.|Ask IT to verify and install it.|Install it outside work hours.|Turn off antivirus if it blocks it.
""";

    public IReadOnlyList<EmployeeTicket> Tickets { get; } = Build();

    private static IReadOnlyList<EmployeeTicket> Build()
    {
        var rows = Data.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var tickets = new List<EmployeeTicket>();
        foreach (var row in rows)
            foreach (var staff in Staff)
            {
                int n = tickets.Count;
                var f = row.Replace("{p}", PhishingDomains.All[n % PhishingDomains.All.Count]).Split('|');
                var options = new List<TicketOption>
                {
                    new(f[3], true, "Correct. " + f[3]),
                    new(f[4], false, "Not safe. Look for a way to verify or report."),
                    new(f[5], false, "Not safe. This still leaves the risk open."),
                };
                // Rotate so the correct answer moves around
                var rotated = options.Skip(n % 3).Concat(options.Take(n % 3)).ToArray();
                tickets.Add(new EmployeeTicket($"T-{n + 1:000}", staff, f[1], f[2], int.Parse(f[0]), rotated));
            }
        return tickets;
    }
}
