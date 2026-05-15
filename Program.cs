using System;
using System.Windows;

namespace SerialAssistant
{
    public class Program
    {
        [STAThread]
        public static void Main()
        {
            try
            {
                Console.WriteLine("Starting SerialAssistant...");

                var app = new Application();
                var window = new MainWindow();

                Console.WriteLine("MainWindow created successfully");
                window.Show();

                Console.WriteLine("Window displayed");
                app.Run();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FATAL ERROR: {ex.GetType().Name}");
                Console.WriteLine($"Message: {ex.Message}");
                Console.WriteLine($"StackTrace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"\nInner Exception: {ex.InnerException.GetType().Name}");
                    Console.WriteLine($"Inner Message: {ex.InnerException.Message}");
                    Console.WriteLine($"Inner StackTrace: {ex.InnerException.StackTrace}");
                }

                Environment.Exit(1);
            }
        }
    }
}