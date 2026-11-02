using Ipatsu.Core;

namespace Ipatsu.Tests;

public class UserSettingsTests
{
    private static string TempPath() => Path.Combine(Path.GetTempPath(), $"ipatsu-{Guid.NewGuid():N}", "settings.json");

    [Fact]
    public void Defaults_MatchCustomerDecisions()
    {
        var s = new UserSettings();
        Assert.Equal(GameMode.Tonsen, s.Mode);
        Assert.True(s.Kuitan);
        Assert.False(s.RedFives);
        var game = s.ToGameSettings(seed: 5);
        Assert.Equal(25000, game.StartingPoints);
        Assert.Equal(5, game.Seed);
    }

    [Fact]
    public void SaveThenLoad_RoundTrips()
    {
        var path = TempPath();
        var s = new UserSettings { Mode = GameMode.Hanchan, Kuitan = false, RedFives = true, BotDelayMs = 250, Volume = 10 };
        s.Save(path);
        Assert.Equal(s, UserSettings.Load(path));
        var game = UserSettings.Load(path).ToGameSettings();
        Assert.Equal(GameMode.Hanchan, game.Mode);
        Assert.False(game.Kuitan);
        Assert.True(game.RedFives);
    }

    [Fact]
    public void Load_MissingOrCorruptFile_GivesDefaults()
    {
        Assert.Equal(new UserSettings(), UserSettings.Load(TempPath()));

        var path = TempPath();
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "{ not json");
        Assert.Equal(new UserSettings(), UserSettings.Load(path));
    }

    [Fact]
    public void Normalize_ClampsOutOfRangeValues()
    {
        var s = new UserSettings { BotDelayMs = 99999, Volume = -5, Mode = (GameMode)42 }.Normalize();
        Assert.Equal(UserSettings.MaxBotDelayMs, s.BotDelayMs);
        Assert.Equal(0, s.Volume);
        Assert.Equal(GameMode.Tonsen, s.Mode);
    }
}
