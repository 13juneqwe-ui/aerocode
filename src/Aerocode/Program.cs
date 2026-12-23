using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Aerocode
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            TlsSupport.Configure();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (sender, args) =>
            {
                LogCrash(args.Exception);
                MessageBox.Show(
                    args.Exception.Message,
                    "Aerocode — ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                LogCrash(ex);
                MessageBox.Show(
                    "Не удалось запустить Aerocode:\n\n" + ex.Message,
                    "Aerocode — ошибка",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private static void LogCrash(Exception ex)
        {
            try
            {
                var dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Aerocode");
                Directory.CreateDirectory(dir);
                File.AppendAllText(
                    Path.Combine(dir, "crash.log"),
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + ex + Environment.NewLine + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch
            {
                // Logging must never mask the original error.
            }
        }
    }
}
