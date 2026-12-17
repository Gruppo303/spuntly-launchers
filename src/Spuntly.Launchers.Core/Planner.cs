using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Spuntly.Launchers;

public enum EntryKind
{
    NewNote,
    Capture,
    ToggleNotes,
    OpenApp,
    Note,
    SearchSetup,
    SearchOff,
    SearchBadToken,
    SearchError,
    NoResults,
    GetSpuntly,
}

/// <summary>One row to show in the launcher, whatever the launcher is.</summary>
public sealed record Entry(EntryKind Kind, string Title, string Subtitle, string Link, int Score)
{
    /// <summary>Only for <see cref="EntryKind.Note"/>.</summary>
    public ApiNote? Note { get; init; }

    /// <summary>Text for «Copy» (note text, or the title when the text is hidden).</summary>
    public string? CopyText { get; init; }
}

/// <summary>
/// Decides what the launcher shows for a query. Shared by the Flow Launcher
/// plugin and the Command Palette extension, and fully tested without Windows.
/// </summary>
public static class Planner
{
    public const int MaxNotes = 8;

    /// <param name="query">What the person typed (without the action keyword).</param>
    /// <param name="links">Links with the scheme Spuntly registered, or null if Spuntly is not installed.</param>
    /// <param name="search">Search answer for <paramref name="query"/>, or null if no search ran.</param>
    /// <param name="storeCid">Campaign id for the Store link (e.g. "flowlauncher").</param>
    /// <param name="now">For dates like «today 09:00».</param>
    public static IReadOnlyList<Entry> Build(string? query, Links? links, SearchOutcome? search, string storeCid, DateTimeOffset now)
    {
        var q = (query ?? "").Trim();
        var list = new List<Entry>();
        if (links is null)
        {
            list.Add(new Entry(EntryKind.GetSpuntly, Texts.T("getSpuntly"), Texts.T("getSpuntlySub"), Links.StorePage(storeCid), 100));
            return list;
        }

        if (q.Length == 0)
        {
            list.Add(new Entry(EntryKind.NewNote, Texts.T("newNote"), Texts.T("newNoteEmptySub"), links.NewNote(), 100));
            list.Add(new Entry(EntryKind.Capture, Texts.T("capture"), Texts.T("captureSub"), links.Capture(), 90));
            list.Add(new Entry(EntryKind.ToggleNotes, Texts.T("toggleNotes"), Texts.T("toggleNotesSub"), links.ToggleNotes(), 80));
            list.Add(new Entry(EntryKind.OpenApp, Texts.T("openApp"), Texts.T("openAppSub"), links.Main(), 70));
            if (search?.Status == SearchStatus.NotConfigured)
            {
                list.Add(new Entry(EntryKind.SearchSetup, Texts.T("searchNotes"), Texts.T("searchSetupSub"), links.Integrations(), 60));
            }
            return list;
        }

        var text = Links.Clean(q);
        list.Add(new Entry(EntryKind.NewNote, Texts.T("newNoteWith", OneLine(text, 120)), Texts.T("newNoteWithSub"), links.NewNote(text), 1000));

        switch (search?.Status)
        {
            case null:
                break;
            case SearchStatus.NotConfigured:
                list.Add(new Entry(EntryKind.SearchSetup, Texts.T("searchNotes"), Texts.T("searchSetupSub"), links.Integrations(), 10));
                break;
            case SearchStatus.Off:
                list.Add(new Entry(EntryKind.SearchOff, Texts.T("searchOff"), Texts.T("searchOffSub"), links.Integrations(), 10));
                break;
            case SearchStatus.BadToken:
                list.Add(new Entry(EntryKind.SearchBadToken, Texts.T("searchBadToken"), Texts.T("searchOffSub"), links.Integrations(), 10));
                break;
            case SearchStatus.Error:
                list.Add(new Entry(EntryKind.SearchError, Texts.T("searchError"), Texts.T("searchOffSub"), links.Integrations(), 10));
                break;
            case SearchStatus.Ok when search.Notes.Count == 0:
                list.Add(new Entry(EntryKind.NoResults, Texts.T("noResults", OneLine(q, 60)), Texts.T("newNoteWithSub"), links.NewNote(text), 10));
                break;
            case SearchStatus.Ok:
                var score = 900;
                foreach (var n in search.Notes.Where(n => IsSafeId(n.Id)).Take(MaxNotes))
                {
                    list.Add(new Entry(EntryKind.Note, NoteTitle(n), NoteSubtitle(n, now), links.Note(n.Id), score)
                    {
                        Note = n,
                        CopyText = string.IsNullOrEmpty(n.Text) ? NoteTitle(n) : n.Text,
                    });
                    score -= 10;
                }
                break;
        }
        return list;
    }

