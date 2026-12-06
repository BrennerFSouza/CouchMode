using CouchMode.App.ViewModels;
using CouchMode.Core.Audio;
using CouchMode.Core.Displays;
using CouchMode.Core.Modes;

namespace CouchMode.App.Tests;

public class ModeEditorViewModelTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "cm-edit-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); }

    private readonly FakeDisplayApi _disp = new(
        new DisplayInfo("main", "Monitor A", true, true, false),
        new DisplayInfo("side", "Monitor B", true, false, false),
        new DisplayInfo("tv", "Sala-TV", false, false, false));
    private readonly FakeAudioApi _aud = new(
        new AudioDeviceInfo("razer", "Razer", AudioDeviceState.Active, true, false, false),
        new AudioDeviceInfo("steam", "Steam Streaming", AudioDeviceState.Active, false, false, true));

    private ModeSettingsStore Settings => new(Path.Combine(_dir, "config.json"));
    private ModeStateStore State => new(Path.Combine(_dir, "state.json"));

    private static readonly Mode Tv = new("tv", "Modo TV", [new DisplayRule("tv", "Sala-TV", DisplayAction.On)], null,
        new AudioTarget(AudioTargetKind.Device, null, "Sala-TV"));
    private static readonly Mode Normal = new("normal", "Modo normal", [new DisplayRule("tv", "Sala-TV", DisplayAction.Off)], null,
        new AudioTarget(AudioTargetKind.Previous));

    private ModeEditorViewModel Editor(params Mode[] modes)
    {
        if (modes.Length > 0) Settings.Save(new ModeSettings(modes, new ModeOptions()));
        var vm = new ModeEditorViewModel(new DisplayService(_disp), new AudioService(_aud), Settings, State);
        vm.Load();
        return vm;
    }

    private static DisplayRow Row(ModeDraft draft, string id) => draft.Rows.Single(r => r.Id == id);

    [Fact]
    public void Lists_every_real_display_with_its_saved_action_and_what_will_happen()
    {
        var tv = Editor(Tv, Normal).Modes[0];

        Assert.Equal(["Monitor A", "Monitor B", "Sala-TV"], tv.Rows.Select(r => r.Name));
        Assert.Equal(DisplayAction.Keep, Row(tv, "main").Action);
        Assert.Equal("Fica como está", Row(tv, "main").Description);
        Assert.Equal(DisplayAction.On, Row(tv, "tv").Action);
        Assert.Equal("Será ligada, estendida à esquerda", Row(tv, "tv").Description);

        Row(tv, "main").Action = DisplayAction.On;
        Assert.Equal("Fica ligada", Row(tv, "main").Description);
        Row(tv, "main").Action = DisplayAction.Off;
        Assert.Equal("Será desligada", Row(tv, "main").Description);
    }

    [Fact]
    public void Keeps_the_rule_of_a_disconnected_display()
    {
        var old = new Mode("tv", "Modo TV", [new DisplayRule("gone", "Projetor", DisplayAction.On)], null,
            new AudioTarget(AudioTargetKind.Keep));
        var vm = Editor(old);

        var row = Row(vm.Modes[0], "gone");
        Assert.Equal("Não detectada", row.Description);

        Assert.True(vm.Save());
        Assert.Equal(old.Displays, Settings.Load().Modes[0].Displays);
    }

    [Fact]
    public void Primary_choices_exclude_displays_being_turned_off()
    {
        var tv = Editor(Tv, Normal).Modes[0];
        Assert.Equal(["Manter a atual", "Monitor A", "Monitor B", "Sala-TV"], tv.PrimaryChoices.Select(c => c.Label));
        tv.PrimaryId = "side";

        Row(tv, "side").Action = DisplayAction.Off;

        Assert.DoesNotContain(tv.PrimaryChoices, c => c.Id == "side");
        Assert.Null(tv.PrimaryId);
    }

    [Fact]
    public void Saving_a_primary_keeps_its_name_in_the_rules()
    {
        var vm = Editor(Tv, Normal);
        vm.Modes[0].PrimaryId = "side";

        Assert.True(vm.Save());

        var saved = Settings.Load().Modes[0];
        Assert.Equal("side", saved.PrimaryDisplayId);
        Assert.Contains(new DisplayRule("side", "Monitor B", DisplayAction.Keep), saved.Displays);
    }

    [Fact]
    public void Refuses_a_mode_that_turns_every_display_off()
    {
        var vm = Editor(Tv, Normal);
        foreach (var row in vm.Modes[1].Rows) row.Action = DisplayAction.Off;

        Assert.False(vm.Save());

        Assert.Contains("Modo normal", vm.Message);
        Assert.Equal(Normal.Displays, Settings.Load().Modes[1].Displays);
    }

    [Fact]
    public void Offers_previous_keep_real_outputs_and_the_outputs_of_displays_still_off()
    {
        var tv = Editor(Tv, Normal).Modes[0];

        Assert.Equal(["Saída anterior", "Não mexer", "Razer", "Sala-TV"], tv.AudioChoices.Select(c => c.Label));
        Assert.Equal("Sala-TV", tv.Audio.Label);
    }

    [Fact]
    public void Untouched_audio_is_saved_exactly_as_it_was()
    {
        var target = new AudioTarget(AudioTargetKind.Device, "old-id", "Fone antigo", "razer");
        var vm = Editor(Tv with { Audio = target }, Normal);
        Assert.Equal("Fone antigo", vm.Modes[0].Audio.Label);

        Assert.True(vm.Save());

        Assert.Equal(target, Settings.Load().Modes[0].Audio);
    }

    [Fact]
    public void Choosing_an_output_saves_its_id_and_name()
    {
        var vm = Editor(Tv, Normal);
        var normal = vm.Modes[1];
        normal.Audio = normal.AudioChoices.Single(c => c.Label == "Razer");

        Assert.True(vm.Save());

        Assert.Equal(new AudioTarget(AudioTargetKind.Device, "razer", "Razer"), Settings.Load().Modes[1].Audio);
    }

    [Fact]
    public void Without_saved_modes_both_start_neutral_and_ready_to_configure()
    {
        var vm = Editor();

        Assert.Equal(["Modo TV", "Modo normal"], vm.Modes.Select(m => m.Name));
        Assert.All(vm.Modes.SelectMany(m => m.Rows), r => Assert.Equal(DisplayAction.Keep, r.Action));
        Assert.Equal(AudioTargetKind.Keep, vm.Modes[0].Audio.Target.Kind);
        Assert.Equal(AudioTargetKind.Previous, vm.Modes[1].Audio.Target.Kind);
    }

    [Fact]
    public void Restore_default_reloads_the_factory_rule_but_does_not_save()
    {
        var vm = Editor(Tv, Normal);
        vm.Selected = vm.Modes[0];
        Row(vm.Selected, "tv").Action = DisplayAction.Keep;
        Row(vm.Selected, "side").Action = DisplayAction.Off;
        vm.Selected.PrimaryId = "main";
        vm.Selected.Audio = vm.Selected.AudioChoices.Single(c => c.Label == "Não mexer");

        vm.RestoreDefault();

        Assert.Equal(DisplayAction.On, Row(vm.Selected, "tv").Action);
        Assert.Equal(DisplayAction.Keep, Row(vm.Selected, "side").Action);
        Assert.Null(vm.Selected.PrimaryId);
        Assert.Equal("Sala-TV", vm.Selected.Audio.Label);
        Assert.Equal(Tv.Displays, Settings.Load().Modes[0].Displays);
    }

    [Fact]
    public void Restore_default_without_a_recognisable_tv_explains_why()
    {
        _disp.Displays.RemoveAt(2);
        var vm = Editor();

        vm.RestoreDefault();

        Assert.Contains("TV", vm.Message);
        Assert.All(vm.Selected.Rows, r => Assert.Equal(DisplayAction.Keep, r.Action));
    }

    [Fact]
    public void Saving_without_any_previous_audio_forgets_the_remembered_one()
    {
        State.Save(new ModeState("tv", new AudioDefaults("razer", null)));
        var vm = Editor(Tv, Normal);
        vm.Modes[1].Audio = vm.Modes[1].AudioChoices.Single(c => c.Label == "Razer");

        vm.Save();

        Assert.Equal(new ModeState("tv"), State.Load());
    }

    [Fact]
    public void Saving_publishes_the_new_settings_and_keeps_the_options()
    {
        Settings.Save(new ModeSettings([Tv, Normal], new ModeOptions(Notify: false)));
        var vm = new ModeEditorViewModel(new DisplayService(_disp), new AudioService(_aud), Settings, State);
        vm.Load();
        ModeSettings? published = null;
        vm.Saved += s => published = s;

        vm.Save();

        Assert.False(published!.Options.Notify);
        Assert.Equal(2, published.Modes.Count);
        Assert.Equal("Modos salvos.", vm.Message);
    }

    [Fact]
    public void Knows_when_there_are_unsaved_edits()
    {
        var vm = Editor(Tv, Normal);
        Assert.False(vm.IsDirty);

        Row(vm.Modes[0], "side").Action = DisplayAction.Off;
        Assert.True(vm.IsDirty);

        vm.Save();
        Assert.False(vm.IsDirty);
    }
}
