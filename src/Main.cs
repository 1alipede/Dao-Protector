using System;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Dao Protector")]
[assembly: System.Reflection.AssemblyProduct("Dao Protector")]
[assembly: System.Reflection.AssemblyVersion("1.4.0.0")]

/// <summary>Where the program begins. The only place that knows the real player, the real watcher, the real macros and the real fighter.</summary>
public partial class App
{
    [STAThread]
    static void Main()
    {
        EventWaitHandle bell = First(@"Local\Dao Protector");
        if (bell == null) return;
        Aware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (bell) using (App app = new App(new Player(), new Cultivation.Watcher("RobloxPlayerBeta"), new Macro("RobloxPlayerBeta"), new Bosses.Boss("RobloxPlayerBeta")))
        {
            Application.ThreadException += (s, e) => app.Fail(e.Exception);
            app.Listen(bell);
            Application.Run(app);
        }
    }
}
