using System;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public static class FrogCartWebBuild
{
    const string Request = "Library/FrogCartWebBuild.request";
    static HttpListener server;
    static double nextCheck;
    static FrogCartWebBuild()
    {
        EditorApplication.update += ProcessRequest;
        AssemblyReloadEvents.beforeAssemblyReload += StopServer;
        EditorApplication.quitting += StopServer;
    }

    [MenuItem("Frog Cart/Build Web Game")]
    public static void QueueBuild()
    {
        File.WriteAllText(Request, "Build the saved Frog Cart scene for WebGL.\n");
        Debug.Log("Frog Cart Web build queued. It will run after Play stops and the scene is saved.");
    }

    static void ProcessRequest()
    {
        if (EditorApplication.timeSinceStartup < nextCheck) return;
        nextCheck = EditorApplication.timeSinceStartup + 1;
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode ||
            EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) return;
        try
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                throw new InvalidOperationException("The Unity Web Build Support module is not installed.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL))
                    throw new InvalidOperationException("Could not switch to the installed Web build target.");
                return;
            }
            File.Delete(Request);
            FrogCartSceneTools.ValidateScene();
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
            Directory.CreateDirectory("Builds/WebGL");
            BuildReport result = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { FrogCartSceneTools.ScenePath }, locationPathName = "Builds/WebGL",
                target = BuildTarget.WebGL, options = BuildOptions.None
            });
            Directory.CreateDirectory("Logs");
            string report = result.summary.result + ": " + result.summary.totalSize + " bytes, " +
                result.summary.totalErrors + " errors, " + result.summary.totalTime + " elapsed.\n";
            File.WriteAllText("Logs/frog-cart-web-build.txt", report);
            if (result.summary.result != BuildResult.Succeeded) throw new InvalidOperationException(report);
            Debug.Log("Frog Cart Web build: " + report);
            StartServer();
        }
        catch (Exception error)
        {
            if (File.Exists(Request)) File.Delete(Request);
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/frog-cart-web-build.txt", "FAIL: " + error + "\n");
            Debug.LogException(error);
        }
    }

    [MenuItem("Frog Cart/Start Web Preview Server")]
    public static void StartServer()
    {
        StopServer();
        string root = Path.GetFullPath("Builds/WebGL");
        if (!File.Exists(Path.Combine(root, "index.html"))) throw new FileNotFoundException("Build the Web game first.");
        server = new HttpListener();
        server.Prefixes.Add("http://localhost:8793/");
        server.Start();
        HttpListener active = server;
        _ = Task.Run(async () => {
            while (active.IsListening)
            {
                HttpListenerContext context;
                try { context = await active.GetContextAsync(); } catch { break; }
                try
                {
                    string relative = Uri.UnescapeDataString(context.Request.Url.AbsolutePath).TrimStart('/');
                    string path = Path.GetFullPath(Path.Combine(root, string.IsNullOrEmpty(relative) ? "index.html" : relative));
                    if (!path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) || !File.Exists(path))
                    { context.Response.StatusCode = 404; context.Response.Close(); continue; }
                    context.Response.ContentType = path.EndsWith(".html") ? "text/html" : path.EndsWith(".js") ?
                        "application/javascript" : path.EndsWith(".wasm") ? "application/wasm" : path.EndsWith(".css") ? "text/css" :
                        path.EndsWith(".png") ? "image/png" : path.EndsWith(".svg") ? "image/svg+xml" : "application/octet-stream";
                    byte[] bytes = File.ReadAllBytes(path);
                    context.Response.ContentLength64 = bytes.Length;
                    await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                    context.Response.Close();
                }
                catch { try { context.Response.Abort(); } catch { } }
            }
        });
        Debug.Log("Frog Cart preview: http://localhost:8793/");
    }

    [MenuItem("Frog Cart/Stop Web Preview Server")]
    public static void StopServer()
    {
        if (server == null) return;
        server.Close();
        server = null;
    }
}
