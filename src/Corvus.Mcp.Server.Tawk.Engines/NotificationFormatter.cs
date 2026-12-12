using System.Globalization;
using Corvus.Mcp.Server.Tawk.Core;

namespace Corvus.Mcp.Server.Tawk.Engines;

public sealed class NotificationFormatter(TimeProvider? timeProvider = null) : INotificationFormatter
{
    private readonly TimeZoneInfo _timeZone = (timeProvider ?? TimeProvider.System).LocalTimeZone;

    public string Header(ChatRef chat, ChatMessage message)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(message);
        var sender = message.FromMe ? "the user (sent from their own account)" : Name(message.SenderName ?? message.Sender ?? "someone");
        return $"WhatsApp message from {sender} in \"{Name(chat.Name)}\":";
    }

    public string Read(ChatRef chat, string messageId, ReaderRef reader)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(reader);
        var who = Name(string.IsNullOrWhiteSpace(reader.Name) ? reader.Jid : reader.Name);
        return $"Read receipt: {who} read the user's message in \"{Name(chat.Name)}\" (id {Name(messageId)}).";
    }

    public string ReadMany(ChatRef chat, int count, ReaderRef reader)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(reader);
        var who = Name(string.IsNullOrWhiteSpace(reader.Name) ? reader.Jid : reader.Name);
        return string.Create(CultureInfo.InvariantCulture, $"Read receipts: {who} read {count} of the user's messages in \"{Name(chat.Name)}\".");
    }

    public string Played(ChatRef chat, string messageId, ReaderRef player, long at)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(player);
        var who = Name(string.IsNullOrWhiteSpace(player.Name) ? player.Jid : player.Name);
        var when = at > 0
            ? " at " + TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(at), _timeZone).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            : string.Empty;
        return $"Played: {who} played the user's voice note or video in \"{Name(chat.Name)}\" (id {Name(messageId)}){when}.";
    }

    public string Activity(MessageActivityEvent activity)
    {
        ArgumentNullException.ThrowIfNull(activity);
        var who = Name(string.IsNullOrWhiteSpace(activity.Who?.Name) ? activity.Who?.Jid ?? "someone" : activity.Who.Name);
        var chat = Name(activity.Chat.Name);
        var id = Name(activity.MessageId);
        return activity.Kind switch
        {
            ActivityKind.Reaction when string.IsNullOrEmpty(activity.Emoji) =>
                $"Reaction removed: {who} took back their reaction to the user's message in \"{chat}\" (id {id}).",
            ActivityKind.Reaction =>
                $"Reaction: {who} reacted {Name(activity.Emoji!)} to the user's message in \"{chat}\" (id {id}).",
            ActivityKind.Edited => $"Message edited: {who} changed their message in \"{chat}\" (id {id}). It now reads:",
            ActivityKind.Deleted => $"Message deleted: {who} deleted their message in \"{chat}\" (id {id}).",
            _ => $"Scheduled message sent: the user's scheduled message {id} went out in \"{chat}\".",
        };
    }

    public string Presence(PresenceEvent presence)
    {
        ArgumentNullException.ThrowIfNull(presence);
        var who = Name(string.IsNullOrWhiteSpace(presence.Who.Name) ? presence.Who.Jid : presence.Who.Name);
        var chat = Name(presence.Chat.Name);
        if (presence.Online)
        {
            return $"Online status: {who} came online in \"{chat}\".";
        }

        if (presence.LastSeen is not { } seconds)
        {
            return $"Online status: {who} went offline in \"{chat}\".";
        }

        var seen = TimeZoneInfo.ConvertTime(DateTimeOffset.FromUnixTimeSeconds(seconds), _timeZone);
        return string.Create(CultureInfo.InvariantCulture, $"Online status: {who} went offline in \"{chat}\" (last seen {seen:yyyy-MM-dd HH:mm}).");
    }

    private static string Name(string name) => PlainName.Of(name);
}
