using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Adilisha.Shared.Editor
{
    /// <summary>
    /// One-click WebGL builders for the lab and every experiment.
    /// Register a new experiment by adding an entry to <see cref="Experiments"/>.
    /// Outputs land under <c>Builds/web/&lt;slug&gt;/</c> next to the project root.
    /// </summary>
    public static class AdilishaBuilder
    {
        private readonly struct Experiment
        {
            public readonly string Slug;
            public readonly string ScenePath;

            public Experiment(string slug, string scenePath)
            {
                Slug = slug;
                ScenePath = scenePath;
            }
        }

        private static readonly Experiment[] Experiments =
        {
            new("lab",           "Assets/VirtualLab/Scenes/LabEnvironment.unity"),
            new("build-circuit", "Assets/Simulations/BuildCircuit/Scenes/BuildCircuit.unity"),
            new("chemical-kinetics", "Assets/Simulations/ChemicalKinetics/Scenes/ChemicalKinetics.unity"),
        };

        [MenuItem("Adilisha/Build/Lab (WebGL)")]
        public static void BuildLab() => BuildOne("lab");

        [MenuItem("Adilisha/Build/Build-Circuit (WebGL)")]
        public static void BuildBuildCircuit() => BuildOne("build-circuit");

        [MenuItem("Adilisha/Build/Chemical-Kinetics (WebGL)")]
        public static void BuildChemicalKinetics() => BuildOne("chemical-kinetics");

        [MenuItem("Adilisha/Build/All WebGL")]
        public static void BuildAll()
        {
            foreach (var exp in Experiments) BuildOne(exp.Slug);
        }

        private static void BuildOne(string slug)
        {
            var exp = FindBySlug(slug);
            if (exp == null)
            {
                Debug.LogError($"[AdilishaBuilder] Unknown slug '{slug}'.");
                return;
            }

            EnsureWebGLTarget();

            var projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            var outputDir = Path.Combine(projectRoot, "Builds", "web", exp.Value.Slug);
            Directory.CreateDirectory(outputDir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { exp.Value.ScenePath },
                locationPathName = outputDir,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            Debug.Log($"[AdilishaBuilder] Building '{exp.Value.Slug}' -> {outputDir}");
            var report = BuildPipeline.BuildPlayer(options);

            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[AdilishaBuilder] '{exp.Value.Slug}' built in " +
                          $"{report.summary.totalTime.TotalSeconds:0.0}s. " +
                          $"Serve from: {outputDir}");
            }
            else
            {
                Debug.LogError($"[AdilishaBuilder] '{exp.Value.Slug}' build failed: " +
                               report.summary.result);
            }
        }

        private static Experiment? FindBySlug(string slug)
        {
            foreach (var e in Experiments)
                if (string.Equals(e.Slug, slug, StringComparison.OrdinalIgnoreCase))
                    return e;
            return null;
        }

        private static void EnsureWebGLTarget()
        {
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.WebGL) return;

            var switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.WebGL, BuildTarget.WebGL);
            if (!switched)
            {
                Debug.LogWarning(
                    "[AdilishaBuilder] Could not switch to WebGL. " +
                    "Install the WebGL Build Support module in Unity Hub.");
            }
        }

        // Exposed for programmatic access from tests / CI.
        public static IEnumerable<string> AllSlugs
        {
            get
            {
                foreach (var e in Experiments) yield return e.Slug;
            }
        }
    }
}
