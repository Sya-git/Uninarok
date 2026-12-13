using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.Front;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Pipeline;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0023 FR-1; PLAN-0023 4.7. Gera o FrontSkin no padrão do RoHotbarSkinImporter: uma peça cuja conversão falha
    // fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoFrontSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/FrontSkin.asset";
        public const string UiFolder = "texture/유저인터페이스/";
        public const string LoginFolder = UiFolder + "login_interface/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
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
            return pieces.ToArray();
        }

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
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
            using (var session = new RoImportApi.Session(options, report))
            {
                for (int i = 0; i < Pieces.Length; i++)
                {
                    var path = RoPath.Parse(Pieces[i].File + ".bmp");
                    RoResult<Texture2D> result = session.Context.Texture(path);
                    if (result.Status != RoStatus.Failed)
                        sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GetAssetPath(result.Value));
                    if (sprites[i] == null)
                        Debug.LogWarning($"[FrontSkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; fica nula.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<FrontSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<FrontSkin>();
                AssetDatabase.CreateAsset(skin, assetPath);
            }

            string before = EditorJsonUtility.ToJson(skin);
            int tiles = FrontSkin.BackgroundRows * FrontSkin.BackgroundColumns;
            if (skin.Background == null || skin.Background.Length != tiles) skin.Background = new Sprite[tiles];
            int filled = 0;
            for (int i = 0; i < Pieces.Length; i++)
            {
                Pieces[i].Set(skin, sprites[i]);
                if (sprites[i] != null) filled++;
            }

            if (EditorJsonUtility.ToJson(skin) != before) EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssetIfDirty(skin);

            Debug.Log($"[FrontSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
