using System;

namespace Spuntly.Launchers;

/// <summary>
/// Links that Spuntly understands (the same ones listed in Spuntly ›
/// Settings › Integrations). They work without the local API and without an
/// account: Windows hands them to the running Spuntly, or starts it.
/// </summary>
public sealed class Links
{
    /// <summary>Longest text sent in a link. Spuntly accepts 100,000
    /// characters; a link this long stays well inside Windows' limits.</summary>
    public const int MaxText = 8000;

    public Links(string scheme = "spuntly")
    {
        Scheme = scheme;
    }

    /// <summary>"spuntly" (since Spuntly 0.3) or "appunto" (older versions).</summary>
    public string Scheme { get; }

    public string NewNote(string? text = null)
    {
        var t = Clean(text);
        return t.Length == 0 ? $"{Scheme}://new" : $"{Scheme}://new?text={Uri.EscapeDataString(t)}";
    }

    public string Capture() => $"{Scheme}://capture";

    public string ToggleNotes() => $"{Scheme}://toggle-notes";

    public string Main() => $"{Scheme}://main";

    public string Integrations() => $"{Scheme}://main/settings/integrations";

    /// <summary>Opens a note (as a sticky note when they are on).</summary>
    public string Note(string id) => $"{Scheme}://note/{SafeId(id)}";

    /// <summary>Opens a note inside the main window.</summary>
    public string NoteInMain(string id) => $"{Scheme}://main/note/{SafeId(id)}";

    /// <summary>Spuntly's page in the Microsoft Store, opened by the Store app.
    /// <paramref name="cid"/> lets Partner Center count where installs come from.</summary>
    public static string StorePage(string cid) =>
        $"ms-windows-store://pdp/?ProductId=9NHV4BRTW17K&cid={Uri.EscapeDataString(cid)}";

    /// <summary>Trims, drops control characters except new lines and tabs, cuts to <see cref="MaxText"/>.</summary>
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }
        var sb = new System.Text.StringBuilder(Math.Min(text.Length, MaxText));
        foreach (var c in text.Trim())
        {
            if (char.IsControl(c) && c != '\n' && c != '\t')
            {
                continue;
            }
            if (sb.Length >= MaxText)
            {
                break;
            }
            sb.Append(c);
        }
        // Never cut a surrogate pair in half.
        if (sb.Length > 0 && char.IsHighSurrogate(sb[^1]))
        {
            sb.Length--;
        }
        return sb.ToString().Trim();
    }

    /// <summary>Spuntly ids are UUIDs/ULIDs: anything else is refused here too.</summary>
    public static string SafeId(string id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > 64)
        {
            throw new ArgumentException("invalid note id", nameof(id));
        }
        foreach (var c in id)
        {
            if (!(char.IsAsciiLetterOrDigit(c) || c == '-' || c == '_'))
            {
                throw new ArgumentException("invalid note id", nameof(id));
            }
        }
        return id;
    }
}
