using System;
using System.Threading;
using Microsoft.CommandPalette.Extensions;
using Shmuelie.WinRTServer;
using Shmuelie.WinRTServer.CsWinRT;

namespace Spuntly.CommandPalette;

public static class Program
{
    [MTAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "-RegisterProcessAsComServer")
        {
            ComServer server = new();
            ManualResetEvent disposed = new(false);
            SpuntlyExtension extension = new(disposed);
            server.RegisterClass<SpuntlyExtension, IExtension>(() => extension);
            server.Start();
            disposed.WaitOne();
            server.Stop();
            server.UnsafeDispose();
        }
        else
        {
            // Started by hand (Start menu): show this extension's page in
            // Command Palette (it opens the Gallery if the page is not there yet).
            try
            {
                Spuntly.Launchers.Install.Open("x-cmdpal://extensions/gallery/gruppo303.spuntly");
            }
            catch (Exception)
            {
                // Command Palette is not installed: nothing else to do.
            }
        }
    }
}
