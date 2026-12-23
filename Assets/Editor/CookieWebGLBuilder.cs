#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CookieClicker.Editor
{
    public static class CookieWebGLBuilder
    {
        private const string OutputDir = "docs";

        [MenuItem("Tools/Cookie Clicker/Build WebGL for GitHub Pages")]
        public static void BuildForGitHubPages()
        {
            if (!File.Exists("Assets/Scenes/MainScene.unity"))
            {
                CookieClickerSceneBuilder.BuildMobileScene();
            }

            // GitHub Pages serves static files without custom Content-Encoding headers,
            // so uncompressed WebGL guarantees instant zero-error loading on iOS/Android/Desktop.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.runInBackground = true;

            if (Directory.Exists(OutputDir))
            {
                Directory.Delete(OutputDir, true);
            }
            Directory.CreateDirectory(OutputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/MainScene.unity" },
                locationPathName = OutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            Debug.Log("[CookieClicker] Starting WebGL build for GitHub Pages -> docs/");
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[CookieClicker] WebGL build failed: {summary.result} (errors: {summary.totalErrors})");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            WriteMobileResponsiveIndexHtml();
            File.WriteAllText(Path.Combine(OutputDir, ".nojekyll"), "");
            Debug.Log($"[CookieClicker] WebGL build SUCCEEDED ({summary.totalSize / (1024f * 1024f):F2} MB) -> {OutputDir}/index.html");
        }

        private static void WriteMobileResponsiveIndexHtml()
        {
            string buildDir = Path.Combine(OutputDir, "Build");
            if (!Directory.Exists(buildDir)) return;

            string FindFile(string suffix)
            {
                foreach (string f in Directory.GetFiles(buildDir))
                {
                    string name = Path.GetFileName(f);
                    if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return name;
                }
                return string.Empty;
            }

            string loaderFile = FindFile(".loader.js");
            string dataFile = FindFile(".data");
            string frameworkFile = FindFile(".framework.js");
            string wasmFile = FindFile(".wasm");

            if (string.IsNullOrEmpty(loaderFile) || string.IsNullOrEmpty(dataFile) ||
                string.IsNullOrEmpty(frameworkFile) || string.IsNullOrEmpty(wasmFile))
            {
                Debug.LogWarning("[CookieClicker] Keeping Unity default index.html because expected Build/* files were not all matched.");
                return;
            }

            string html = $@"<!DOCTYPE html>
<html lang=""en"">
<head>
  <meta charset=""utf-8"" />
  <meta name=""viewport"" content=""width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no, viewport-fit=cover"" />
  <meta name=""apple-mobile-web-app-capable"" content=""yes"" />
  <title>Cookie Clicker</title>
  <style>
    * {{ box-sizing: border-box; margin: 0; padding: 0; -webkit-tap-highlight-color: transparent; }}
    html, body {{
      width: 100%; height: 100%; overflow: hidden;
      background: linear-gradient(180deg, #4cb8e8 0%, #8ad9df 100%);
      display: flex; align-items: center; justify-content: center;
      font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
      touch-action: manipulation;
    }}
    #frame {{
      position: relative;
      width: 100vw; height: 100dvh;
      max-width: calc(100dvh * 9 / 16);
      max-height: 100dvh;
      background: #76d6f8;
      box-shadow: 0 20px 60px rgba(18, 42, 66, 0.35);
      overflow: hidden;
    }}
    @media (min-aspect-ratio: 9/16) {{
      #frame {{ border-radius: 26px; height: min(96dvh, 960px); width: calc(min(96dvh, 960px) * 9 / 16); }}
    }}
    #unity-canvas {{ width: 100%; height: 100%; display: block; }}
    #loader {{
      position: absolute; inset: 0;
      display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 14px;
      background: linear-gradient(180deg, #76d6f8 0%, #c6f4e8 100%);
      color: #fff; text-shadow: 0 2px 6px rgba(214, 72, 68, 0.55);
      z-index: 10; transition: opacity 0.35s ease;
    }}
    #loader h1 {{ font-size: 32px; font-weight: 800; letter-spacing: 0.5px; }}
    #bar-wrap {{
      width: 72%; max-width: 300px; height: 16px; border-radius: 999px;
      background: rgba(255,255,255,0.45); overflow: hidden; border: 2px solid #fff;
    }}
    #bar-fill {{ width: 4%; height: 100%; background: linear-gradient(90deg, #ff7666, #ffae3a); transition: width 0.15s ease; }}
    #pct {{ font-size: 14px; font-weight: 700; }}
  </style>
</head>
<body>
  <div id=""frame"">
    <canvas id=""unity-canvas"" tabindex=""-1""></canvas>
    <div id=""loader"">
      <h1>Cookie Clicker</h1>
      <div id=""bar-wrap""><div id=""bar-fill""></div></div>
      <div id=""pct"">Baking... 0%</div>
    </div>
  </div>
  <script src=""Build/{loaderFile}""></script>
  <script>
    const canvas = document.getElementById('unity-canvas');
    const barFill = document.getElementById('bar-fill');
    const pct = document.getElementById('pct');
    const loader = document.getElementById('loader');

    createUnityInstance(canvas, {{
      dataUrl: 'Build/{dataFile}',
      frameworkUrl: 'Build/{frameworkFile}',
      codeUrl: 'Build/{wasmFile}',
      streamingAssetsUrl: 'StreamingAssets',
      companyName: 'bladewizz',
      productName: 'Cookie Clicker',
      productVersion: '1.0'
    }}, (progress) => {{
      const p = Math.round(progress * 100);
      barFill.style.width = Math.max(4, p) + '%';
      pct.textContent = 'Baking... ' + p + '%';
    }}).then(() => {{
      loader.style.opacity = '0';
      setTimeout(() => loader.remove(), 380);
    }}).catch((err) => {{
      pct.textContent = 'Load error: ' + err;
    }});
  </script>
</body>
</html>";

            File.WriteAllText(Path.Combine(OutputDir, "index.html"), html);
        }
    }
}
#endif
