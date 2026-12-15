using System;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using Uninarok.RoImport.Core.Paths;
using Uninarok.RoImport.Core.Results;
using Uninarok.RoImport.Editor.Pipeline;
using Uninarok.World.UI.Chat;
using RoImportApi = Uninarok.RoImport.Editor.Pipeline.RoImport;   // o nome da classe é igual ao do namespace raiz

namespace Uninarok.RoImport.Editor.Ui
{
    // SPEC-0022 FR-1; PLAN-0022 4.6. Gera o ChatSkin com a mesma conversão e a mesma regra de peça nula do
    // RoNpcSkinImporter: uma peça cuja conversão falha fica nula (um aviso por peça), nunca com a textura magenta.
    [NoAutoStaticsCleanup] // tabela somente leitura, nada a reiniciar
    public static class RoChatSkinImporter
    {
        public const string DefaultAssetPath = "Assets/Data/UI/ChatSkin.asset";
        public const string BasicFolder = "texture/유저인터페이스/basic_interface/";

        // Peça -> arquivo de origem (.bmp, relativo a texture/) e destino no skin.
        static readonly (string File, Action<ChatSkin, Sprite> Set)[] Pieces =
        {
            (BasicFolder + "chatwin1_left", (skin, sprite) => skin.WindowLeft = sprite),
            (BasicFolder + "chatwin1_mid", (skin, sprite) => skin.WindowMid = sprite),
            (BasicFolder + "chatwin1_right", (skin, sprite) => skin.WindowRight = sprite),
            (BasicFolder + "chatwin1_line", (skin, sprite) => skin.WindowLine = sprite),
            (BasicFolder + "chatwin0_bg", (skin, sprite) => skin.RoomCreateBackground = sprite),
            (BasicFolder + "chat_tab_0", (skin, sprite) => skin.TabsFirstActive = sprite),
            (BasicFolder + "chat_tab_1", (skin, sprite) => skin.TabsSecondActive = sprite),
            (BasicFolder + "dialog_bg", (skin, sprite) => skin.InputBar = sprite),
            (BasicFolder + "dialog_bg2", (skin, sprite) => skin.InputBarBlue = sprite),
            (BasicFolder + "dialog_left", (skin, sprite) => skin.InputLeft = sprite),
            (BasicFolder + "dialog_mid", (skin, sprite) => skin.InputMid = sprite),
            (BasicFolder + "dialog_right", (skin, sprite) => skin.InputRight = sprite),
            (BasicFolder + "dialog_resize", (skin, sprite) => skin.InputResize = sprite),
            (BasicFolder + "dialog_btn0", (skin, sprite) => skin.RecipientButtonNormal = sprite),
            (BasicFolder + "dialog_btn1", (skin, sprite) => skin.RecipientButtonOver = sprite),
            (BasicFolder + "dialog_btn2", (skin, sprite) => skin.RecipientButtonPressed = sprite),
            (BasicFolder + "dialog_his", (skin, sprite) => skin.HistoryMark = sprite),
            (BasicFolder + "chatmode_on", (skin, sprite) => skin.ChatModeOn = sprite),
            (BasicFolder + "chatmode_off", (skin, sprite) => skin.ChatModeOff = sprite),
            (BasicFolder + "dialbtn_his", (skin, sprite) => skin.HistoryButtonNormal = sprite),
            (BasicFolder + "dialbtn_his0", (skin, sprite) => skin.HistoryButtonOver = sprite),
            (BasicFolder + "dialbtn_opt", (skin, sprite) => skin.OptionsButtonNormal = sprite),
            (BasicFolder + "dialbtn_opt0", (skin, sprite) => skin.OptionsButtonOver = sprite),
            (BasicFolder + "battle_option2_a", (skin, sprite) => skin.GearNormal = sprite),
            (BasicFolder + "battle_option2_b", (skin, sprite) => skin.GearOver = sprite),
            (BasicFolder + "lock_dragwnd", (skin, sprite) => skin.LockClosed = sprite),
            (BasicFolder + "unlock_dragwnd", (skin, sprite) => skin.LockOpen = sprite),
        };

        // Arquivos de origem (sem extensão, relativos a texture/ da raiz do cliente), na ordem da tabela: usado pelos testes.
        public static string[] SourceFiles()
        {
            var files = new string[Pieces.Length];
            for (int i = 0; i < Pieces.Length; i++) files[i] = Pieces[i].File;
            return files;
        }

        [MenuItem("Tools/Ragnarok/UI/Import Chat Skin", priority = 61)]
        static void ImportChatSkin() => Run();

        // Cria ou atualiza o asset. Uma peça cuja conversão falha fica nula, com um aviso, nunca com a textura magenta.
        public static ChatSkin Run(RoImportOptions options = null, string assetPath = DefaultAssetPath)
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
                        Debug.LogWarning($"[ChatSkin] Peça ausente ou sem conversão: {Pieces[i].File}.bmp; vale o Chat.uss.");
                }
            }

            var skin = AssetDatabase.LoadAssetAtPath<ChatSkin>(assetPath);
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<ChatSkin>();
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

            Debug.Log($"[ChatSkin] {filled} de {Pieces.Length} peças gravadas em {assetPath}.");
            return skin;
        }
    }
}
