using System;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.World.UI.Social;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0031 FR-1; PLAN-0031 4.8. Gera o PartySkin com a mesma conversão e a mesma regra de peça nula do
    // RoChatSkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoPartySkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/PartySkin.asset";
        public const string BasicFolder = "texture/유저인터페이스/basic_interface/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
        static readonly (string File, Action<PartySkin, Sprite> Set)[] Pieces =
        {
            (BasicFolder + "grp_leader", (skin, sprite) => skin.LeaderMark = sprite),
            (BasicFolder + "grp_online", (skin, sprite) => skin.OnlineMark = sprite),
            (BasicFolder + "grp_offline", (skin, sprite) => skin.OfflineMark = sprite),
            (BasicFolder + "lock_dragwnd", (skin, sprite) => skin.LockClosed = sprite),
            (BasicFolder + "unlock_dragwnd", (skin, sprite) => skin.LockOpen = sprite),
            // party1 a party3 são os três estados do botão "grupo"; o de amigos tem as versões off e on.
            (BasicFolder + "party1", (skin, sprite) => skin.PartyTabOff = sprite),
            (BasicFolder + "party3", (skin, sprite) => skin.PartyTabOn = sprite),
            (BasicFolder + "btn_friend_off", (skin, sprite) => skin.FriendTabOff = sprite),
            (BasicFolder + "btn_friend_on", (skin, sprite) => skin.FriendTabOn = sprite),
            // Botões de ícone da janela original: 08 (grupo), 010 (pessoa com +), 01 (opções) e 09 (aceno de saída).
            (BasicFolder + "mesbtn_08", (skin, sprite) => skin.CreateNormal = sprite),
            (BasicFolder + "mesbtn_08_a", (skin, sprite) => skin.CreateOver = sprite),
            (BasicFolder + "mesbtn_08_b", (skin, sprite) => skin.CreatePressed = sprite),
            (BasicFolder + "mesbtn_010", (skin, sprite) => skin.InviteNormal = sprite),
            (BasicFolder + "mesbtn_010_a", (skin, sprite) => skin.InviteOver = sprite),
            (BasicFolder + "mesbtn_010_b", (skin, sprite) => skin.InvitePressed = sprite),
            (BasicFolder + "mesbtn_01", (skin, sprite) => skin.OptionsNormal = sprite),
            (BasicFolder + "mesbtn_01_a", (skin, sprite) => skin.OptionsOver = sprite),
            (BasicFolder + "mesbtn_01_b", (skin, sprite) => skin.OptionsPressed = sprite),
            (BasicFolder + "mesbtn_09", (skin, sprite) => skin.LeaveNormal = sprite),
            (BasicFolder + "mesbtn_09_a", (skin, sprite) => skin.LeaveOver = sprite),
            (BasicFolder + "mesbtn_09_b", (skin, sprite) => skin.LeavePressed = sprite),
        };

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Tools/Ragnarok/UI/Import Party Skin", priority = 63)]
        static void ImportPartySkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static PartySkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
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
                        Debug.LogWarning($"[PartySkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; vale o Party.uss.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<PartySkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<PartySkin>();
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

            Debug.Log($"[PartySkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
