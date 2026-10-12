using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>Trạng thái trận đang diễn ra; kỹ năng dùng các hàm ở đây để tác động và ghi event.</summary>
    public sealed class BattleContext
    {
        private readonly List<BattleUnit> _sideA;
        private readonly List<BattleUnit> _sideB;

        private readonly List<BattleUnit> _hurt = new List<BattleUnit>();
        private int _nextSummonId = 200;

        public IRandom Random { get; }
        public List<BattleEvent> Events { get; } = new List<BattleEvent>();

        /// <summary>Lấy và xoá danh sách con vừa trúng đòn (để kích hoạt OnHurt).</summary>
        public List<BattleUnit> TakeHurt()
        {
            var list = new List<BattleUnit>(_hurt);
            _hurt.Clear();
            return list;
        }

        /// <summary>Triệu hồi def ngay sau vị trí của source (thường là con vừa bị hạ). Trả null nếu bên đó đã đủ quân.</summary>
        public BattleUnit Summon(BattleUnit source, UnitDef def, int attack, int health)
        {
            if (source == null || def == null) return null;
            var list = RawSide(source.Side);
            if (Alive(source.Side).Count >= GameRules.BoardSize) return null;
            var unit = new BattleUnit(_nextSummonId++, source.Side, def, attack, health);
            int at = list.IndexOf(source) + 1;
            list.Insert(at, unit);
            int aliveIndex = 0;
            for (int i = 0; i < at; i++) if (!list[i].IsDead) aliveIndex++;
            Events.Add(BattleEvent.SummonEvent(source.Id, unit, aliveIndex));
            return unit;
        }

        public BattleContext(List<BattleUnit> sideA, List<BattleUnit> sideB, IRandom random)
        {
            _sideA = sideA;
            _sideB = sideB;
            Random = random;
        }

        /// <summary>Danh sách gốc của một bên (có thể còn chứa con đã chết chưa dọn).</summary>
        public List<BattleUnit> RawSide(BattleSide side) => side == BattleSide.A ? _sideA : _sideB;

        /// <summary>Các con còn sống của một bên, theo thứ tự từ đầu hàng.</summary>
        public List<BattleUnit> Alive(BattleSide side)
        {
            var result = new List<BattleUnit>();
            foreach (var u in RawSide(side)) if (!u.IsDead) result.Add(u);
            return result;
        }

        public List<BattleUnit> Allies(BattleUnit self, bool includeSelf = false)
        {
            var result = Alive(self.Side);
            if (!includeSelf) result.Remove(self);
            return result;
        }

        public List<BattleUnit> Enemies(BattleUnit self) => Alive(Opposite(self.Side));

        public static BattleSide Opposite(BattleSide side) => side == BattleSide.A ? BattleSide.B : BattleSide.A;

        /// <summary>Con còn sống đứng ngay sau self (dùng được cả khi self vừa bị hạ).</summary>
        public BattleUnit UnitBehind(BattleUnit self)
        {
            var list = RawSide(self.Side);
            int idx = list.IndexOf(self);
            for (int i = idx + 1; i < list.Count; i++)
                if (!list[i].IsDead) return list[i];
            return null;
        }

        /// <summary>Con còn sống đứng ngay trước self.</summary>
        public BattleUnit UnitAhead(BattleUnit self)
        {
            var list = RawSide(self.Side);
            int idx = list.IndexOf(self);
            for (int i = idx - 1; i >= 0; i--)
                if (!list[i].IsDead) return list[i];
            return null;
        }

        /// <summary>Lấy tối đa count phần tử ngẫu nhiên không trùng.</summary>
        public List<BattleUnit> PickRandom(List<BattleUnit> from, int count)
        {
            var pool = new List<BattleUnit>(from);
            var result = new List<BattleUnit>();
            while (result.Count < count && pool.Count > 0)
            {
                int i = Random.Next(pool.Count);
                result.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return result;
        }

        public void DealDamage(BattleUnit source, BattleUnit target, int amount)
        {
            if (target == null || target.IsDead || amount <= 0) return;
            target.Health -= amount;
            if (!_hurt.Contains(target)) _hurt.Add(target);
            Events.Add(BattleEvent.DamageEvent(source != null ? source.Id : -1, target.Id, amount, target.Attack, target.Health));
        }

        public void Buff(BattleUnit source, BattleUnit target, int attack, int health)
        {
            if (target == null || target.IsDead || (attack == 0 && health == 0)) return;
            target.Attack += attack;
            target.Health += health;
            Events.Add(BattleEvent.BuffEvent(source != null ? source.Id : -1, target.Id, attack, health, target.Attack, target.Health));
        }
    }
}
