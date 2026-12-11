namespace Ingat.Domain.Enums;

/// <summary>What a mail really is. Hidden from the player: the Email tab never shows the category.</summary>
public enum MailCategory { NonMalicious, Newsletter, Advertisement, Spam, Phishing }

/// <summary>The folder the mail filter delivers a mail to. Some junk slips into the Inbox, some phishing is caught.</summary>
public enum MailFolder { Inbox, Spam }

public enum MailAction { None, MarkRead, Report, Delete }
