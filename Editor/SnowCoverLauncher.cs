using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class SnowCoverLauncher
{
    private const string RequestFile = "Library/SnowToolRequest.txt";

    static SnowCoverLauncher()
    {
        EditorApplication.delayCall += CheckCommandLine;
        EditorApplication.update += PollRequest;
    }

    private static void CheckCommandLine()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        foreach (string a in args)
        {
            if (a == "-openSnowTool") { OpenTool(); break; }
        }
    }

    private static void PollRequest()
    {
        try
        {
            if (!File.Exists(RequestFile)) return;
            File.Delete(RequestFile);
            OpenTool();
        }
        catch { }
    }

    private static void OpenTool()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += OpenTool;
            return;
        }
        SnowCoverTool.Open();
    }
}
