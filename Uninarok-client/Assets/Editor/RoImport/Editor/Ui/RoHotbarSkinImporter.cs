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
    // SPEC-0020 FR-3, FR-8, FR-9; PLAN-0020 4.6 e D8. Gera o HotbarSkin com a mesma conversão e a mesma regra de peça
    // nula do RoUiSkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoHotbarSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/HotbarSkin.asset";
        public const string UiFolder = "texture/유저인터페이스/";
        public const string ShortcutFolder = UiFolder + "shortcut/";
        public const string BasicFolder = UiFolder + "basic_interface/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
        static readonly (string File, Action<HotbarSkin, Sprite> Set)[] Pieces =
        {
            (ShortcutFolder + "shortcut_frame_item_2", (skin, sprite) => skin.BarFrame = sprite),
            (ShortcutFolder + "shortcut_frame_item", (skin, sprite) => skin.LastBarFrame = sprite),
            (BasicFolder + "quickslot", (skin, sprite) => skin.ExtraFrame = sprite),
            // O botão de versão fica na raiz da pasta da interface, não em shortcut.
            (UiFolder + "shortcut_1_bts", (skin, sprite) => skin.TabOne = sprite),
            (UiFolder + "shortcut_2_bts", (skin, sprite) => skin.TabTwo = sprite),
            (ShortcutFolder + "btn_minus_normal", (skin, sprite) => skin.FewerNormal = sprite),
            (ShortcutFolder + "btn_minus_over", (skin, sprite) => skin.FewerOver = sprite),
            (ShortcutFolder + "btn_minus_press", (skin, sprite) => skin.FewerPressed = sprite),
            (ShortcutFolder + "btn_plus_normal", (skin, sprite) => skin.MoreNormal = sprite),
            (ShortcutFolder + "btn_plus_over", (skin, sprite) => skin.MoreOver = sprite),
            (ShortcutFolder + "btn_plus_press", (skin, sprite) => skin.MorePressed = sprite),
            (ShortcutFolder + "btn_plus_disable", (skin, sprite) => skin.MoreDisabled = sprite),
        };

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Hotbar skin")]
        static void ImportHotbarSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static HotbarSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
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
                        Debug.LogWarning($"[HotbarSkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<HotbarSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<HotbarSkin>();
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

            Debug.Log($"[HotbarSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
