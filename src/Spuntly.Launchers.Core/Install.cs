using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Spuntly.Launchers;

/// <summary>Is Spuntly on this PC, and which link scheme does it answer to?</summary>
public static class Install
{
    private static Links? _cached;
    private static DateTime _checkedAt;

    /// <summary>
    /// Links for the installed Spuntly, or null when no program answers to
    /// spuntly:// or appunto://. Checked at most once every 30 seconds, so a
    /// fresh install is seen without restarting the launcher.
    /// </summary>
    public static Links? Find()
    {
        if (_checkedAt != default && DateTime.UtcNow - _checkedAt < TimeSpan.FromSeconds(30))
        {
            return _cached;
        }
        _cached = Detect(HasHandler);
        _checkedAt = DateTime.UtcNow;
        return _cached;
    }

    /// <summary>The choice itself, testable: "spuntly" first, then the old "appunto".</summary>
    public static Links? Detect(Func<string, bool> hasHandler)
    {
        foreach (var scheme in new[] { "spuntly", "appunto" })
        {
            if (hasHandler(scheme))
            {
                return new Links(scheme);
            }
        }
        return null;
    }

    /// <summary>Windows: asks the shell which program opens the scheme. The installer
    /// version answers with an executable; the Microsoft Store version has none (the
    /// shell gives ERROR_NO_ASSOCIATION) but answers with an «AppX…» ProgID, as seen
    /// on Windows with Spuntly 0.3.25 from the Store (screenshots workflow, 18/12/2026).</summary>
    public static bool HasHandler(string scheme)
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }
        try
        {
            var exe = Query(AssocstrExecutable, scheme);
            if (exe.Length > 0)
            {
                return true;
            }
            return Query(AssocstrProgId, scheme).StartsWith("AppX", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string Query(int what, string scheme)
    {
        uint size = 1024;
        var sb = new StringBuilder((int)size);
        var hr = AssocQueryStringW(AssocfIsProtocol | AssocfNoTruncate, what, scheme, null, sb, ref size);
        return hr == 0 ? sb.ToString() : "";
    }

    /// <summary>Opens a link with the program Windows assigns to it.</summary>
    public static void Open(string link)
    {
        Process.Start(new ProcessStartInfo(link) { UseShellExecute = true })?.Dispose();
    }

    private const uint AssocfNoTruncate = 0x00000020;
    private const uint AssocfIsProtocol = 0x00001000;
    private const int AssocstrExecutable = 2;
    private const int AssocstrProgId = 20;

    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int AssocQueryStringW(uint flags, int str, string pszAssoc, string? pszExtra, StringBuilder pszOut, ref uint pcchOut);
}
