using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SevenYearPact.Core;

namespace SevenYearPact.Simulation
{
    public static class PeerRomanceEngine
    {
        public static List<PeerMember> GenerateRandomPeers(string playerMbti, int count = 4)
        {
            var usedNames = new HashSet<string>();
            var list = new List<PeerMember>();
            for (int i = 0; i < count; i++)
            {
                string n = GameConfig.PeerFirstNames[Random.Range(0, GameConfig.PeerFirstNames.Length)];
                int guard = 0;
                while (usedNames.Contains(n) && guard++ < 20)
                    n = GameConfig.PeerFirstNames[Random.Range(0, GameConfig.PeerFirstNames.Length)];
                usedNames.Add(n);

                string mbti = GameConfig.MbtiPool[Random.Range(0, GameConfig.MbtiPool.Length)];
                list.Add(new PeerMember
                {
                    name = n,
                    role = GameConfig.PeerRoles[i % GameConfig.PeerRoles.Length],
                    personality = GameConfig.PeerPersonalities[Random.Range(0, GameConfig.PeerPersonalities.Length)],
                    mbti = mbti,
                    affinity = Random.Range(42, 58),
                    popularity = Random.Range(42, 62),
                    compat = ComputeCompat(playerMbti, mbti),
                    storyStage = 0,
                    isTeammate = true,
                    departed = false,
                    weeklyNote = "在练习室抠细节"
                });
            }
            return list;
        }

