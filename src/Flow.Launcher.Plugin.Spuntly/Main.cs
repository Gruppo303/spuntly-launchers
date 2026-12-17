using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using Spuntly.Launchers;

namespace Flow.Launcher.Plugin.Spuntly;

/// <summary>Settings saved by Flow Launcher in its own settings folder.</summary>
public class Settings
{
    public int Port { get; set; } = LocalApi.DefaultPort;
    public string Token { get; set; } = "";
}

/// <summary>
/// «sp» in Flow Launcher: «sp compra il latte» saves a note in Spuntly; the
/// same text also searches the notes when the local API is set up.
/// </summary>
public class Main : IAsyncPlugin, IContextMenu, ISettingProvider, IPluginI18n, IDisposable
{
    private const string Icon = "Images\\spuntly.png";
    internal const string StoreCid = "flowlauncher";

    private PluginInitContext _context = null!;
    private Settings _settings = new();
    private readonly LocalApi _api = new();

    public Task InitAsync(PluginInitContext context)
    {
        _context = context;
        _settings = context.API.LoadSettingJsonStorage<Settings>();
        return Task.CompletedTask;
    }

    public async Task<List<Result>> QueryAsync(Query query, CancellationToken token)
    {
        var text = query.Search ?? "";
        var links = Install.Find();
        SearchOutcome? search = null;
        if (links is not null)
        {
            if (string.IsNullOrWhiteSpace(_settings.Token))
            {
                search = SearchOutcome.Of(SearchStatus.NotConfigured);
            }
            else if (!string.IsNullOrWhiteSpace(text))
            {
                search = await _api.SearchAsync(_settings.Port, _settings.Token, text, Planner.MaxNotes, token).ConfigureAwait(false);
            }
        }
        token.ThrowIfCancellationRequested();
        return Planner.Build(text, links, search, StoreCid, DateTimeOffset.Now).Select(ToResult).ToList();
    }

    private Result ToResult(Entry e)
    {
        var r = new Result
        {
            Title = e.Title,
            SubTitle = e.Subtitle,
            IcoPath = Icon,
            Score = e.Score,
            ContextData = e,
            Action = _ => Open(e.Link),
        };
        if (e.Kind == EntryKind.Note && e.Note is not null)
        {
            r.CopyText = e.CopyText;
            r.Preview = new Result.PreviewInfo { Description = e.CopyText };
        }
        return r;
    }

    private bool Open(string link)
    {
        try
        {
            Install.Open(link);
            return true;
        }
        catch (Exception ex)
        {
            _context.API.ShowMsgError("Spuntly", ex.Message);
            return false;
        }
    }

    public List<Result> LoadContextMenus(Result selected)
    {
        if (selected.ContextData is not Entry { Kind: EntryKind.Note, Note: not null } e)
        {
            return new List<Result>();
        }
        var links = Install.Find() ?? new Links();
        return new List<Result>
        {
            new() { Title = Texts.T("openNote"), IcoPath = Icon, Action = _ => Open(e.Link) },
            new() { Title = Texts.T("openInMain"), IcoPath = Icon, Action = _ => Open(links.NoteInMain(e.Note.Id)) },
            new()
            {
                Title = Texts.T("copyText"),
                IcoPath = Icon,
                Action = _ =>
                {
                    _context.API.CopyToClipboard(e.CopyText ?? "", false, true);
                    return true;
                },
            },
        };
    }

    public Control CreateSettingPanel() => new SettingsPanel(_settings, () => _context.API.SaveSettingJsonStorage<Settings>());

    public string GetTranslatedPluginTitle() => "Spuntly";

    public string GetTranslatedPluginDescription() => Texts.T("pluginDescription");

    public void OnCultureInfoChanged(CultureInfo newCulture)
    {
        Texts.Language = newCulture.TwoLetterISOLanguageName;
    }

    public void Dispose() => _api.Dispose();
}
