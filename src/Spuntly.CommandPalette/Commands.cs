using System;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Spuntly.Launchers;

namespace Spuntly.CommandPalette;

/// <summary>Opens a Spuntly link. The link is worked out when invoked, so it
/// always uses the scheme of the Spuntly installed right now.</summary>
internal sealed partial class OpenLinkCommand : InvokableCommand
{
    internal const string StoreCid = "cmdpal";

    private readonly Func<Links, string> _link;

    public OpenLinkCommand(string name, Func<Links, string> link)
    {
        Name = name;
        _link = link;
        Icon = Icons.Spuntly;
    }

    public override ICommandResult Invoke()
    {
        var links = Install.Find();
        try
        {
            Install.Open(links is null ? Links.StorePage(StoreCid) : _link(links));
            return CommandResult.Dismiss();
        }
        catch (Exception)
        {
            return CommandResult.KeepOpen();
        }
    }
}

internal static class Icons
{
    public static readonly IconInfo Spuntly = IconHelpers.FromRelativePath("Assets\\Spuntly.png");
}
