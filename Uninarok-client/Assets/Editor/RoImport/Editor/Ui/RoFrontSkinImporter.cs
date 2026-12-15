using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Uninarok.Front;
using System.Text;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Pipeline;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0023 FR-1, FR-9, FR-13, FR-17; PLAN-0023 4.7. Gera o FrontSkin no padrão do RoHotbarSkinImporter: uma peça cuja conversão falha
    // fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoFrontSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/FrontSkin.asset";
        public const string UiFolder = "texture/유저인터페이스/";
        public const string LoginFolder = UiFolder + "login_interface/";
        public const string PinFolder = UiFolder + "basic_interface/";
        public const string SelectFolder = UiFolder + "select_character_ver3/";
        public const string DeleteFolder = UiFolder + "select_character/";
        public const string CreationFolder = UiFolder + "make_character_ver2/";
        public const string LoadingGroup = "front-loading";

        // loading??.jpg direto na pasta da interface (o caminho relativo a UiFolder).
        static readonly Regex LoadingFile = new Regex(@"^loading\d\d\.jpg$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        // Peça -> arquivo de origem (relativo a texture/; .bmp quando sem extensão) e destino no skin.
        static readonly (string File, Action<FrontSkin, Sprite> Set)[] Pieces = BuildPieces();

        static (string, Action<FrontSkin, Sprite>)[] BuildPieces()
        {
            var pieces = new List<(string, Action<FrontSkin, Sprite>)>();

            // Fundo em mosaico, na raiz da pasta da interface.
            for (int row = 0; row < FrontSkin.BackgroundRows; row++)
            {
                for (int column = 0; column < FrontSkin.BackgroundColumns; column++)
                {
                    int tile = row * FrontSkin.BackgroundColumns + column;
                    pieces.Add(($"{UiFolder}t_배경{row + 1}-{column + 1}", (skin, sprite) => skin.Background[tile] = sprite));
                }
            }

            pieces.Add((LoginFolder + "win_login", (skin, sprite) => skin.LoginWindow = sprite));
            pieces.Add((LoginFolder + "chk_saveoff", (skin, sprite) => skin.SaveIdOff = sprite));
            pieces.Add((LoginFolder + "chk_saveon", (skin, sprite) => skin.SaveIdOn = sprite));
            pieces.Add((LoginFolder + "btn_connect", (skin, sprite) => skin.ConnectNormal = sprite));
            pieces.Add((LoginFolder + "btn_connect_a", (skin, sprite) => skin.ConnectHover = sprite));
            pieces.Add((LoginFolder + "btn_connect_b", (skin, sprite) => skin.ConnectPressed = sprite));
            pieces.Add((LoginFolder + "btn_exit", (skin, sprite) => skin.ExitNormal = sprite));
            pieces.Add((LoginFolder + "btn_exit_a", (skin, sprite) => skin.ExitHover = sprite));
            pieces.Add((LoginFolder + "btn_exit_b", (skin, sprite) => skin.ExitPressed = sprite));
            pieces.Add((LoginFolder + "win_service", (skin, sprite) => skin.ServerWindow = sprite));
            pieces.Add((LoginFolder + "btn_ok", (skin, sprite) => skin.ServerOk = sprite));
            pieces.Add((LoginFolder + "btn_cancel", (skin, sprite) => skin.ServerCancel = sprite));
            AddPinPieces(pieces);
            AddSelectionPieces(pieces);
            AddCreationPieces(pieces);
            return pieces.ToArray();
        }

        static void AddPinPieces(List<(string, Action<FrontSkin, Sprite>)> pieces)
        {
            void Add(string file, Action<FrontSkin, Sprite> set) => pieces.Add((PinFolder + file, set));

            Add("2ndpassword_bg", (skin, sprite) => skin.PinWindow = sprite);
            for (int i = 0; i < FrontSkin.PinKeys; i++)
            {
                int digit = i;
                Add($"btn_num{i}", (skin, sprite) => skin.PinDigits[digit] = sprite);
                Add($"btn_num{i}_a", (skin, sprite) => skin.PinDigitsHover[digit] = sprite);
                Add($"btn_num{i}_b", (skin, sprite) => skin.PinDigitsPressed[digit] = sprite);
            }

            Add("btn_numr", (skin, sprite) => skin.PinReset = sprite);
            Add("btn_numr_a", (skin, sprite) => skin.PinResetHover = sprite);
            Add("btn_numr_b", (skin, sprite) => skin.PinResetPressed = sprite);
        }

        static void AddSelectionPieces(List<(string, Action<FrontSkin, Sprite>)> pieces)
        {
            void Add(string file, Action<FrontSkin, Sprite> set) => pieces.Add((SelectFolder + file, set));

            Add("bg_back1.tga", (skin, sprite) => skin.SelectionDim = sprite);
            Add("img_slot_normal", (skin, sprite) => skin.SlotNormal = sprite);
            Add("img_slot_over", (skin, sprite) => skin.SlotHover = sprite);
            Add("img_slot_press", (skin, sprite) => skin.SlotPressed = sprite);
            Add("img_slot_select", (skin, sprite) => skin.SlotSelected = sprite);
            Add("img_slot2_normal", (skin, sprite) => skin.EmptySlotNormal = sprite);
            Add("img_slot2_over", (skin, sprite) => skin.EmptySlotHover = sprite);
            Add("img_slot2_press", (skin, sprite) => skin.EmptySlotPressed = sprite);
            Add("img_slot2_select", (skin, sprite) => skin.EmptySlotSelected = sprite);
            Add("img_slot_lock", (skin, sprite) => skin.LockedSlot = sprite);
            Add("img_info", (skin, sprite) => skin.InfoPanel = sprite);
            Add("bt_left_on", (skin, sprite) => skin.PageLeftNormal = sprite);
            Add("bt_left_over", (skin, sprite) => skin.PageLeftHover = sprite);
            Add("bt_left_press", (skin, sprite) => skin.PageLeftPressed = sprite);
            Add("bt_left_off", (skin, sprite) => skin.PageLeftDisabled = sprite);
            Add("bt_right_on", (skin, sprite) => skin.PageRightNormal = sprite);
            Add("bt_right_over", (skin, sprite) => skin.PageRightHover = sprite);
            Add("bt_right_press", (skin, sprite) => skin.PageRightPressed = sprite);
            Add("bt_right_off", (skin, sprite) => skin.PageRightDisabled = sprite);
            Add("bt_gamestart_on", (skin, sprite) => skin.StartNormal = sprite);
            Add("bt_gamestart_over", (skin, sprite) => skin.StartHover = sprite);
            Add("bt_gamestart_press", (skin, sprite) => skin.StartPressed = sprite);
            Add("bt_gamestart_off", (skin, sprite) => skin.StartDisabled = sprite);
            Add("bt_info_normal", (skin, sprite) => skin.PanelButtonNormal = sprite);
            Add("bt_info_over", (skin, sprite) => skin.PanelButtonHover = sprite);
            Add("bt_info_press", (skin, sprite) => skin.PanelButtonPressed = sprite);
            Add("bt_close2_normal", (skin, sprite) => skin.SelectionCloseNormal = sprite);
            Add("bt_close2_over", (skin, sprite) => skin.SelectionCloseHover = sprite);
            Add("bt_close2_press", (skin, sprite) => skin.SelectionClosePressed = sprite);

            // Os botões de exclusão só existem na pasta antiga da seleção.
            void AddDelete(string file, Action<FrontSkin, Sprite> set) => pieces.Add((DeleteFolder + file, set));

            AddDelete("btn_delete_reserve_out", (skin, sprite) => skin.DeleteReserveNormal = sprite);
            AddDelete("btn_delete_reserve_over", (skin, sprite) => skin.DeleteReserveHover = sprite);
            AddDelete("btn_delete_reserve_press", (skin, sprite) => skin.DeleteReservePressed = sprite);
            AddDelete("btn_delete_cancel_out", (skin, sprite) => skin.DeleteCancelNormal = sprite);
            AddDelete("btn_delete_cancel_over", (skin, sprite) => skin.DeleteCancelHover = sprite);
            AddDelete("btn_delete_cancel_press", (skin, sprite) => skin.DeleteCancelPressed = sprite);
            AddDelete("btn_delete_out", (skin, sprite) => skin.DeleteNormal = sprite);
            AddDelete("btn_delete_over", (skin, sprite) => skin.DeleteHover = sprite);
            AddDelete("btn_delete_press", (skin, sprite) => skin.DeletePressed = sprite);
            AddDelete("btn_delete_disable", (skin, sprite) => skin.DeleteDisabled = sprite);
        }

        static void AddCreationPieces(List<(string, Action<FrontSkin, Sprite>)> pieces)
        {
            void Add(string file, Action<FrontSkin, Sprite> set) => pieces.Add((CreationFolder + file, set));

            Add("bg_back2.tga", (skin, sprite) => skin.CreationBackdrop = sprite);
            Add("bg_makebg", (skin, sprite) => skin.CreationWindow = sprite);
            Add("bt_close_normal", (skin, sprite) => skin.CreationCloseNormal = sprite);
            Add("bt_close_over", (skin, sprite) => skin.CreationCloseHover = sprite);
            Add("bt_close_press", (skin, sprite) => skin.CreationClosePressed = sprite);
            Add("bt_make_normal", (skin, sprite) => skin.MakeNormal = sprite);
            Add("bt_make_over", (skin, sprite) => skin.MakeHover = sprite);
            Add("bt_make_press", (skin, sprite) => skin.MakePressed = sprite);
            Add("img_human_off", (skin, sprite) => skin.HumanOff = sprite);
            Add("img_human_on", (skin, sprite) => skin.HumanOn = sprite);
            Add("img_doram_off", (skin, sprite) => skin.DoramOff = sprite);
            Add("img_doram_on", (skin, sprite) => skin.DoramOn = sprite);
            Add("bt_male_off", (skin, sprite) => skin.MaleOff = sprite);
            Add("bt_male_on", (skin, sprite) => skin.MaleOn = sprite);
            Add("bt_male_over", (skin, sprite) => skin.MaleHover = sprite);
            Add("bt_male_press", (skin, sprite) => skin.MalePressed = sprite);
            Add("bt_female_off", (skin, sprite) => skin.FemaleOff = sprite);
            Add("bt_female_on", (skin, sprite) => skin.FemaleOn = sprite);
            Add("bt_female_over", (skin, sprite) => skin.FemaleHover = sprite);
            Add("bt_female_press", (skin, sprite) => skin.FemalePressed = sprite);
            Add("bt_leftturn_normal", (skin, sprite) => skin.RotateLeftNormal = sprite);
            Add("bt_leftturn_over", (skin, sprite) => skin.RotateLeftHover = sprite);
            Add("bt_leftturn_press", (skin, sprite) => skin.RotateLeftPressed = sprite);
            Add("bt_rightturn_normal", (skin, sprite) => skin.RotateRightNormal = sprite);
            Add("bt_rightturn_over", (skin, sprite) => skin.RotateRightHover = sprite);
            Add("bt_rightturn_press", (skin, sprite) => skin.RotateRightPressed = sprite);
            Add("bt_hairstyle_normal", (skin, sprite) => skin.HairStyleCellNormal = sprite);
            Add("bt_hairstyle_over", (skin, sprite) => skin.HairStyleCellHover = sprite);
            Add("bt_hairstyle_press", (skin, sprite) => skin.HairStyleCellPressed = sprite);
            Add("bt_hairstyle_select", (skin, sprite) => skin.HairStyleCellSelected = sprite);

            for (int i = 0; i < FrontSkin.HumanHairStyles; i++)
            {
                int index = i;
                Add($"img_hairstyle{i + 1:00}", (skin, sprite) => skin.MaleHairStyles[index] = sprite);
                Add($"img_hairstyle_girl{i + 1:00}", (skin, sprite) => skin.FemaleHairStyles[index] = sprite);
            }

            for (int i = 0; i < FrontSkin.DoramHairStyles; i++)
            {
                int index = i;
                Add($"img_hairstyle_doramboy{i + 1:00}", (skin, sprite) => skin.DoramMaleHairStyles[index] = sprite);
                Add($"img_hairstyle_doramgirl{i + 1:00}", (skin, sprite) => skin.DoramFemaleHairStyles[index] = sprite);
            }

            for (int i = 0; i < FrontSkin.HairColors; i++)
            {
                int index = i;
                Add($"color{i + 1:00}_off", (skin, sprite) => skin.HairColorOff[index] = sprite);
                Add($"color{i + 1:00}_on", (skin, sprite) => skin.HairColorOn[index] = sprite);
                Add($"color{i + 1:00}_over", (skin, sprite) => skin.HairColorHover[index] = sprite);
                Add($"color{i + 1:00}_press", (skin, sprite) => skin.HairColorPressed[index] = sprite);
            }
        }

        // Arquivos de origem (relativos a texture/ da raiz do cliente, sem extensão quando .bmp), na ordem da tabela:
        // usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Uninarok/RO Import/Front skin")]
        static void ImportFrontSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static FrontSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
        {
            var sprites = new Sprite[Pieces.Length];
            var report = new RoReport();
            var loading = new List<string>();   // caminhos no projeto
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
                        Debug.LogWarning($"[FrontSkin] Peça ausente ou sem conversão: {path.Canonical}; fica nula.");
                }

                ConvertLoadingImages(session.Context, loading);
            }

            var skin = AssetDatabase.LoadAssetAtPath<FrontSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<FrontSkin>();
                AssetDatabase.CreateAsset(skin, assetPath);
            }

            // Outra pasta de saída (testes) só entra no Addressables quando as configurações são informadas.
            if (loading.Count > 0 && (options?.Roots == null || options.CatalogAddressables != null))
                EnsureLoadingEntries(options?.CatalogAddressables ?? AddressableAssetSettingsDefaultObject.GetSettings(true), loading);

            string before = EditorJsonUtility.ToJson(skin);
            Resize(ref skin.Background, FrontSkin.BackgroundRows * FrontSkin.BackgroundColumns);
            Resize(ref skin.PinDigits, FrontSkin.PinKeys);
            Resize(ref skin.PinDigitsHover, FrontSkin.PinKeys);
            Resize(ref skin.PinDigitsPressed, FrontSkin.PinKeys);
            Resize(ref skin.MaleHairStyles, FrontSkin.HumanHairStyles);
            Resize(ref skin.FemaleHairStyles, FrontSkin.HumanHairStyles);
            Resize(ref skin.DoramMaleHairStyles, FrontSkin.DoramHairStyles);
            Resize(ref skin.DoramFemaleHairStyles, FrontSkin.DoramHairStyles);
            Resize(ref skin.HairColorOff, FrontSkin.HairColors);
            Resize(ref skin.HairColorOn, FrontSkin.HairColors);
            Resize(ref skin.HairColorHover, FrontSkin.HairColors);
            Resize(ref skin.HairColorPressed, FrontSkin.HairColors);
            int filled = 0;
            var list = new StringBuilder();
            for (int i = 0; i < Pieces.Length; i++)
            {
                Pieces[i].Set(skin, sprites[i]);
                if (sprites[i] != null) filled++;
                list.Append('\n').Append(Pieces[i].File.Substring(UiFolder.Length));
                if (sprites[i] == null) list.Append(" (nula)");
                else list.Append(' ').Append((int)sprites[i].rect.width).Append('x').Append((int)sprites[i].rect.height);
            }

            skin.LoadingImages = new AssetReferenceT<Texture2D>[loading.Count];
            list.Append("\nloading: ").Append(loading.Count).Append(" referências");
            for (int i = 0; i < loading.Count; i++)
            {
                string guid = AssetDatabase.AssetPathToGUID(loading[i]);
                skin.LoadingImages[i] = new AssetReferenceT<Texture2D>(guid);
                list.Append('\n').Append(loading[i]).Append(' ').Append(guid);
            }

            if (EditorJsonUtility.ToJson(skin) != before) EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssetIfDirty(skin);

            Debug.Log($"[FrontSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.{list}");
            return skin;
        }

        // Imagem que falha fica fora da lista (com aviso), para o sorteio nunca cair em referência vazia.
        static void ConvertLoadingImages(RoImportContext context, List<string> converted)
        {
            foreach (var path in context.Source.Enumerate(UiFolder.TrimEnd('/')))
            {
                if (!LoadingFile.IsMatch(path.Canonical.Substring(UiFolder.Length))) continue;
                RoResult<Texture2D> result = context.Texture(path);
                if (result.Status == RoStatus.Failed)
                    Debug.LogWarning($"[FrontSkin] Imagem de loading sem conversão: {path.Canonical}; fica fora da lista.");
                else
                    converted.Add(AssetDatabase.GetAssetPath(result.Value));
            }

            if (converted.Count == 0)
                Debug.LogWarning($"[FrontSkin] Nenhuma imagem loading??.jpg em {UiFolder}.");
        }

        // Um bundle por imagem, para liberar a imagem descarregar a textura. Endereço = caminho no projeto. Só muda o que falta.
        static void EnsureLoadingEntries(AddressableAssetSettings settings, List<string> paths)
        {
            bool changed = false;
            var group = settings.FindGroup(LoadingGroup);
            if (group == null)
            {
                group = settings.CreateGroup(LoadingGroup, false, false, false, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
                var schema = group.GetSchema<BundledAssetGroupSchema>();
                schema.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
                schema.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
                schema.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
                changed = true;
            }

            foreach (string path in paths)
            {
                string guid = AssetDatabase.AssetPathToGUID(path);
                var entry = settings.FindAssetEntry(guid);
                if (entry == null || entry.parentGroup != group)
                {
                    entry = settings.CreateOrMoveEntry(guid, group, false, false);
                    changed = true;
                }
                if (entry.address != path)
                {
                    entry.SetAddress(path, false);
                    changed = true;
                }
            }

            if (!changed) return;
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            AssetDatabase.SaveAssets();
        }

        static void Resize(ref Sprite[] sprites, int length)
        {
            if (sprites == null || sprites.Length != length) sprites = new Sprite[length];
        }
    }
}
