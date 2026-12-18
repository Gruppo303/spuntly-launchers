// Windows smoke test, run by .github/workflows/build.yml on a Windows machine.
//
//   WindowsSmoke record <link>             (used as the spuntly:// handler)
//   WindowsSmoke flow <plugin folder>      Flow Launcher plugin, real Flow.Launcher.Plugin.dll
//   WindowsSmoke cmdpal                    Command Palette extension, installed package, real COM
//
// Both run against a fake Spuntly local API (127.0.0.1:47399) and a fake
// spuntly:// handler (this program with «record») registered for the user.
// Any failed check ends the program with code 1.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

internal static class Program
{
    private const int Port = 47399;
    private const string Token = "smoke-token-1234567890";
    private static readonly string LinksFile = Path.Combine(Path.GetTempPath(), "spuntly-smoke-links.txt");
    private static int _failures;

    private static async Task<int> Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "record")
        {
            File.AppendAllText(LinksFile, args[1] + Environment.NewLine);
            return 0;
        }
        System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        System.Globalization.CultureInfo.CurrentUICulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        RegisterRecorder();
        using var api = FakeApi.Start();
        try
        {
            switch (args.FirstOrDefault())
            {
                case "flow":
                    await FlowTest.Run(args[1]);
                    break;
                case "cmdpal":
                    await CmdPal.Run();
                    break;
                default:
                    Console.WriteLine("usage: flow <plugin folder> | cmdpal");
                    return 2;
            }
        }
        catch (Exception e)
        {
            Fail("unexpected exception: " + e);
        }
        Console.WriteLine(_failures == 0 ? "ALL CHECKS PASSED" : $"{_failures} CHECK(S) FAILED");
        return _failures == 0 ? 0 : 1;
    }

    internal static void Check(bool ok, string what)
    {
        Console.WriteLine((ok ? "  ok   " : "  FAIL ") + what);
        if (!ok)
        {
            _failures++;
        }
    }

    internal static void Fail(string what) => Check(false, what);

    /// <summary>spuntly:// → this program with «record», for the current user only.</summary>
    private static void RegisterRecorder()
    {
        var exe = Environment.ProcessPath!;
        using var key = Registry.CurrentUser.CreateSubKey(@"Software\Classes\spuntly");
        key.SetValue("", "URL:Spuntly (smoke test)");
        key.SetValue("URL Protocol", "");
        using var cmd = key.CreateSubKey(@"shell\open\command");
        cmd.SetValue("", $"\"{exe}\" record \"%1\"");
        File.Delete(LinksFile);
    }

    /// <summary>Waits until the recorder has written <paramref name="link"/>. Windows hands the
    /// handler «spuntly://new/?text=…» for «spuntly://new?text=…» (it adds the slash before the
    /// query); Spuntly reads both the same way (cli.rs, test deep_links), so both count.</summary>
    internal static async Task<bool> Opened(string link)
    {
        static string Same(string l) => l.Trim().Replace("/?", "?");
        for (var i = 0; i < 50; i++)
        {
            if (File.Exists(LinksFile) && File.ReadAllLines(LinksFile).Any(l => Same(l) == Same(link)))
            {
                return true;
            }
            await Task.Delay(200);
        }
        Console.WriteLine("    links seen: " + (File.Exists(LinksFile) ? File.ReadAllText(LinksFile) : "(none)"));
        return false;
    }

    internal static class FakeApi
    {
        public static int Requests;

        public static HttpListener Start()
        {
            var l = new HttpListener();
            l.Prefixes.Add($"http://127.0.0.1:{Port}/");
            l.Start();
            _ = Task.Run(async () =>
            {
                while (l.IsListening)
                {
                    HttpListenerContext ctx;
                    try
                    {
                        ctx = await l.GetContextAsync();
                    }
                    catch
                    {
                        return;
                    }
                    Interlocked.Increment(ref Requests);
                    var auth = ctx.Request.Headers["Authorization"];
                    string body;
                    if (auth != "Bearer " + Token)
                    {
                        ctx.Response.StatusCode = 401;
                        body = """{"error":{"code":"unauthorized","message":"Token mancante o non valido."}}""";
                    }
                    else if (ctx.Request.Url!.AbsolutePath == "/v1/notes" && (ctx.Request.QueryString["q"] ?? "").Contains("latte"))
                    {
                        body = """[{"id":"01a285ca-75eb-7568-8f98-fbb0c91663ab","kind":"quick","title":"","text":"compra il latte\ne il pane","html":"","color":"yellow","urgent":true,"pinned":false,"done":false,"priority":0,"listId":null,"tagIds":[],"dueAt":null,"reminderAt":null,"onDesktop":true,"archived":false,"deleted":false,"createdAt":1,"updatedAt":2}]""";
                    }
                    else
                    {
                        body = "[]";
                    }
                    var bytes = Encoding.UTF8.GetBytes(body);
                    ctx.Response.ContentType = "application/json";
                    await ctx.Response.OutputStream.WriteAsync(bytes);
                    ctx.Response.Close();
                }
            });
            return l;
        }
    }

    // -----------------------------------------------------------------------
    // Flow Launcher
    // -----------------------------------------------------------------------
    internal static class FlowTest
    {
        public static async Task Run(string folder)
        {
            Console.WriteLine("Flow Launcher plugin");
            var json = File.ReadAllText(Path.Combine(folder, "plugin.json"));
            var asm = Assembly.LoadFrom(Path.Combine(folder, "Flow.Launcher.Plugin.Spuntly.dll"));
            var mainType = asm.GetType("Flow.Launcher.Plugin.Spuntly.Main", throwOnError: true)!;
            var settingsType = asm.GetType("Flow.Launcher.Plugin.Spuntly.Settings", throwOnError: true)!;
            Check(json.Contains("\"ExecuteFileName\": \"Flow.Launcher.Plugin.Spuntly.dll\""), "plugin.json points to the dll");
            Check(!File.Exists(Path.Combine(folder, "Flow.Launcher.Plugin.dll")), "the plugin does not carry its own Flow.Launcher.Plugin.dll");

            foreach (var (token, expectNote) in new[] { (Token, true), ("wrong-token", false), ("", false) })
            {
                var settings = Activator.CreateInstance(settingsType)!;
                settingsType.GetProperty("Port")!.SetValue(settings, Port);
                settingsType.GetProperty("Token")!.SetValue(settings, token);
                var api = ApiProxy.Create(settings);
                var plugin = (global::Flow.Launcher.Plugin.IAsyncPlugin)Activator.CreateInstance(mainType)!;
                var meta = new global::Flow.Launcher.Plugin.PluginMetadata { ID = "2638b3ea-73b2-4e3c-ba54-deec70730804", Name = "Spuntly" };
                await plugin.InitAsync(new global::Flow.Launcher.Plugin.PluginInitContext(meta, api));
                var results = await plugin.QueryAsync(MakeQuery("sp latte", "sp", "latte"), CancellationToken.None);
                Console.WriteLine($"  token «{token}»: " + string.Join(" | ", results.Select(r => r.Title)));
                Check(results.Count >= 2, "at least two results");
                Check(results[0].Title == "New note: latte", "first result is the new note");
                if (expectNote)
                {
                    Check(results.Any(r => r.Title == "compra il latte" && r.SubTitle.StartsWith("Urgent")), "the note from Spuntly is listed");
                    var note = results.First(r => r.Title == "compra il latte");
                    var menu = ((global::Flow.Launcher.Plugin.IContextMenu)plugin).LoadContextMenus(note);
                    Check(menu.Count == 3, "note context menu has three entries");
                    note.Action!(new global::Flow.Launcher.Plugin.ActionContext());
                    Check(await Opened("spuntly://note/01a285ca-75eb-7568-8f98-fbb0c91663ab"), "Enter on the note opens it in Spuntly");
                    results[0].Action!(new global::Flow.Launcher.Plugin.ActionContext());
                    Check(await Opened("spuntly://new?text=latte"), "Enter on «New note» sends the text to Spuntly");
                }
                else if (token.Length > 0)
                {
                    Check(results.Any(r => r.Title.StartsWith("The token is no longer valid")), "wrong token is explained");
                }
                else
                {
                    Check(results.Any(r => r.Title == "Search your notes"), "search setup is explained");
                }
            }
            var empty = (global::Flow.Launcher.Plugin.IAsyncPlugin)Activator.CreateInstance(mainType)!;
            var s2 = Activator.CreateInstance(settingsType)!;
            await empty.InitAsync(new global::Flow.Launcher.Plugin.PluginInitContext(new global::Flow.Launcher.Plugin.PluginMetadata(), ApiProxy.Create(s2)));
            var home = await empty.QueryAsync(MakeQuery("sp ", "sp", ""), CancellationToken.None);
            Check(home.Select(r => r.Title).SequenceEqual(new[] { "New note", "Quick capture", "Show or hide sticky notes", "Open Spuntly", "Search your notes" }), "empty query lists the actions");
            // WPF controls live on an STA thread, as in Flow Launcher.
            object? panel = null;
            Exception? panelError = null;
            var sta = new Thread(() =>
            {
                try
                {
                    panel = ((global::Flow.Launcher.Plugin.ISettingProvider)empty).CreateSettingPanel();
                }
                catch (Exception e)
                {
                    panelError = e;
                }
            });
            sta.SetApartmentState(ApartmentState.STA);
            sta.Start();
            sta.Join();
            Check(panel is not null && panelError is null, "settings panel builds " + panelError?.Message);
        }

        private static global::Flow.Launcher.Plugin.Query MakeQuery(string raw, string keyword, string search)
        {
            var q = new global::Flow.Launcher.Plugin.Query();
            void Set(string name, object value)
            {
                var p = typeof(global::Flow.Launcher.Plugin.Query).GetProperty(name)!;
                if (p.SetMethod is not null)
                {
                    p.SetValue(q, value);
                    return;
                }
                var f = typeof(global::Flow.Launcher.Plugin.Query).GetField($"<{name}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                f?.SetValue(q, value);
            }
            Set("RawQuery", raw);
            Set("OriginalQuery", raw);
            Set("ActionKeyword", keyword);
            Set("Search", search);
            Set("SearchTerms", search.Split(' ', StringSplitOptions.RemoveEmptyEntries));
            return q;
        }
    }

    /// <summary>IPublicAPI with only what the plugin uses; everything else returns defaults.</summary>
    public class ApiProxy : DispatchProxy
    {
        private object _settings = null!;

        public static global::Flow.Launcher.Plugin.IPublicAPI Create(object settings)
        {
            var p = Create<global::Flow.Launcher.Plugin.IPublicAPI, ApiProxy>();
            ((ApiProxy)(object)p)._settings = settings;
            return p;
        }

        protected override object? Invoke(MethodInfo? method, object?[]? args)
        {
            if (method is null)
            {
                return null;
            }
            if (method.Name == "LoadSettingJsonStorage")
            {
                return _settings;
            }
            if (method.Name is "ShowMsgError" or "ShowMsg")
            {
                Fail("plugin showed an error: " + string.Join(" / ", args ?? []));
                return null;
            }
            var t = method.ReturnType;
            if (t == typeof(void))
            {
                return null;
            }
            if (t == typeof(Task))
            {
                return Task.CompletedTask;
            }
            return t.IsValueType ? Activator.CreateInstance(t) : null;
        }
    }

    // -----------------------------------------------------------------------
    // Command Palette
    // -----------------------------------------------------------------------
    internal static class CmdPal
    {
        private static readonly Guid Clsid = new("30CC530B-17FE-4F7E-92A7-6D24C99218A5");

        [DllImport("ole32.dll")]
        private static extern int CoCreateInstance(in Guid clsid, IntPtr outer, uint ctx, in Guid iid, out IntPtr ppv);

        public static async Task Run()
        {
            Console.WriteLine("Command Palette extension");
            // The extension reads port and token from its settings file (written
            // here before it starts, as the Settings page would).
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Spuntly.CommandPalette");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "settings.json"), $$"""{"port":"{{Port}}","token":"{{Token}}"}""");

            // Same call as Command Palette (ExtensionWrapper): ask directly for IExtension.
            var iid = typeof(Microsoft.CommandPalette.Extensions.IExtension).GUID;
            var hr = CoCreateInstance(Clsid, IntPtr.Zero, 4 /* CLSCTX_LOCAL_SERVER */, iid, out var ptr);
            Check(hr == 0, $"COM activation of the installed extension (hr=0x{hr:X8})");
            if (hr != 0)
            {
                return;
            }
            var ext = WinRT.MarshalInterface<Microsoft.CommandPalette.Extensions.IExtension>.FromAbi(ptr);
            Marshal.Release(ptr);
            var provider = ext.GetProvider(Microsoft.CommandPalette.Extensions.ProviderType.Commands) as Microsoft.CommandPalette.Extensions.ICommandProvider;
            Check(provider is not null, "the extension gives a commands provider");
            if (provider is null)
            {
                return;
            }
            Check(provider.DisplayName == "Spuntly", "provider name");
            var top = provider.TopLevelCommands();
            Console.WriteLine("  top level: " + string.Join(" | ", top.Select(c => c.Title)));
            Check(top.Length == 3, "three top level commands");
            Check(top.Select(c => c.Title).SequenceEqual(new[] { "Spuntly", "Quick capture", "Show or hide sticky notes" }), "top level titles");

            var fallbacks = provider.FallbackCommands();
            Check(fallbacks?.Length == 1, "one fallback command");
            if (fallbacks?.Length == 1)
            {
                var fb = fallbacks[0];
                fb.FallbackHandler.UpdateQuery("compra il latte");
                Console.WriteLine("  fallback: " + fb.Title);
                Check(fb.Title == "Save in Spuntly: compra il latte", "fallback title follows the query");
                var res = ((Microsoft.CommandPalette.Extensions.IInvokableCommand)fb.Command).Invoke(null!);
                Check(res.Kind == Microsoft.CommandPalette.Extensions.CommandResultKind.Dismiss, "fallback closes the palette");
                Check(await Opened("spuntly://new?text=compra%20il%20latte"), "fallback sends the text to Spuntly");
                fb.FallbackHandler.UpdateQuery("");
                Check(fb.Title == "", $"fallback hides with an empty query (title «{fb.Title}»)");
            }

            var page = top[0].Command as Microsoft.CommandPalette.Extensions.IDynamicListPage;
            Check(page is not null, "«Spuntly» opens a dynamic list page");
            if (page is null)
            {
                return;
            }
            var home = page.GetItems();
            Console.WriteLine("  page (empty): " + string.Join(" | ", home.Select(i => i.Title)));
            Check(home.Length == 4 && home[0].Title == "New note", "empty page lists the actions");
            var before = FakeApi.Requests;
            page.SearchText = "latte";
            Microsoft.CommandPalette.Extensions.IListItem[] items = [];
            for (var i = 0; i < 40; i++)
            {
                await Task.Delay(100);
                items = page.GetItems();
                if (items.Any(x => x.Title == "compra il latte"))
                {
                    break;
                }
            }
            Console.WriteLine("  page «latte»: " + string.Join(" | ", items.Select(i => $"{i.Title} ({i.Subtitle})")));
            Check(FakeApi.Requests > before, "the page asked Spuntly's local API");
            Check(items.Length >= 2 && items[0].Title == "New note: latte", "first row is the new note");
            var note = items.FirstOrDefault(x => x.Title == "compra il latte");
            Check(note is not null && note.Subtitle.StartsWith("Urgent"), "the note from Spuntly is listed with its flags");
            if (note is not null)
            {
                Check(note.MoreCommands.Length == 2, "note has «open in main window» and «copy»");
                var r = ((Microsoft.CommandPalette.Extensions.IInvokableCommand)note.Command).Invoke(null!);
                Check(r.Kind == Microsoft.CommandPalette.Extensions.CommandResultKind.Dismiss, "opening a note closes the palette");
                Check(await Opened("spuntly://note/01a285ca-75eb-7568-8f98-fbb0c91663ab"), "Enter on the note opens it in Spuntly");
            }
            ((IDisposable)ext).Dispose();
        }
    }
}
