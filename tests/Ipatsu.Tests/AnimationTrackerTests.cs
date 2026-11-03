using Ipatsu.Core;
using Ipatsu.Core.Animation;

namespace Ipatsu.Tests;

public class AnimationTrackerTests
{
    private static Round NewRound()
    {
        var players = Enumerable.Range(0, 4)
            .Select(i => new Player(i, $"P{i}", PlayerKind.Bot, 25000))
            .ToList();
        var round = new Round(players, Wall.CreateShuffled(1), 0, TileKind.East, new Random(1));
        round.Deal();
        return round;
    }

    [Fact]
    public void NewRound_StartsDealAnimation_ThatFinishes()
    {
        var tracker = new AnimationTracker(0);
        tracker.Observe(NewRound(), 1000);
        Assert.True(tracker.IsAnimating(1000));
        Assert.InRange(tracker.DealProgress(1000 + (AnimationTracker.DealMs / 2)), 0.4f, 0.6f);
        Assert.Equal(1f, tracker.DealProgress(1000 + AnimationTracker.DealMs));
        Assert.False(tracker.IsAnimating(1000 + AnimationTracker.DealMs + 1));
    }

    [Fact]
    public void Discard_StartsSlideForThatSeatOnly()
    {
        var round = NewRound();
        var tracker = new AnimationTracker(0);
        tracker.Observe(round, 0);
        var seat = round.CurrentSeat;
        round.DiscardTile(round.CurrentPlayer.Hand[0]);
        tracker.Observe(round, 5000);

        Assert.InRange(tracker.DiscardProgress(seat, 5000 + (AnimationTracker.DiscardMs / 2)), 0.4f, 0.6f);
        Assert.Equal(1f, tracker.DiscardProgress((seat + 1) % 4, 5000));
        Assert.Equal(1f, tracker.DiscardProgress(seat, 5000 + AnimationTracker.DiscardMs));
    }

    [Fact]
    public void Win_ShowsRonOrTsumoBanner_AtWinnerSeat()
    {
        var tsumo = NewRound();
        var tracker = new AnimationTracker(0);
        tracker.Observe(tsumo, 0);
        tsumo.EndWithWin(2);
        tracker.Observe(tsumo, 3000);
        var banner = tracker.ActiveBanner(3100);
        Assert.NotNull(banner);
        Assert.Equal(BannerKind.Tsumo, banner!.Value.Kind);
        Assert.Equal(2, banner.Value.Seat);
        Assert.Null(tracker.ActiveBanner(3000 + AnimationTracker.BannerMs));

        var ron = NewRound();
        var ronTracker = new AnimationTracker(0);
        ronTracker.Observe(ron, 0);
        ron.EndWithWin(1, fromSeat: 3);
        ronTracker.Observe(ron, 10);
        Assert.Equal(BannerKind.Ron, ronTracker.ActiveBanner(20)!.Value.Kind);
    }

    [Fact]
    public void ExhaustiveDraw_HasNoBanner()
    {
        var round = NewRound();
        var tracker = new AnimationTracker(0);
        tracker.Observe(round, 0);
        round.EndWithExhaustiveDraw();
        tracker.Observe(round, 4000);
        Assert.Null(tracker.ActiveBanner(4010));
    }

    [Fact]
    public void Disabled_NeverAnimates()
    {
        var round = NewRound();
        var tracker = new AnimationTracker(0) { Enabled = false };
        tracker.Observe(round, 0);
        round.DiscardTile(round.CurrentPlayer.Hand[0]);
        tracker.Observe(round, 100);
        round.EndWithWin(0);
        tracker.Observe(round, 200);

        Assert.False(tracker.IsAnimating(210));
        Assert.Equal(1f, tracker.DealProgress(0));
        Assert.Null(tracker.ActiveBanner(210));
    }

    [Fact]
    public void EaseOut_IsMonotonicAndClamped()
    {
        Assert.Equal(0f, AnimationTracker.EaseOut(0f));
        Assert.Equal(1f, AnimationTracker.EaseOut(1f));
        Assert.Equal(1f, AnimationTracker.EaseOut(5f));
        Assert.True(AnimationTracker.EaseOut(0.5f) > 0.5f);
    }
}
