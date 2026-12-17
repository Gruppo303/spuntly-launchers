using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Spuntly.Launchers.Tests;

[Collection("texts")]
public class LinksTests
{
    [Fact]
    public void NewNoteEncodesEverything()
    {
        var l = new Links();
        Assert.Equal("spuntly://new", l.NewNote(""));
        Assert.Equal("spuntly://new", l.NewNote("   "));
        Assert.Equal("spuntly://new?text=compra%20il%20latte%20domani", l.NewNote(" compra il latte domani "));
        // & = # ? and accents must not break the link or add parameters.
        var link = l.NewNote("a&title=x#y?z è €");
        Assert.Equal("spuntly://new?text=a%26title%3Dx%23y%3Fz%20%C3%A8%20%E2%82%AC", link);
        Assert.DoesNotContain("&title", link);
    }

    [Fact]
    public void CleanDropsControlCharsAndCuts()
    {
        Assert.Equal("ab\ncd", Links.Clean("a\u0000b\ncd\u0007"));
        var longText = new string('x', Links.MaxText + 50);
        Assert.Equal(Links.MaxText, Links.Clean(longText).Length);
        // A surrogate pair at the cut is dropped whole, never split.
        var emoji = new string('x', Links.MaxText - 1) + "😀";
        var cleaned = Links.Clean(emoji);
        Assert.False(char.IsHighSurrogate(cleaned[^1]));
    }

    [Fact]
    public void OldSchemeWorksToo()
    {
        var l = new Links("appunto");
        Assert.Equal("appunto://capture", l.Capture());
        Assert.Equal("appunto://toggle-notes", l.ToggleNotes());
        Assert.Equal("appunto://main/settings/integrations", l.Integrations());
    }

    [Theory]
    [InlineData("01HZY3")]
    [InlineData("0193b1f2-aaaa-7bbb-8ccc-1234567890ab")]
    [InlineData("a_b-c")]
    public void GoodIdsPass(string id) => Assert.Equal($"spuntly://note/{id}", new Links().Note(id));

    [Theory]
    [InlineData("")]
    [InlineData("../settings")]
    [InlineData("a/b")]
    [InlineData("a?x=1")]
    [InlineData("è")]
    public void BadIdsAreRefused(string id) => Assert.Throws<ArgumentException>(() => new Links().Note(id));

    [Fact]
    public void StoreLinkCarriesTheChannel()
    {
        Assert.Equal("ms-windows-store://pdp/?ProductId=9NHV4BRTW17K&cid=flowlauncher", Links.StorePage("flowlauncher"));
    }

    [Fact]
    public void DetectPrefersNewScheme()
    {
        Assert.Equal("spuntly", Install.Detect(_ => true)!.Scheme);
        Assert.Equal("appunto", Install.Detect(s => s == "appunto")!.Scheme);
        Assert.Null(Install.Detect(_ => false));
        Assert.False(Install.HasHandler("spuntly")); // not Windows: never claims Spuntly is there
    }
}

public class LocalApiTests
{
    [Fact]
    public async Task NoTokenMeansNotConfiguredAndNoRequest()
    {
        var h = new FakeHandler();
        using var api = new LocalApi(h);
        var r = await api.SearchAsync(LocalApi.DefaultPort, "  ", "latte", 8, CancellationToken.None);
        Assert.Equal(SearchStatus.NotConfigured, r.Status);
        Assert.Empty(h.Seen);
        r = await api.SearchAsync(80, "tok", "latte", 8, CancellationToken.None);
        Assert.Equal(SearchStatus.NotConfigured, r.Status);
        Assert.Empty(h.Seen);
    }

