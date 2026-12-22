using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEditor;

/// <summary>Runs git for the project folder and writes what it printed to RepoTools.log (next to Assets).</summary>
public static class RepoTools
{
    static string Run(string exe, string args, string dir, int timeoutMs = 600000)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"> {exe} {args}");
        try
        {
            var p = new Process
            {
                StartInfo = new ProcessStartInfo(exe, args)
                {
                    WorkingDirectory = dir,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                }
            };
            p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
            p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sb) sb.AppendLine(e.Data); };
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            if (!p.WaitForExit(timeoutMs)) { p.Kill(); sb.AppendLine("(timed out)"); }
            else { p.WaitForExit(); sb.AppendLine($"(exit {p.ExitCode})"); }
        }
        catch (System.Exception e) { sb.AppendLine("FAILED: " + e.Message); }
        return sb.ToString();
    }

    [MenuItem("Heritage/Repo: Check Git")]
    public static void Check()
    {
        string dir = Path.GetFullPath(".");
        var log = new StringBuilder();
        log.Append(Run("git", "--version", dir));
        log.Append(Run("git", "lfs version", dir));
        log.Append(Run("git", "config --global --get user.name", dir));
        log.Append(Run("git", "config --global --get user.email", dir));
        log.Append(Run("git", "config --global --get credential.helper", dir));
        log.Append(Run("git", "ls-remote https://github.com/nourchehab/Lebanese-Heritage-House.git", dir, 60000));
        log.Append(Run("gh", "--version", dir));
        File.WriteAllText("RepoTools.log", log.ToString());
        UnityEngine.Debug.Log("Heritage: git check written to RepoTools.log");
    }

    /// <summary>Starts push_retry.bat in the background; progress goes to RepoPush.log.</summary>
    [MenuItem("Heritage/7. Upload To GitHub")]
    public static void Push()
    {
        string bat = Path.GetFullPath("push_retry.bat");
        if (!File.Exists(bat)) { UnityEngine.Debug.LogError("Heritage: push_retry.bat not found"); return; }
        Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"")
        {
            WorkingDirectory = Path.GetFullPath("."),
            UseShellExecute = false,
            CreateNoWindow = true,
        });
        UnityEngine.Debug.Log("Heritage: GitHub push started, see RepoPush.log");
    }

    [MenuItem("Heritage/Repo: Status")]
    public static void Status()
    {
        string dir = Path.GetFullPath(".");
        var log = new StringBuilder();
        log.Append(Run("tasklist", "/FO CSV /NH", dir, 30000));
        File.WriteAllText("RepoStatus.log", log.ToString());
        UnityEngine.Debug.Log("Heritage: status written to RepoStatus.log");
    }

    /// <summary>Runs repo_script.bat in the background (output in RepoScript.log).</summary>
    [MenuItem("Heritage/8. Run Repo Script")]
    public static void RunScript()
    {
        string bat = Path.GetFullPath("repo_script.bat");
        if (!File.Exists(bat)) { UnityEngine.Debug.LogError("Heritage: repo_script.bat not found"); return; }
        Process.Start(new ProcessStartInfo("cmd.exe", "/c \"" + bat + "\"")
        { WorkingDirectory = Path.GetFullPath("."), UseShellExecute = false, CreateNoWindow = true });
        UnityEngine.Debug.Log("Heritage: repo script started");
    }
}
