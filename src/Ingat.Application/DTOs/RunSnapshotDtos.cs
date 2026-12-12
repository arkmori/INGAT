using Ingat.Domain.Enums;

namespace Ingat.Application.DTOs;

public sealed record SavedDecision(string OrderId, bool Accepted, int Shift);
public sealed record SavedFlag(RecordKind Kind, string RecordId, FlagReason Reason, int Shift);
public sealed record LogisticsSnapshot(Guid RunId, int CurrentShift, RunPhase Phase,
    List<SavedDecision> Decisions, List<SavedFlag> Flags, List<ShiftResultDto> Results);
public sealed record SavedTicket(int Shift, string Id, int Attempts, bool IsResolved, bool IsCorrect, int Points,
    string? LastFeedback);
public sealed record SavedThreat(int Shift, string Source, bool Accepted);
public sealed record SavedMail(MailAction Action, bool LinkClicked, int Points);
public sealed record MailSnapshot(int Seed, Dictionary<string, SavedMail> Progress);
public sealed record RunSnapshot(LogisticsSnapshot Logistics, List<SavedTicket> Tickets, List<SavedThreat> Threats,
    MailSnapshot? Mail, Dictionary<int, DailyReportDto> Reports, int? ObjectivesEmailOpenedShift);
