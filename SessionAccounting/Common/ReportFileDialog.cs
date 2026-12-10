using System.IO;
using System.Windows.Forms;

namespace SessionAccounting.Common;

public static class ReportFileDialog
{
    public static string ReportsDirectory
    {
        get
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Reports");

            try
            {
                Directory.CreateDirectory(path);
                return path;
            }
            catch (UnauthorizedAccessException)
            {
                var fallback = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SessionAccounting",
                    "Reports");

                Directory.CreateDirectory(fallback);
                return fallback;
            }
        }
    }

    public static SaveFileDialog Create(string filter, string defaultExt, string fileName)
    {
        var directory = ReportsDirectory;

        return new SaveFileDialog
        {
            Filter = filter,
            DefaultExt = defaultExt,
            FileName = Path.Combine(directory, fileName),
            InitialDirectory = directory,
            OverwritePrompt = true,
            CheckPathExists = true,
            ValidateNames = true
        };
    }
}
