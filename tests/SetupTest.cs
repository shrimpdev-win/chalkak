// Only linked into the isolated setup integration test.
using System;
using System.IO;

namespace ChalkakSetup
{
    static class SetupTest
    {
        public static readonly string Root = GetRoot();
        public static readonly string Keys = @"Software\Chalkak-Test-" + Path.GetFileName(Root);

        public static void CloseOnShow(SetupForm form)
        {
            form.ShowInTaskbar = false;
            form.Opacity = 0;
            form.Shown += delegate { form.BeginInvoke(new Action(form.Close)); };
        }

        static string GetRoot()
        {
            string root = Environment.GetEnvironmentVariable("CHALKAK_TEST_ROOT");
            Guid id;
            if (string.IsNullOrEmpty(root) || !Path.IsPathRooted(root) ||
                !Guid.TryParseExact(Path.GetFileName(root), "N", out id))
                throw new InvalidOperationException("No isolated test root");
            return root;
        }
    }
}
