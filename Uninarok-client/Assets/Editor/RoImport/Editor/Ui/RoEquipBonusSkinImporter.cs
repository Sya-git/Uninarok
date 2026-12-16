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
    // SPEC-0027 FR-13, FR-14; PLAN-0027 4.8 e D17. Gera o EquipBonusSkin com a mesma conversão e a mesma regra de peça nula
    // do RoInventorySkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoEquipBonusSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/EquipBonusSkin.asset";
        public const string BonusFolder = "texture/유저인터페이스/equipmentpropertieswnd/";
        public const string BasicFolder = "texture/유저인터페이스/basic_interface/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
        static readonly (string File, Action<EquipBonusSkin, Sprite> Set)[] Pieces = BuildPieces();

        static (string, Action<EquipBonusSkin, Sprite>)[] BuildPieces()
        {
            var pieces = new List<(string, Action<EquipBonusSkin, Sprite>)>
            {
                (BonusFolder + "bg", (skin, sprite) => skin.Background = sprite),
                (BasicFolder + "btn_comparison_resize", (skin, sprite) => skin.ResizeHandle = sprite),
            };

            // A aba 0 (Tud) é "total"; as abas 1 a 7 seguem a ordem numérica de category1..7.
            for (int i = 0; i < EquipBonusView.TabCount; i++)
            {
                int tab = i;
                string name = BonusFolder + (tab == 0 ? "tab_total" : "tab_category" + tab);
                pieces.Add((name + "_on", (skin, sprite) => skin.TabOn[tab] = sprite));
                pieces.Add((name + "_off", (skin, sprite) => skin.TabOff[tab] = sprite));
            }

            return pieces.ToArray();
        }

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Equipment bonus skin")]
        static void ImportEquipBonusSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static EquipBonusSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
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
                        Debug.LogWarning($"[EquipBonusSkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<EquipBonusSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<EquipBonusSkin>();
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

            Debug.Log($"[EquipBonusSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
