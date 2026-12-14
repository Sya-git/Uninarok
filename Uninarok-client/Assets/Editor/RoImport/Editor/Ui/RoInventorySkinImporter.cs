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
    // SPEC-0026 FR-1, FR-9, FR-12, FR-17; PLAN-0026 4.9. Gera o InventorySkin com a mesma conversão e a mesma regra de peça
    // nula do RoHotbarSkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoInventorySkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/InventorySkin.asset";
        public const string UiFolder = "texture/유저인터페이스/";
        public const string BasicFolder = UiFolder + "basic_interface/";
        public const string InventoryFolder = UiFolder + "inventory/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
        static readonly (string File, Action<InventorySkin, Sprite> Set)[] Pieces =
        {
            // tab_pri_* é a coluna Item, Equip, Etc e Fav; tab_itm_ex_* é a do armazém, com sete abas.
            (BasicFolder + "tab_pri_01", (skin, sprite) => skin.TabItem = sprite),
            (BasicFolder + "tab_pri_02", (skin, sprite) => skin.TabEquip = sprite),
            (BasicFolder + "tab_pri_03", (skin, sprite) => skin.TabEtc = sprite),
            (BasicFolder + "tab_pri_04", (skin, sprite) => skin.TabFav = sprite),
            (BasicFolder + "itemwin_mid", (skin, sprite) => skin.Slot = sprite),
            (BasicFolder + "new_item", (skin, sprite) => skin.NewItem = sprite),
            (InventoryFolder + "item_drop_lock_on", (skin, sprite) => skin.DropLockOn = sprite),
            (InventoryFolder + "item_drop_lock_off", (skin, sprite) => skin.DropLockOff = sprite),
            (InventoryFolder + "icon_weight", (skin, sprite) => skin.WeightIcon = sprite),
            (InventoryFolder + "icon_num", (skin, sprite) => skin.CountIcon = sprite),
            (BasicFolder + "btn_comparison_resize", (skin, sprite) => skin.ResizeHandle = sprite),
            // Os encaixes ficam na raiz da pasta da interface.
            (UiFolder + "empty_card_slot", (skin, sprite) => skin.EmptyCardSlot = sprite),
            (UiFolder + "disable_card_slot", (skin, sprite) => skin.DisabledCardSlot = sprite),
        };

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Inventory skin")]
        static void ImportInventorySkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static InventorySkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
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
                        Debug.LogWarning($"[InventorySkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<InventorySkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<InventorySkin>();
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

            Debug.Log($"[InventorySkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
