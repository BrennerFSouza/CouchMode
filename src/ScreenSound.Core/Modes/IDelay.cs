namespace ScreenSound.Core.Modes;

public interface IDelay
{
    Task Delay(TimeSpan time, CancellationToken ct);
}

public sealed class SystemDelay : IDelay
{
    public Task Delay(TimeSpan time, CancellationToken ct) => Task.Delay(time, ct);
}
