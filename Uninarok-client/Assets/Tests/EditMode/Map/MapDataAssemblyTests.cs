using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Uninarok.Map.Tests
{
    // TASKS-0005 T1.1, T1.3 (FR-4, PLAN-0005 4.3, D3): the map data lives in a runtime assembly that references no editor
    // and no importer code, so it exists in player builds without the source files.
    public class MapDataAssemblyTests
    {
        const string AssemblyName = "Uninarok.Map";

        [Test]
        public void TheAssetClasses_AreInTheRuntimeAssembly()
        {
            Assert.AreEqual(AssemblyName, typeof(MapData).Assembly.GetName().Name);
            Assert.AreEqual(AssemblyName, typeof(MapRoot).Assembly.GetName().Name);
            Assert.AreEqual(AssemblyName, typeof(MapCellType).Assembly.GetName().Name);
        }

        [Test]
        public void TheMapMarkers_AreInTheRuntimeAssembly_EachInAFileNamedAfterIt()
        {
            // TASKS-0006 T4.1 (FR-9, FR-10, PLAN-0006 D2, D15): saved in scenes that ship, so runtime code, one file each.
            foreach (var type in new[] { typeof(MapLightMarker), typeof(MapSoundMarker), typeof(MapEffectMarker), typeof(MapMissingModelMarker) })
            {
                Assert.AreEqual(AssemblyName, type.Assembly.GetName().Name, type.Name);
                Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "Scripts/Map", type.Name + ".cs")), type.Name + ".cs");
            }
        }

        [Test]
        public void TheLifeData_IsEmptyByDefault_AndSurvivesSerialization()
        {
            // TASKS-0006 T15.5 (FR-29, FR-30): emissores vazios e céu nulo por padrão; os dados novos passam pelo JsonUtility.
            var data = ScriptableObject.CreateInstance<MapData>();
            try
            {
                Assert.AreEqual(0, data.Emitters.Length);
                Assert.IsNull(data.Sky);
                Assert.AreEqual(Color.black, data.Settings.BackgroundColor);

                data.AssignLife(new[] { new MapEmitter { texture = "smoke1.bmp", maxCount = 30, rate = new Vector2(3f, 5f), eternity = true, scale = new Vector2(1f, 2f) } },
                    new MapSkyData { starEffect = true, clouds = new[] { new MapCloudLayer { num = 4, cullDist = 120f, color = Color.white } } });

                var copy = ScriptableObject.CreateInstance<MapData>();
                try
                {
                    JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(data), copy);
                    Assert.AreEqual(1, copy.Emitters.Length);
                    Assert.AreEqual("smoke1.bmp", copy.Emitters[0].texture);
                    Assert.AreEqual(new Vector2(3f, 5f), copy.Emitters[0].rate);
                    Assert.IsTrue(copy.Emitters[0].eternity);
                    Assert.AreEqual(new Vector2(1f, 2f), copy.Emitters[0].scale);
                    Assert.IsNotNull(copy.Sky);
                    Assert.IsTrue(copy.Sky.starEffect);
                    Assert.AreEqual(4, copy.Sky.clouds[0].num);
                    Assert.AreEqual(120f, copy.Sky.clouds[0].cullDist);
                }
                finally { UnityEngine.Object.DestroyImmediate(copy); }
            }
            finally { UnityEngine.Object.DestroyImmediate(data); }
        }

        [Test]
        public void TheRuntimeAssembly_ReferencesNoEditorAndNoImporterAssembly()
        {
            var references = typeof(MapData).Assembly.GetReferencedAssemblies().Select(r => r.Name).ToArray();

            var offenders = references.Where(n => n.StartsWith("UnityEditor", StringComparison.Ordinal)
                                                  || n.StartsWith("Uninarok.RoImport", StringComparison.Ordinal)
                                                  || n == "GRF").ToArray();

            CollectionAssert.IsEmpty(offenders);
        }

        [Test]
        public void TheAssemblyDefinition_IsForAllPlatforms_WithNoReferences()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "Scripts/Map/Uninarok.Map.asmdef"));

            var asmdef = JsonUtility.FromJson<Asmdef>(json);

            Assert.AreEqual(AssemblyName, asmdef.name);
            CollectionAssert.IsEmpty(asmdef.includePlatforms ?? new string[0], "all platforms, so players get the asset");
            CollectionAssert.IsEmpty(asmdef.excludePlatforms ?? new string[0]);
            CollectionAssert.IsEmpty(asmdef.references ?? new string[0]);
        }

        [Serializable]
        sealed class Asmdef
        {
            public string name;
            public string[] references;
            public string[] includePlatforms;
            public string[] excludePlatforms;
        }
    }
}
