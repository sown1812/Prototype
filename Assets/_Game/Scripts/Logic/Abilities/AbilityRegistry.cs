using System.Collections.Generic;

namespace Game.Logic
{
    /// <summary>Tra cứu kỹ năng theo abilityId.</summary>
    public sealed class AbilityRegistry
    {
        private readonly Dictionary<string, Ability> _abilities = new Dictionary<string, Ability>();

        public IEnumerable<Ability> All => _abilities.Values;

        public void Register(Ability ability)
        {
            if (ability == null) return;
            _abilities[ability.Id] = ability;
        }

        /// <summary>Trả null nếu id rỗng hoặc không tồn tại.</summary>
        public Ability Get(string abilityId)
        {
            if (string.IsNullOrEmpty(abilityId)) return null;
            return _abilities.TryGetValue(abilityId, out var a) ? a : null;
        }

        public bool Has(string abilityId) => Get(abilityId) != null;

        /// <summary>Registry đã đăng ký sẵn mọi kỹ năng mẫu.</summary>
        public static AbilityRegistry CreateDefault()
        {
            var r = new AbilityRegistry();
            r.Register(new FaintAttackBehind());
            r.Register(new FaintHealthBehind());
            r.Register(new FaintBuffTwoBehind());
            r.Register(new FaintDamageAll());
            r.Register(new StartSnipeRandom());
            r.Register(new StartSnipeLast());
            r.Register(new StartBuffAhead());
            r.Register(new BuyBuffRandom());
            r.Register(new SellGold());
            r.Register(new SellHealthTwo());
            foreach (var a in ZodiacAbilities.All()) r.Register(a);
            return r;
        }
    }
}
