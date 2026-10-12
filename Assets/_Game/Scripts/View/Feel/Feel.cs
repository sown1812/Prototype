using UnityEngine;

namespace Game.View
{
    /// <summary>
    /// Mặt tiền "cảm giác game": mỗi sự kiện gameplay = 1 dòng gọi, gộp SFX + VFX + rung.
    /// pos là anchoredPosition trong parent (parent = field trận hoặc root pha chuẩn bị).
    /// </summary>
    public static class Feel
    {
        private static readonly Color Spark = new Color(1f, 0.85f, 0.4f);
        private static readonly Color HitRed = new Color(1f, 0.45f, 0.35f);
        private static readonly Color SmokeGrey = new Color(0.85f, 0.82f, 0.78f, 0.8f);
        private static readonly Color Heal = new Color(0.55f, 1f, 0.6f);

        private static AudioService A => AudioService.Instance;

        // ---------- Giao diện ----------
        public static void Click() => A.Play(SfxId.Click, 0.6f, 0.03f);
        public static void Error() => A.Play(SfxId.Error, 0.7f, 0f);
        public static void Tick() => A.Play(SfxId.Tick, 0.5f, 0f);
        public static void Ready() => A.Play(SfxId.Ready);
        public static void MatchFound() => A.Play(SfxId.MatchFound, 0.9f, 0f);

        public static void PrepMusic() => A.PlayMusic(MusicId.Prep);
        public static void BattleMusic() => A.PlayMusic(MusicId.Battle);
        public static void StopMusic() => A.PlayMusic(MusicId.None);

        // ---------- Pha chuẩn bị ----------
        public static void Buy(RectTransform parent, Vector2 pos)
        {
            A.Play(SfxId.Buy);
            Vfx.Smoke(parent, pos + Vector2.down * 40f, SmokeGrey, 4);
            Vfx.Stars(parent, pos, Spark, 5);
        }

        public static void Merge(RectTransform parent, Vector2 pos)
        {
            A.Play(SfxId.Merge);
            Vfx.Shockwave(parent, pos, new Color(1f, 0.9f, 0.5f, 0.9f), 220f);
            Vfx.Stars(parent, pos, Spark, 6);
        }

        /// <summary>Bán: khói + xu bay về ô vàng (coinTarget = toạ độ ô vàng trong cùng parent).</summary>
        public static void Sell(RectTransform parent, Vector2 pos, Vector2? coinTarget = null, int coins = 3)
        {
            A.Play(SfxId.Faint, 0.6f);
            Vfx.Smoke(parent, pos, SmokeGrey, 6);
            if (coinTarget.HasValue) Vfx.Coins(parent, pos, coinTarget.Value, coins, () => A.Play(SfxId.Coin));
            else A.Play(SfxId.Coin);
        }

        public static void Reroll(RectTransform parent, Vector2 shopCenter)
        {
            A.Play(SfxId.Reroll);
            Vfx.Smoke(parent, shopCenter, new Color(1f, 1f, 1f, 0.5f), 5);
        }

        public static void Freeze(RectTransform parent, Vector2 pos, bool frozen)
        {
            A.Play(SfxId.Freeze, frozen ? 1f : 0.6f);
            if (frozen) Vfx.IceShards(parent, pos);
        }

        public static void Food(RectTransform parent, Vector2 pos)
        {
            A.Play(SfxId.Food);
            Vfx.Stars(parent, pos, Heal, 6);
        }

        public static void LevelUp(RectTransform parent, Vector2 pos)
        {
            A.Play(SfxId.LevelUp);
            Vfx.Shockwave(parent, pos, new Color(1f, 0.85f, 0.3f, 1f), 320f, 0.45f);
            Vfx.Stars(parent, pos, Ui.Gold, 14);
        }

        public static void AbilityShop(RectTransform parent, Vector2 pos)
        {
            A.Play(SfxId.Ability, 0.7f);
            Vfx.Stars(parent, pos, Ui.Highlight, 6);
        }

        // ---------- Trận ----------
        public static void Attack() => A.Play(SfxId.Attack, 0.8f);

        /// <summary>Trúng đòn. Sát thương lớn (≥ 5) thêm rung field + khựng hình.</summary>
        public static void Hit(RectTransform field, Vector2 pos, int amount)
        {
            bool heavy = amount >= 5;
            A.Play(heavy ? SfxId.HitHeavy : SfxId.Hit);
            Vfx.Sparks(field, pos, heavy ? HitRed : Spark, heavy ? 16 : 9, heavy ? 650f : 480f);
            if (heavy)
            {
                Vfx.Shockwave(field, pos, new Color(1f, 0.6f, 0.4f, 0.8f), 240f, 0.25f);
                Vfx.Shake(field, 14f, 0.22f);
                Vfx.HitStop(0.05f);
            }
        }

        public static void Projectile() => A.Play(SfxId.Projectile, 0.7f);

        public static void Ability(RectTransform field, Vector2 pos)
        {
            A.Play(SfxId.Ability, 0.8f);
            Vfx.Shockwave(field, pos, new Color(1f, 0.9f, 0.4f, 0.7f), 200f, 0.3f);
        }

        public static void Buff(RectTransform field, Vector2 pos)
        {
            A.Play(SfxId.Buff, 0.7f);
            Vfx.Stars(field, pos, Heal, 6);
        }

        public static void Faint(RectTransform field, Vector2 pos)
        {
            A.Play(SfxId.Faint);
            Vfx.Smoke(field, pos, SmokeGrey, 8);
            Vfx.Sparks(field, pos, Color.white, 6, 300f);
        }

        public static void Summon(RectTransform field, Vector2 pos)
        {
            A.Play(SfxId.Summon);
            Vfx.Smoke(field, pos, new Color(0.9f, 0.95f, 1f, 0.8f), 5);
            Vfx.Shockwave(field, pos, new Color(0.8f, 0.95f, 1f, 0.8f), 180f, 0.3f);
        }

        /// <summary>Kết quả trận: outcome "win" / "loss" / "draw".</summary>
        public static void Result(RectTransform canvasRoot, string outcome)
        {
            switch (outcome)
            {
                case "win":
                    A.Play(SfxId.Win, 1f, 0f);
                    Vfx.ScreenFlash(canvasRoot, new Color(1f, 0.95f, 0.6f, 0.35f), 0.4f);
                    break;
                case "loss":
                    A.Play(SfxId.Lose, 1f, 0f);
                    Vfx.ScreenFlash(canvasRoot, new Color(0.6f, 0.1f, 0.1f, 0.3f), 0.5f);
                    break;
                default:
                    A.Play(SfxId.Draw, 1f, 0f);
                    break;
            }
        }

        public static void GameOver(bool victory) => A.Play(victory ? SfxId.Victory : SfxId.Defeat, 1f, 0f);
    }
}