    [Fact]
    public async Task AsksOnlyLoopbackWithBearer()
    {
        var h = new FakeHandler
        {
            Reply = _ => FakeHandler.Json("""[{"id":"n1","kind":"quick","title":"","text":"compra il latte","html":"","color":"yellow","urgent":true,"pinned":false,"done":false,"priority":0,"listId":null,"tagIds":[],"dueAt":null,"reminderAt":1765965600000,"onDesktop":true,"archived":false,"deleted":false,"createdAt":1,"updatedAt":2}]"""),
        };
        using var api = new LocalApi(h);
        var r = await api.SearchAsync(47321, " secret ", "latte & pane", 99, CancellationToken.None);
        Assert.Equal(SearchStatus.Ok, r.Status);
        var req = Assert.Single(h.Seen);
        Assert.Equal("127.0.0.1", req.RequestUri!.Host);
        Assert.Equal(47321, req.RequestUri.Port);
        Assert.Equal("/v1/notes", req.RequestUri.AbsolutePath);
        Assert.Equal("?q=latte%20%26%20pane&limit=50", req.RequestUri.Query);
        Assert.Equal("Bearer secret", req.Headers.Authorization!.ToString());
        var n = Assert.Single(r.Notes);
        Assert.Equal("n1", n.Id);
        Assert.True(n.Urgent);
        Assert.Equal(1765965600000, n.ReminderAt);
    }

    [Fact]
    public async Task StatusesMapToWords()
    {
        var h = new FakeHandler { Reply = _ => FakeHandler.Json("""{"error":{"code":"unauthorized","message":"x"}}""", HttpStatusCode.Unauthorized) };
        using var api = new LocalApi(h);
        Assert.Equal(SearchStatus.BadToken, (await api.SearchAsync(47321, "t", "a", 8, default)).Status);
        h.Reply = _ => FakeHandler.Json("{}", HttpStatusCode.Forbidden);
        Assert.Equal(SearchStatus.Error, (await api.SearchAsync(47321, "t", "a", 8, default)).Status);
        h.Reply = _ => FakeHandler.Json("not json");
        Assert.Equal(SearchStatus.Error, (await api.SearchAsync(47321, "t", "a", 8, default)).Status);
    }

    [Fact]
    public async Task ClosedPortMeansOff()
    {
        // Take a free port, then close it: nothing listens there.
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        using var api = new LocalApi();
        var r = await api.SearchAsync(port, "t", "a", 8, CancellationToken.None);
        Assert.Equal(SearchStatus.Off, r.Status);
    }

    [Fact]
    public async Task CancelledSearchThrows()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var h = new FakeHandler();
        using var api = new LocalApi(h);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => api.SearchAsync(47321, "t", "a", 8, cts.Token));
    }
}

[CollectionDefinition("texts", DisableParallelization = true)]
public class TextsCollection
{
}

