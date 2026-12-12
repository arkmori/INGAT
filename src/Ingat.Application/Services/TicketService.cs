using Ingat.Application.DTOs;
using Ingat.Application.Interfaces;
using Ingat.Application.Scoring;
using Ingat.Domain.Entities;

namespace Ingat.Application.Services;

/// <summary>
/// Employee tickets. Each shift draws one to five tickets from the seed; later shifts allow harder questions. The player answers a
/// multiple-choice question per ticket. A ticket closes on the first correct answer, or after the third wrong one.
/// </summary>
public sealed class TicketService
{
    private sealed class State
    {
        public State(EmployeeTicket ticket) => Ticket = ticket;
        public EmployeeTicket Ticket { get; }
        public int Attempts { get; set; }
        public bool IsResolved { get; set; }
        public bool IsCorrect { get; set; }
        public int Points { get; set; }
        public string? LastFeedback { get; set; }
    }

    private readonly ITicketSeed _seed;
    private readonly int? _randomSeed;
    private readonly Dictionary<int, List<State>> _byShift = new();
    private Random _random;

    public TicketService(ITicketSeed seed, int? randomSeed = null)
    {
        _seed = seed;
        _randomSeed = randomSeed;
        _random = randomSeed is null ? new Random() : new Random(randomSeed.Value);
    }

    public event Action? Changed;

    /// <summary>Legacy progression target retained for older callers; runs use a random count from one to five.</summary>
    public static int TicketCountForShift(int shift) => Math.Clamp(1 + (Math.Max(shift, 1) - 1) / 2, 1, 3);

    /// <summary>The highest ticket tier available on a shift.</summary>
    public static int MaxDifficultyForShift(int shift) => Math.Clamp(shift, 1, 5);

    /// <summary>Starts a new run: every shift draws again.</summary>
    public void Reset()
    {
        _byShift.Clear();
        _random = _randomSeed is null ? new Random() : new Random(_randomSeed.Value);
        Changed?.Invoke();
    }

    public List<SavedTicket> Capture() => _byShift
        .SelectMany(p => p.Value.Select(s => new SavedTicket(p.Key, s.Ticket.Id, s.Attempts, s.IsResolved,
            s.IsCorrect, s.Points, s.LastFeedback)))
        .ToList();

    public void Restore(IEnumerable<SavedTicket> saved)
    {
        _byShift.Clear();
        foreach (var t in saved)
        {
            var ticket = _seed.Tickets.FirstOrDefault(x => x.Id == t.Id);
            if (ticket is null) continue;
            if (!_byShift.TryGetValue(t.Shift, out var list)) _byShift[t.Shift] = list = new List<State>();
            list.Add(new State(ticket)
            {
                Attempts = t.Attempts, IsResolved = t.IsResolved, IsCorrect = t.IsCorrect,
                Points = t.Points, LastFeedback = t.LastFeedback
            });
        }
    }

    public void NotifyChanged() => Changed?.Invoke();

    public IReadOnlyList<TicketDto> GetTickets(int shift) => Drawn(shift).Select(ToDto).ToList();

    public int Total(int shift) => Drawn(shift).Count;
    public int Resolved(int shift) => Drawn(shift).Count(s => s.IsResolved);
    public int Points(int shift) => Drawn(shift).Sum(s => s.Points);

    /// <summary>Picks an answer. Returns null when the ticket or option does not exist or the ticket is already closed.</summary>
    public TicketAnswerDto? Answer(int shift, string ticketId, int optionIndex)
    {
        var state = Drawn(shift).FirstOrDefault(s => s.Ticket.Id == ticketId);
        if (state is null || state.IsResolved) return null;
        if (optionIndex < 0 || optionIndex >= state.Ticket.Options.Count) return null;

        var option = state.Ticket.Options[optionIndex];
        state.Attempts++;
        state.LastFeedback = option.Feedback;

        if (option.IsCorrect)
        {
            state.IsResolved = true;
            state.IsCorrect = true;
            state.Points = ActionScoring.ForCorrect(state.Attempts);
        }
        else if (state.Attempts >= ActionScoring.MaxAttempts)
        {
            state.IsResolved = true;
            state.Points = ActionScoring.ForIncorrect;
        }

        Changed?.Invoke();
        return new TicketAnswerDto(option.IsCorrect, state.IsResolved, state.Points, option.Feedback);
    }

    // Draws once per shift, so the same tickets show every time the player comes back to the tab
    private List<State> Drawn(int shift)
    {
        if (_byShift.TryGetValue(shift, out var existing)) return existing;

        int wanted = _random.Next(1, 6);
        int maxDifficulty = MaxDifficultyForShift(shift);
        var allTickets = _seed.Tickets.Where(t => t.Options.Any(o => o.IsCorrect)).ToList();
        // Each question prompt has four employee-specific ticket instances. Track the prompt,
        // not only the ticket ID, so a player cannot receive the same question under another name.
        var usedPrompts = _byShift.Values.SelectMany(v => v)
            .Select(s => s.Ticket.Subject)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var pool = allTickets.Where(t => !usedPrompts.Contains(t.Subject))
            .GroupBy(t => t.Subject, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderBy(_ => _random.Next()).First())
            .ToList();
        var fitting = pool.Where(t => t.Difficulty <= maxDifficulty).ToList();

        // Prefer tickets at the shift's difficulty, fall back to easier ones, then to anything left
        var picked = fitting.OrderByDescending(t => t.Difficulty == maxDifficulty).ThenBy(_ => _random.Next())
            .Take(wanted).ToList();
        if (picked.Count < wanted)
            picked.AddRange(pool.Except(picked).OrderBy(_ => _random.Next()).Take(wanted - picked.Count));
        var drawn = picked.Select(t => new State(t)).ToList();
        _byShift[shift] = drawn;
        return drawn;
    }

    private static TicketDto ToDto(State s) => new(
        s.Ticket.Id, s.Ticket.Employee, s.Ticket.Subject, s.Ticket.Message,
        s.Ticket.Options.Select(o => o.Text).ToList(),
        s.Attempts, Math.Max(0, ActionScoring.MaxAttempts - s.Attempts),
        s.IsResolved, s.IsCorrect, s.Points, s.LastFeedback);
}