    public static bool IsSafeId(string id)
    {
        try
        {
            Links.SafeId(id);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public static string NoteTitle(ApiNote n)
    {
        var t = OneLine(n.Title, 120);
        if (t.Length > 0)
        {
            return t;
        }
        var first = (n.Text ?? "").Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0) ?? "";
        first = OneLine(first, 120);
        return first.Length > 0 ? first : Texts.T("untitled");
    }

    /// <summary>Flags first (reminder, due date, urgent, done, archived), then a
    /// piece of the text that is not already the title. Spuntly never sends the
    /// text of a password-protected note: such a note shows its title only.</summary>
    public static string NoteSubtitle(ApiNote n, DateTimeOffset now)
    {
        var parts = new List<string>();
        if (n.ReminderAt is long r && r > 0)
        {
            parts.Add(Texts.T("reminder", When(r, now)));
        }
        if (n.DueAt is long d && d > 0)
        {
            parts.Add(Texts.T("due", When(d, now)));
        }
        if (n.Urgent)
        {
            parts.Add(Texts.T("urgent"));
        }
        if (n.Done)
        {
            parts.Add(Texts.T("done"));
        }
        if (n.Archived)
        {
            parts.Add(Texts.T("archived"));
        }
        var title = NoteTitle(n);
        var body = OneLine(n.Text, 400);
        if (body.StartsWith(title, StringComparison.Ordinal))
        {
            body = body[title.Length..].TrimStart(' ', '·', '-', ':');
        }
        if (body.Length > 0)
        {
            parts.Add(OneLine(body, 140));
        }
        return string.Join(" · ", parts);
    }

    /// <summary>«14:30» today, «mar 3 dic 14:30» this year, with the year otherwise.</summary>
    public static string When(long unixMs, DateTimeOffset now)
    {
        var at = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToOffset(now.Offset);
        var culture = CultureFor(Texts.Current);
        if (at.Date == now.Date)
        {
            return at.ToString("t", culture);
        }
        var pattern = at.Year == now.Year ? "ddd d MMM" : "d MMM yyyy";
        return $"{at.ToString(pattern, culture)} {at.ToString("t", culture)}";
    }

    internal static CultureInfo CultureFor(string lang) => lang switch
    {
        "it" => CultureInfo.GetCultureInfo("it-IT"),
        "de" => CultureInfo.GetCultureInfo("de-DE"),
        "es" => CultureInfo.GetCultureInfo("es-ES"),
        "fr" => CultureInfo.GetCultureInfo("fr-FR"),
        "pt" => CultureInfo.GetCultureInfo("pt-BR"),
        _ => CultureInfo.GetCultureInfo("en-GB"),
    };

    /// <summary>Collapses white space and cuts with «…».</summary>
    public static string OneLine(string? s, int max)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            return "";
        }
        var flat = string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (flat.Length <= max)
        {
            return flat;
        }
        var cut = flat[..(max - 1)];
        if (char.IsHighSurrogate(cut[^1]))
        {
            cut = cut[..^1];
        }
        return cut.TrimEnd() + "…";
    }
}
