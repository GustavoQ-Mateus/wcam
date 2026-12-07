using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;

namespace Wcam.App;

internal sealed class TimelineLanePeer : ControlAutomationPeer, ISelectionProvider
{
    private readonly TimelineLane _lane;
    private readonly Dictionary<string, TimelineClipPeer> _clips = [];

    public TimelineLanePeer(TimelineLane lane)
        : base(lane)
    {
        _lane = lane;
    }

    public bool CanSelectMultiple => false;

    public bool IsSelectionRequired => false;

    public IReadOnlyList<AutomationPeer> GetSelection() =>
        _lane.SelectedId is { } id && _clips.TryGetValue(id, out TimelineClipPeer? peer) ? [peer] : [];

    internal TimelineLane Lane => _lane;

    internal void ClipsChanged() => InvalidateChildren();

    internal void SelectionMoved(string? previous, string? current)
    {
        if (previous is not null && _clips.TryGetValue(previous, out TimelineClipPeer? old))
        {
            old.RaiseSelected(false);
        }
        if (current is not null && _clips.TryGetValue(current, out TimelineClipPeer? now))
        {
            now.RaiseSelected(true);
        }
    }

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;

    protected override IReadOnlyList<AutomationPeer>? GetChildrenCore()
    {
        IReadOnlyList<TimelineClip> clips = _lane.Clips;
        foreach (string id in _clips.Keys.Except(clips.Select(clip => clip.Id)).ToList())
        {
            _clips.Remove(id);
        }
        return clips.Select(clip => (AutomationPeer)Clip(clip.Id)).ToList();
    }

    private TimelineClipPeer Clip(string id)
    {
        if (!_clips.TryGetValue(id, out TimelineClipPeer? peer))
        {
            peer = new TimelineClipPeer(this, id);
            _clips[id] = peer;
        }
        return peer;
    }
}

internal sealed class TimelineClipPeer : ControlAutomationPeer, ISelectionItemProvider
{
    private readonly TimelineLanePeer _parent;
    private readonly string _id;

    public TimelineClipPeer(TimelineLanePeer parent, string id)
        : base(parent.Lane)
    {
        _parent = parent;
        _id = id;
    }

    public bool IsSelected => _parent.Lane.SelectedId == _id;

    public ISelectionProvider SelectionContainer => _parent;

    public void Select() => _parent.Lane.SelectClip(_id);

    public void AddToSelection() => Select();

    public void RemoveFromSelection()
    {
    }

    internal void RaiseSelected(bool selected) =>
        RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !selected, selected);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    protected override string? GetAutomationIdCore() => _id;

    protected override Rect GetBoundingRectangleCore()
    {
        Rect lane = base.GetBoundingRectangleCore();
        if (_parent.Lane.ClipBounds(_id) is not { } clip)
        {
            return default;
        }
        return new Rect(lane.X + clip.X, lane.Y + clip.Y, clip.Width, clip.Height);
    }

    protected override IReadOnlyList<AutomationPeer>? GetChildrenCore() => [];

    protected override string GetClassNameCore() => nameof(TimelineClip);

    protected override string? GetNameCore() => _parent.Lane.ClipName(_id);

    protected override AutomationPeer? GetParentCore() => _parent;

    protected override bool HasKeyboardFocusCore() => IsSelected && _parent.Lane.IsFocused;

    protected override bool IsKeyboardFocusableCore() => false;
}
