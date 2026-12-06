namespace ScreenSound.Core.Modes;

public enum ModeStatus { Applied, AlreadyApplied, WaitingTimedOut, Cancelled, Error }

public enum ModeReason
{
    None, DisplayNotFound, DisplayFailed, AudioDeviceNotAppeared, AudioFailed, NoAudioToRestore
}

public enum ModeStepKind { ApplyingDisplays, WaitingForAudio, SwitchingAudio, RestoringAudio, Done }

public sealed record ModeStep(ModeStepKind Kind, string Description);

/// <param name="Reason">Motivo de erro/espera, ou aviso quando o status é Applied.</param>
public sealed record ModeResult(
    ModeStatus Status, ModeReason Reason, string Message, IReadOnlyList<ModeStep> Steps)
{
    public bool Succeeded => Status is ModeStatus.Applied or ModeStatus.AlreadyApplied;
}
