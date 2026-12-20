using Microsoft.Win32;
using System.Security.Principal;
internal static class StationDiagnostics
{
    public static string Report()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        string edition = key?.GetValue("EditionID")?.ToString() ?? "לא ידוע";
        string build = key?.GetValue("CurrentBuildNumber")?.ToString() ?? "לא ידוע";
        using var identity = WindowsIdentity.GetCurrent();
        bool admin = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        return $"מהדורה: {edition}\nBuild: {build}\nהרשאות מנהל בתהליך: {admin}\n\nבדיקת מידע בלבד. מדיניות חסימה לא אומתה. יש לבדוק תמיכה לפי מהדורה וגרסה לפני אכיפה.";
    }
}
