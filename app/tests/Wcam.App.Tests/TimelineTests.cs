namespace Wcam.App.Tests;

public class TimelineTests
{
    private static readonly LibraryVideo Meeting = new("v1", "reuniao.mov", 42.5, 60, 1920, 1080);
    private static readonly IReadOnlyList<TimelineClip> Clips =
    [
        new("c1", "v1", 2, 12),
        new("c2", "v2", 0, 5),
        new("c3", "v1", 20, 30),
    ];

    [Fact]
    public void DownArrow_SelectsTheNextClip()
    {
        Assert.Equal("c2", Timeline.Neighbor(Clips, "c1", 1));
    }

    [Fact]
    public void UpArrow_SelectsThePreviousClip()
    {
        Assert.Equal("c1", Timeline.Neighbor(Clips, "c2", -1));
    }

    [Fact]
    public void ArrowPastTheEnds_KeepsTheEdgeClip()
    {
        Assert.Equal("c3", Timeline.Neighbor(Clips, "c3", 1));
        Assert.Equal("c1", Timeline.Neighbor(Clips, "c1", -1));
    }

    [Fact]
    public void ArrowWithoutSelection_StartsAtTheMatchingEnd()
    {
        Assert.Equal("c1", Timeline.Neighbor(Clips, null, 1));
        Assert.Equal("c3", Timeline.Neighbor(Clips, null, -1));
    }

    [Fact]
    public void ArrowOnEmptyTimeline_SelectsNothing()
    {
        Assert.Null(Timeline.Neighbor([], null, 1));
    }

    [Fact]
    public void TimelineLength_IsTheSumOfTheClipLengths()
    {
        Assert.Equal(25, Timeline.Length(Clips));
    }

    [Fact]
    public void ClipStarts_FollowEachOtherWithoutGaps()
    {
        Assert.Equal([0, 10, 15], Timeline.Starts(Clips));
    }

    [Fact]
    public void TimeInsideTheSecondClip_MapsToThatClipAndItsOffset()
    {
        Assert.Equal(new ClipPlace(1, 2), Timeline.ClipAt(Clips, 12));
    }

    [Fact]
    public void TimeAtTheEndOfTheTimeline_MapsToNoClip()
    {
        Assert.Null(Timeline.ClipAt(Clips, 25));
    }

    [Fact]
    public void MovingAClipForward_PlacesItAtTheTargetIndex()
    {
        Assert.Equal(["c2", "c1", "c3"], Timeline.Move(Clips, 0, 1).Select(clip => clip.Id));
    }

    [Fact]
    public void MovingAClipPastTheEnd_KeepsItLast()
    {
        Assert.Equal(["c2", "c3", "c1"], Timeline.Move(Clips, 0, 9).Select(clip => clip.Id));
    }

    [Fact]
    public void InsertingAVideo_AddsTheWholeVideoAtTheIndex()
    {
        IReadOnlyList<TimelineClip> clips = Timeline.Insert(Clips, Meeting, 1, "c9");

        Assert.Equal(new TimelineClip("c9", "v1", 0, 42.5), clips[1]);
        Assert.Equal(4, clips.Count);
    }

    [Fact]
    public void InsertingIntoAFullTimeline_ChangesNothing()
    {
        IReadOnlyList<TimelineClip> full = Enumerable.Range(0, Timeline.MaximumClips)
            .Select(index => new TimelineClip($"c{index}", "v1", 0, 1))
            .ToList();

        Assert.Same(full, Timeline.Insert(full, Meeting, 0, "extra"));
    }

    [Fact]
    public void TrimmingTheStart_KeepsAtLeastHalfASecondInTheClip()
    {
        Assert.Equal(11.5, Timeline.TrimStart(Clips, 0, 50)[0].InSeconds);
    }

    [Fact]
    public void TrimmingTheStart_NeverGoesBeforeTheVideoStart()
    {
        Assert.Equal(0, Timeline.TrimStart(Clips, 0, -3)[0].InSeconds);
    }

    [Fact]
    public void TrimmingTheEnd_NeverGoesPastTheVideoDuration()
    {
        Assert.Equal(42.5, Timeline.TrimEnd(Clips, 0, 90, Meeting.DurationSeconds)[0].OutSeconds);
    }

