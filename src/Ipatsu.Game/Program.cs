using Ipatsu.Core;

namespace Ipatsu.Game;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        var settings = UserSettings.Load();
        Loc.Current = settings.Language;
        Application.Run(new MainMenuForm(settings));
    }
}
