using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace DongbaPrototype {
    public static class ForestWebBuilder {
        [MenuItem("Dongba Prototype/Build Forest of Glyphs (Web)")]
        public static void Build() {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                throw new BuildFailedException("Switch to Web in Build Profiles first, or launch Unity with -buildTarget WebGL.");
            string output = Path.Combine(Environment.GetEnvironmentVariable("DONGBA_BUILD_ROOT") ?? "Builds", "Web");
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled && !s.path.StartsWith("Assets/PicoMR/"))
                .Select(s => s.path).ToArray();
            if (scenes.FirstOrDefault() != "Assets/Ivan/Scenes/Title.unity" ||
                !scenes.Contains("Assets/DongbaPrototype/ObliqueForest.unity"))
                throw new BuildFailedException("Expected the desktop story scene list with Title first.");
            var template = PlayerSettings.WebGL.template;
            var compression = PlayerSettings.WebGL.compressionFormat;
            var fallback = PlayerSettings.WebGL.decompressionFallback;
            var hashes = PlayerSettings.WebGL.nameFilesAsHashes;
            try {
                PlayerSettings.WebGL.template = "PROJECT:Forest";
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.nameFilesAsHashes = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = scenes, locationPathName = output, target = BuildTarget.WebGL
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Web build failed. See the first compiler or linker error.");
                File.Copy("Assets/DongbaPrototype/Resources/DictionaryArt/plant_00.png", Path.Combine(output,"pine.png"), true);
                Debug.Log("Forest web player ready at " + Path.GetFullPath(output));
            } finally {
                PlayerSettings.WebGL.template = template;
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                PlayerSettings.WebGL.nameFilesAsHashes = hashes;
            }
        }
    }
}
