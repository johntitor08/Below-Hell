using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using System.IO;

public class WebGLBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => int.MaxValue;

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.WebGL) return;

        string output = report.summary.outputPath;
        Directory.CreateDirectory(Path.Combine(output, "TemplateData"));
        Directory.CreateDirectory(Path.Combine(output, "Build"));
    }
}
