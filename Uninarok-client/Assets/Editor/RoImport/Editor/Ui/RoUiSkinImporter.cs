using System;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.UI;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0018 FR-4; PLAN-0018 4.5. Gera o UiSkin a partir das imagens da interface do cliente original: converte cada
    // peça pelo pipeline de texturas e liga o Sprite ao campo. Só roda pelo menu ou por código.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoUiSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/UiSkin.asset";
        public const string SourceFolder = "texture/유저인터페이스/basic_interface/";

        // Peça -> arquivo de origem (.bmp) em SourceFolder.
        static readonly (string File, Action<UiSkin, Sprite> Set)[] Pieces =
        {
            ("skill_upbar_left", (skin, sprite) => skin.TitleLeft = sprite),
            ("skill_upbar_mid", (skin, sprite) => skin.TitleMid = sprite),
            ("skill_upbar_right", (skin, sprite) => skin.TitleRight = sprite),
            ("skill_botbar_left", (skin, sprite) => skin.FooterLeft = sprite),
            ("skill_botbar_mid", (skin, sprite) => skin.FooterMid = sprite),
            ("skill_botbar_right", (skin, sprite) => skin.FooterRight = sprite),
            ("sys_base_off", (skin, sprite) => skin.TitleIconNormal = sprite),
            ("sys_base_on", (skin, sprite) => skin.TitleIconHover = sprite),
            ("sys_close_off", (skin, sprite) => skin.CloseNormal = sprite),
            ("sys_close_on", (skin, sprite) => skin.CloseHover = sprite),
            ("sys_mini_off", (skin, sprite) => skin.MinimizeNormal = sprite),
            ("sys_mini_on", (skin, sprite) => skin.MinimizeHover = sprite),
            ("itemwin_mid", (skin, sprite) => skin.Slot = sprite),
            ("btn_close", (skin, sprite) => skin.ButtonNormal = sprite),
            ("btn_close_a", (skin, sprite) => skin.ButtonHover = sprite),
            ("btn_close_b", (skin, sprite) => skin.ButtonPressed = sprite),
        };

        [MenuItem("Tools/Ragnarok/UI/Import UI Skin", priority = 60)]
        static void ImportUiSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, nunca com a textura magenta.
        public static UiSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
        {
            var sprites = new Sprite[Pieces.Length];
            var report = new RoReport();
            using (var session = new RoImportApi.Session(options, report))
            {
                for (int i = 0; i < Pieces.Length; i++)
                {
                    var path = RoPath.Parse(SourceFolder + Pieces[i].File + ".bmp");
                    RoResult<Texture2D> result = session.Context.Texture(path);
                    if (result.Status != RoStatus.Failed)
                        sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(result.Value));
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<UiSkin>();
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

            Debug.Log($"[UiSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
