using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Spuntly.Launchers;

namespace Spuntly.CommandPalette;

/// <summary>
/// The «Spuntly» page: what you type becomes a new note (first row), and the
/// same words search your notes when Spuntly's local API is set up.
/// </summary>
internal sealed partial class SpuntlyPage : DynamicListPage, IDisposable
{
    private readonly SettingsStore _settings;
    private readonly LocalApi _api = new();
    private readonly object _gate = new();
    private CancellationTokenSource? _pending;
    private IListItem[] _items = [];

    public SpuntlyPage(SettingsStore settings)
    {
        _settings = settings;
        Icon = Icons.Spuntly;
        Title = "Spuntly";
        Name = Texts.T("openApp");
        PlaceholderText = Texts.T("newNoteEmptySub");
        ShowDetails = true;
        Show("", null);
    }

    public override IListItem[] GetItems()
    {
        lock (_gate)
        {
            return _items;
        }
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        CancellationTokenSource cts;
        lock (_gate)
        {
            _pending?.Cancel();
            _pending = cts = new CancellationTokenSource();
        }
        var links = Install.Find();
        var token = _settings.Token;
        var configured = !string.IsNullOrWhiteSpace(token);
        // The «new note» row shows at once; notes follow when Spuntly answers.
        Show(newSearch, links is null ? null : configured ? null : SearchOutcome.Of(SearchStatus.NotConfigured));
        if (links is null || !configured || string.IsNullOrWhiteSpace(newSearch))
        {
            return;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(120, cts.Token).ConfigureAwait(false);
                IsLoading = true;
                var outcome = await _api.SearchAsync(_settings.Port, token, newSearch, Planner.MaxNotes, cts.Token).ConfigureAwait(false);
                if (!cts.IsCancellationRequested)
                {
                    Show(newSearch, outcome);
                }
            }
            catch (OperationCanceledException)
            {
            }
            finally
            {
                if (!cts.IsCancellationRequested)
                {
                    IsLoading = false;
                }
            }
        });
    }

    private void Show(string search, SearchOutcome? outcome)
    {
        var links = Install.Find();
        if (links is not null && string.IsNullOrWhiteSpace(search) && outcome is null && string.IsNullOrWhiteSpace(_settings.Token))
        {
            outcome = SearchOutcome.Of(SearchStatus.NotConfigured);
        }
        var entries = Planner.Build(search, links, outcome, OpenLinkCommand.StoreCid, DateTimeOffset.Now);
        var items = entries.Select(e => (IListItem)ToItem(e, links)).ToArray();
        lock (_gate)
        {
            _items = items;
        }
        RaiseItemsChanged(items.Length);
    }

    private static ListItem ToItem(Entry e, Links? links)
    {
        var command = new OpenLinkCommand(e.Kind == EntryKind.Note ? Texts.T("openNote") : e.Title, _ => e.Link);
        var item = new ListItem(command)
        {
            Title = e.Title,
            Subtitle = e.Subtitle,
            Icon = Icons.Spuntly,
        };
        if (e.Kind == EntryKind.Note && e.Note is not null && links is not null)
        {
            var id = e.Note.Id;
            item.MoreCommands =
            [
                new CommandContextItem(new OpenLinkCommand(Texts.T("openInMain"), l => l.NoteInMain(id))),
                new CommandContextItem(new CopyTextCommand(e.CopyText ?? "") { Name = Texts.T("copyText") }),
            ];
            if (!string.IsNullOrEmpty(e.Note.Text))
            {
                item.Details = new Details { Title = e.Title, Body = e.Note.Text };
            }
        }
        return item;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _pending?.Cancel();
        }
        _api.Dispose();
    }
}
