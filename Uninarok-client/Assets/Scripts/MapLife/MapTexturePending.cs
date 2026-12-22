using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uninarok.MapLife
{
    /// <summary>
    /// Texturas de efeito que ainda não chegaram quando o sistema foi criado. O catálogo de efeitos carrega o asset de forma assíncrona,
    /// então a primeira busca de uma textura pode voltar vazia e o sistema nasce com a textura reserva (disco macio ou risco). Cada
    /// sistema nesse caso se registra aqui; a cada <see cref="RecheckMs"/> a busca se repete e, quando a textura chega, o material do
    /// renderer é trocado pelo real. Sem pendência não faz nada nem aloca (SPEC-0006, FR-29).
    /// </summary>
    public static class MapTexturePending
    {
        /// <summary>Espera (ms, relógio do jogo) entre duas conferências das texturas pendentes.</summary>
        public const uint RecheckMs = 250u;

        struct Item
        {
            public Func<Func<string, Texture2D>> lookup;
            public string path;
            public Renderer renderer;
            public Func<Texture2D, Material> make;
        }

        static readonly List<Item> Items = new List<Item>();
        static uint next;

        /// <summary>Quantas texturas esperam.</summary>
        public static int Count => Items.Count;

        /// <summary>
        /// Registra o <paramref name="renderer"/> se a textura de <paramref name="path"/> ainda não é achada. <paramref name="lookup"/> devolve a
        /// busca em vigor (lida a cada conferência, pois o catálogo pode ser ligado depois); <paramref name="make"/> monta o material da
        /// textura real. Caminho vazio não espera nada.
        /// </summary>
        public static void Watch(Func<Func<string, Texture2D>> lookup, string path, Renderer renderer, Func<Texture2D, Material> make)
        {
            if (lookup == null || renderer == null || make == null || string.IsNullOrEmpty(path)) return;
            var find = lookup();
            if (find != null && find(path) != null) return;   // já achada: o material nasceu com ela
            Items.Add(new Item { lookup = lookup, path = path, renderer = renderer, make = make });
        }

        /// <summary>A parte do quadro: confere as pendências a cada <see cref="RecheckMs"/> e troca o material de quem a textura chegou.</summary>
        public static void Tick(uint now)
        {
            if (Items.Count == 0 || (int)(now - next) < 0) return;
            next = now + RecheckMs;
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var item = Items[i];
                if (item.renderer == null) { Items.RemoveAt(i); continue; }   // o sistema foi destruído
                var find = item.lookup();
                var texture = find != null ? find(item.path) : null;
                if (texture == null) continue;
                var material = item.make(texture);
                if (material != null) item.renderer.sharedMaterial = material;
                Items.RemoveAt(i);
            }
        }

        /// <summary>Esquece todas as pendências (troca de mapa).</summary>
        public static void Clear()
        {
            Items.Clear();
            next = 0u;
        }
    }
}
