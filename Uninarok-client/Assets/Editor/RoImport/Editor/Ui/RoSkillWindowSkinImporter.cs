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
    // SPEC-0019 FR-1, FR-4, FR-9; PLAN-0019 4.7 e D4. Gera o SkillWindowSkin com a mesma conversão e a mesma regra de peça
    // nula do RoUiSkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoSkillWindowSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/SkillWindowSkin.asset";
        public const string UiFolder = "texture/유저인터페이스/";
        public const string BasicFolder = UiFolder + "basic_interface/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
        static readonly (string File, Action<SkillWindowSkin, Sprite> Set)[] Pieces = BuildPieces();

        static (string, Action<SkillWindowSkin, Sprite>)[] BuildPieces()
        {
            var list = new System.Collections.Generic.List<(string, Action<SkillWindowSkin, Sprite>)>
            {
                (BasicFolder + "no_skill", (skin, sprite) => skin.EmptyCell = sprite),
                (BasicFolder + "arw_left", (skin, sprite) => skin.ArrowLeft = sprite),
                (BasicFolder + "arw_right", (skin, sprite) => skin.ArrowRight = sprite),
                (BasicFolder + "arw_right_on", (skin, sprite) => skin.ArrowRightOn = sprite),
                (BasicFolder + "skill_up_a", (skin, sprite) => skin.LevelUp = sprite),
                (BasicFolder + "skill_up_b", (skin, sprite) => skin.LevelUpOver = sprite),
                (BasicFolder + "skill_up_c", (skin, sprite) => skin.LevelUpPressed = sprite),
                // As barras de rolagem ficam na raiz da pasta da interface, não em basic_interface.
                (UiFolder + "scroll0up", (skin, sprite) => skin.ScrollUp = sprite),
                (UiFolder + "scroll0mid", (skin, sprite) => skin.ScrollTrack = sprite),
                (UiFolder + "scroll0down", (skin, sprite) => skin.ScrollDown = sprite),
                (UiFolder + "scroll0bar_up", (skin, sprite) => skin.ThumbTop = sprite),
                (UiFolder + "scroll0bar_mid", (skin, sprite) => skin.ThumbMid = sprite),
                (UiFolder + "scroll0bar_down", (skin, sprite) => skin.ThumbBottom = sprite),
                (UiFolder + "skilldelayinfo/btn_sd_normal", (skin, sprite) => skin.CastInfo = sprite),
                (UiFolder + "skilldelayinfo/btn_sd_over", (skin, sprite) => skin.CastInfoOver = sprite),
                (UiFolder + "skilldelayinfo/btn_sd_pressed", (skin, sprite) => skin.CastInfoPressed = sprite),
            };
            AddButton(list, "btn_out_", skin => skin.ButtonNormal);
            AddButton(list, "btn_over_", skin => skin.ButtonOver);
            AddButton(list, "btn_press_", skin => skin.ButtonPressed);
            AddButton(list, "btn_disable_", skin => skin.ButtonDisabled);
            return list.ToArray();
        }

        static void AddButton(System.Collections.Generic.List<(string, Action<SkillWindowSkin, Sprite>)> list, string prefix, Func<SkillWindowSkin, Sprite[]> parts)
        {
            string[] names = { "left", "mid", "right" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                list.Add((BasicFolder + prefix + names[i], (skin, sprite) => parts(skin)[index] = sprite));
            }
        }

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Skill window skin")]
        static void ImportSkillWindowSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static SkillWindowSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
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
                        Debug.LogWarning($"[SkillWindowSkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<SkillWindowSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<SkillWindowSkin>();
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

            Debug.Log($"[SkillWindowSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
