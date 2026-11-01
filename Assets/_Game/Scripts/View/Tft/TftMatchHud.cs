using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Game.Logic.Tft;
using UnityEngine;
using UnityEngine.UI;

namespace Game.View.Tft
{
    /// <summary>Top HUD, standings, spectator strip and final standings for a local match.</summary>
    public sealed class TftMatchHud : MonoBehaviour
    {
        private static readonly string[] AvatarIds = { "knight", "elf", "necromancer", "dragon", "beast", "dwarf", "witch", "captain" };
        private static readonly string[] NamesVi = { "Hiệp Sĩ", "Tiên Tộc", "Tử Linh", "Rồng", "Thú", "Người Lùn", "Phù Thuỷ", "Thuyền Trưởng" };
        private static readonly string[] NamesEn = { "Knight", "Elf", "Necromancer", "Dragon", "Beast", "Dwarf", "Witch", "Captain" };
        private static readonly Color[] AvatarColors = { new Color(.25f,.48f,.7f), new Color(.2f,.65f,.38f), new Color(.43f,.28f,.62f), new Color(.77f,.27f,.18f), new Color(.65f,.47f,.18f), new Color(.45f,.32f,.2f), new Color(.56f,.25f,.65f), new Color(.18f,.56f,.62f) };

        private RectTransform _root, _top, _players, _watch, _result;
        private Text _round, _timer, _watchText, _resultTitle;
        private Image _timerFill;
        private Button _ready, _pauseButton, _ownButton, _replayButton, _menuButton;
        private readonly List<PlayerRow> _rows = new List<PlayerRow>();
        private Action<int> _view;
        private Action _readyAction, _own, _replay, _menu, _pause;
        private TftMatch _resultMatch;

        private sealed class PlayerRow { public Button Button; public Image Panel, Hp, AvatarBg, Portrait; public Text Avatar, Name, HpText, Streak; }

