using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Game.Logic.Tft;
using UnityEngine;

namespace Game.View.Tft
{
    [Serializable]
    public sealed class TftSavedCommand
    {
        public string kind;
        public int[] args;
        public TftSavedCommand(string kind, params int[] args) { this.kind = kind; this.args = args; }
    }

    [Serializable]
    public sealed class TftOfflineSaveData
    {
        public int version = 2;
        public string rules;
        public string model;
        public int seed;
        public int difficulty;
        public int brain;
        public int prepSeconds;
        public string avatar;
        public List<TftSavedCommand> commands = new List<TftSavedCommand>();
    }

    /// <summary>
    /// Crash-safe offline continuation through deterministic action replay. The journal contains no rules:
    /// it recreates the match from its seed and submits the same successful shop actions in order.
    /// </summary>
    public static class TftOfflineSave
    {
        private const string FileName = "tft-offline-save.json";
        private static string PathName => Path.Combine(Application.persistentDataPath, FileName);
        private static string BackupName => PathName + ".bak";
        public static bool Exists => File.Exists(PathName) || File.Exists(BackupName);

        public static TftOfflineSaveData Create(int seed, BotDifficulty difficulty, BrainKind brain, int prepSeconds, string avatar, string modelHash = null)
        {
            var data = new TftOfflineSaveData { rules=TftRules.RulesVersion, model=brain == BrainKind.Rl ? modelHash ?? "" : "",
                seed=seed, difficulty=(int)difficulty, brain=(int)brain, prepSeconds=prepSeconds, avatar=avatar ?? "knight" };
            Write(data); return data;
        }

        public static void Append(TftOfflineSaveData data, TftSavedCommand command)
        {
            if (data == null || command == null) return;
            data.commands.Add(command); Write(data);
        }

        public static bool TryLoad(out TftOfflineSaveData data, string modelHash = null)
        {
            data = Read(PathName);
            if (Compatible(data, modelHash)) return true;
            data = Read(BackupName);
            if (Compatible(data, modelHash)) return true;
            data = null;
            if (Exists) Clear();
            return false;
        }

        public static string PolicyHash(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(json));
                var text = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash) text.Append(value.ToString("x2"));
                return text.ToString();
            }
        }

        private static bool Compatible(TftOfflineSaveData data, string modelHash)
        {
            if (data == null || data.version != 2 || data.seed == 0 || data.commands == null || data.rules != TftRules.RulesVersion) return false;
            return (BrainKind)data.brain != BrainKind.Rl || (!string.IsNullOrEmpty(modelHash) && data.model == modelHash);
        }

        public static void Clear()
        {
            TryDelete(PathName); TryDelete(BackupName);
        }

        private static void Write(TftOfflineSaveData data)
        {
            try
            {
                string json = JsonUtility.ToJson(data);
                if (File.Exists(PathName)) File.Copy(PathName, BackupName, true);
                File.WriteAllText(PathName, json);
            }
            catch (Exception e) { Debug.LogWarning("Could not save offline TFT match: " + e.Message); }
        }

        private static TftOfflineSaveData Read(string path)
        {
            try { return File.Exists(path) ? JsonUtility.FromJson<TftOfflineSaveData>(File.ReadAllText(path)) : null; }
            catch (Exception e) { Debug.LogWarning("Could not read offline TFT match: " + e.Message); return null; }
        }
        private static void TryDelete(string path) { try { if (File.Exists(path)) File.Delete(path); } catch (Exception e) { Debug.LogWarning(e.Message); } }

        public static bool Replay(TftMatch match, TftOfflineSaveData data)
        {
            if (match == null || data == null) return false;
            foreach (TftSavedCommand command in data.commands)
            {
                if (!ReplayOne(match, command)) return false;
            }
            return match.Phase == TftPhase.Prep;
        }

        private static bool ReplayOne(TftMatch match, TftSavedCommand c)
        {
            int[] a = c.args ?? Array.Empty<int>();
            TftShop shop = match.ShopFor(0);
            if (c.kind == "round") return match.EndPrep() != null && match.FinishRound() != null && match.Phase == TftPhase.Prep;
            ShopResult result;
            switch (c.kind)
            {
                case "buy": result = a.Length >= 1 ? shop.Buy(a[0]) : null; break;
                case "reroll": result = shop.Reroll(); break;
                case "xp": result = shop.BuyXp(); break;
                case "lock": result = shop.ToggleLock(); break;
                case "sell": result = a.Length >= 3 ? shop.Sell(Decode(a,0)) : null; break;
                case "move": result = a.Length >= 6 ? shop.Move(Decode(a,0), Decode(a,3)) : null; break;
                case "equip": result = a.Length >= 4 ? shop.Equip(a[0], Decode(a,1)) : null; break;
                default: return false;
            }
            return result != null && result.Ok;
        }

        public static int[] LocationArgs(Location location) => location.Kind == LocationKind.Bench
            ? new[] { 0, location.Index, 0 }
            : new[] { 1, location.Cell.Col, location.Cell.Row };

        private static Location Decode(int[] values, int offset) => values[offset] == 0
            ? Location.Bench(values[offset+1])
            : Location.Board(new Cell(values[offset+1], values[offset+2]));
    }
}
