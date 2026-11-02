using Ipatsu.Core;

namespace Ipatsu.Game;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainMenuForm(UserSettings.Load()));
    }
}