        public static int ComputeCompat(string a, string b)
        {
            if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b) || a.Length < 4 || b.Length < 4) return 72;
            int score = 62;
            if (a[1] == b[1]) score += 12; // N/S alignment
            if (a[2] == b[2]) score += 10; // F/T alignment
            if (a[0] != b[0]) score += 8;  // E/I complementarity
            if (a[3] != b[3]) score += 4;
            return Mathf.Clamp(score, 52, 98);
        }

        public static bool IsAdultRomanceAllowed(GameState st, AppSettingsData settings)
        {
            if (st == null || settings == null || !settings.matureRomance) return false;
            int pAge = st.romance != null && st.romance.partnerAge > 0 ? st.romance.partnerAge : Mathf.Max(st.PlayerAge, 19);
            return st.PlayerAge >= 18 && pAge >= 18;
        }

        public static (int lv, string name) GetRomanceStage(GameState st, AppSettingsData settings)
        {
            var r = st?.romance;
            if (r == null || r.status != "dating") return (0, "单身");
            bool adultOk = IsAdultRomanceAllowed(st, settings);
            if (adultOk && r.affection >= 85f && r.intimacy >= 75f) return (4, "秘密同居");
            if (r.affection >= 68f && r.intimacy >= 52f) return (3, "深度热恋");
            if (r.affection >= 45f && r.intimacy >= 30f) return (2, "稳定交往");
            return (1, "心动暧昧");
        }

        public static void UpdatePeersWeekly(GameState st)
        {
            if (st.peers == null) return;
            string[] notes = { "在练舞室加练", "发了超甜自拍", "录制团综笑翻全场", "深夜练高音", "买了奶茶请大家喝" };
            foreach (var p in st.peers)
            {
                if (p.departed) continue;
                int delta = Random.Range(-2, 4);
                p.popDelta = delta;
                p.popularity = Mathf.Clamp(p.popularity + delta, 18f, 98f);
                p.weeklyNote = notes[Random.Range(0, notes.Length)];
            }
        }

        public static string ConfessToPeer(GameState st, string peerName)
        {
            if (st == null || st.stage < 2) return "出道后才开放恋爱线";
            if (st.romance.status == "dating") return "当前已有恋人，请先处理现有关系";
            var p = st.peers.FirstOrDefault(x => x.name == peerName && !x.departed);
            if (p == null) return "未找到该队友";
            if (p.affinity < 78f || p.compat < 70) return $"需好感≥78且相性≥70%（当前好感{Mathf.RoundToInt(p.affinity)} / 相性{p.compat}%）";

            string[] styles = { "浪漫型", "热烈型", "克制型" };
            st.romance = new RomanceState
            {
                status = "dating",
                partnerType = "队内恋人",
                partnerName = p.name,
                affection = 65f,
                intimacy = 35f,
                longing = 25f,
                trust = 72f,
                exposureRisk = 8f,
                dateCount = 1,
                startWeek = st.week,
                partnerAge = Mathf.Max(18, st.PlayerAge),
                style = styles[Random.Range(0, styles.Length)],
                isTeammate = true,
                exposureChain = new ExposureChainState()
            };
            st.mood = Mathf.Clamp(st.mood + 15f, 0f, 100f);
            st.timeline.Insert(0, $"💗 {GameConfig.FormatDate(st.week)} 与队友 {p.name} 互诉心意，开启秘密队内恋情");
            return $"💗 告白成功！与 {p.name} 成为秘密恋人";
        }

        public static string DatePartner(GameState st, string mode)
        {
            var r = st?.romance;
            if (r == null || r.status != "dating") return "当前未恋爱";

            if (mode == "cover")
            {
                if (r.lastCoverWeek == st.week) return "本周已做过反狗仔公关";
                if (st.cash < 2500) return "现金不足 ₩2,500";
                st.cash -= 2500;
                r.lastCoverWeek = st.week;
                r.exposureRisk = Mathf.Clamp(r.exposureRisk - 24f, 0f, 100f);
                return "🛡️ 反狗仔掩护生效，曝光风险 -24%";
            }

            if (r.lastDateWeek == st.week) return "本周已与恋人约会过啦";

            if (mode == "trip")
            {
                if (r.tripCooldown > 0) return $"海外度假冷却中（剩余 {r.tripCooldown} 周）";
                if (st.cash < 6000) return "现金不足 ₩6,000";
                st.cash -= 6000;
                r.lastDateWeek = st.week;
                r.tripCooldown = 4;
                r.dateCount++;
                r.affection = Mathf.Clamp(r.affection + 18f, 0f, 100f);
                if (!r.isPublic) r.exposureRisk = Mathf.Clamp(r.exposureRisk + 2f, 0f, 100f);
                st.mood = Mathf.Clamp(st.mood + 18f, 0f, 100f);
                st.health = Mathf.Clamp(st.health + 8f, 0f, 100f);
                st.stress = Mathf.Clamp(st.stress - 18f, 0f, 100f);
                return $"✈️ 与 {r.partnerName} 匿名海外度假，身心满血治愈（4周冷却）";
            }

            r.lastDateWeek = st.week;
            r.dateCount++;
            r.affection = Mathf.Clamp(r.affection + 10f, 0f, 100f);
            r.longing = Mathf.Clamp(r.longing - 15f, 0f, 100f);
            if (!r.isPublic) r.exposureRisk = Mathf.Clamp(r.exposureRisk + 4f, 0f, 100f);
            st.mood = Mathf.Clamp(st.mood + 10f, 0f, 100f);
            st.stress = Mathf.Clamp(st.stress - 8f, 0f, 100f);
            return $"🌙 与 {r.partnerName} 深夜私密约会，甜蜜度 +10";
        }

        public static string ToggleProtection(GameState st, AppSettingsData settings)
        {
            if (st == null || st.romance.status != "dating" || !IsAdultRomanceAllowed(st, settings))
                return "需开启 18+ 成年向开关且双方 ≥18 岁";
            st.romance.protection = !st.romance.protection;
            string bonus = "";
            if (st.romance.protection && !st.romance.protectionTrustGiven)
            {
                st.romance.protectionTrustGiven = true;
                st.romance.trust = Mathf.Clamp(st.romance.trust + 3f, 0f, 100f);
                bonus = "（首次开启信任 +3）";
            }
            return st.romance.protection ? $"🛡️ 已开启防护提醒{bonus}" : "已关闭防护提醒";
        }
    }
}
