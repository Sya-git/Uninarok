using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEngine;

namespace Uninarok.Front.Tests
{
    /// <summary>
    /// SPEC-0043 FR-6: o release não pode depender de código de dev. Compila os scripts de player sem o
    /// define de dev (<see cref="ScriptCompilationOptions.None"/>, sem DevelopmentBuild), sem gerar build,
    /// e confere que todo script de Login.unity e Entry.prefab existe no resultado. No editor o define de
    /// dev existe, então um "script ausente" no release não aparece em outro lugar.
    /// Lento (dezenas de segundos): fica na categoria Slow e roda só na tarefa de verificação.
    /// </summary>
    [Category("Slow")]
    public class ReleaseScriptsTests
    {
        private const string LoginScenePath = "Assets/Scenes/Login.unity";
        private const string EntryPrefabPath = "Assets/Prefabs/Entry/Entry.prefab";

        // Pasta temporária dentro do projeto (fora de Assets, ignorada pelo Unity e pelo git).
        private static readonly string OutputFolder = "Temp/ReleaseScriptsTests";

        private ScriptCompilationResult _result;
        private bool _compiled;

        [OneTimeSetUp]
        public void CompileOnce()
        {
            CleanOutput();
            Directory.CreateDirectory(OutputFolder);
        }

        [OneTimeTearDown]
        public void RemoveOutput() => CleanOutput();

        private static void CleanOutput()
        {
            if (Directory.Exists(OutputFolder))
                Directory.Delete(OutputFolder, true);
        }

        // Compila sob demanda e reaproveita o resultado entre os dois testes da classe.
        private ScriptCompilationResult Compile()
        {
            if (_compiled) return _result;
            var settings = new ScriptCompilationSettings
            {
                group = BuildTargetGroup.Standalone,
                target = BuildTarget.StandaloneWindows64,
                options = ScriptCompilationOptions.None // sem DevelopmentBuild: sem o define de dev
            };
            _result = PlayerBuildInterface.CompilePlayerScripts(settings, OutputFolder);
            _compiled = true;
            return _result;
        }

        [Test]
        public void PlayerScripts_CompileWithoutDevDefine()
        {
            ScriptCompilationResult result = Compile();

            Assert.IsNotNull(result.assemblies, "a compilação de player não devolveu assemblies (FR-6)");
            Assert.IsNotEmpty(result.assemblies, "nenhum assembly compilado sem o define de dev (FR-6)");
            Assert.IsNotNull(result.typeDB, "a compilação de player não devolveu o typeDB (FR-6)");
        }

        [Test]
        public void LoginAndEntry_ScriptsExistInReleaseCompile()
        {
            ScriptCompilationResult result = Compile();
            Assert.IsNotNull(result.typeDB, "sem typeDB: a compilação sem o define de dev falhou (FR-6)");

            // O TypeDB desta versão do Unity não expõe consulta de tipos; os tipos compilados no release são
            // lidos dos assemblies gerados (nome completo do tipo). A carga é só de metadados para reflexão.
            var compiled = new HashSet<string>(StringComparer.Ordinal);
            foreach (string assemblyName in result.assemblies)
            {
                string dll = Path.Combine(OutputFolder, assemblyName);
                Assert.IsTrue(File.Exists(dll), "assembly compilado ausente: " + dll);
                System.Reflection.Assembly asm = System.Reflection.Assembly.Load(File.ReadAllBytes(dll));
                Type[] types;
                try { types = asm.GetTypes(); }
                catch (System.Reflection.ReflectionTypeLoadException e) { types = e.Types.Where(x => x != null).ToArray(); }
                foreach (Type t in types) compiled.Add(t.FullName);
            }

            var playerAssemblies = new HashSet<string>(
                UnityEditor.Compilation.CompilationPipeline.GetAssemblies(UnityEditor.Compilation.AssembliesType.Player).Select(a => a.name),
                StringComparer.Ordinal);

            var missing = new List<string>();
            int checkedScripts = 0;
            foreach (string path in new[] { LoginScenePath, EntryPrefabPath })
            {
                foreach (string dep in AssetDatabase.GetDependencies(path, true))
                {
                    var script = AssetDatabase.LoadAssetAtPath<MonoScript>(dep);
                    if (script == null) continue;
                    Type type = script.GetClass();
                    if (type == null) { missing.Add(path + " -> " + dep + " (sem classe)"); continue; }
                    // GetDependencies traz também scripts de editor (ex.: importador de .inputactions), que nunca
                    // entram num player. Só contam os que podem ser componentes/dados de runtime e que moram
                    // num assembly de player.
                    if (!typeof(MonoBehaviour).IsAssignableFrom(type) && !typeof(ScriptableObject).IsAssignableFrom(type)) continue;
                    if (typeof(UnityEditor.Editor).IsAssignableFrom(type) || typeof(UnityEditor.EditorWindow).IsAssignableFrom(type)) continue;
                    if (!playerAssemblies.Contains(type.Assembly.GetName().Name)) continue;
                    checkedScripts++;
                    if (!compiled.Contains(type.FullName))
                        missing.Add(path + " -> " + type.FullName + " (" + dep + ")");
                }
            }

            Assert.Greater(checkedScripts, 0, "nenhum MonoScript encontrado nas dependências de Login e Entry");
            Assert.IsEmpty(missing, "scripts de Login/Entry ausentes na compilação sem o define de dev (FR-6):\n" + string.Join("\n", missing));
        }
    }
}
