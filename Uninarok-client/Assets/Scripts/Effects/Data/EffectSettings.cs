using Unity.Cinemachine;
using UnityEngine;

namespace Uninarok.Effects
{
    [CreateAssetMenu] public sealed class EffectSettings : ScriptableObject
    {
        public Shader Shader;                       // Uninarok/RoEffect, set in T5.1
        [Tooltip("Lead (roBrowserLegacy): 35 STR pixels per cell, the same ratio as sprites (70 PPU, 1 cell = 0.5 u). Doubtful until the owner check.")] public float PixelsPerCell = 35f;
        [Tooltip("Lead (roBrowserLegacy): canvas 640 wide, art centre (320, 320) on the effect position.")] public Vector2 Pivot = new Vector2(320, 320);
        [Tooltip("Células que o centro do quadro do STR (320, 320) fica abaixo da âncora; negativo, acima. −0,7 (PLAN-0012 D65): medido nos GIFs do Cavaleiro (a explosão da Estocada no peito, o 144 nos pés); o roBrowserLegacy usava 0,5 abaixo.")] public float VerticalBaseCells = -0.7f;
        [Tooltip("Lead (roBrowserLegacy), checked in T0.1 (str-reference.md): 1024 angle units per turn.")] public float AngleUnitsPerTurn = 1024f;
        [Tooltip("Lead: clip-space depth bias toward the camera, as Uninarok/RoSprite (PLAN-0009 D7).")] public float DepthBias = 0.5f;
        [Tooltip("Avanço na profundidade, em unidades do mundo, dos billboards de efeito (10 = 2 células): o efeito fica na frente do modelo em que está (a chama sobre o braseiro). O cliente de referência puxa todo efeito para a frente (rustnarok effect_vertex).")] public float BillboardDepthBias = 10f;
        [Tooltip("Fator da taxa dos STRs sobre o fps do cabeçalho (PLAN-0012 D66): 1,25 medido nos GIFs do Cavaleiro (o original toca cerca de 75 quadros por segundo de um arquivo de 60). 1 toca a taxa do arquivo.")] public float StrSpeed = 1f;
        public Texture2D PlaceholderTexture;        // set in T5.2
        [Tooltip("Lead: seconds a placeholder part plays (plan 4.6).")] public float PlaceholderSeconds = 1f;
        [Tooltip("Lead: client tick 1/60 s. Frame step and frame number for authored entries (FR-11).")] public float AuthoredFrameRate = 60f;
        // Revisão 2026-12-07 (FR-12, FR-13, FR-14); todos são pistas, a verificar
        [Tooltip("Pista do rustnarok (TICK 16 ms): tick dos procedurais e das linhas spr em ticks. A verificar.")] public float ProcedureTickSeconds = 0.016f;
        [Tooltip("Pista do rustnarok (CELL): unidades de mundo do rustnarok por célula, para converter as constantes dos procedurais. A verificar.")] public float RoUnitsPerCell = 5f;
        [Tooltip("Sinal de ruído do Cinemachine (asset nosso, a partir do preset \"6D Shake\"), só posição. A força é a amplitude dele (D55): pico de cerca de 0,1 unidade (pista do rustnarok, ~1,0 unidade RO). A verificar.")] public NoiseSettings ShakeSignal;
        [Tooltip("Pista do rustnarok: canal do tremor de câmera (1). A verificar.")] public int ShakeChannel = 1;
        [Tooltip("Pista do rustnarok: fila de renderBeforeEntities dos efeitos (2990). A verificar.")] public int BeforeEntitiesQueue = 2990;
        [Tooltip("Fila base dos efeitos, depois das unidades (Uninarok/RoSprite, 3000): o efeito fica na frente delas (PLAN-0012 D64; roBrowserLegacy MapRenderer, rustnarok world.rs). Mais o zIndex limitado a ±50.")] public int AfterEntitiesQueue = 3100;
        [Tooltip("Pista do rustnarok: teto de cópias de uma linha (999); duplicate=-1 usa os golpes do contexto (D46). A verificar.")] public int MaxRowCopies = 999;
    }
}
