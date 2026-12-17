using System;
using System.Windows;
using System.Windows.Controls;
using Spuntly.Launchers;

namespace Flow.Launcher.Plugin.Spuntly;

/// <summary>Settings page inside Flow Launcher › Plugins › Spuntly, built in code.</summary>
public sealed class SettingsPanel : UserControl
{
    public SettingsPanel(Settings settings, Action save)
    {
        var help = new TextBlock
        {
            Text = Texts.T("settingsHelp"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12),
        };

        var port = new TextBox { Text = settings.Port.ToString(System.Globalization.CultureInfo.InvariantCulture), Width = 120, HorizontalAlignment = HorizontalAlignment.Left };
        var token = new PasswordBox { Password = settings.Token, MinWidth = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var saved = new TextBlock { Margin = new Thickness(0, 8, 0, 0), Opacity = 0.7 };

        void Save()
        {
            if (int.TryParse(port.Text.Trim(), out var p) && LocalApi.ValidPort(p))
            {
                settings.Port = p;
            }
            settings.Token = token.Password.Trim();
            save();
            saved.Text = Texts.T("settingsSaved");
        }

        port.LostFocus += (_, _) => Save();
        token.PasswordChanged += (_, _) => Save();

        var stack = new StackPanel { Margin = new Thickness(70, 14, 18, 14) };
        stack.Children.Add(help);
        stack.Children.Add(new TextBlock { Text = Texts.T("settingsPort"), Margin = new Thickness(0, 0, 0, 4) });
        stack.Children.Add(port);
        stack.Children.Add(new TextBlock { Text = Texts.T("settingsToken"), Margin = new Thickness(0, 12, 0, 4) });
        stack.Children.Add(token);
        stack.Children.Add(saved);
        Content = stack;
    }
}
