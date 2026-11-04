using Game.Logic.Tft;
using Game.View.Tft;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.View.Tests
{
    /// <summary>
    /// Shader "sharp pixel" (Resources/Shaders) phải nạp được và thật sự được gắn cho sprite tướng – nếu shader
    /// bị đổi tên/rơi khỏi Resources, PixelSharp lặng lẽ quay về vật liệu mặc định và pixel lại to nhỏ không đều.
    /// </summary>
    public sealed class PixelSharpTests
    {
        [Test]
        public void SharpPixelMaterialsLoadAndChampionsUseThem()
        {
            Assert.IsNotNull(PixelSharp.SpriteMaterial, "Game/SharpPixelSprite không nạp được");
            Assert.IsNotNull(PixelSharp.UiMaterial, "Game/SharpPixelUI không nạp được");

            var go = new GameObject("Champion");
            try
            {
                var view = go.AddComponent<ChampionView>();
                var def = TftCatalog.Default.Champions[0];
                view.Bind(new ChampionInstance(1, def, 2), default(Location), null);
                foreach (var renderer in go.GetComponentsInChildren<SpriteRenderer>(true))
                    Assert.AreSame(PixelSharp.SpriteMaterial, renderer.sharedMaterial, renderer.name + " chưa dùng vật liệu sharp pixel");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
