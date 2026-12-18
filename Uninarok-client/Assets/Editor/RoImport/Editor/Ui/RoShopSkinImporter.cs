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
    // SPEC-0029 FR-2; PLAN-0029 4.9. Gera o ShopSkin no molde do RoNpcSkinImporter: lê pelo GRF, e uma peça cuja conversão
    // falha fica nula (um aviso por peça), nunca com a textura magenta. Os nomes vêm da listagem dos dados e o responsável
    // confere o visual (T3.3).
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoShopSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/ShopSkin.asset";
        public const string UiFolder = "texture/유저인터페이스/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin. Sufixo _a: hover; _b: pressionado.
        static readonly (string File, Action<ShopSkin, Sprite> Set)[] Pieces =
        {
            (UiFolder + "btn_buy", (skin, sprite) => skin.BuyNormal = sprite),
            (UiFolder + "btn_buy_a", (skin, sprite) => skin.BuyOver = sprite),
            (UiFolder + "btn_buy_b", (skin, sprite) => skin.BuyPressed = sprite),
            (UiFolder + "btn_sell", (skin, sprite) => skin.SellNormal = sprite),
            (UiFolder + "btn_sell_a", (skin, sprite) => skin.SellOver = sprite),
            (UiFolder + "btn_sell_b", (skin, sprite) => skin.SellPressed = sprite),
            (UiFolder + "btn_ok", (skin, sprite) => skin.OkNormal = sprite),
            (UiFolder + "btn_ok_a", (skin, sprite) => skin.OkOver = sprite),
            (UiFolder + "btn_ok_b", (skin, sprite) => skin.OkPressed = sprite),
            (UiFolder + "btn_cancel", (skin, sprite) => skin.CancelNormal = sprite),
            (UiFolder + "btn_cancel_a", (skin, sprite) => skin.CancelOver = sprite),
            (UiFolder + "btn_cancel_b", (skin, sprite) => skin.CancelPressed = sprite),
            (UiFolder + "basic_interface/btn_comparison_resize", (skin, sprite) => skin.ResizeHandle = sprite),
        };

        // Arquivos de origem (sem extensão, relativos à raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Shop skin")]
        static void ImportShopSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static ShopSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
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
                        Debug.LogWarning($"[ShopSkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<ShopSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<ShopSkin>();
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

            Debug.Log($"[ShopSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
