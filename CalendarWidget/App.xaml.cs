using System;
using System.Threading;
using System.Windows;

namespace WinWidgets
{
    public partial class App : Application
    {
        private static Mutex? _mutex = null;

        protected override void OnStartup(StartupEventArgs e)
        {
            const string appName = "WinWidgets_CalendarWidget";
            bool createdNew;
            _mutex = new Mutex(true, appName, out createdNew);

            if (!createdNew)
            {
                MessageBox.Show("Calendar Widget is already running!");
                Shutdown();
                return;
            }

            base.OnStartup(e);
        }
    }
}
