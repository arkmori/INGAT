using Ingat.Application.DTOs;
using Ingat.Application.Interfaces;
using Ingat.Application.Validation;
using Ingat.Domain.Entities;
using Ingat.Domain.Enums;

namespace Ingat.Application.Services;

/// <summary>
/// The player's mail. Every shift a random batch of mails arrives (newsletters, ads, spam, harmless work mail and
/// phishing attempts). The draw is random per run but fixed by the run's seed, so a run can be replayed in tests.
/// A mail is never delivered twice in one run until its category runs out of unused mails.
/// </summary>
public sealed class MailboxService
{
    // How many mails of each kind arrive per shift (inclusive ranges)
    private static readonly (MailCategory Category, int Min, int Max)[] BatchPlan =
    {
        (MailCategory.NonMalicious, 1, 2),
        (MailCategory.Newsletter, 1, 1),
        (MailCategory.Advertisement, 1, 2),
        (MailCategory.Spam, 1, 2),
        (MailCategory.Phishing, 1, 2),
    };

    private const int FirstMinute = 6 * 60;      // mails arrive between 06:00 and 17:59
    private const int MinutesInWorkday = 12 * 60;

    private readonly IMailTemplateSource _source;
    private readonly LogisticsRunService _run;
    private readonly Func<int> _seedFactory;
    private readonly List<IReadOnlyList<MailDto>> _batches = new();   // index 0 = shift 1
    private readonly HashSet<string> _usedTemplates = new();
    private int _runNumber = -1;
    private int _seed;
    private (int Run, int Shift) _announced = (-1, -1);

    public MailboxService(IMailTemplateSource source, LogisticsRunService run, Func<int>? seedFactory = null)
    {
        _source = source;
        _run = run;
        _seedFactory = seedFactory ?? (() => Random.Shared.Next());
        _run.Changed += OnRunChanged;
        _announced = (_run.RunNumber, _run.CurrentShift);
    }

    /// <summary>Raised when new mails have arrived (a new shift started) or the run was reset.</summary>
    public event Action? Changed;

    /// <summary>The mails of one folder that have arrived so far, newest first.</summary>
    public IReadOnlyList<MailDto> GetMessages(string folder)
    {
        Sync();
        return _batches
            .SelectMany(b => b)
            .Where(m => m.Folder == folder)
            .OrderByDescending(m => m.Shift)
            .ThenByDescending(m => m.MinuteOfDay)
            .ThenBy(m => m.Id, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>Every mail that has arrived so far, in no particular order.</summary>
    public IReadOnlyList<MailDto> GetAll()
    {
        Sync();
        return _batches.SelectMany(b => b).ToList();
    }

    private void OnRunChanged()
    {
        var now = (_run.RunNumber, _run.CurrentShift);
        if (now == _announced) return;

        _announced = now;
        Sync();
        Changed?.Invoke();
    }

    // Starts over after a reset and delivers the batches of every shift up to the current one
    private void Sync()
    {
        if (_runNumber != _run.RunNumber)
        {
            _runNumber = _run.RunNumber;
            _seed = _seedFactory();
            _batches.Clear();
            _usedTemplates.Clear();
        }

        while (_batches.Count < _run.CurrentShift) _batches.Add(Deliver(_batches.Count + 1));
    }

    private IReadOnlyList<MailDto> Deliver(int shift)
    {
        // One random generator per shift, derived from the run seed, so a batch never depends on timing
        var random = new Random(unchecked(_seed * 397 + shift));
        var batch = new List<MailDto>();

        foreach (var (category, min, max) in BatchPlan)
        {
            int count = random.Next(min, max + 1);
            var pool = _source.Templates.Where(t => t.Category == category).ToList();
            var unused = pool.Where(t => !_usedTemplates.Contains(t.Id)).ToList();

            for (int i = 0; i < count; i++)
            {
                // Out of fresh mails in this category: fall back to the whole pool so a shift is never empty
                var candidates = unused.Count > 0 ? unused : pool;
                if (candidates.Count == 0) break;

                var template = candidates[random.Next(candidates.Count)];
                unused.Remove(template);
                _usedTemplates.Add(template.Id);
                batch.Add(ToMail(template, shift, FirstMinute + random.Next(MinutesInWorkday)));
            }
        }

        return batch;
    }

    private static MailDto ToMail(MailTemplate t, int shift, int minute) => new(
        $"{t.Id}@{shift}", t.Category, t.Folder.ToString(), t.SenderName, t.SenderAddress, t.Subject,
        ShiftCalendar.Sent(shift, minute), shift, minute, t.Body, t.Attachment);
}
