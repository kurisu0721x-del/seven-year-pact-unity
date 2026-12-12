using System;
using System.Collections.Generic;
using UnityEngine;

namespace SevenYearPact.Core
{
    public static class GameConfig
    {
        public struct AgencyDef
        {
            public string Id, Name, Tag;
            public int StartCash, StartDebt;
            public float StartSplit;
        }

        public struct ConceptDef
        {
            public string Id, Name, Desc;
        }

        public struct ActionDef
        {
            public string Id, Label, Icon;
            public float EnergyCost, StressDelta, HealthDelta, MoodDelta;
        }

        public struct PetSpeciesDef
        {
            public string Id, Ico, Label, DefaultName;
        }

        public static readonly AgencyDef[] Agencies =
        {
            new AgencyDef { Id = "sm", Name = "SM 璀璨企划", Tag = "声乐豪门", StartCash = 8000, StartDebt = 28000, StartSplit = 0.28f },
            new AgencyDef { Id = "jyp", Name = "JYP 活力工坊", Tag = "舞台团魂", StartCash = 7500, StartDebt = 22000, StartSplit = 0.32f },
            new AgencyDef { Id = "mid", Name = "星曜娱乐", Tag = "中坚黑马", StartCash = 6000, StartDebt = 18000, StartSplit = 0.35f },
            new AgencyDef { Id = "small", Name = "微光独立社", Tag = "高分成逆袭", StartCash = 4500, StartDebt = 10000, StartSplit = 0.42f }
        };

        public static readonly ConceptDef[] Concepts =
        {
            new ConceptDef { Id = "y2k", Name = "Y2K 复古清纯", Desc = "轻快洗脑旋律，国民度拉满" },
            new ConceptDef { Id = "girlcrush", Name = "Girl Crush 暗黑酷飒", Desc = "刀群舞炸场，死忠粘性极强" },
            new ConceptDef { Id = "cyber", Name = "赛博未来美学", Desc = "视觉概念前卫，海外热度飙升" },
            new ConceptDef { Id = "dream", Name = "梦幻仙气芭蕾", Desc = "氛围感神图频出，站姐最爱" },
            new ConceptDef { Id = "band", Name = "流行摇滚乐队风", Desc = "全开麦实力圈粉，音源长尾稳" }
        };

        public static readonly ActionDef[] ScheduleActions =
        {
            new ActionDef { Id = "vocal", Label = "声乐特训", Icon = "🎤", EnergyCost = 14, StressDelta = 6, HealthDelta = -1.5f, MoodDelta = -1 },
            new ActionDef { Id = "dance", Label = "刀群舞练", Icon = "💃", EnergyCost = 16, StressDelta = 6, HealthDelta = -2.2f, MoodDelta = -1 },
            new ActionDef { Id = "stage", Label = "表情舞台", Icon = "✨", EnergyCost = 13, StressDelta = 5, HealthDelta = -1.2f, MoodDelta = 1 },
            new ActionDef { Id = "compose", Label = "词曲创作", Icon = "🎹", EnergyCost = 11, StressDelta = 4, HealthDelta = -0.5f, MoodDelta = 2 },
            new ActionDef { Id = "variety", Label = "综艺网感", Icon = "🎬", EnergyCost = 12, StressDelta = 4, HealthDelta = -0.8f, MoodDelta = 3 },
            new ActionDef { Id = "pilates", Label = "普拉提塑形", Icon = "🧘", EnergyCost = 9, StressDelta = -3, HealthDelta = 2.5f, MoodDelta = 4 },
            new ActionDef { Id = "rest", Label = "深度休养", Icon = "🛌", EnergyCost = -26, StressDelta = -14, HealthDelta = 6.5f, MoodDelta = 10 }
        };

        public static readonly PetSpeciesDef[] PetSpecies =
        {
            new PetSpeciesDef { Id = "cat", Ico = "🐱", Label = "布偶猫", DefaultName = "奶糖" },
            new PetSpeciesDef { Id = "dog", Ico = "🐶", Label = "小柴犬", DefaultName = "团子" },
            new PetSpeciesDef { Id = "bunny", Ico = "🐰", Label = "垂耳兔", DefaultName = "麻薯" }
        };

