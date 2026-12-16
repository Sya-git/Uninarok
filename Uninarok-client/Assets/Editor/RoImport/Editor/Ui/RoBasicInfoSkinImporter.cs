using System;
using System.Collections.Generic;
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
    // SPEC-0025 FR-4, FR-6, FR-7, FR-9; PLAN-0025 4.3. Gera o BasicInfoSkin com a mesma conversão e a mesma regra de peça
    // nula do RoStatusSkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabelas somente leitura, nada a reiniciar
    public static class RoBasicInfoSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/BasicInfoSkin.asset";
        public const string BasicFolder = "texture/유저인터페이스/basic_interface/";
        public const string MenuFolder = "texture/유저인터페이스/menu_icon/";

        // Sufixo de bt_<nome> de cada botão, na ordem do enum GameMenuButton (o índice é o mesmo de BasicInfoSkin.Buttons).
        static readonly string[] ButtonNames =
        {
            "status", "equip", "item", "skill", "party",
            "guild", "quest", "map", "navigation", "option",
            "bank", "rec", "mail", "achievement", "tip",
            "shop", "keyboard", "attendance", "adventureragency", "repute",
            "probability",
        };

        // Peça -> arquivo de origem (relativo a texture/; sem extensão é .bmp) e destino no skin.
        static readonly (string File, Action<BasicInfoSkin, Sprite> Set)[] Pieces = BuildPieces();

        static (string, Action<BasicInfoSkin, Sprite>)[] BuildPieces()
        {
            var pieces = new List<(string, Action<BasicInfoSkin, Sprite>)>
            {
                (BasicFolder + "basewin_bg2", (skin, sprite) => skin.Background = sprite),
                (BasicFolder + "basewin_mini", (skin, sprite) => skin.CompactBackground = sprite),
                (BasicFolder + "gzeblue_left", (skin, sprite) => skin.Bar.Left = sprite),
                (BasicFolder + "gzeblue_mid", (skin, sprite) => skin.Bar.Mid = sprite),
                (BasicFolder + "gzeblue_right", (skin, sprite) => skin.Bar.Right = sprite),
                (BasicFolder + "gzered_left", (skin, sprite) => skin.LowBar.Left = sprite),
                (BasicFolder + "gzered_mid", (skin, sprite) => skin.LowBar.Mid = sprite),
                (BasicFolder + "gzered_right", (skin, sprite) => skin.LowBar.Right = sprite),
                (BasicFolder + "gze_bg_left", (skin, sprite) => skin.BarTrack.Left = sprite),
                (BasicFolder + "gze_bg_mid", (skin, sprite) => skin.BarTrack.Mid = sprite),
                (BasicFolder + "gze_bg_right", (skin, sprite) => skin.BarTrack.Right = sprite),
                (MenuFolder + "bg_menu.tga", (skin, sprite) => skin.MenuBackground = sprite),
                (MenuFolder + "bt_menu_normal", (skin, sprite) => skin.MenuArrow.Normal = sprite),
                (MenuFolder + "bt_menu_over", (skin, sprite) => skin.MenuArrow.Over = sprite),
                (MenuFolder + "bt_menu_press", (skin, sprite) => skin.MenuArrow.Press = sprite),
                (MenuFolder + "bt_menu_close_normal", (skin, sprite) => skin.MenuArrowClose.Normal = sprite),
                (MenuFolder + "bt_menu_close_over", (skin, sprite) => skin.MenuArrowClose.Over = sprite),
                (MenuFolder + "bt_menu_close_press", (skin, sprite) => skin.MenuArrowClose.Press = sprite),
            };

            for (int i = 0; i < ButtonNames.Length; i++)
            {
                int button = i;
                string file = MenuFolder + "bt_" + ButtonNames[i];
                pieces.Add((file, (skin, sprite) => skin.Buttons[button].Normal = sprite));
                pieces.Add((file + "_press", (skin, sprite) => skin.Buttons[button].Press = sprite));

                // Só estes três botões têm aviso (SPEC-0025 FR-9).
                if (ButtonNames[i] is "status" or "item" or "skill")
                {
                    pieces.Add((file + "_new", (skin, sprite) => skin.Buttons[button].Alert = sprite));
                    pieces.Add((file + "_new_press", (skin, sprite) => skin.Buttons[button].AlertPress = sprite));
                }
            }

            return pieces.ToArray();
        }

        // Arquivos de origem (relativos a texture/ da raiz do cliente; só o .tga leva extensão), na ordem da tabela: usado
        // pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Basic info skin")]
        static void ImportBasicInfoSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static BasicInfoSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
        {
            var sprites = new Sprite[Pieces.Length];
            var report = new RoReport();
            using (var session = new RoImportApi.Session(options, report))
            {
                for (int i = 0; i < Pieces.Length; i++)
                {
                    string file = Pieces[i].File;
                    var path = RoPath.Parse(file.EndsWith(".tga", StringComparison.Ordinal) ? file : file + ".bmp");
                    RoResult<Texture2D> result = session.Context.Texture(path);
                    if (result.Status != RoStatus.Failed)
                        sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(result.Value));
                    if (sprites[i] == null)
                        Debug.LogWarning($"[BasicInfoSkin] Peça ausente ou sem conversão: {path.Canonical}; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<BasicInfoSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<BasicInfoSkin>();
                AssetDatabase.CreateAsset(skin, assetPath);
            }

            string before = EditorJsonUtility.ToJson(skin);
            if (skin.Buttons == null || skin.Buttons.Length != ButtonNames.Length)
                Array.Resize(ref skin.Buttons, ButtonNames.Length);

            int filled = 0;
            for (int i = 0; i < Pieces.Length; i++)
            {
                Pieces[i].Set(skin, sprites[i]);
                if (sprites[i] != null) filled++;
            }

            if (EditorJsonUtility.ToJson(skin) != before) EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssetIfDirty(skin);

            Debug.Log($"[BasicInfoSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
