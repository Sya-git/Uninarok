using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Audio.Tests
{
    // SPEC-0013 FR-8 (dev-only code), FR-10 (offline testable, no own pan, no mixer read-back); plan 3, 4.6, 4.7, 6.
    public sealed class AudioArchitectureTests
    {
        const string DevGuard = "UNITY_EDITOR || DEVELOPMENT_BUILD";

        static string AssetsPath => Application.dataPath;
        static string AudioRoot => Path.Combine(AssetsPath, "Scripts", "Audio");

        [Serializable]
        class AsmdefJson
        {
            public string name;
            public string[] references;
            public string[] includePlatforms;
            public string[] defineConstraints;
        }

        static AsmdefJson ReadAsmdef(string relativePath) =>
            JsonUtility.FromJson<AsmdefJson>(File.ReadAllText(Path.Combine(AssetsPath, relativePath)));

        // ---- FR-10: the runtime assembly stands alone ----

        [TestCase("World")]
        [TestCase("Units")]
        [TestCase("CameraRig")]
        [TestCase("Effects")]
        public void AudioRuntime_DeclaresNoReferenceTo(string family)
        {
            var asmdef = ReadAsmdef("Scripts/Audio/Uninarok.Audio.asmdef");
            Assert.AreEqual("Uninarok.Audio", asmdef.name);

            var offenders = (asmdef.references ?? Array.Empty<string>())
                .Where(r => r == "Uninarok." + family || r.StartsWith("Uninarok." + family + ".", StringComparison.Ordinal)).ToArray();
            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void AudioRuntime_DeclaresNoEditorAssemblyAndNoOtherGameAssembly()
        {
            var references = ReadAsmdef("Scripts/Audio/Uninarok.Audio.asmdef").references ?? Array.Empty<string>();

            CollectionAssert.IsEmpty(references.Where(r => r.EndsWith(".Editor", StringComparison.Ordinal) || r.Contains("Editor")));
            CollectionAssert.IsEmpty(references.Where(r => r.StartsWith("Uninarok.", StringComparison.Ordinal)),
                "the runtime audio assembly references no other game assembly");
        }

        [Test]
        public void AudioRuntime_CompiledAssembly_ReferencesNoWorldUnitsCameraRigEffectsOrEditor()
        {
            var referenced = typeof(SoundSystem).Assembly.GetReferencedAssemblies().Select(a => a.Name).ToArray();

            Assert.AreEqual("Uninarok.Audio", typeof(SoundSystem).Assembly.GetName().Name);
            CollectionAssert.IsEmpty(referenced.Where(n =>
                n.StartsWith("Uninarok.World", StringComparison.Ordinal)
                || n.StartsWith("Uninarok.Units", StringComparison.Ordinal)
                || n.StartsWith("Uninarok.CameraRig", StringComparison.Ordinal)
                || n.StartsWith("Uninarok.Effects", StringComparison.Ordinal)
                || n.StartsWith("UnityEditor", StringComparison.Ordinal)
                || n.EndsWith(".Editor", StringComparison.Ordinal)));
        }

        // ---- FR-10: test and editor assemblies never ship ----

        [TestCase("Scripts/Audio/Testing/Uninarok.Audio.Testing.asmdef")]
        [TestCase("Scripts/Audio/Editor/Uninarok.Audio.Editor.asmdef")]
        public void TestingAndEditorAssemblies_AreEditorOnly(string path)
        {
            var asmdef = ReadAsmdef(path);

            CollectionAssert.AreEqual(new[] { "Editor" }, asmdef.includePlatforms ?? Array.Empty<string>());
        }

        // ---- FR-8: the dev assembly keeps its constraint ----

        [Test]
        public void WorldDev_KeepsItsDevDefineConstraint()
        {
            var asmdef = ReadAsmdef("Scripts/World/Dev/Uninarok.World.Dev.asmdef");

            CollectionAssert.Contains(asmdef.defineConstraints ?? Array.Empty<string>(), DevGuard);
        }

        // ---- FR-10: no own pan code, no mixer read-back ----

        [TestCase("panStereo")]
        [TestCase("GetFloat")]
        public void RuntimeSources_DoNotUse(string token)
        {
            var offenders = RuntimeSources()
                .Where(f => CodeLines(f).Any(l => l.Contains(token)))
                .Select(Path.GetFileName).ToArray();

            CollectionAssert.IsEmpty(offenders, token + " is forbidden in the runtime audio sources");
        }

        // ---- FR-8: dev members only inside the dev guard ----

        [TestCase("SpatialInForce")]
        [TestCase("SetSpatialOverride")]
        [TestCase("ClearSpatialOverride")]
        [TestCase("FillDebug")]
        [TestCase("FillDebugState")]
        public void DevMembers_AreDeclaredInsideTheDevGuard(string member)
        {
            var declaration = new Regex(@"^\s*(public|internal)\b[^=;(]*\b" + member + @"\s*(\(|=>|\{)");
            var found = 0;
            var outside = new List<string>();

            foreach (var file in RuntimeSources())
            {
                var lines = File.ReadAllLines(file);
                var guard = new Stack<bool>(); // true when the block is the dev guard
                for (var i = 0; i < lines.Length; i++)
                {
                    var t = lines[i].Trim();
                    if (t.StartsWith("#if ", StringComparison.Ordinal))
                        guard.Push(t.Substring(4).Trim() == DevGuard);
                    else if (t.StartsWith("#endif", StringComparison.Ordinal) && guard.Count > 0)
                        guard.Pop();
                    else if (declaration.IsMatch(lines[i]))
                    {
                        found++;
                        if (!guard.Contains(true)) outside.Add(Path.GetFileName(file) + ":" + (i + 1));
                    }
                }
            }

            Assert.Greater(found, 0, member + " should be declared in the runtime sources");
            CollectionAssert.IsEmpty(outside, member + " must sit inside #if " + DevGuard);
        }

        [Test]
        public void DebugInfoFile_IsWhollyInsideTheDevGuard()
        {
            var lines = File.ReadAllLines(Path.Combine(AudioRoot, "SoundDebugInfo.cs"));
            var first = lines.First(l => l.Trim().Length > 0).Trim();
            var last = lines.Last(l => l.Trim().Length > 0).Trim();

            Assert.AreEqual("#if " + DevGuard, first);
            Assert.AreEqual("#endif", last);
        }

        // The runtime assembly's .cs files: Audio/ without its Editor/ and Testing/ assemblies.
        static IEnumerable<string> RuntimeSources() =>
            Directory.GetFiles(AudioRoot, "*.cs", SearchOption.AllDirectories)
                .Where(f =>
                {
                    var rel = f.Substring(AudioRoot.Length).Replace('\\', '/').TrimStart('/');
                    return !rel.StartsWith("Editor/", StringComparison.Ordinal) && !rel.StartsWith("Testing/", StringComparison.Ordinal);
                });

        // Lines with // comments removed.
        static IEnumerable<string> CodeLines(string file) =>
            File.ReadAllLines(file).Select(l => { var c = l.IndexOf("//", StringComparison.Ordinal); return c >= 0 ? l.Substring(0, c) : l; });
    }
}