[Collection("texts")]
public class PlannerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void WithoutSpuntlyOnlyTheStoreLink()
    {
        Texts.Language = "it";
        var e = Assert.Single(Planner.Build("latte", null, null, "cmdpal", Now));
        Assert.Equal(EntryKind.GetSpuntly, e.Kind);
        Assert.Equal("Installa Spuntly (gratis)", e.Title);
        Assert.EndsWith("cid=cmdpal", e.Link);
    }

    [Fact]
    public void EmptyQueryListsActions()
    {
        Texts.Language = "en";
        var r = Planner.Build("", new Links(), SearchOutcome.Of(SearchStatus.NotConfigured), "x", Now);
        Assert.Equal(new[] { EntryKind.NewNote, EntryKind.Capture, EntryKind.ToggleNotes, EntryKind.OpenApp, EntryKind.SearchSetup }, r.Select(x => x.Kind));
        Assert.Equal("spuntly://new", r[0].Link);
        Assert.Equal("spuntly://main/settings/integrations", r[4].Link);
        // Search already set up: no setup row.
        r = Planner.Build("", new Links(), null, "x", Now);
        Assert.DoesNotContain(r, x => x.Kind == EntryKind.SearchSetup);
    }

    [Fact]
    public void TextGivesNewNoteFirstThenNotes()
    {
        Texts.Language = "it";
        var notes = new[]
        {
            new ApiNote { Id = "a1", Title = "", Text = "compra il latte\ne il pane", ReminderAt = Now.AddHours(2).ToUnixTimeMilliseconds(), Urgent = true },
            new ApiNote { Id = "bad/id", Text = "skip me" },
            new ApiNote { Id = "b2", Title = "Spesa", Text = "Spesa: latte, uova", Done = true },
            new ApiNote { Id = "c3", Title = "Segreta", Text = "" },
        };
        var r = Planner.Build("  latte ", new Links(), new SearchOutcome(SearchStatus.Ok, notes), "x", Now);
        Assert.Equal(EntryKind.NewNote, r[0].Kind);
        Assert.Equal("Nuova nota: latte", r[0].Title);
        Assert.Equal("spuntly://new?text=latte", r[0].Link);
        Assert.Equal(1000, r[0].Score);
        Assert.Equal(new[] { "a1", "b2", "c3" }, r.Skip(1).Select(x => x.Note!.Id));
        Assert.Equal("compra il latte", r[1].Title);
        Assert.Equal("Promemoria 12:00 · Urgente · e il pane", r[1].Subtitle);
        Assert.Equal("spuntly://note/a1", r[1].Link);
        Assert.Equal("Spesa", r[2].Title);
        Assert.Equal("Fatta · latte, uova", r[2].Subtitle);
        Assert.Equal("Segreta", r[3].Title);
        Assert.Equal("", r[3].Subtitle);
        Assert.Equal("Segreta", r[3].CopyText);
        Assert.True(r[1].Score > r[2].Score);
    }

    [Theory]
    [InlineData(SearchStatus.NotConfigured, EntryKind.SearchSetup)]
    [InlineData(SearchStatus.Off, EntryKind.SearchOff)]
    [InlineData(SearchStatus.BadToken, EntryKind.SearchBadToken)]
    [InlineData(SearchStatus.Error, EntryKind.SearchError)]
    [InlineData(SearchStatus.Ok, EntryKind.NoResults)]
    public void EverySearchProblemHasOneClearRow(SearchStatus s, EntryKind k)
    {
        Texts.Language = "en";
        var r = Planner.Build("milk", new Links(), SearchOutcome.Of(s), "x", Now);
        Assert.Equal(2, r.Count);
        Assert.Equal(EntryKind.NewNote, r[0].Kind);
        Assert.Equal(k, r[1].Kind);
        Assert.True(r[1].Score < r[0].Score);
    }

    [Fact]
    public void DatesReadNaturally()
    {
        Texts.Language = "it";
        var today = Now.AddHours(4).ToUnixTimeMilliseconds();
        Assert.Equal("14:00", Planner.When(today, Now));
        var later = new DateTimeOffset(2026, 12, 23, 9, 30, 0, Now.Offset).ToUnixTimeMilliseconds();
        Assert.Equal("mer 23 dic 09:30", Planner.When(later, Now));
        var nextYear = new DateTimeOffset(2027, 1, 5, 9, 30, 0, Now.Offset).ToUnixTimeMilliseconds();
        Assert.Equal("5 gen 2027 09:30", Planner.When(nextYear, Now));
        Texts.Language = "en";
        Assert.Equal("Wed 23 Dec 09:30", Planner.When(later, Now));
    }

    [Fact]
    public void LongTextIsCutOnOneLine()
    {
        Assert.Equal("a b c", Planner.OneLine(" a\n b\t c ", 50));
        Assert.Equal("abcd…", Planner.OneLine("abcdefgh", 5));
        Assert.Equal("", Planner.OneLine(null, 5));
    }

    [Fact]
    public void EveryTextHasSixLanguagesAndPlaceholdersMatch()
    {
        foreach (var (key, row) in Texts.Table)
        {
            Assert.True(row.Length == Texts.Languages.Length, key);
            var holes = row[1].Contains("{0}");
            foreach (var t in row)
            {
                Assert.False(string.IsNullOrWhiteSpace(t), key);
                Assert.Equal(holes, t.Contains("{0}"));
            }
        }
        Texts.Language = "ja";
        Assert.Equal("en", Texts.Current);
        Texts.Language = null;
    }
}
