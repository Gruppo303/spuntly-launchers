using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Spuntly.Launchers;

namespace Spuntly.CommandPalette;

public sealed partial class SpuntlyCommandsProvider : CommandProvider
{
    private readonly SettingsStore _settings = new();
    private readonly ICommandItem[] _commands;
    private readonly IFallbackCommandItem[] _fallbacks;

    public SpuntlyCommandsProvider()
    {
        Id = "Gruppo303.Spuntly";
        DisplayName = "Spuntly";
        Icon = Icons.Spuntly;
        Settings = _settings.Settings;

        _commands =
        [
            new CommandItem(new SpuntlyPage(_settings))
            {
                Title = "Spuntly",
                Subtitle = Texts.T("pluginDescription"),
                Icon = Icons.Spuntly,
                MoreCommands = [new CommandContextItem(_settings.Settings.SettingsPage)],
            },
            new CommandItem(new OpenLinkCommand(Texts.T("capture"), l => l.Capture()))
            {
                Title = Texts.T("capture"),
                Subtitle = "Spuntly",
                Icon = Icons.Spuntly,
            },
            new CommandItem(new OpenLinkCommand(Texts.T("toggleNotes"), l => l.ToggleNotes()))
            {
                Title = Texts.T("toggleNotes"),
                Subtitle = "Spuntly",
                Icon = Icons.Spuntly,
            },
        ];
        _fallbacks = [new SaveInSpuntlyFallback()];
    }

    public override ICommandItem[] TopLevelCommands() => _commands;

    public override IFallbackCommandItem[]? FallbackCommands() => _fallbacks;
}

/// <summary>
/// Shown under anything typed in Command Palette's main box:
/// «Save in Spuntly: …». One Enter and the thought is saved.
/// </summary>
internal sealed partial class SaveInSpuntlyFallback : FallbackCommandItem
{
    private readonly SaveCommand _save;

    public SaveInSpuntlyFallback()
        : this(new SaveCommand())
    {
    }

    private SaveInSpuntlyFallback(SaveCommand save)
        : base(save, Texts.T("saveInSpuntly", "…").TrimEnd('…', ' ', ':'), "Gruppo303.Spuntly.save")
    {
        _save = save;
        Icon = Icons.Spuntly;
        _save.Name = "";
        Title = "";
        Subtitle = "";
    }

    public override void UpdateQuery(string query)
    {
        var text = Links.Clean(query);
        _save.Text = text;
        if (text.Length == 0)
        {
            // An item with no title takes its command's name: clear both, or the
            // fallback would show «New note» with nothing typed.
            _save.Name = "";
            Title = "";
            Subtitle = "";
            return;
        }
        _save.Name = Texts.T("newNote");
        Title = Texts.T("saveInSpuntly", Planner.OneLine(text, 120));
        Subtitle = Install.Find() is null ? Texts.T("getSpuntly") : Texts.T("newNoteWithSub");
    }

    private sealed partial class SaveCommand : InvokableCommand
    {
        public string Text { get; set; } = "";

        public SaveCommand()
        {
            Name = Texts.T("newNote");
            Icon = Icons.Spuntly;
        }

        public override ICommandResult Invoke()
        {
            var links = Install.Find();
            try
            {
                Install.Open(links is null ? Links.StorePage(OpenLinkCommand.StoreCid) : links.NewNote(Text));
                return CommandResult.Dismiss();
            }
            catch (System.Exception)
            {
                return CommandResult.KeepOpen();
            }
        }
    }
}
