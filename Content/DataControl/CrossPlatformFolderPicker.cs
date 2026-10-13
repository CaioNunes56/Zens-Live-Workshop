//using System;
//using System.Diagnostics;
//using System.IO;
//using System.Runtime.InteropServices;

namespace ZensLiveWorkshop.Content.DataControl
{
    /// <summary>
    /// Class responsible for managing the displayed file explorer depending on the users OS. Currently not being used as I opted for a custom file explorer
    /// </summary>
    public static class CrossPlatformFolderPicker
    {
        // --- Commented-out / temporary code ---

        //public static bool _isPickerOpen = false;
        //public static string SelectFolder()
        //{
        //    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        //    {
        //        return SelectFolderWindows();
        //    }
        //    else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
        //    {
        //        return SelectFolderMac();
        //    }
        //    else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        //    {
        //        return SelectFolderLinux();
        //    }

        //    return string.Empty;
        //}

        //// 1. WINDOWS: Uses a fast PowerShell script to open the native Windows picker
        //private static string SelectFolderWindows()
        //{
        //    // The added VB interaction block forces the folder browser to snap directly to the front focal point
        //    string psScript = "[System.Reflection.Assembly]::LoadWithPartialName('System.Windows.Forms') | Out-Null;" +
        //                      "[System.Reflection.Assembly]::LoadWithPartialName('Microsoft.VisualBasic') | Out-Null;" +
        //                      "$g = New-Object System.Windows.Forms.FolderBrowserDialog;" +
        //                      "$g.Description = 'Select Code Output Folder';" +
        //                      // This forces Windows to hook focus directly onto the newly generated UI thread:
        //                      "[[Microsoft.VisualBasic.Interaction]]::AppActivate([System.Diagnostics.Process]::GetCurrentProcess().Id);" +
        //                      "if($g.ShowDialog() -eq 'OK') { $g.SelectedPath }";

        //    return RunProcess("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -Command \"{psScript}\"");
        //}

        //// 2. MACOS: Invokes native AppleScript to trigger the Finder folder picker
        //private static string SelectFolderMac()
        //{
        //    string asScript = "choose folder with prompt \"Select Code Output Folder\"";
        //    string result = RunProcess("osascript", $"-e '{asScript}'");

        //    // Clean up AppleScript path format (alias "Macintosh HD:Users:path:to:folder:")
        //    if (result.StartsWith("alias "))
        //    {
        //        result = result.Substring(6).Replace(":", "/");
        //        // Basic correction for macOS root mounting paths
        //        int firstSlash = result.IndexOf('/');
        //        if (firstSlash != -1) result = result.Substring(firstSlash);
        //    }
        //    return result;
        //}

        //// 3. LINUX: Checks for common native dialog packages (Zenity or KDialog)
        //private static string SelectFolderLinux()
        //{
        //    if (File.Exists("/usr/bin/zenity"))
        //    {
        //        return RunProcess("zenity", "--file-selection --directory --title=\"Select Code Output Folder\"");
        //    }
        //    if (File.Exists("/usr/bin/kdialog"))
        //    {
        //        return RunProcess("kdialog", "--getexistingdirectory");
        //    }
        //    return string.Empty;
        //}

        //// Helper to safely execute background processes and catch the string result
        //private static string RunProcess(string executable, string arguments)
        //{
        //    try
        //    {
        //        ProcessStartInfo psi = new ProcessStartInfo
        //        {
        //            FileName = executable,
        //            Arguments = arguments,
        //            RedirectStandardOutput = true,
        //            UseShellExecute = false,
        //            CreateNoWindow = true
        //        };

        //        using (Process process = Process.Start(psi))
        //        {
        //            string output = process.StandardOutput.ReadToEnd().Trim();
        //            process.WaitForExit();
        //            return process.ExitCode == 0 ? output : string.Empty;
        //        }
        //    }
        //    catch
        //    {
        //        return string.Empty; // Fail gracefully if an OS utility is blocked or missing
        //    }
        //}
    }
}
