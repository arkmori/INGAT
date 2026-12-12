namespace Ingat.App.ViewModels.Browser;

public sealed record EmailMessage(
    string Folder,
    string Sender,
    string SenderAddress,
    string Subject,
    string Time,
    IReadOnlyList<string> Body,
    IReadOnlyList<string> Objectives,
    string? Attachment = null,
    string? Id = null,
    Ingat.Domain.Enums.MailCategory? Category = null,
    Ingat.Domain.Enums.MailAction Action = Ingat.Domain.Enums.MailAction.None,
    bool LinkClicked = false,
    int Points = 0,
    bool IsObjectivesMail = false)
{
    public string? TutorialId => IsObjectivesMail ? Ingat.App.ViewModels.Tutorial.TutorialIds.ObjectiveMail : null;
    public string From => $"{Sender} <{SenderAddress}>";
    public string Preview => Body.Count > 0 ? Body[0] : "";
    public bool HasObjectives => Objectives.Count > 0;
    public bool HasAttachment => !string.IsNullOrEmpty(Attachment);
    public bool HasLink => Body.Any(line =>
        line.Contains("http://", StringComparison.OrdinalIgnoreCase) ||
        line.Contains("https://", StringComparison.OrdinalIgnoreCase));
    public bool IsScorableMail => Id is not null;

    public IReadOnlyList<string> NumberedObjectives =>
        Objectives.Select((o, i) => $"{i + 1}. {o}").ToList();
}