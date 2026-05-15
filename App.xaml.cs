using System;
using System.Text;
using System.Windows;

namespace SerialAssistant
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            base.OnStartup(e);
        }
    }
}