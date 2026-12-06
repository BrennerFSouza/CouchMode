namespace ScreenSound.App.Services;

/// <summary>Uma instância por usuário; uma segunda execução avisa a primeira e sai.</summary>
public sealed class SingleInstance : IDisposable
{
    private const string MutexName = @"Local\ScreenSound.SingleInstance";
    private const string EventName = @"Local\ScreenSound.ShowPanel";

    private readonly Mutex _mutex;
    private readonly EventWaitHandle _signal;
    private readonly CancellationTokenSource _cts = new();

    private SingleInstance(Mutex mutex, EventWaitHandle signal) { _mutex = mutex; _signal = signal; }

    /// <summary>Devolve a instância se esta for a primeira; senão sinaliza a primeira e devolve null.</summary>
    public static SingleInstance? TryStart()
    {
        var mutex = new Mutex(true, MutexName, out var first);
        var signal = new EventWaitHandle(false, EventResetMode.AutoReset, EventName);
        if (first) return new SingleInstance(mutex, signal);
        signal.Set();
        signal.Dispose(); mutex.Dispose();
        return null;
    }

    /// <summary>Chama <paramref name="onSecondLaunch"/> (em outra thread) a cada nova tentativa de abrir o app.</summary>
    public void Listen(Action onSecondLaunch) => Task.Run(() =>
    {
        var handles = new[] { _signal, _cts.Token.WaitHandle };
        while (WaitHandle.WaitAny(handles) == 0) onSecondLaunch();
    });

    public void Dispose()
    {
        _cts.Cancel();
        _mutex.ReleaseMutex(); _mutex.Dispose(); _signal.Dispose();
    }
}
