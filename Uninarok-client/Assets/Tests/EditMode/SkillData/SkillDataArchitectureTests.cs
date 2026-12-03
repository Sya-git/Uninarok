using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.SkillData.Tests
{
    // SPEC-0014 FR-9: the runtime assembly stands on Audio and Addressables only; importer, menus and viewer are editor-only.
    // Plan 3, 6 (SkillDataArchitectureTests).
    public sealed class SkillDataArchitectureTests
    {
        const string RuntimeAssembly = "Uninarok.SkillData";
        const string EditorAssembly = "Uninarok.RoImport.Editor";

        [Serializable]
        sealed class AsmdefJson
        {
            public string name;
            public string[] references;
            public string[] includePlatforms;
            public string[] excludePlatforms;
        }

        static AsmdefJson ReadAsmdef(string relativePath) =>
            JsonUtility.FromJson<AsmdefJson>(File.ReadAllText(Path.Combine(Application.dataPath, relativePath)));

        [Test]
        public void RuntimeAssembly_ReferencesOnlyAudioAndAddressables()
        {
            var asmdef = ReadAsmdef("Scripts/SkillData/Uninarok.SkillData.asmdef");

            Assert.AreEqual(RuntimeAssembly, asmdef.name);
            CollectionAssert.AreEquivalent(
                new[] { "Uninarok.Audio", "Unity.Addressables", "Unity.ResourceManager" },
                asmdef.references ?? Array.Empty<string>());
        }

        [Test]
        public void RuntimeAssembly_IsForAllPlatforms()
        {
            var asmdef = ReadAsmdef("Scripts/SkillData/Uninarok.SkillData.asmdef");

            CollectionAssert.IsEmpty(asmdef.includePlatforms ?? Array.Empty<string>());
            CollectionAssert.IsEmpty(asmdef.excludePlatforms ?? Array.Empty<string>());
        }

        [Test]
        public void RuntimeAssembly_Compiled_ReferencesNoEditorNoImporterAndNoGrf()
        {
            var runtime = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == RuntimeAssembly);
            Assert.IsNotNull(runtime, "the runtime assembly is loaded");

            var offenders = runtime.GetReferencedAssemblies().Select(r => r.Name)
                .Where(n => n.StartsWith("UnityEditor", StringComparison.Ordinal) || n.StartsWith("Uninarok.RoImport", StringComparison.Ordinal)
                            || n == "GRF" || n.EndsWith(".Editor", StringComparison.Ordinal))
                .ToArray();

            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void ImporterAssembly_IsEditorOnly()
        {
            var asmdef = ReadAsmdef("Editor/RoImport/Editor/Uninarok.RoImport.Editor.asmdef");

            Assert.AreEqual(EditorAssembly, asmdef.name);
            CollectionAssert.AreEqual(new[] { "Editor" }, asmdef.includePlatforms);
            CollectionAssert.IsEmpty(asmdef.excludePlatforms ?? Array.Empty<string>());
        }

        [TestCase("Uninarok.RoImport.Editor.Skills.RoSkillDataImporter")]
        [TestCase("Uninarok.RoImport.Editor.Skills.RoSkillDataMenu")]
        [TestCase("Uninarok.RoImport.Editor.Skills.RoSkillDataWindow")]
        public void ImporterMenuAndViewer_LiveInTheEditorOnlyAssembly(string typeName)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name == EditorAssembly)
                .Select(a => a.GetType(typeName)).FirstOrDefault(t => t != null);

            Assert.IsNotNull(type, typeName + " is in " + EditorAssembly);
            Assert.AreEqual(EditorAssembly, type.Assembly.GetName().Name);
            Assert.AreNotEqual(RuntimeAssembly, type.Assembly.GetName().Name);
        }

        [Test]
        public void RuntimeAssembly_HoldsNoImporterMenuOrViewerType()
        {
            var runtime = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == RuntimeAssembly);

            var offenders = runtime.GetTypes().Select(t => t.Name)
                .Where(n => n == "RoSkillDataImporter" || n == "RoSkillDataMenu" || n == "RoSkillDataWindow").ToArray();

            CollectionAssert.IsEmpty(offenders);
        }
    }
}
