using ScreenSound.Core.Displays;

namespace ScreenSound.Core.Tests;

public class FakeDisplayApi : IDisplayApi
{
    public List<DisplayInfo> Displays { get; }
    public List<string> Calls { get; } = new();

    public FakeDisplayApi(params DisplayInfo[] displays) => Displays = displays.ToList();

    public IReadOnlyList<DisplayInfo> QueryAll() => Displays.ToList();

    public void Activate(string id)
    {
        Calls.Add($"activate:{id}");
        Replace(id, d => d with { IsActive = true });
    }

    public void Deactivate(string id)
    {
        Calls.Add($"deactivate:{id}");
        Replace(id, d => d with { IsActive = false, IsPrimary = false });
    }

    public void SetPrimary(string id)
    {
        Calls.Add($"primary:{id}");
        for (var i = 0; i < Displays.Count; i++)
            Displays[i] = Displays[i] with { IsPrimary = Displays[i].Id == id };
    }

    private void Replace(string id, Func<DisplayInfo, DisplayInfo> f)
    {
        var i = Displays.FindIndex(d => d.Id == id);
        Displays[i] = f(Displays[i]);
    }
}

public class DisplayServiceTests
{
    private static DisplayInfo D(string id, bool active, bool primary = false, bool virt = false) =>
        new(id, id, active, primary, virt);

    private static (DisplayService, FakeDisplayApi) Make(params DisplayInfo[] ds)
    {
        var api = new FakeDisplayApi(ds);
        return (new DisplayService(api), api);
    }

    [Fact]
    public void List_includes_inactive_and_hides_virtual_by_default()
    {
        var (s, _) = Make(D("a", true, true), D("tv", false), D("parsec", true, virt: true));

        Assert.Equal(new[] { "a", "tv" }, s.List().Select(d => d.Id));
        Assert.Equal(3, s.List(includeVirtual: true).Count);
    }

    [Fact]
    public void Activate_calls_api_for_inactive_display()
    {
        var (s, api) = Make(D("a", true, true), D("tv", false));
        s.Activate("tv");
        Assert.Equal(new[] { "activate:tv" }, api.Calls);
    }

    [Fact]
    public void Activate_is_noop_when_already_active()
    {
        var (s, api) = Make(D("a", true, true));
        s.Activate("a");
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void Unknown_id_throws_in_all_operations()
    {
        var (s, _) = Make(D("a", true, true));
        Assert.Throws<DisplayNotFoundException>(() => s.Activate("x"));
        Assert.Throws<DisplayNotFoundException>(() => s.Deactivate("x"));
        Assert.Throws<DisplayNotFoundException>(() => s.SetPrimary("x"));
    }

    [Fact]
    public void Deactivate_calls_api_for_active_non_primary()
    {
        var (s, api) = Make(D("a", true, true), D("tv", true));
        s.Deactivate("tv");
        Assert.Equal(new[] { "deactivate:tv" }, api.Calls);
    }

    [Fact]
    public void Deactivate_is_noop_when_already_inactive()
    {
        var (s, api) = Make(D("a", true, true), D("tv", false));
        s.Deactivate("tv");
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void Deactivate_refuses_the_last_active_display()
    {
        var (s, api) = Make(D("a", true, true), D("tv", false));
        Assert.Throws<InvalidOperationException>(() => s.Deactivate("a"));
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void Deactivate_primary_first_hands_primary_to_another_real_display()
    {
        var (s, api) = Make(D("a", true, true), D("parsec", true, virt: true), D("b", true));
        s.Deactivate("a");
        Assert.Equal(new[] { "primary:b", "deactivate:a" }, api.Calls);
    }

    [Fact]
    public void SetPrimary_requires_active_display()
    {
        var (s, api) = Make(D("a", true, true), D("tv", false));
        Assert.Throws<InvalidOperationException>(() => s.SetPrimary("tv"));
        Assert.Empty(api.Calls);
    }

    [Fact]
    public void SetPrimary_is_noop_when_already_primary_else_calls_api()
    {
        var (s, api) = Make(D("a", true, true), D("b", true));
        s.SetPrimary("a");
        Assert.Empty(api.Calls);
        s.SetPrimary("b");
        Assert.Equal(new[] { "primary:b" }, api.Calls);
    }
}