        public void Build(Transform parent, Action ready, Action<int> view, Action own, Action replay, Action menu, Action pauseAction)
        {
            _readyAction = ready; _view = view; _own = own; _replay = replay; _menu = menu; _pause = pauseAction;
            _root = Ui.Rect("TftMatchHud", parent); _root.Stretch();
            _top = Ui.Rect("TopHud", _root); _top.anchorMin = new Vector2(.2f, 1); _top.anchorMax = new Vector2(.82f, 1); _top.pivot = new Vector2(.5f, 1); _top.sizeDelta = new Vector2(0, 88);
            PixelUi.Panel("TopPanel", _top).rectTransform.Stretch();
            _round = Ui.Text("Round", _top, "", 28, Color.white, TextAnchor.MiddleLeft); _round.rectTransform.anchorMin = new Vector2(0, .25f); _round.rectTransform.anchorMax = new Vector2(.45f, 1); _round.rectTransform.offsetMin = new Vector2(24, 0); _round.rectTransform.offsetMax = Vector2.zero;
            var track = Ui.Surface("TimerTrack", _top, new Color(0,0,0,.35f)); track.rectTransform.anchorMin = new Vector2(.28f,.12f); track.rectTransform.anchorMax = new Vector2(.72f,.27f); track.rectTransform.offsetMin = track.rectTransform.offsetMax = Vector2.zero;
            _timerFill = Ui.Surface("TimerFill", track.transform, Ui.Good); _timerFill.rectTransform.Stretch(); _timerFill.rectTransform.pivot = new Vector2(0,.5f);
            _timer = Ui.Text("Timer", _top, "", 22, Color.white); _timer.rectTransform.anchorMin = new Vector2(.45f,.28f); _timer.rectTransform.anchorMax = new Vector2(.64f,1); _timer.rectTransform.offsetMin = _timer.rectTransform.offsetMax = Vector2.zero;
            _ready = Ui.Button("Ready", _top, L("SẴN SÀNG", "READY"), Ui.Accent, () => _readyAction?.Invoke()); _ready.GetComponent<RectTransform>().anchorMin = new Vector2(.75f,.15f); _ready.GetComponent<RectTransform>().anchorMax = new Vector2(.98f,.85f); _ready.GetComponent<RectTransform>().offsetMin = _ready.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            _pauseButton = Ui.Button("Pause", _root, "Ⅱ", Ui.Secondary, () => _pause?.Invoke()); _pauseButton.GetComponent<RectTransform>().Place(0,1,new Vector2(40,-40),new Vector2(64,64));

            _players = Ui.Rect("PlayerList", _root); _players.anchorMin = new Vector2(.84f,.08f); _players.anchorMax = new Vector2(.995f,.91f); _players.offsetMin = _players.offsetMax = Vector2.zero;
            PixelUi.Panel("PlayersPanel", _players).rectTransform.Stretch();
            var list = Ui.Rect("Rows", _players); list.Stretch(); list.offsetMin = new Vector2(8,8); list.offsetMax = new Vector2(-8,-8);
            var vertical = list.gameObject.AddComponent<VerticalLayoutGroup>(); vertical.spacing = 5; vertical.childControlHeight = true; vertical.childForceExpandHeight = true;
            for (int i = 0; i < 8; i++) CreateRow(list, i);

            _watch = Ui.Rect("SpectatorBanner", _root); _watch.anchorMin = new Vector2(.3f,.84f); _watch.anchorMax = new Vector2(.72f,.9f); _watch.offsetMin = _watch.offsetMax = Vector2.zero;
            PixelUi.Panel("WatchPanel", _watch).rectTransform.Stretch();
            _watchText = Ui.Text("Label", _watch, "", 22, Color.white); _watchText.rectTransform.anchorMin = Vector2.zero; _watchText.rectTransform.anchorMax = new Vector2(.72f,1); _watchText.rectTransform.offsetMin = _watchText.rectTransform.offsetMax = Vector2.zero;
            _ownButton = Ui.Button("OwnBoard", _watch, "", Ui.Secondary, () => _own?.Invoke()); _ownButton.GetComponent<RectTransform>().anchorMin = new Vector2(.72f,.1f); _ownButton.GetComponent<RectTransform>().anchorMax = new Vector2(.98f,.9f); _ownButton.GetComponent<RectTransform>().offsetMin = _ownButton.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            BuildResult();
            Localization.Changed += RefreshLanguage; RefreshLanguage();
            ApplyLayout();
            SetMode(false, false, false);
        }

        private void OnDestroy() => Localization.Changed -= RefreshLanguage;
        private void RefreshLanguage()
        {
            if(_ready!=null)_ready.SetLabel(L("SẴN SÀNG","READY")); if(_ownButton!=null)_ownButton.SetLabel(L("Về bàn mình","My board"));
            if(_replayButton!=null)_replayButton.SetLabel(L("CHƠI LẠI","PLAY AGAIN")); if(_menuButton!=null)_menuButton.SetLabel(L("VỀ MENU","MENU"));
            if(_resultMatch!=null && _result!=null && _result.gameObject.activeSelf) ShowResult(_resultMatch);
        }

        private void ApplyLayout()
        {
            bool compact = ScreenLayout.Compact || ScreenLayout.Portrait;
            _top.anchorMin = new Vector2(compact ? .08f : .2f,1); _top.anchorMax = new Vector2(compact ? .78f : .82f,1);
            _players.anchorMin = new Vector2(compact ? .79f : .84f,.08f); _players.anchorMax = new Vector2(.995f,.91f);
            _result.Find("ResultPanel").GetComponent<RectTransform>().anchorMin = compact ? new Vector2(.05f,.035f) : new Vector2(.18f,.06f);
            _result.Find("ResultPanel").GetComponent<RectTransform>().anchorMax = compact ? new Vector2(.95f,.965f) : new Vector2(.82f,.94f);
        }

