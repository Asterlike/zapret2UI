using Zapret2UI.Mvvm;

namespace Zapret2UI.ViewModels;

/// <summary>The parts of switching the HMS chain on, in the order they happen. The first two belong to
/// the app (the engine, the WARP device), the rest to <see cref="Services.Warp.MasqueService"/>.</summary>
public enum HmsStep { Bypass, Device, Tor, Entrance, Cloudflare, Exit }

public enum StageState { Pending, Running, Done, Failed }

/// <summary>One line of the chain's step-by-step status: what is being done, and how far it got.
///
/// <para>Exists because a chain through Tor takes a minute or more, and one status line that changes
/// text every few seconds reads as a hang — and, when it fails, does not say WHICH part failed, which is
/// the only thing the user can act on.</para></summary>
public sealed class ChainStageRow : ObservableObject
{
    public HmsStep Step { get; }
    public string Title { get; }

    public ChainStageRow(HmsStep step, string title)
    {
        Step = step;
        Title = title;
    }

    private StageState _state = StageState.Pending;
    public StageState State
    {
        get => _state;
        set
        {
            if (SetField(ref _state, value))
            {
                OnPropertyChanged(nameof(IsRunning));
                OnPropertyChanged(nameof(IsDone));
                OnPropertyChanged(nameof(IsFailed));
            }
        }
    }

    /// <summary>What the step found, once it found it: the entrance's country, the exit's.</summary>
    private string _detail = "";
    public string Detail
    {
        get => _detail;
        set { if (SetField(ref _detail, value)) OnPropertyChanged(nameof(HasDetail)); }
    }

    public bool HasDetail => Detail.Length > 0;
    public bool IsRunning => State == StageState.Running;
    public bool IsDone => State == StageState.Done;
    public bool IsFailed => State == StageState.Failed;
}