        public static readonly string[] PeerFirstNames =
            { "智秀", "采源", "敏智", "雪允", "瑞妍", "宥真", "美延", "娜琏", "礼志", "宁宁", "夏琳", "恩彩", "昭熙", "诗恩" };
        public static readonly string[] PeerRoles =
            { "主唱", "主舞", "门面", "全能Ace", "主Rap" };
        public static readonly string[] PeerPersonalities =
            { "温柔治愈", "热血努力", "傲娇猫系", "冷静理智", "元气开心果" };
        public static readonly string[] MbtiPool =
            { "ENFP", "INFJ", "ENTJ", "ISFP", "ESFJ", "INTP", "ENFJ", "ISTJ" };

        public static List<RivalGroup> CreateInitialRivals()
        {
            var raw = new (string n, string a, string c, float p, float d, float s, float b, float f)[]
            {
                ("aespa", "SM", "cyber", 92, 6, 8, 7, 6),
                ("IVE", "Starship", "dream", 91, 8, 6, 8, 5),
                ("NewJeans", "ADOR", "y2k", 90, 9, 5, 9, 4),
                ("LE SSERAFIM", "Source", "girlcrush", 88, 5, 6, 7, 8),
                ("(G)I-DLE", "Cube", "band", 87, 8, 5, 6, 5),
                ("BLACKPINK", "YG", "girlcrush", 96, 7, 9, 10, 9),
                ("TWICE", "JYP", "y2k", 89, 5, 9, 7, 6),
                ("ITZY", "JYP", "girlcrush", 81, 2, 4, 4, 7),
                ("NMIXX", "JYP", "band", 80, 4, 5, 3, 6),
                ("ILLIT", "BELIFT", "dream", 84, 7, 4, 6, 5),
                ("BABYMONSTER", "YG", "girlcrush", 83, 4, 6, 5, 7),
                ("KISS OF LIFE", "S2", "girlcrush", 79, 5, 3, 5, 7),
                ("STAYC", "HighUp", "y2k", 76, 4, 3, 4, 3),
                ("Red Velvet", "SM", "dream", 85, 6, 5, 6, 5),
                ("fromis_9", "Pledis", "y2k", 74, 4, 2, 3, 5),
                ("tripleS", "MODHAUS", "cyber", 75, 2, 5, 4, 4),
                ("FIFTY FIFTY", "ATTRAKT", "dream", 73, 6, 2, 3, 2),
                ("QWER", "Tamago", "band", 78, 7, 2, 4, 3)
            };

            var list = new List<RivalGroup>(raw.Length);
            foreach (var r in raw)
            {
                list.Add(new RivalGroup
                {
                    name = r.n,
                    agency = r.a,
                    concept = r.c,
                    pop = r.p,
                    nextCb = UnityEngine.Random.Range(4, 28),
                    activity = r.p >= 90 ? "promo" : "hiatus",
                    status = r.p >= 88 ? "peak" : "active",
                    biasDigital = r.d,
                    biasSales = r.s,
                    biasBrand = r.b,
                    biasFancam = r.f
                });
            }
            return list;
        }

        public static string FormatDate(int week)
        {
            var start = new DateTime(2025, 3, 3);
            var dt = start.AddDays((Mathf.Max(1, week) - 1) * 7);
            return $"{dt:yyyy年MM月dd日} · W{week:000}";
        }

        public static string FormatMoney(int amount)
        {
            if (Mathf.Abs(amount) >= 10000) return $"₩{amount / 1000f:0.0}k";
            return $"₩{amount:N0}";
        }

        public static string FormatNum(int n)
        {
            if (n >= 1000000) return $"{n / 1000000f:0.00}M";
            if (n >= 10000) return $"{n / 10000f:0.0}万";
            return n.ToString("N0");
        }
    }
}
