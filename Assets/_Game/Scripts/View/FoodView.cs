using Game.Data;
using Game.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View
{
    /// <summary>Renders catalog food; purchasing and effects stay in ShopLogic.</summary>
    public sealed class FoodView : MonoBehaviour
    {
        private FoodDef _food;
        private Text _name;
        private Text _letter;
        private Image _icon;
        private Image _fallback;
        private GameObject _frozen;
        private CanvasGroup _ice;
        private bool _isFrozen;

        public static FoodView Create(Transform parent)
        {
            var root = Ui.Rect("Food", parent).Stretch();
            var view = root.gameObject.AddComponent<FoodView>();
            view._name = Ui.Text("Name", root, "", 20, Ui.Dark);
            view._name.rectTransform.Place(0.5f, 1, new Vector2(0, -12), new Vector2(136, 32));
            Ui.Emphasize(view._name);
            // Kiểu SAP: chỉ hiện món ăn; tên ở panel thông tin khi chọn.
            view._name.gameObject.SetActive(false);
            view._fallback = Ui.Surface("Fallback", root, new Color(0.88f, 0.93f, 0.85f));
            view._fallback.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(88, 88));
            view._fallback.raycastTarget = false;
            view._icon = Ui.Image("Icon", root, Color.white);
            view._icon.rectTransform.Place(0.5f, 0.5f, new Vector2(0, 14), new Vector2(136, 136));
            view._icon.raycastTarget = false;
            view._letter = Ui.Text("Letter", root, "", 40, Ui.Accent);
            view._letter.rectTransform.Place(0.5f, 0.5f, Vector2.zero, new Vector2(88, 88));
            Ui.Emphasize(view._letter);
            var cost = Ui.Text("Cost", root, "", 19, Ui.Muted);
            cost.rectTransform.Place(0.5f, 0, new Vector2(0, 12), new Vector2(136, 28));
            LocalizedLabel.Bind(cost, () => Localization.Format("food_cost", GameRules.FoodCost));
            cost.gameObject.SetActive(false); // giá nằm trên nhãn "Đồ ăn" – dưới món là bệ đứng
            var frozen = Ui.Surface("Frozen", root, new Color(0.78f, 0.92f, 0.99f));
            frozen.rectTransform.Place(0.5f, 0, new Vector2(0, 48), new Vector2(94, 28));
            frozen.raycastTarget = false;
            var label = Ui.LocalizedText("Label", frozen.transform, "frozen", 16, Ui.Secondary);
            label.rectTransform.Stretch();
            view._frozen = frozen.gameObject;
            return view;
        }

        public void Set(FoodDef food, UiSkin skin, bool frozen)
        {
            _food = food;
            gameObject.SetActive(food != null);
            if (food == null) return;
            _icon.sprite = skin != null ? skin.FoodSprite(food.Id) : null;
            _icon.preserveAspect = true;
            _icon.color = _icon.sprite != null ? Color.white : Color.clear;
            _fallback.gameObject.SetActive(_icon.sprite == null);
            _frozen.SetActive(frozen);
            if (_ice == null) _ice = Fx.FrozenFrame((RectTransform)transform);
            if (_isFrozen != frozen)
            {
                _isFrozen = frozen;
                StartCoroutine(Tween.Fade(_ice, frozen ? 1 : 0, 0.2f));
            }
            RefreshLanguage();
        }

        private void OnEnable() { Localization.Changed += RefreshLanguage; RefreshLanguage(); }
        private void OnDisable()
        {
            Localization.Changed -= RefreshLanguage;
            StopAllCoroutines();
            if (_ice != null) _ice.alpha = _isFrozen ? 1 : 0;
        }
        private void RefreshLanguage()
        {
            if (_food == null || _name == null) return;
            _name.text = Localization.FoodName(_food);
            _letter.text = _icon.sprite == null && _name.text.Length > 0 ? _name.text.Substring(0, 1) : "";
        }
    }
}