        public void SetMode(bool match, bool prep, bool result)
        {
            if (_root == null) return;
            _root.gameObject.SetActive(match || result); _top.gameObject.SetActive(match); _players.gameObject.SetActive(match); _ready.gameObject.SetActive(prep); _pauseButton.gameObject.SetActive(match); _result.gameObject.SetActive(result);
            if (!prep) _watch.gameObject.SetActive(false);
        }

        public void Refresh(TftMatch match, bool prep, int viewId, int opponentId, int seconds, int totalSeconds, Func<TftPlayer,int> hp)
        {
            if (match == null) return;
            string phase = prep ? L("Chuẩn bị", "Prep") : L("Giao tranh", "Combat");
            _round.text = string.Format(L("Vòng {0}-{1} · {2} · {3}", "Round {0}-{1} · {2} · {3}"), match.Stage, match.StageRound, match.IsPveRound ? "PvE" : "PvP", phase);
            bool timed = prep && totalSeconds > 0;
            _timer.gameObject.SetActive(timed); _timerFill.transform.parent.gameObject.SetActive(timed);
            if (timed)
            {
                _timer.text = seconds + "s"; float f = Mathf.Clamp01(seconds / (float)totalSeconds); _timerFill.rectTransform.anchorMax = new Vector2(f,1);
                bool danger = seconds <= 5; _timerFill.color = danger ? Ui.Bad : Ui.Good; _timer.canvasRenderer.SetAlpha(!danger || Mathf.FloorToInt(Time.unscaledTime * 4) % 2 == 0 ? 1 : .25f);
            }
            for (int i = 0; i < _rows.Count; i++) UpdateRow(_rows[i], match.PlayerById(i), i, viewId, opponentId, hp);
            _watch.gameObject.SetActive(prep && viewId != 0);
            if (viewId != 0) _watchText.text = string.Format(L("Đang xem: {0}", "Watching: {0}"), DisplayName(viewId));
        }

        public void ShowResult(TftMatch match)
        {
            _resultMatch=match;
            SetMode(false, false, true);
            int place = match.PlayerById(0).Placement;
            _resultTitle.text = place == 1 ? L("CHIẾN THẮNG", "VICTORY") : string.Format(L("BẠN VỀ HẠNG {0}", "YOU PLACED #{0}"), place);
            var list = _result.Find("ResultPanel/Standings");
            foreach (Transform child in list) Destroy(child.gameObject);
            foreach (TftPlayer p in match.Players.OrderBy(p => p.Placement))
            {
                var row = PixelUi.Panel("Place" + p.Placement, list); row.color=p.Id == 0 ? new Color(.45f,.34f,.08f,1f) : PixelUi.NavyRaised;
                var le = row.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 56;
                string team = string.Join("  ", p.Board.Values.Take(6).Select(c => Localization.Get("champ." + c.Def.Id) + new string('★', c.Star)));
                var text = Ui.Text("Label", row.transform, $"#{p.Placement}   {DisplayName(p.Id)}   {Mathf.Max(0,p.Hp)} HP     {team}", 20, PixelUi.Ink, TextAnchor.MiddleLeft); text.rectTransform.Stretch(); text.rectTransform.offsetMin = new Vector2(16,0);
            }
        }

        public static string DisplayName(int id) { id = Mathf.Clamp(id, 0, 7); return Localization.Language == GameLanguage.Vietnamese ? NamesVi[id] : NamesEn[id]; }
        public static string AvatarId(int id) => AvatarIds[Mathf.Clamp(id,0,7)];

        public void ShowDamage(int playerId,int damage)
        {
            if(damage<=0||playerId<0||playerId>=_rows.Count)return;
            PlayerRow row=_rows[playerId]; var text=Ui.Text("Damage",row.Panel.transform,"-"+damage,25,Ui.Bad);
            text.rectTransform.Place(.75f,.5f,Vector2.zero,new Vector2(100,42)); Ui.Stroke(text); StartCoroutine(FloatDamage(text));
        }

