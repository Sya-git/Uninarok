using System;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.World.UI;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0027 FR-1, FR-8, FR-20; PLAN-0027 4.8. Gera o StatusSkin com a mesma conversão e a mesma regra de peça nula do
    // RoInventorySkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoStatusSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/StatusSkin.asset";
        public const string StatusFolder = "texture/유저인터페이스/statuswnd/";
        public const string BasicFolder = "texture/유저인터페이스/basic_interface/";
        public const string ShortcutFolder = "texture/유저인터페이스/shortcut/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
        static readonly (string File, Action<StatusSkin, Sprite> Set)[] Pieces =
        {
            (StatusFolder + "w_statwin_bg", (skin, sprite) => skin.Background = sprite),
            (BasicFolder + "statwin0_bg", (skin, sprite) => skin.Background0 = sprite),
            (StatusFolder + "w_ex_statwin_bg", (skin, sprite) => skin.ExpandedBackground = sprite),
            (ShortcutFolder + "btn_plus_normal", (skin, sprite) => skin.PlusNormal = sprite),
            (ShortcutFolder + "btn_plus_over", (skin, sprite) => skin.PlusOver = sprite),
            (ShortcutFolder + "btn_plus_press", (skin, sprite) => skin.PlusPress = sprite),
            (ShortcutFolder + "btn_plus_disable", (skin, sprite) => skin.PlusDisable = sprite),
        };

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Status skin")]
        static void ImportStatusSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static StatusSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
        {
            var sprites = new Sprite[Pieces.Length];
            var report = new RoReport();
            using (var session = new RoImportApi.Session(options, report))
            {
                for (int i = 0; i < Pieces.Length; i++)
                {
                    var path = RoPath.Parse(Pieces[i].File + ".bmp");
                    RoResult<Texture2D> result = session.Context.Texture(path);
                    if (result.Status != RoStatus.Failed)
                        sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(result.Value));
                    if (sprites[i] == null)
                        Debug.LogWarning($"[StatusSkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<StatusSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<StatusSkin>();
                AssetDatabase.CreateAsset(skin, assetPath);
            }

            string before = EditorJsonUtility.ToJson(skin);
            int filled = 0;
            for (int i = 0; i < Pieces.Length; i++)
            {
                Pieces[i].Set(skin, sprites[i]);
                if (sprites[i] != null) filled++;
            }

            if (EditorJsonUtility.ToJson(skin) != before) EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssetIfDirty(skin);

            Debug.Log($"[StatusSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
