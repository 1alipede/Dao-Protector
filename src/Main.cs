using System;
using System.Threading;
using System.Windows.Forms;

#if LITE
[assembly: System.Reflection.AssemblyTitle("Dao Protector Lite")]
[assembly: System.Reflection.AssemblyProduct("Dao Protector Lite")]
#else
[assembly: System.Reflection.AssemblyTitle("Dao Protector")]
[assembly: System.Reflection.AssemblyProduct("Dao Protector")]
#endif
[assembly: System.Reflection.AssemblyVersion("1.4.2.0")]

/// <summary>Where the program begins. The only place that knows the real player, the real watcher and the real macros.</summary>
public partial class App
{
#if LITE
    static IPlayer Alchemist() { return new NoPlayer(); }
#else
    static IPlayer Alchemist() { return new Player(); }
#endif
    [STAThread]
    static void Main()
    {
        // Lite has the same name here: the two never run side by side, or everything would come twice.
        EventWaitHandle bell = First(@"Local\Dao Protector");
        if (bell == null) return;
        Aware();
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (bell) using (App app = new App(Alchemist(), new Cultivation.Watcher("RobloxPlayerBeta"), new Macro("RobloxPlayerBeta")))
        {
            Application.ThreadException += (s, e) => app.Fail(e.Exception);
            app.Listen(bell);
            Application.Run(app);
        }
    }
}
