using System;
using UnityEngine;
using Uninarok.Sprites;
using Uninarok.World.View;

namespace Uninarok.World.UI.Chat
{
    // SPEC-0022 FR-20; PLAN-0022 4.8, D7. Os emotes sobre as unidades: um SpriteActor por unidade, de um pool preenchido
    // conforme o uso, que toca um ciclo sobre a cabeça. Componente à parte pela ordem de execução, como o BalloonsView: a
    // posição é lida depois de a câmera e as unidades andarem. Thread principal.
    [DefaultExecutionOrder(960)]
    internal sealed class EmoteView : MonoBehaviour
    {
        const int Pool = 64;
        /// <summary>Acima das partes de qualquer unidade.</summary>
        const int SortingBase = 4096;

        // Vaga livre: prazo zero.
        readonly uint[] _units = new uint[Pool];
        readonly float[] _expires = new float[Pool];
        readonly SpriteActor[] _actors = new SpriteActor[Pool];
        Action<int, Action<SpriteAnimation, int>> _sprites;
        UnitHead _head;
        Func<Camera> _camera;
        Material _material;
        // Muda a cada Clear: uma carga pedida antes dele não mostra nada.
        int _generation;

        /// <summary>Chamado uma vez, logo depois do AddComponent.</summary>
        public void Init(Action<int, Action<SpriteAnimation, int>> sprites, UnitHead head, Func<Camera> camera, Material material)
        {
            _sprites = sprites;
            _head = head;
            _camera = camera;
            _material = material;
        }

        /// <summary>Um emote sobre uma unidade; substitui o que ela mostrava. Tipo sem sprite ou sem ação: nada.</summary>
        public void Show(uint unit, int type)
        {
            int generation = _generation;
            _sprites(type, (animation, action) =>
            {
                if (generation == _generation) Play(unit, animation, action);
            });
        }

        public void Clear()
        {
            _generation++;
            for (int i = 0; i < Pool; i++) Free(i);
        }

        void Play(uint unit, SpriteAnimation animation, int action)
        {
            if (animation == null || !animation.TryGetAction(action, 0, SpriteMissingAction.DrawNothing, out int unique)) return;
            var data = animation.Actions[unique];
            float seconds = data.FrameCount * data.FrameMs / 1000f;
            if (!(seconds > 0f)) return;

            int slot = SlotFor(unit);
            _units[slot] = unit;
            // O relógio é o do SpriteSystem, que avança o ator.
            _expires[slot] = Time.time + seconds;
            SpriteActor actor = _actors[slot] != null ? _actors[slot] : _actors[slot] = NewActor();
            actor.Data = animation;
            actor.gameObject.SetActive(true);
            actor.Play(action, 0);
            Place(slot, _camera());
        }

        SpriteActor NewActor()
        {
            var go = new GameObject("Emote");
            go.SetActive(false);
            go.transform.SetParent(transform, false);
            var actor = go.AddComponent<SpriteActor>();
            // Vira-se aqui para a câmera inteira, não só para o giro dela.
            actor.Billboard = false;
            actor.Material = _material;
            actor.SortingBase = SortingBase;
            actor.SetGround(0f, 1f); // SPEC-0009 FR-16
            return actor;
        }

        // A da própria unidade; senão a de prazo mais curto, que é uma livre enquanto houver.
        int SlotFor(uint unit)
        {
            int shortest = 0;
            for (int i = 0; i < Pool; i++)
            {
                if (_expires[i] > 0f && _units[i] == unit) return i;
                if (_expires[i] < _expires[shortest]) shortest = i;
            }

            return shortest;
        }

        void Free(int slot)
        {
            _expires[slot] = 0f;
            _units[slot] = 0;
            if (_actors[slot] != null) _actors[slot].gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            Camera camera = null;
            float now = Time.time;
            for (int i = 0; i < Pool; i++)
            {
                if (_expires[i] <= 0f) continue;
                if (now >= _expires[i])
                {
                    Free(i);
                    continue;
                }

                if (camera == null) camera = _camera();
                Place(i, camera);
            }
        }

        // Sem a unidade à vista o emote fica escondido até o prazo.
        void Place(int slot, Camera camera)
        {
            SpriteActor actor = _actors[slot];
            Vector3 head = default;
            bool seen = camera != null && _head(_units[slot], camera, out head);
            actor.gameObject.SetActive(seen);
            if (seen) actor.transform.SetPositionAndRotation(head, camera.transform.rotation);
        }

        void OnDestroy()
        {
            Clear();
            foreach (SpriteActor actor in _actors)
                if (actor != null) Destroy(actor.gameObject);
        }
    }
}
