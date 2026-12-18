using System;
using System.Collections.Generic;

namespace Uninarok.World
{
    /// <summary>
    /// Carrinho da loja de NPC (SPEC-0029 FR-4, FR-6, FR-7; PLAN-0029 4.3). Uma linha por chave;
    /// o total usa o preço final e é <c>long</c>. A lista interna é reaproveitada (sem alocação depois de crescer).
    /// </summary>
    public sealed class ShopCart
    {
        public const int MaxAmount = 30000;

        readonly List<ShopLine> _lines = new List<ShopLine>();
        readonly bool _selling;
        long _total;
        int _version;

        public ShopCart(bool selling) { _selling = selling; }

        public int Count => _lines.Count;
        public ShopLine this[int line] => _lines[line];
        public long Total => _total;
        public int Version => _version;

        public int AmountOf(uint key)
        {
            int i = IndexOf(key);
            return i < 0 ? 0 : _lines[i].Amount;
        }

        /// <summary>Quanto ainda cabe: limite menos o que já está no carrinho; na compra, também o que o zeny paga pelo preço final.</summary>
        public int Room(in ShopLine unit, int limit, long zeny)
        {
            long room = (long)limit - AmountOf(unit.Key);
            if (!_selling && unit.FinalPrice > 0)
                room = Math.Min(room, (zeny - _total) / unit.FinalPrice);
            if (room < 0) return 0;
            return room > int.MaxValue ? int.MaxValue : (int)room;
        }

        public bool TryAdd(in ShopLine unit, int amount, int limit, long zeny)
        {
            int add = Math.Min(amount, Room(unit, limit, zeny));
            if (add <= 0) return false;
            int i = IndexOf(unit.Key);
            if (i < 0)
                _lines.Add(new ShopLine(unit.Key, unit.ItemId, unit.ListPrice, unit.FinalPrice, unit.Type, add));
            else
            {
                var old = _lines[i];
                _lines[i] = new ShopLine(old.Key, old.ItemId, old.ListPrice, old.FinalPrice, old.Type, old.Amount + add);
            }
            _total += (long)unit.FinalPrice * add;
            _version++;
            return true;
        }

        /// <summary>Tira <paramref name="amount"/> da linha; zerou, a linha sai.</summary>
        public bool Remove(int line, int amount)
        {
            if (line < 0 || line >= _lines.Count || amount <= 0) return false;
            var old = _lines[line];
            int take = Math.Min(amount, old.Amount);
            _total -= (long)old.FinalPrice * take;
            if (take >= old.Amount)
                _lines.RemoveAt(line);
            else
                _lines[line] = new ShopLine(old.Key, old.ItemId, old.ListPrice, old.FinalPrice, old.Type, old.Amount - take);
            _version++;
            return true;
        }

        public void Clear()
        {
            _lines.Clear();
            _total = 0;
            _version++;
        }

        int IndexOf(uint key)
        {
            for (int i = 0; i < _lines.Count; i++)
                if (_lines[i].Key == key) return i;
            return -1;
        }
    }
}