        private static IEnumerator FloatDamage(Text text)
        {
            float elapsed=0; Vector2 start=text.rectTransform.anchoredPosition;
            while(elapsed<1.1f&&text!=null){elapsed+=Time.unscaledDeltaTime;text.rectTransform.anchoredPosition=start+Vector2.up*elapsed*42;Color c=text.color;c.a=1-Mathf.Clamp01(elapsed/1.1f);text.color=c;yield return null;}
            if(text!=null) Destroy(text.gameObject);
        }

        private void CreateRow(Transform parent, int id)
        {
            var panel = PixelUi.Panel("Player" + id, parent);panel.color=PixelUi.NavyRaised;
            var button = panel.gameObject.AddComponent<Button>(); button.targetGraphic = panel; int captured = id; button.onClick.AddListener(() => _view?.Invoke(captured));
            var avatarBg = Ui.Ellipse("Avatar", panel.transform, AvatarColors[id]); avatarBg.rectTransform.anchorMin = new Vector2(.02f,.18f); avatarBg.rectTransform.anchorMax = new Vector2(.27f,.82f); avatarBg.rectTransform.offsetMin = avatarBg.rectTransform.offsetMax = Vector2.zero;
            var avatar = Ui.Text("Initial", avatarBg.transform, NamesEn[id].Substring(0,1), 22, Color.white); avatar.rectTransform.Stretch();
            var portrait = Ui.Image("Portrait", panel.transform, Color.white); portrait.preserveAspect = true; portrait.raycastTarget = false;
            portrait.rectTransform.anchorMin = new Vector2(.02f,.08f); portrait.rectTransform.anchorMax = new Vector2(.27f,.92f); portrait.rectTransform.offsetMin = portrait.rectTransform.offsetMax = Vector2.zero; portrait.gameObject.SetActive(false);
            var name = Ui.Text("Name", panel.transform, "", 18, Color.white, TextAnchor.MiddleLeft); name.rectTransform.anchorMin = new Vector2(.3f,.48f); name.rectTransform.anchorMax = new Vector2(.98f,.96f); name.rectTransform.offsetMin = name.rectTransform.offsetMax = Vector2.zero;
            var hpTrack = Ui.Surface("HpTrack", panel.transform, new Color(0,0,0,.45f)); hpTrack.rectTransform.anchorMin = new Vector2(.3f,.16f); hpTrack.rectTransform.anchorMax = new Vector2(.82f,.38f); hpTrack.rectTransform.offsetMin = hpTrack.rectTransform.offsetMax = Vector2.zero;
            var hp = Ui.Surface("Hp", hpTrack.transform, Ui.Good); hp.rectTransform.Stretch(); hp.rectTransform.pivot = new Vector2(0,.5f);
            var hpText = Ui.Text("HpText", panel.transform, "", 15, Color.white); hpText.rectTransform.anchorMin = new Vector2(.82f,.08f); hpText.rectTransform.anchorMax = new Vector2(.99f,.44f); hpText.rectTransform.offsetMin = hpText.rectTransform.offsetMax = Vector2.zero;
            var streak = Ui.Text("Streak", panel.transform, "", 16, Ui.Gold, TextAnchor.MiddleRight); streak.rectTransform.anchorMin = new Vector2(.68f,.5f); streak.rectTransform.anchorMax = new Vector2(.98f,.95f); streak.rectTransform.offsetMin = streak.rectTransform.offsetMax = Vector2.zero;
            _rows.Add(new PlayerRow { Button=button, Panel=panel, Hp=hp, AvatarBg=avatarBg, Portrait=portrait, Avatar=avatar, Name=name, HpText=hpText, Streak=streak });
        }

