using System;
using System.Collections.Generic;
using UnityEngine;

namespace TowerDefense.Gameplay
{
    /// <summary>
    /// Converts the active save slot (PlayerPrefs keys "S{slot}_...") to JSON and back,
    /// so progress can be uploaded to the backend and restored on another device.
    /// </summary>
    public static class TDCloudSave
    {
        [Serializable] class IntEntry { public string k; public int v; }
        [Serializable] class StrEntry { public string k; public string v; }
        [Serializable] class SaveDoc { public int version = 1; public List<IntEntry> ints = new(); public List<StrEntry> strs = new(); }

        static IEnumerable<string> IntKeys()
        {
            yield return "Exists";
            yield return "UnlockedStage";
            yield return "EndlessBestWave";
            yield return "BonusTestStars";
            yield return "TestSupportCh1";
            for (int s = 1; s <= 40; s++) yield return $"Stars_{s}";
            foreach (StarUpgradeType t in Enum.GetValues(typeof(StarUpgradeType))) yield return $"Upg_{t}";
            foreach (string id in TDProgressManager.AllEnemyIds) yield return $"Seen_{id}";
        }

        static readonly string[] StrKeys = { "EquippedHeroes", "EquippedSupports" };

        static string Key(string k) => $"S{TDProgressManager.ActiveSlot}_{k}";

        public static string Export()
        {
            var doc = new SaveDoc();
            foreach (var k in IntKeys())
                if (PlayerPrefs.HasKey(Key(k))) doc.ints.Add(new IntEntry { k = k, v = PlayerPrefs.GetInt(Key(k)) });
            foreach (var k in StrKeys)
                if (PlayerPrefs.HasKey(Key(k))) doc.strs.Add(new StrEntry { k = k, v = PlayerPrefs.GetString(Key(k)) });
            return JsonUtility.ToJson(doc);
        }

        /// <returns>number of values restored, -1 if the JSON is invalid.</returns>
        public static int Import(string json)
        {
            SaveDoc doc;
            try { doc = JsonUtility.FromJson<SaveDoc>(json); } catch { return -1; }
            if (doc == null) return -1;
            foreach (var e in doc.ints) PlayerPrefs.SetInt(Key(e.k), e.v);
            foreach (var e in doc.strs) PlayerPrefs.SetString(Key(e.k), e.v);
            PlayerPrefs.SetInt(Key("Exists"), 1);
            PlayerPrefs.Save();
            return doc.ints.Count + doc.strs.Count;
        }
    }
}
