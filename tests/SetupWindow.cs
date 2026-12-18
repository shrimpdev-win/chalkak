using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// A disposable window in the test installation. A second copy elsewhere must be left alone.
class SetupWindow : Form
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int RegisterWindowMessage(string name);
    readonly int quit = RegisterWindowMessage("Chalkak.Quit");

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == quit)
        {
            File.WriteAllText(Application.ExecutablePath + ".quit", "saved");
            Close();
            return;
        }
        base.WndProc(ref message);
    }

    [STAThread]
    static void Main()
    {
        using (SetupWindow form = new SetupWindow())
        {
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.Shown += delegate { File.WriteAllText(Application.ExecutablePath + ".ready", "ready"); };
            using (Timer timeout = new Timer { Interval = 30000 })
            {
                timeout.Tick += delegate { form.Close(); };
                timeout.Start();
                Application.Run(form);
            }
        }
    }
}