        private static void UpdateRow(PlayerRow row, TftPlayer p, int id, int viewId, int opponentId, Func<TftPlayer,int> shownHp)
        {
            if (p == null) { row.Panel.gameObject.SetActive(false); return; }
            row.Panel.gameObject.SetActive(true);
            Sprite face = TftArt.Ui("avatar_" + p.AvatarId);
            row.Portrait.sprite = face; row.Portrait.gameObject.SetActive(face != null); row.AvatarBg.enabled = face == null; row.Avatar.enabled = face == null;
            row.Portrait.color = p.Placement > 0 ? new Color(.45f,.45f,.45f) : Color.white;
            int hp = shownHp(p); float f = Mathf.Clamp01(hp/(float)TftRules.StartHp);
            row.Name.text = (id == opponentId ? "⚔ " : "") + DisplayName(id) + (p.Placement > 0 ? "  #" + p.Placement : ""); row.HpText.text = hp.ToString();
            row.Hp.rectTransform.anchorMax = new Vector2(f,1); row.Hp.color = f < .3f ? Ui.Bad : Ui.Good;
            row.Streak.text = p.Streak == 0 ? "" : (p.Streak > 0 ? "🔥 +" : "❄ ") + p.Streak;
            row.Panel.color = p.Placement > 0 ? new Color(.1f,.1f,.1f,.42f) : id == 0 ? new Color(.48f,.36f,.08f,.96f) : id == viewId ? new Color(.12f,.35f,.34f,.96f) : new Color(.08f,.13f,.15f,.92f);
            row.Button.interactable = p.Placement == 0;
        }

        private void BuildResult()
        {
            _result = Ui.Rect("ResultScreen", _root); _result.Stretch(); Ui.Image("Scrim", _result, new Color(.02f,.05f,.06f,.94f)).rectTransform.Stretch();
            var panel = PixelUi.FramedPanel("ResultPanel", _result).rectTransform; panel.anchorMin = new Vector2(.18f,.06f); panel.anchorMax = new Vector2(.82f,.94f); panel.offsetMin = panel.offsetMax = Vector2.zero;
            _resultTitle = Ui.Text("Title", panel, "", 38, PixelUi.GoldBright); _resultTitle.rectTransform.anchorMin = new Vector2(.05f,.87f); _resultTitle.rectTransform.anchorMax = new Vector2(.95f,.98f); _resultTitle.rectTransform.offsetMin = _resultTitle.rectTransform.offsetMax = Vector2.zero; Ui.Emphasize(_resultTitle);PixelUi.PixelShadow(_resultTitle);
            var podium = Ui.Text("Podium", panel, "🥈      🥇      🥉", 42, Ui.Gold); podium.rectTransform.anchorMin = new Vector2(.1f,.76f); podium.rectTransform.anchorMax = new Vector2(.9f,.87f); podium.rectTransform.offsetMin = podium.rectTransform.offsetMax = Vector2.zero;
            var list = Ui.Rect("Standings", panel); list.anchorMin = new Vector2(.06f,.15f); list.anchorMax = new Vector2(.94f,.75f); list.offsetMin = list.offsetMax = Vector2.zero; var v = list.gameObject.AddComponent<VerticalLayoutGroup>(); v.spacing=5; v.childControlHeight=true; v.childForceExpandHeight=true;
            _replayButton = Ui.Button("Replay", panel, "", Ui.Accent, () => _replay?.Invoke()); _replayButton.GetComponent<RectTransform>().anchorMin = new Vector2(.12f,.04f); _replayButton.GetComponent<RectTransform>().anchorMax = new Vector2(.48f,.13f); _replayButton.GetComponent<RectTransform>().offsetMin = _replayButton.GetComponent<RectTransform>().offsetMax = Vector2.zero;
            PixelUi.StyleButton(_replayButton,true);
            _menuButton = Ui.Button("Menu", panel, "", Ui.Secondary, () => _menu?.Invoke()); _menuButton.GetComponent<RectTransform>().anchorMin = new Vector2(.52f,.04f); _menuButton.GetComponent<RectTransform>().anchorMax = new Vector2(.88f,.13f); _menuButton.GetComponent<RectTransform>().offsetMin = _menuButton.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        }
        private static string L(string vi, string en) => Localization.Language == GameLanguage.Vietnamese ? vi : en;
    }
}
