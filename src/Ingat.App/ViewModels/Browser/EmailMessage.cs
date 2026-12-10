namespace Ingat.App.ViewModels.Browser;

public sealed record EmailMessage(
    string Folder,
    string Sender,
    string SenderAddress,
    string Subject,
    string Time,
    IReadOnlyList<string> Body,
    IReadOnlyList<string> Objectives,
    string? Attachment = null)
{
    public string From => $"{Sender} <{SenderAddress}>";
    public string Preview => Body.Count > 0 ? Body[0] : "";
    public bool HasObjectives => Objectives.Count > 0;
    public bool HasAttachment => !string.IsNullOrEmpty(Attachment);

    public IReadOnlyList<string> NumberedObjectives =>
        Objectives.Select((o, i) => $"{i + 1}. {o}").ToList();
}