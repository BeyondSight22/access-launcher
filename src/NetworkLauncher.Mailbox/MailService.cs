using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using MimeKit;

namespace AccessLauncher;

internal sealed record MailMessageSummary(
    UniqueId Id, string From, string Subject, string Date, bool Seen,
    bool HasAttachments);

internal sealed record MailAttachmentInfo(string FileName, long Size);

internal sealed record MailFolderInfo(string Name, string FullName);

// Real mail over IMAP and SMTP. No web pages, no service links:
// folders, messages, reading, replying, composing, deleting.
internal sealed class MailService
{
    private readonly MailAccount _account;
    private ImapClient? _client;
    private IMailFolder? _folder;

    public MailService(MailAccount account) => _account = account;

    private async Task<ImapClient> ConnectAsync()
    {
        if (_client is { IsConnected: true, IsAuthenticated: true })
        {
            return _client;
        }

        _client?.Dispose();
        _client = new ImapClient();
        await _client.ConnectAsync(_account.ImapHost, _account.ImapPort, true);
        await _client.AuthenticateAsync(_account.Email, _account.Password);
        return _client;
    }

    public async Task<List<MailFolderInfo>> GetFoldersAsync()
    {
        var client = await ConnectAsync();
        var folders = new List<MailFolderInfo> { new("Inbox", client.Inbox.FullName) };
        foreach (var folder in await client.GetFoldersAsync(client.PersonalNamespaces[0]))
        {
            if (folder.FullName.Equals(client.Inbox.FullName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var name = folder.Name;
            if (name.Contains("Sent", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Draft", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Trash", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Spam", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Junk", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("Archive", StringComparison.OrdinalIgnoreCase) ||
                name.Contains("All Mail", StringComparison.OrdinalIgnoreCase))
            {
                folders.Add(new MailFolderInfo(name, folder.FullName));
            }
        }

        return folders;
    }

    public async Task<List<MailMessageSummary>> GetMessagesAsync(string folderFullName, int count = 50)
    {
        var client = await ConnectAsync();
        _folder = await client.GetFolderAsync(folderFullName);
        await _folder.OpenAsync(FolderAccess.ReadWrite);
        var total = _folder.Count;
        if (total == 0)
        {
            return [];
        }

        var start = Math.Max(0, total - count);
        var summaries = await _folder.FetchAsync(
            start, total - 1,
            MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope |
            MessageSummaryItems.Flags | MessageSummaryItems.BodyStructure);
        return summaries
            .OrderByDescending(s => s.Envelope?.Date ?? DateTimeOffset.MinValue)
            .Select(s => new MailMessageSummary(
                s.UniqueId,
                s.Envelope?.From?.FirstOrDefault()?.Name
                    ?? s.Envelope?.From?.FirstOrDefault()?.ToString() ?? "Unknown sender",
                string.IsNullOrWhiteSpace(s.Envelope?.Subject) ? "(no subject)" : s.Envelope.Subject,
                (s.Envelope?.Date ?? DateTimeOffset.MinValue).LocalDateTime
                    .ToString("MMM d, h:mm tt"),
                s.Flags?.HasFlag(MessageFlags.Seen) ?? false,
                HasAttachment(s.Body)))
            .ToList();
    }

    public async Task<List<MailMessageSummary>> SearchMessagesAsync(
        string folderFullName, string query, int count = 50)
    {
        var client = await ConnectAsync();
        _folder = await client.GetFolderAsync(folderFullName);
        await _folder.OpenAsync(FolderAccess.ReadWrite);
        var search = SearchQuery.SubjectContains(query)
            .Or(SearchQuery.FromContains(query))
            .Or(SearchQuery.BodyContains(query));
        var ids = await _folder.SearchAsync(search);
        if (ids.Count == 0)
        {
            return [];
        }

        var take = ids.Skip(Math.Max(0, ids.Count - count)).ToList();
        var summaries = await _folder.FetchAsync(
            take,
            MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope |
            MessageSummaryItems.Flags | MessageSummaryItems.BodyStructure);
        return summaries
            .OrderByDescending(s => s.Envelope?.Date ?? DateTimeOffset.MinValue)
            .Select(s => new MailMessageSummary(
                s.UniqueId,
                s.Envelope?.From?.FirstOrDefault()?.Name
                    ?? s.Envelope?.From?.FirstOrDefault()?.ToString() ?? "Unknown sender",
                string.IsNullOrWhiteSpace(s.Envelope?.Subject) ? "(no subject)" : s.Envelope.Subject,
                (s.Envelope?.Date ?? DateTimeOffset.MinValue).LocalDateTime
                    .ToString("MMM d, h:mm tt"),
                s.Flags?.HasFlag(MessageFlags.Seen) ?? false,
                HasAttachment(s.Body)))
            .ToList();
    }

    private static bool HasAttachment(BodyPart? part) => part switch
    {
        BodyPartMultipart multipart => multipart.BodyParts.Any(HasAttachment),
        BodyPartBasic basic => basic.IsAttachment,
        _ => false
    };

    public async Task<(string From, string Subject, string Body,
        List<MailAttachmentInfo> Attachments)> ReadMessageAsync(UniqueId id)
    {
        var client = await ConnectAsync();
        if (_folder is null || !_folder.IsOpen)
        {
            _folder = client.Inbox;
            await _folder.OpenAsync(FolderAccess.ReadWrite);
        }

        var message = await _folder.GetMessageAsync(id);
        await _folder.AddFlagsAsync(id, MessageFlags.Seen, true);
        var body = message.TextBody;
        if (string.IsNullOrWhiteSpace(body))
        {
            body = StripHtml(message.HtmlBody ?? "");
        }

        var attachments = message.Attachments
            .OfType<MimePart>()
            .Select(part => new MailAttachmentInfo(
                part.FileName ?? "attachment",
                part.Content?.Stream?.Length ?? 0))
            .ToList();
        return (
            message.From.FirstOrDefault()?.ToString() ?? "Unknown sender",
            message.Subject ?? "(no subject)",
            string.IsNullOrWhiteSpace(body) ? "(empty message)" : body.Trim(),
            attachments);
    }

    // Saves every attachment of a message into a folder,
    // returning the saved file names. Existing files are kept
    // by numbering the new copy.
    public async Task<List<string>> SaveAttachmentsAsync(UniqueId id, string folder)
    {
        var client = await ConnectAsync();
        if (_folder is null || !_folder.IsOpen)
        {
            _folder = client.Inbox;
            await _folder.OpenAsync(FolderAccess.ReadWrite);
        }

        var message = await _folder.GetMessageAsync(id);
        System.IO.Directory.CreateDirectory(folder);
        var saved = new List<string>();
        foreach (var part in message.Attachments.OfType<MimePart>())
        {
            var name = System.IO.Path.GetFileName(part.FileName ?? "attachment");
            var path = System.IO.Path.Combine(folder, name);
            var stem = System.IO.Path.GetFileNameWithoutExtension(name);
            var ext = System.IO.Path.GetExtension(name);
            var counter = 2;
            while (System.IO.File.Exists(path))
            {
                path = System.IO.Path.Combine(folder, $"{stem} ({counter}){ext}");
                counter++;
            }

            await using var stream = System.IO.File.Create(path);
            if (part.Content is not null)
            {
                await part.Content.DecodeToAsync(stream);
            }

            saved.Add(System.IO.Path.GetFileName(path));
        }

        return saved;
    }

    public async Task DeleteMessageAsync(UniqueId id)
    {
        if (_folder is null)
        {
            return;
        }

        await _folder.AddFlagsAsync(id, MessageFlags.Deleted, true);
        await _folder.ExpungeAsync();
    }

    public async Task SendAsync(string to, string subject, string body,
        IReadOnlyList<string>? attachmentPaths = null)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_account.Email));
        foreach (var address in to.Split([';', ','], StringSplitOptions.RemoveEmptyEntries))
        {
            message.To.Add(MailboxAddress.Parse(address.Trim()));
        }

        message.Subject = subject;
        var builder = new BodyBuilder { TextBody = body };
        if (attachmentPaths is not null)
        {
            foreach (var path in attachmentPaths)
            {
                builder.Attachments.Add(path);
            }
        }

        message.Body = builder.ToMessageBody();

        using var smtp = new SmtpClient();
        await smtp.ConnectAsync(_account.SmtpHost, _account.SmtpPort,
            MailKit.Security.SecureSocketOptions.StartTls);
        await smtp.AuthenticateAsync(_account.Email, _account.Password);
        await smtp.SendAsync(message);
        await smtp.DisconnectAsync(true);
    }

    private static string StripHtml(string html)
    {
        var text = System.Text.RegularExpressions.Regex.Replace(html, "<[^>]+>", " ");
        text = System.Net.WebUtility.HtmlDecode(text);
        return System.Text.RegularExpressions.Regex.Replace(text, @"[ \t]+", " ").Trim();
    }
}
