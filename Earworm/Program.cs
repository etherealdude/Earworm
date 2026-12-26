namespace Earworm;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        using (var splash = new SplashForm())
            splash.ShowDialog();

        System.Windows.Forms.Application.Run(new MainForm(args));
    }
}
