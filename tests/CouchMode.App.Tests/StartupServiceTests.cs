using CouchMode.App.Services;
using CouchMode.App.ViewModels;
using CouchMode.Core.Modes;

namespace CouchMode.App.Tests;

public class FakeStartupRegistry : IStartupRegistry
{
    public string? Command { get; set; }
    public byte[]? Approval { get; set; }
}

public class StartupServiceTests
{
    private const string Exe = @"C:\Apps\CouchMode.exe";
    private readonly FakeStartupRegistry _reg = new();
    private readonly HashSet<string> _files = [Exe];

    private StartupService Service => new(_reg, Exe, _files.Contains);

    [Fact]
    public void Is_off_until_the_user_turns_it_on()
    {
        Assert.False(Service.IsEnabled);
        Assert.Null(_reg.Command);
    }

    [Fact]
    public void Turning_on_registers_the_quoted_exe_path_and_off_removes_it()
    {
        Service.SetEnabled(true);
        Assert.Equal("\"C:\\Apps\\CouchMode.exe\"", _reg.Command);
        Assert.True(Service.IsEnabled);

        Service.SetEnabled(false);
        Assert.Null(_reg.Command);
        Assert.False(Service.IsEnabled);
    }

    // o Gerenciador de Tarefas grava um primeiro byte ímpar ao desativar o item
    [Theory]
    [InlineData(0x02, true)]
    [InlineData(0x06, true)]
    [InlineData(0x03, false)]
    [InlineData(0x07, false)]
    public void Respects_what_the_task_manager_decided(byte first, bool enabled)
    {
        _reg.Command = "\"C:\\Apps\\CouchMode.exe\"";
        _reg.Approval = [first, 0, 0, 0];

        Assert.Equal(enabled, Service.IsEnabled);
    }

    [Fact]
    public void Turning_on_again_clears_the_task_manager_block()
    {
        _reg.Approval = [0x03, 0, 0, 0];

        Service.SetEnabled(true);

        Assert.True(Service.IsEnabled);
        Assert.Null(_reg.Approval);
    }

    [Fact]
    public void A_moved_exe_is_registered_again_at_the_new_place()
    {
        _reg.Command = "\"D:\\Antigo\\CouchMode.exe\"";

        Service.RepairPath();

        Assert.Equal("\"C:\\Apps\\CouchMode.exe\"", _reg.Command);
    }

    [Fact]
    public void Another_copy_that_still_exists_is_left_alone()
    {
        _reg.Command = "\"D:\\Outro\\CouchMode.exe\"";
        _files.Add(@"D:\Outro\CouchMode.exe");

        Service.RepairPath();

        Assert.Equal("\"D:\\Outro\\CouchMode.exe\"", _reg.Command);
    }

    [Fact]
    public void Repair_never_turns_it_on_by_itself()
    {
        Service.RepairPath();

        Assert.Null(_reg.Command);
    }

    [Fact]
    public void The_settings_switch_reflects_and_changes_the_registration()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cm-start-" + Guid.NewGuid());
        var vm = new SettingsViewModel(new ModeSettingsStore(Path.Combine(dir, "config.json")), Service);
        Assert.False(vm.StartWithWindows);

        vm.StartWithWindows = true;

        Assert.True(vm.StartWithWindows);
        Assert.NotNull(_reg.Command);
        Assert.False(Directory.Exists(dir)); // não é uma opção do config.json
    }
}
