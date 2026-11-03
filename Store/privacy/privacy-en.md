# Privacy Policy — `Pixel Beast Tactics`

**Last updated:** 3 November 2026
**App:** `Pixel Beast Tactics` (Android, package `com.sonnn.pixelbeasttactics`)
**Contact:** sown0888228563@gmail.com

> Every claim in this document is traceable to source code. The `file:line` citations sit in blockquotes after
> each section and do **not** appear on the public page (`index.html`) — they exist so maintainers can re-verify.

---

## 1. Short version

- Playing **offline against bots**: the app **collects nothing and sends nothing**. Everything stays on your device.
- Playing **online**: the app sends the server a **display name you choose** and a **random code** it generates
  so your ranking can be tracked.
- **No ads.** **No third-party analytics SDKs.** **No player-to-player chat.**
- The app **never requests** your location, contacts, camera, microphone, photos or files.
- We **do not sell or share** your data with third parties.

---

## 2. What we collect

### 2.1 Stored on your device, never sent

| Data | Purpose |
|---|---|
| Sound volume, language (Vietnamese/English), bot difficulty, AI level, prep timer, replay speed, AI overlay, avatar | Remember your preferences between sessions |
| Your in-progress offline match | Enable the "Continue match" button |
| The display name you typed | Pre-fill the name field next time |
| A random profile code (`Online.Profile`) | Generated **once per device**; lets the server recognise you when playing online |
| A reconnect token (`Online.Token`) | Rejoin the same match if your connection drops |

All of this lives in the app's private storage on your device. **Uninstalling the app deletes all of it.**

> `Assets/_Game/Scripts/Online/OnlineSession.cs:17-18` (storage key names) ·
> `OnlineSession.cs:173-190` (the profile code is a random `Guid.NewGuid()`, generated once and then reused) ·
> `Assets/_Game/Scripts/View/OnlineMenuView.cs:12` (display name)

**The profile code is a random string, not a device identifier.** It is not your IMEI, not the Android ID,
not an advertising ID, and it cannot be correlated with any other app.

### 2.2 Sent to the server — only when you play online

If and only if you choose to play online, the app sends:

| Data | Purpose |
|---|---|
| The display name you chose | Shown to the other players in your match |
| The random profile code | So the server credits ranking points to the right profile |
| The reconnect token | So you can rejoin a match in progress |
| Your in-match actions (buy, sell, place units, reroll…) | To run the match |

> `Assets/_Game/Scripts/Net/TftProtocol.cs:15` (the `hello` packet carries `name`, `token`, `profile`)

### 2.3 What the server stores

**Ranking profile** — written to files on the server:

| Field | Contents |
|---|---|
| Public id | The **first 10 characters of the SHA-256 hash** of the profile code you send. The server **does not store the original code.** |
| Display name | Exactly the name you chose |
| Rating, games played, first places, top-two finishes, last played (UTC) | Leaderboard and matchmaking |

> `Server/GameServer/ProfileStore.cs:9-19` (fields) · `ProfileStore.cs:11` (public id is the first 10 chars of
> SHA-256) · `ProfileStore.cs:200-201` (stored in `profiles.json` and `history.json`)

**Match telemetry** — one JSON line per finished match, used for game balancing and the AI research part of
this university project. Each line contains: room id, whether the room was private, seed, number of rounds,
AI level, number of human players, finish time, and per seat: **seat number**, whether it was a bot, placement,
level, and the final list of champions and traits.

**No names and no profile codes appear in this log** — only seat numbers within the room.

> `Server/GameServer/Telemetry.cs:7-10` (code comment: "no names or profile keys are written – only the seat id
> in the room") · `Server/GameServer/TftRoom.cs:554-563` and `TftRoom.cs:578-586` (full field list, no name field) ·
> `Server/GameServer/Program.cs:26` (on by default; operators disable it with `--no-telemetry` or `TELEMETRY=0`)

---

## 3. What we do NOT collect

The app never requests or reads: location, contacts, calendar, camera, microphone, photos, files, installed
app list, phone number, email address, advertising id or device id.

**No ads and no third-party analytics SDKs** (no AdMob, Firebase, AppsFlyer, GameAnalytics, Adjust or
Facebook SDK anywhere in the project).

> We audited `Packages/manifest.json` and all of `Assets/` — none of those packages or their code are present.
> `Packages/manifest.json:43` lists `com.unity.modules.unityanalytics`, but that is a **built-in Unity module
> present in every project**, and no code under `Assets/` calls `UnityEngine.Analytics`.
> ⚠️ Before release, re-confirm on the real build: check Project Settings → Services and verify Unity Analytics /
> Unity Gaming Services are **off**, then fill in the Data Safety form accordingly.

**No player-to-player chat.** There is no chat channel in the protocol or the server, so there is no
user-generated content to store or moderate.

> We audited all of `Server/GameServer/*.cs`: no `chat`, `ChatMessage` or equivalent command exists.

---

## 4. Sharing

We **do not sell, rent or share** your data with third parties. Data stays on servers operated by the
development team, used only to run the game and for this project's AI research.

Data is transmitted over an encrypted connection (WebSocket over TLS, `wss://`) once the public server is
deployed.

> ⚠️ As of this update, **the online server is not yet publicly deployed.** The closed-testing release is
> **offline play against bots**, so in practice no data leaves the device at all.
> This section describes the behaviour once online play is enabled.

---

## 5. Retention

- **On your device:** until you clear the app's data or uninstall it.
- **On the server:** `<DECISION REQUIRED — see section 8>`

---

## 6. Your choices

- **Delete local data:** uninstall the app, or go to Android Settings → Apps → `Pixel Beast Tactics` → Clear data.
  This also deletes the profile code, so the next time you play online you receive a fresh profile and the
  old ranking is no longer associated with you.
- **Delete server data:** email **sown0888228563@gmail.com**. Because we store no email address or any other
  contact detail for you, please include the **display name** you used so we can find the right profile.
  `<DECISION REQUIRED — see section 8>`

---

## 7. Children

This app is intended for people aged **13 and over** and is **not directed at children**. We do not knowingly
collect data from children under 13. If you believe your child has sent us data, email us and we will delete it.

---

## 8. Open items to settle before release

The source code cannot answer the following. The operator must decide and fill them in. Do not guess.

1. **Server-side retention period.** `ProfileStore` overwrites `profiles.json`/`history.json` with no
   time-based deletion; `TelemetryWriter` writes daily files (`tft-games-YYYYMMDD.jsonl`) and never prunes them.
   In other words, **the current default is indefinite retention.** Either commit to a figure (e.g. 12 months)
   and implement it, or state plainly in the policy that retention is indefinite.
2. **Deletion request procedure.** There is currently no code path to delete a single profile. Either define a
   manual procedure (who receives the email, how deletion is performed, within what time) or implement one.
3. **Server location** (country / provider) — needed for a cross-border transfer statement, if applicable.
~~4. Final game name and package name.~~ **Settled 2026-11-03:** `Pixel Beast Tactics` / `com.sonnn.pixelbeasttactics`.
