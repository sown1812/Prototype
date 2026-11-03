# Google Play store listing — English

Secondary language. Vietnamese (default): `listing-vi.md`.
Character counts in brackets are **measured**, not estimated (see the end of this file).

---

## ✅ App name settled — see `listing-vi.md` §0 for the full rationale

The old menu title **“ĐẤU TRƯỜNG CHIẾN THUẬT”** is Riot Games' official Vietnamese name for Teamfight
Tactics, so it could not be used as an app name in either locale. It has been replaced in the game itself
(`GameTitle.cs`). Genre wording (“auto battler”, “auto-chess”) is generic and safe.

App name settled 2026-11-03: **Pixel Beast Tactics** (19 chars, under the 30-char cap). Same name in
both locales. Package: `com.sonnn.pixelbeasttactics`. Rationale and rejected candidates: `listing-vi.md`.

---

## 1. App name (max 30 characters)

```
Pixel Beast Tactics
```

## 2. Short description (max 80 characters)

```
8-player auto battler. Build your team, pick the AI, watch it fight.
```
**(68 characters)**

Alternative:

```
Draft pixel heroes, choose the AI that controls them, auto-battle 7 rivals.
```
**(75 characters)**

## 3. Full description (max 4000 characters)

```
Buy champions, arrange them on a hex board, then watch your team fight on its own. You never control a single attack — you decide who plays, where they stand, and what they carry. The AI handles the rest.

Eight players, random matchups each round. Lose a fight and you lose health. The last player standing wins.

◆ WHAT MAKES THIS DIFFERENT: YOU CHOOSE THE AI

Most games in this genre hide their AI. Here you pick it from the menu, and the difference is visible:

• Fixed rules — the AI follows a simple rule set and always attacks whatever is closest. Predictable, good for learning the game.
• Role-based scoring — each champion acts according to its role. Ranged units back away when something closes in; tanks step forward to shield the carry.
• Reinforcement learning — the AI was trained over thousands of simulated matches and worked out its own tactics rather than following hand-written rules.

Switch the AI level, replay the same team, and watch the fight unfold differently.

◆ CONTENT

• 30 champions, each with its own ability
• 12 origins and classes, stacking at 2 / 4 / 6 units
• 20 items, crafted from components
• Merge three copies of a champion to star it up
• Monster rounds that drop items and gold
• An economy with interest and win/loss streaks — hoard or spend, your call

◆ PLAY IT YOUR WAY

• Full offline play against bots, no connection needed
• No prep timer against bots — take as long as you like
• Three bot difficulty levels
• Pause, save and quit mid-match, pick it up later
• Fast-forward ×2 or skip the fight entirely
• A built-in guide covering every champion, item, origin and class
• Full Vietnamese and English, switchable at any time

◆ FAIR PLAY

• No ads
• No in-app purchases
• No personal data collected during offline play

Pixel art, landscape orientation, roughly 20–30 minutes per match.

An 8-player online mode is in development and will arrive in a later update.
```

⚠️ Keep the final line while online play is not shipped. `ROADMAP_TFT.md` still lists the `wss://` server
deployment as `[ ]`, so the store page must not imply online play works.

---

## 4. Screenshots — ✅ selected (2026-11-03)

The upload set lives in **`Store/screenshots/en/`** (Vietnamese: `Store/screenshots/vi/`), 8 images each,
1920 × 1080 PNG. Filenames are numbered in **the exact order they must be uploaded to Play**.

Selected and validated by `python Tools/Art/pick_store_screenshots.py`, which pulls from the
`TftPreviewTests` output in `.utmp/tft-screens/1920x1080/` and checks Play's limits (short side ≥ 320 px,
long side ≤ 3840 px, landscape, ≤ 8 MB).

| # | File | Suggested caption (if a framed version is produced) |
|---|---|---|
| 1 | `01-combat.png` | **Then watch your team fight on its own** |
| 2 | `02-prep-mid.png` | **Buy, position, combine items** |
| 3 | `03-drag-champion.png` | **Drag and drop to build your board** |
| 4 | `04-bubble-champion.png` | **Inspect any champion's stats and ability** |
| 5 | `05-combat-details.png` | **See per-champion damage after the round** |
| 6 | `06-result.png` | **8 players, one winner** |
| 7 | `07-banner-pve.png` | **Win a round, take items and gold** |
| 8 | `08-spectate.png` | **Scout any opponent's board at any time** |

The first two carry the most weight — most viewers only glance at those.

**Why there is no main-menu or splash shot:** both screens print the game title, and the captures were
taken before the rename, so they still show the old infringing title. Re-run `TftPreviewTests` and add
`menu` to `SHOTS` in the script if those screens are wanted.

---

## 5. Feature graphic brief — 1024 × 500, PNG/JPG, no alpha

Play crops this aggressively in some layouts, so keep anything important away from the edges.

| Zone | Contents |
|---|---|
| Background | Pixel arena at a slight angle, night-blue `#11151c` → `#1d2732`, faint hexes underneath |
| Left (0–45%) | Game name, bold pixel type in gold `#e0b341` with a 3 px dark outline. **Must stay readable when scaled to 320 px wide** → at least 90 px type in the source |
| Centre (45–75%) | Three or four pixel champions lined up on a plinth, large, with drop shadows |
| Right (75–100%) | Keep clear, lighting effects only — this band is what gets cropped |
| Never include | Small type, shrunken screenshots, store badges, borders near the edges |

Optional tagline: **“Pick the AI. Build the team. Watch it fight.”** — short, at least 40 px type.

## 6. Icon brief — 512 × 512, 32-bit PNG, no transparency

Play rounds the corners itself, so **fill the whole square** and do not pre-round it.

| Requirement | Contents |
|---|---|
| Subject | **One** pixel champion facing forward, head and shoulders filling ≈ 70% of the frame |
| Background | A solid hex in gold `#e0b341` or blue `#1d2732`, strongly contrasting with the subject |
| Outline | An 8–12 px dark outline around the subject so it reads on any wallpaper |
| Text | **None.** At 48 px, text becomes a smudge |
| Required check | Scaled to **48 × 48**, the creature must still be recognisable |
| Export to | `Store/app_icon.png` |

Use the **same champion** for the icon and the feature graphic so the app stays recognisable as users move
between Play surfaces.

---

## 7. Re-checking counts

```bash
python -c "print(len('8-player auto battler. Build your team, pick the AI, watch it fight.'))"
```

Full description is currently **1919 / 4000 characters**, leaving plenty of room.
If you insert the real game name into the short description, **count it again**.
