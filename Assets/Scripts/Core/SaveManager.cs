using System;
using System.IO;
using UnityEngine;

namespace SevenYearPact.Core
{
    public static class SaveManager
    {
        private const string SettingsFile = "settings_v36.json";

        private static string GetSlotPath(int slot) =>
            Path.Combine(Application.persistentDataPath, $"seven_year_pact_slot_{slot}.json");

        private static void WriteAllTextAtomic(string path, string content)
        {
            string tmpPath = path + ".tmp";
            File.WriteAllText(tmpPath, content);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmpPath, path);
        }

        public static bool SaveGame(int slot, GameState state)
        {
            if (state == null) return false;
            try
            {
                state.saveVersion = 36;
                string json = JsonUtility.ToJson(state, false);
                WriteAllTextAtomic(GetSlotPath(slot), json);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to save slot {slot}: {ex.Message}");
                return false;
            }
        }

        public static GameState LoadGame(int slot)
        {
            string path = GetSlotPath(slot);
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path);
                var st = JsonUtility.FromJson<GameState>(json);
                return MigrateState(st);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to load slot {slot}: {ex.Message}");
                return null;
            }
        }

        public static bool HasSave(int slot) => File.Exists(GetSlotPath(slot));

        public static GameState MigrateState(GameState st)
        {
            if (st == null) return null;
            st.saveVersion = 36;
            if (st.abilities == null) st.abilities = new Abilities();
            if (st.peers == null) st.peers = new System.Collections.Generic.List<PeerMember>();
            if (st.rivals == null || st.rivals.Count == 0) st.rivals = GameConfig.CreateInitialRivals();
            if (st.schedule == null || st.schedule.Length != 7) st.schedule = new string[7];
            if (st.comeback == null) st.comeback = new ComebackState();
            if (st.soloProject == null) st.soloProject = new SoloProjectState();
            if (st.romance == null) st.romance = new RomanceState();
            if (st.romance.exposureChain == null) st.romance.exposureChain = new ExposureChainState();
            if (st.exRomance == null) st.exRomance = new ExRomanceState();
            if (st.pet == null) st.pet = new PetState();
            if (st.injuries == null) st.injuries = new System.Collections.Generic.List<string>();
            if (st.awardsWon == null) st.awardsWon = new System.Collections.Generic.List<AwardRecord>();
            if (st.entNews == null) st.entNews = new System.Collections.Generic.List<NewsItem>();
            if (st.bubbleMessages == null) st.bubbleMessages = new System.Collections.Generic.List<BubbleMessage>();
            if (st.logs == null) st.logs = new System.Collections.Generic.List<string>();
            if (st.timeline == null) st.timeline = new System.Collections.Generic.List<string>();

            st.health = Mathf.Clamp(st.health, 0f, 100f);
            st.energy = Mathf.Clamp(st.energy, 0f, 100f);
            st.mood = Mathf.Clamp(st.mood, 0f, 100f);
            st.stress = Mathf.Clamp(st.stress, 0f, 100f);
            st.loyalty = Mathf.Clamp(st.loyalty, 0f, 100f);
            st.publicFav = Mathf.Clamp(st.publicFav, 0f, 100f);
            st.sentiment = Mathf.Clamp(st.sentiment, 0f, 100f);
            st.companyEval = Mathf.Clamp(st.companyEval, 0f, 100f);
            return st;
        }

        public static AppSettingsData LoadSettings()
        {
            string path = Path.Combine(Application.persistentDataPath, SettingsFile);
            if (!File.Exists(path))
            {
                var def = new AppSettingsData();
                // Auto-tune default glass tier by hardware concurrency (4 cores or fewer -> smooth)
                def.glassQuality = SystemInfo.processorCount <= 4 ? "smooth" : "balanced";
                return def;
            }
            try
            {
                var s = JsonUtility.FromJson<AppSettingsData>(File.ReadAllText(path));
                return s ?? new AppSettingsData();
            }
            catch
            {
                return new AppSettingsData();
            }
        }

        public static void SaveSettings(AppSettingsData data)
        {
            if (data == null) return;
            try
            {
                string path = Path.Combine(Application.persistentDataPath, SettingsFile);
                WriteAllTextAtomic(path, JsonUtility.ToJson(data, false));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] Failed to save settings: {ex.Message}");
            }
        }
    }
}
