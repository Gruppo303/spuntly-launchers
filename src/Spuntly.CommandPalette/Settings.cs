using System;
using System.Globalization;
using System.IO;
using Microsoft.CommandPalette.Extensions.Toolkit;
using Spuntly.Launchers;

namespace Spuntly.CommandPalette;

/// <summary>Port and token of Spuntly's local API, saved in this extension's own folder.</summary>
public sealed class SettingsStore : JsonSettingsManager
{
    private readonly TextSetting _port;
    private readonly TextSetting _token;

    public SettingsStore()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Spuntly.CommandPalette");
        Directory.CreateDirectory(dir);
        FilePath = Path.Combine(dir, "settings.json");

        _port = new TextSetting("port", Texts.T("settingsPort"), Texts.T("settingsHelp"), LocalApi.DefaultPort.ToString(CultureInfo.InvariantCulture));
        _token = new TextSetting("token", Texts.T("settingsToken"), "", "");
        Settings.Add(_port);
        Settings.Add(_token);
        LoadSettings();
        Settings.SettingsChanged += (_, _) => SaveSettings();
    }

    public int Port => int.TryParse(_port.Value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var p) && LocalApi.ValidPort(p) ? p : LocalApi.DefaultPort;

    public string Token => _token.Value?.Trim() ?? "";
}
