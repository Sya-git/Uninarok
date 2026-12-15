using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace Uninarok.Front.Tests
{
    /// <summary>
    /// SPEC-0043: as cenas de entrada (Login e Bootstrap) compartilham o prefab Entry. Os testes leem as
    /// cenas e o prefab sem executá-los (YAML como texto do arquivo em disco e AssetDatabase).
    /// Nascem ignorados e são habilitados pelas tarefas T2.x/T3.x que criam o que eles verificam.
    /// </summary>
    public class EntryScenesTests
    {
        private const string LoginScenePath = "Assets/Scenes/Login.unity";
        private const string BootstrapScenePath = "Assets/Scenes/Bootstrap.unity";
        private const string EntryPrefabPath = "Assets/Prefabs/Entry/Entry.prefab";
        private const string DevProfilePath = "Assets/Settings/Build Profiles/Windows Dev.asset";

        // Tipos cujos campos de objeto têm de estar preenchidos no prefab (FR-5).
        private static readonly string[] WiredTypeNames = { "FrontController", "UiRoot", "WorldBootstrap", "OwnInput" };

        private static string ReadText(string assetPath) =>
            File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath)));

        private static string GuidOf(string assetPath)
        {
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            Assert.IsNotEmpty(guid, "asset ausente: " + assetPath);
            return guid;
        }

        private static IEnumerable<string> ScriptGuids(string yaml) =>
            Regex.Matches(yaml, @"m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32}), type: 3\}")
                .Cast<Match>().Select(m => m.Groups[1].Value).Distinct();

        // ---- FR-2, FR-6 ----

        [Test, Ignore("pending T2.2")]
        public void LoginScene_HasNoDevReference()
        {
            foreach (string path in new[] { LoginScenePath, EntryPrefabPath })
            {
                string yaml = ReadText(path);
                foreach (string forbidden in new[] { "DevAutoLogin", "Uninarok.Networking.Dev", "Uninarok.World.Dev" })
                    StringAssert.DoesNotContain(forbidden, yaml, path + " não pode referenciar " + forbidden + " (FR-2, FR-6)");

                // Nenhum script da cena/prefab pode pertencer a um assembly de dev (defineConstraints com DEVELOPMENT_BUILD).
                foreach (string guid in ScriptGuids(yaml))
                {
                    string scriptPath = AssetDatabase.GUIDToAssetPath(guid);
                    if (string.IsNullOrEmpty(scriptPath)) continue; // script ausente: coberto por EntryPrefab_HasNoMissingScripts
                    string asmdef = CompilationPipeline.GetAssemblyDefinitionFilePathFromScriptPath(scriptPath);
                    if (string.IsNullOrEmpty(asmdef)) continue;
                    var def = JsonUtility.FromJson<AsmdefConstraints>(File.ReadAllText(asmdef));
                    bool isDev = def.defineConstraints != null && def.defineConstraints.Any(c => c.Contains("DEVELOPMENT_BUILD"));
                    Assert.IsFalse(isDev, path + " usa " + scriptPath + ", de um assembly de dev (" + asmdef + ")");
                }
            }
        }

        // ---- FR-7 ----

        [Test, Ignore("pending T2.2")]
        public void Scenes_HaveNoCredentials()
        {
            foreach (string path in new[] { LoginScenePath, BootstrapScenePath, EntryPrefabPath })
            {
                string yaml = ReadText(path);
                string lower = yaml.ToLowerInvariant();
                StringAssert.DoesNotContain("password", lower, path);
                StringAssert.DoesNotContain("credential", lower, path);
                StringAssert.DoesNotContain("dev-login", lower, path);
                Assert.IsFalse(Regex.IsMatch(yaml, @"^\s*user\w*:", RegexOptions.Multiline | RegexOptions.IgnoreCase),
                    path + " tem campo de nome de usuário serializado (FR-7)");
            }
        }

        // ---- FR-4, FR-5 ----

        [Test, Ignore("pending T2.2")]
        public void Scenes_UseTheSameEntryPrefab()
        {
            string entryGuid = GuidOf(EntryPrefabPath);
            string login = ReadText(LoginScenePath);
            string bootstrap = ReadText(BootstrapScenePath);

            Assert.AreEqual(1, CountEntryInstances(login, entryGuid), "Login: uma instância do Entry");
            Assert.AreEqual(1, CountEntryInstances(bootstrap, entryGuid), "Bootstrap: uma instância do Entry");

            // A Login não tem outro GameObject raiz além do Entry (instância de prefab).
            Assert.AreEqual(0, RootGameObjectNames(login).Count, "Login: nenhum GameObject raiz fora do Entry");

            // A Bootstrap tem só o Dev Auto Login além do Entry.
            CollectionAssert.AreEqual(new[] { "Dev Auto Login" }, RootGameObjectNames(bootstrap),
                "Bootstrap: só o Dev Auto Login além do Entry");
        }

        private static int CountEntryInstances(string yaml, string entryGuid) =>
            Regex.Matches(yaml, @"m_SourcePrefab: \{fileID: 100100000, guid: " + entryGuid + ",").Count;

        /// <summary>Nomes dos GameObjects raiz comuns (não instâncias de prefab) de uma cena em YAML.</summary>
        private static List<string> RootGameObjectNames(string yaml)
        {
            var goNames = new Dictionary<string, string>();
            var roots = new List<string>();
            // Documentos YAML: "--- !u!<classe> &<id>".
            var docs = Regex.Split(yaml, @"(?m)^--- !u!(\d+) &(\d+)[^\n]*\n").ToList();
            // Split devolve: [preâmbulo, classe, id, corpo, classe, id, corpo, ...]
            var transformOwners = new List<string>();
            for (int i = 1; i + 2 < docs.Count;i += 3)
            {
                string cls = docs[i], id = docs[i + 1], body = docs[i + 2];
                if (cls == "1")
                {
                    Match n = Regex.Match(body, @"m_Name: (.*)");
                    goNames[id] = n.Success ? n.Groups[1].Value.Trim() : "";
                }
                else if (cls == "4")
                {
                    // Transform comum (não "stripped"): raiz se m_Father é 0.
                    if (body.Contains("stripped")) continue;
                    if (Regex.IsMatch(body, @"m_Father: \{fileID: 0\}"))
                    {
                        Match g = Regex.Match(body, @"m_GameObject: \{fileID: (\d+)\}");
                        if (g.Success) transformOwners.Add(g.Groups[1].Value);
                    }
                }
            }
            foreach (string go in transformOwners)
                roots.Add(goNames.TryGetValue(go, out string name) ? name : go);
            return roots;
        }

        // ---- FR-4 ----

        [Test, Ignore("pending T2.2")]
        public void Scenes_ReferenceTheSameAssets()
        {
            var login = new HashSet<string>(AssetDatabase.GetDependencies(LoginScenePath, false));
            var bootstrap = new HashSet<string>(AssetDatabase.GetDependencies(BootstrapScenePath, false));

            string devScript = AssetDatabase.FindAssets("DevAutoLogin t:MonoScript")
                .Select(AssetDatabase.GUIDToAssetPath)
                .FirstOrDefault(p => Path.GetFileNameWithoutExtension(p) == "DevAutoLogin");
            Assert.IsNotNull(devScript, "script DevAutoLogin não encontrado");
            bootstrap.Remove(devScript);

            CollectionAssert.AreEquivalent(bootstrap.OrderBy(x => x), login.OrderBy(x => x),
                "Login deve depender dos mesmos assets que a Bootstrap, menos o DevAutoLogin");

            // Nenhuma cópia de UXML/USS/skin sob as pastas das cenas e do prefab.
            foreach (string folder in new[] { "Assets/Scenes", "Assets/Prefabs/Entry" })
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                var copies = AssetDatabase.FindAssets("", new[] { folder })
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => p.EndsWith(".uxml", StringComparison.OrdinalIgnoreCase)
                             || p.EndsWith(".uss", StringComparison.OrdinalIgnoreCase)
                             || Path.GetFileName(p).IndexOf("skin", StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
                CollectionAssert.IsEmpty(copies, "cópias de UI sob " + folder);
            }
        }

        // ---- FR-5 ----

        [Test, Ignore("pending T2.1")]
        public void EntryPrefab_HasNoMissingScripts_AndNoNullWiring()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(EntryPrefabPath);
            try
            {
                int missing = 0;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                Assert.AreEqual(0, missing, "scripts ausentes no Entry");

                var nulls = new List<string>();
                foreach (MonoBehaviour mb in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    string typeName = mb.GetType().Name;
                    if (!WiredTypeNames.Contains(typeName) && !typeName.EndsWith("Binder")) continue;

                    var so = new SerializedObject(mb);
                    SerializedProperty it = so.GetIterator();
                    for (bool enter = true; it.NextVisible(enter); enter = false)
                    {
                        if (it.propertyType != SerializedPropertyType.ObjectReference || it.name == "m_Script") continue;
                        if (it.objectReferenceValue == null)
                            nulls.Add(typeName + "." + it.propertyPath + " em " + mb.gameObject.name);
                    }
                }
                CollectionAssert.IsEmpty(nulls, "campos de objeto nulos no Entry");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ---- FR-3 ----

        [Test, Ignore("pending T3.1")]
        public void BuildSettings_ListOnlyLogin_FirstAndEnabled()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(1, scenes.Length, "a lista global só tem a Login");
            Assert.AreEqual(LoginScenePath, scenes[0].path);
            Assert.IsTrue(scenes[0].enabled, "a Login está habilitada");
        }

        [Test, Ignore("pending T3.2")]
        public void DevProfile_ListsBootstrapFirst()
        {
            // O perfil só existe se a API de criação de BuildProfile for pública (plano §4.4, D8).
            if (AssetDatabase.LoadMainAssetAtPath(DevProfilePath) == null)
                Assert.Ignore("perfil Windows Dev ainda não existe");

            string yaml = ReadText(DevProfilePath);
            int bootstrap = yaml.IndexOf(GuidOf(BootstrapScenePath), StringComparison.Ordinal);
            int login = yaml.IndexOf(GuidOf(LoginScenePath), StringComparison.Ordinal);
            Assert.GreaterOrEqual(bootstrap, 0, "o perfil lista a Bootstrap");
            Assert.GreaterOrEqual(login, 0, "o perfil lista a Login");
            Assert.Less(bootstrap, login, "a Bootstrap vem primeiro");
        }

        [Serializable]
        private class AsmdefConstraints
        {
            public string[] defineConstraints;
        }
    }
}
