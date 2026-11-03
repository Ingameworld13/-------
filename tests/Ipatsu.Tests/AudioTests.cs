using Ipatsu.Core;
using Ipatsu.Core.Audio;

namespace Ipatsu.Tests;

public class AudioTests
{
    [Fact]
    public void EverySfx_IsAudibleAndWithinRange()
    {
        foreach (var sfx in Enum.GetValues<Sfx>())
        {
            var samples = Synth.Generate(sfx);
            Assert.True(samples.Length > Synth.SampleRate / 20, $"{sfx} занадто короткий");
            Assert.All(samples, s => Assert.InRange(s, -1f, 1f));
            Assert.Contains(samples, s => Math.Abs(s) > 0.05f);
        }
    }

    [Fact]
    public void Music_IsLongLoopableAndDeterministic()
    {
        var first = Synth.Music();
        var second = Synth.Music();
        Assert.True(first.Length > 30 * Synth.SampleRate);
        Assert.Equal(first, second);
        Assert.All(first, s => Assert.InRange(s, -1f, 1f));

        // Музика грає до самого кінця: хвости нот загортаються на початок, а початок — це звичайна атака ноти.
        var lastSecond = first.Skip(first.Length - Synth.SampleRate).Max(Math.Abs);
        Assert.True(lastSecond > 0.05f);
    }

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
    public void Observer_NewRound_StartsWithShuffle()
    {
        var observer = new AudioObserver(0);
        Assert.Equal(new[] { Sfx.RoundStart }, observer.Observe(NewRound()));
        Assert.Empty(new AudioObserver(0).Observe(null));
    }

    [Fact]
    public void Observer_Discard_PlaysDiscardOnce()
    {
        var round = NewRound();
        var observer = new AudioObserver(0);
        observer.Observe(round);
        Assert.Empty(observer.Observe(round));

        round.DiscardTile(round.CurrentPlayer.Hand[0]);
        Assert.Contains(Sfx.Discard, observer.Observe(round));
        Assert.Empty(observer.Observe(round));
    }

    [Fact]
    public void Observer_RoundEnd_PlaysDrawWinOrLoseOnce()
    {
        var draw = NewRound();
        var observer = new AudioObserver(0);
        observer.Observe(draw);
        draw.EndWithExhaustiveDraw();
        Assert.Equal(new[] { Sfx.RoundDraw }, observer.Observe(draw));
        Assert.Empty(observer.Observe(draw));

        var humanWin = NewRound();
        var winObserver = new AudioObserver(0);
        winObserver.Observe(humanWin);
        humanWin.EndWithWin(0);
        Assert.Contains(Sfx.Win, winObserver.Observe(humanWin));

        var botWin = NewRound();
        var loseObserver = new AudioObserver(0);
        loseObserver.Observe(botWin);
        botWin.EndWithWin(2);
        Assert.Contains(Sfx.Lose, loseObserver.Observe(botWin));
    }
}