    [Fact]
    public void TrimmingTheEnd_KeepsAtLeastHalfASecondInTheClip()
    {
        Assert.Equal(2.5, Timeline.TrimEnd(Clips, 0, 1, Meeting.DurationSeconds)[0].OutSeconds);
    }

    [Fact]
    public void TrimValues_AreRoundedToMilliseconds()
    {
        Assert.Equal(3.333, Timeline.TrimStart(Clips, 0, 3.33333)[0].InSeconds);
    }

    [Fact]
    public void SplittingAtThePlayhead_CutsTheClipUnderItInTwo()
    {
        IReadOnlyList<TimelineClip> clips = Timeline.SplitAt(Clips, 4, "c9");

        Assert.Equal(new TimelineClip("c1", "v1", 2, 6), clips[0]);
        Assert.Equal(new TimelineClip("c9", "v1", 6, 12), clips[1]);
        Assert.Equal(4, clips.Count);
    }

    [Fact]
    public void SplittingCloserThanHalfASecondToAClipEdge_ChangesNothing()
    {
        Assert.Same(Clips, Timeline.SplitAt(Clips, 9.8, "c9"));
    }

    [Fact]
    public void DeletingAClip_RemovesOnlyThatClip()
    {
        Assert.Equal(["c1", "c3"], Timeline.Delete(Clips, 1).Select(clip => clip.Id));
    }

    [Fact]
    public void AVideo_IsInUseWhileAnyClipPointsToIt()
    {
        Assert.True(Timeline.InUse(Clips, "v2"));
        Assert.False(Timeline.InUse(Clips, "v7"));
    }

    [Fact]
    public void DraggedClip_LandsAfterEveryClipWhoseMiddleItPassed()
    {
        Assert.Equal(2, Timeline.ReorderTarget(Clips, 0, 21));
    }

    [Fact]
    public void ClipsWithTheSameValues_AreTheSameTimeline()
    {
        Assert.True(Timeline.Same(Clips, Clips.Select(clip => clip with { }).ToList()));
        Assert.False(Timeline.Same(Clips, Timeline.Delete(Clips, 0)));
    }

    [Fact]
    public void RulerStep_IsTheSmallestThatKeepsLabelsApart()
    {
        Assert.Equal(10, Timeline.RulerStep(8, 72));
        Assert.Equal(1, Timeline.RulerStep(100, 72));
        Assert.Equal(3600, Timeline.RulerStep(0.001, 72));
    }

    [Fact]
    public void FilmstripFrame_FollowsTheTimeInTheVideo()
    {
        Assert.Equal(0, Timeline.FilmstripFrame(Meeting, 0));
        Assert.Equal(30, Timeline.FilmstripFrame(Meeting, 21.25));
        Assert.Equal(59, Timeline.FilmstripFrame(Meeting, 99));
    }

    [Fact]
    public void Clock_ShowsMinutesAndPaddedSeconds()
    {
        Assert.Equal("1:05", Timeline.Clock(65.9));
        Assert.Equal("0:00", Timeline.Clock(-2));
    }

    [Fact]
    public void TimelineJson_FollowsTheContract()
    {
        string json = Timeline.ToJson([new TimelineClip("c1", "v1", 2, 12.5)]);

        Assert.Equal("""{"clips":[{"id":"c1","videoId":"v1","inSeconds":2,"outSeconds":12.5}]}""", json);
    }

    [Fact]
    public void StatusWithVideos_ParsesTheLibraryTheClipsAndThePosition()
    {
        const string json = """
            {"videoSource": {"videos": [{"id": "v1", "name": "reuniao.mov", "durationSeconds": 42.5, "width": 1920,
                                         "height": 1080, "fps": 30.0, "codec": "hevc", "filmstripFrames": 60}],
                             "timeline": {"clips": [{"id": "c1", "videoId": "v1", "inSeconds": 2.0, "outSeconds": 30.0}],
                                          "durationSeconds": 28.0},
                             "active": true, "positionSeconds": 12.3, "decoder": "hardware"}}
            """;

        AgentStatus status = AgentStatus.Parse(json);

        Assert.Equal([Meeting], status.Library);
        Assert.Equal([new TimelineClip("c1", "v1", 2, 30)], status.Clips);
        Assert.Equal(12.3, status.PositionSeconds);
    }
}
