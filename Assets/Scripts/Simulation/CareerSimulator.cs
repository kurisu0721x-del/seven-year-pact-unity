using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SevenYearPact.Core;

namespace SevenYearPact.Simulation
{
    public class WeekResult
    {
        public string Summary;
        public string ModalTitle;
        public string ModalBody;
        public List<(string label, string hint, Action act)> ModalChoices;
        public bool HasModal => !string.IsNullOrEmpty(ModalTitle);
    }

    public static class CareerSimulator
    {
        public static GameState CreateNewGame(string name, string groupName, string agencyId, string mbti, int birthYear = 2007)
        {
            var ag = GameConfig.Agencies.FirstOrDefault(a => a.Id == agencyId);
            if (string.IsNullOrEmpty(ag.Id)) ag = GameConfig.Agencies[2];

            var st = new GameState
            {
                name = string.IsNullOrWhiteSpace(name) ? "林星晚" : name.Trim(),
                groupName = string.IsNullOrWhiteSpace(groupName) ? "ASTRALIS" : groupName.Trim(),
                fandomName = "STARLIGHT",
                agencyId = ag.Id,
                agencyName = ag.Name,
                mbti = string.IsNullOrEmpty(mbti) ? "ENFP" : mbti,
                birthYear = birthYear,
                cash = ag.StartCash,
                debt = ag.StartDebt,
                split = ag.StartSplit,
                rivals = GameConfig.CreateInitialRivals(),
                peers = PeerRomanceEngine.GenerateRandomPeers(mbti, 4),
                marketTrend = GameConfig.Concepts[UnityEngine.Random.Range(0, GameConfig.Concepts.Length)].Id
            };

            st.bubbleMessages.Add(new BubbleMessage
            {
                sender = "心动讯号系统",
                text = "欢迎开通 HeartSignal！每周营业可累积连续天数与订阅分成，断更会掉忠诚哦。",
                isPlayer = false
            });
            st.entNews.Add(new NewsItem
            {
                tag = "行业",
                cred = "官方",
                title = $"【新星启航】{st.agencyName} 公布新一代女团企划，练习生 {st.name} 引发关注",
                body = "业内预测明年女团市场竞争将空前激烈，谁能率先破圈拭目以待。",
                week = 1,
                impact = 2
            });
            st.timeline.Add($"✨ {GameConfig.FormatDate(1)} 签约 {st.agencyName}，开启七年星契之旅");
            return st;
        }

        public static void ApplySchedulePreset(GameState st, string preset)
        {
            string[] days = preset switch
            {
                "vocal" => new[] { "vocal", "vocal", "stage", "compose", "pilates", "rest", "rest" },
                "dance" => new[] { "dance", "dance", "stage", "pilates", "variety", "rest", "rest" },
                "chill" => new[] { "vocal", "dance", "pilates", "variety", "rest", "rest", "rest" },
                _ => new[] { "vocal", "dance", "stage", "variety", "pilates", "rest", "rest" }
            };
            for (int i = 0; i < 7; i++) st.schedule[i] = days[i];
        }

        public static WeekResult ExecuteWeek(GameState st, AppSettingsData settings)
        {
            var res = new WeekResult();
            if (st == null || st.ended) return res;

            var summary = new List<string>();
            int vocalDays = 0, danceDays = 0, stageDays = 0;
            bool injured = st.injuries.Count > 0;
            float injMult = injured ? 0.55f : 1.0f;

            // 1. Execute 7-day schedule
            for (int i = 0; i < 7; i++)
            {
                string actId = string.IsNullOrEmpty(st.schedule[i]) ? "rest" : st.schedule[i];
                var def = GameConfig.ScheduleActions.FirstOrDefault(a => a.Id == actId);
                if (string.IsNullOrEmpty(def.Id)) def = GameConfig.ScheduleActions[6];

                st.energy = Mathf.Clamp(st.energy - def.EnergyCost, 0f, 100f);
                st.stress = Mathf.Clamp(st.stress + def.StressDelta, 0f, 100f);
                st.health = Mathf.Clamp(st.health + def.HealthDelta, 0f, 100f);
                st.mood = Mathf.Clamp(st.mood + def.MoodDelta, 0f, 100f);

                float gain = UnityEngine.Random.Range(0.75f, 1.35f) * injMult;
                if (actId == "vocal") { st.abilities.vocal = Mathf.Clamp(st.abilities.vocal + gain, 0, 100); vocalDays++; }
                else if (actId == "dance") { st.abilities.dance = Mathf.Clamp(st.abilities.dance + gain, 0, 100); danceDays++; }
                else if (actId == "stage") { st.abilities.stage = Mathf.Clamp(st.abilities.stage + gain, 0, 100); stageDays++; }
                else if (actId == "compose") st.abilities.compose = Mathf.Clamp(st.abilities.compose + gain * 0.9f, 0, 100);
                else if (actId == "variety") st.abilities.variety = Mathf.Clamp(st.abilities.variety + gain, 0, 100);
                else if (actId == "pilates") st.figure = Mathf.Clamp(st.figure + 1.8f, 0, 100);
            }

            // 2. Overwork injury detection (v3.3 #9)
            CheckOverwork(st, vocalDays, ref st.overworkVocal, "声带小结", summary);
            CheckOverwork(st, danceDays, ref st.overworkDance, "膝盖劳损", summary);
            CheckOverwork(st, stageDays, ref st.overworkStage, "腰肌劳损", summary);

            // 3. Weekly cooldown ticks & resets
            st.socialActsLeft = 2;
            st.prCountThisWeek = 0;
            if (st.bubblePollCooldown > 0) st.bubblePollCooldown--;
            if (st.hairVoteCooldown > 0) st.hairVoteCooldown--;
            if (st.soloProjectCooldown > 0) st.soloProjectCooldown--;
            if (st.negotiateCooldown > 0) st.negotiateCooldown--;
            if (st.romance.tripCooldown > 0) st.romance.tripCooldown--;
            if (st.romance.jealousyCd > 0) st.romance.jealousyCd--;
            if (st.romance.triangleCd > 0) st.romance.triangleCd--;

            // Bubble streak check
            if (!st.bubbleActedThisWeek && st.debuted)
            {
                st.bubbleStreak = 0;
                st.loyalty = Mathf.Clamp(st.loyalty - 1.2f, 0, 100);
            }
            st.bubbleActedThisWeek = false;

            // Gentle eval decay (v3.2.1 tuned)
            st.companyEval = Mathf.Clamp(st.companyEval - 0.05f + (st.abilities.Overall >= 60 ? 0.35f : 0f), 0f, 100f);

            // 4. Solo / Unit 4-week project progression (v3.4 #8)
            if (st.hasSoloProject)
            {
                var sp = st.soloProject;
                sp.weeksLeft--;
                sp.quality = Mathf.Clamp(sp.quality + UnityEngine.Random.Range(2.5f, 5.5f), 25f, 100f);
                if (sp.weeksLeft <= 0)
                {
                    float trendMult = sp.conceptId == st.marketTrend ? 1.18f : 0.98f;
                    float score = (sp.quality * 0.5f + st.abilities.Overall * 0.35f + sp.synergy) * trendMult + UnityEngine.Random.Range(-8f, 10f);
                    string lbl = sp.mode == "unit" ? $"小分队（与 {sp.partnerName}）" : "个人 Solo";
                    if (score >= 76f)
                    {
                        st.soloHits++;
                        st.contractLeverage = Mathf.Clamp(st.contractLeverage + 15f, 0f, 100f);
                        int rev = Mathf.RoundToInt((14000 + st.fans * 0.03f) * st.split);
                        AddIncome(st, rev);
                        st.fans += 8500 + Mathf.RoundToInt(st.fans * 0.04f);
                        st.publicFav = Mathf.Clamp(st.publicFav + 6f, 0, 100);
                        st.soloProjectCooldown = 8;
                        AddNews(st, "爆", "官方", $"【大爆出圈】{st.name} {lbl}《{sp.title}》横扫音源榜！", "个人议价筹码暴涨！", 5);
                        summary.Add($"🌟 {lbl}《{sp.title}》大爆！（筹码+15）");
                    }
                    else if (score >= 54f)
                    {
                        st.contractLeverage = Mathf.Clamp(st.contractLeverage + 6f, 0f, 100f);
                        int rev = Mathf.RoundToInt((6500 + st.fans * 0.014f) * st.split);
                        AddIncome(st, rev);
                        st.fans += 3200;
                        st.soloProjectCooldown = 12;
                        summary.Add($"💿 {lbl}《{sp.title}》稳健收官（筹码+6）");
                    }
                    else
                    {
                        st.companyEval = Mathf.Clamp(st.companyEval - 6f, 0, 100);
                        st.soloProjectCooldown = 26;
                        summary.Add($"📉 {lbl}《{sp.title}》反响平平（评价-6）");
                    }
                    st.hasSoloProject = false;
                }
            }

            // 5. Pet passive healing (v3.4 #14)
            if (st.pet.adopted && UnityEngine.Random.value < 0.28f)
            {
                st.mood = Mathf.Clamp(st.mood + 2f, 0, 100);
                st.stress = Mathf.Clamp(st.stress - 2f, 0, 100);
                summary.Add($"{st.pet.ico} 回家被「{st.pet.name}」治愈了一会儿");
            }

            // 6. Teammates, Romance & Rivals weekly tick
            PeerRomanceEngine.UpdatePeersWeekly(st);
            if (st.romance.status == "dating")
            {
                st.romance.intimacy = Mathf.Clamp(st.romance.intimacy - 0.5f, 0, 100);
                st.romance.longing = Mathf.Clamp(st.romance.longing + (st.stress >= 60 ? 4.5f : 2.2f), 0, 100);
                if (!st.romance.isPublic && !st.romance.exposureChain.active && st.romance.exposureRisk >= 28f && UnityEngine.Random.value < 0.06f)
                {
                    st.romance.exposureChain.active = true;
                    st.romance.exposureChain.stage = 1;
                    st.romance.exposureChain.buyoffCost = st.stage <= 2 ? 3500 : st.stage == 3 ? 9000 : 18000;
                    st.romance.exposureChain.startedWeek = st.week;
                    summary.Add("📸 D社狗仔发来偷拍预警！请前往「关系」页抉择");
                }
            }
            RivalEngine.UpdateWeekly(st);

            // 7. Comeback progression
            if (st.hasComeback) TickComeback(st, summary);

            // 8. Annual settlement & Year-End Awards (v3.3 #7)
            if (st.week % 52 == 0)
            {
                st.marketTrend = GameConfig.Concepts[UnityEngine.Random.Range(0, GameConfig.Concepts.Length)].Id;
                if (st.debuted)
                {
                    float myScore = st.publicFav * 0.5f + st.abilities.Overall * 0.35f + Mathf.Min(20f, st.totalWins * 1.5f);
                    string award = st.week <= 104 && myScore >= 52 ? "年末盛典·最佳女子新人奖"
                        : myScore >= 82 ? "年末盛典·年度大赏 (Daesang)"
                        : myScore >= 64 ? "年末盛典·年度本赏 (Bonsang)" : "";
                    if (!string.IsNullOrEmpty(award))
                    {
                        st.awardsWon.Add(new AwardRecord { week = st.week, name = award });
                        st.loyalty = Mathf.Clamp(st.loyalty + 4f, 0, 100);
                        st.companyEval = Mathf.Clamp(st.companyEval + 5f, 0, 100);
                        AddNews(st, "音乐人", "官方", $"【年末横扫】{st.groupName} 荣膺「{award}」！", $"{st.name} 获奖感言登顶韩网热搜。", 4);
                        summary.Add($"🏆 荣获「{award}」！");
                    }
                }
            }

            // Advance week
            string dateTag = GameConfig.FormatDate(st.week);
            string logLine = summary.Count > 0 ? $"{dateTag}：{string.Join("；", summary)}" : $"{dateTag} 完成行程，综合实力 {st.abilities.Overall:0.0}，粉丝 {GameConfig.FormatNum(st.fans)}。";
            st.logs.Insert(0, logLine);
            if (st.logs.Count > 25) st.logs.RemoveAt(st.logs.Count - 1);

            st.week++;

            // 9. Milestones & Modals (deferred single modal per week — zero collisions!)
            if (st.health <= 5f)
            {
                st.ended = true;
                st.endingTitle = "🏥 过劳退圈结局";
                res.ModalTitle = "🏥 身体亮起红灯";
                res.ModalBody = "长期透支让健康跌破警戒线，你不得不告别舞台休养。";
                res.ModalChoices = new List<(string, string, Action)> { ("确认结局", "可在档案页开启新周目", null) };
            }
            else if (st.week >= st.maxWeeks)
            {
                st.ended = true;
                st.endingTitle = st.totalWins >= 10 ? "👑 传奇顶流女王" : "🌟 闪耀七年星途";
                res.ModalTitle = $"🏆 七年合约期满 · {st.endingTitle}";
                res.ModalBody = $"七年旅程圆满收官！累计粉丝 {GameConfig.FormatNum(st.fans)}、音乐节目 {st.totalWins} 冠、唱片销量 {GameConfig.FormatNum(st.totalSales)} 张。";
                res.ModalChoices = new List<(string, string, Action)> { ("收下星契勋章", "达成正式结局", null) };
            }
            else if (st.stage == 1 && st.week == 41 && !st.debuted)
            {
                bool pass = st.abilities.Overall >= 46f && st.companyEval >= 55f;
                if (pass)
                {
                    st.debuted = true;
                    st.stage = 2;
                    st.fans += 12000;
                    st.nextComebackWeek = st.week + 6;
                    st.timeline.Insert(0, $"🌟 {GameConfig.FormatDate(st.week)} 作为 {st.groupName} 正式出道！");
                    res.ModalTitle = $"🌟 正式出道 · {st.groupName}";
                    res.ModalBody = "历经严苛的月末评价，你终于推开了练习室的门，站上万众瞩目的出道 Showcase 舞台！";
                    res.ModalChoices = new List<(string, string, Action)> { ("踏上星光舞台", "解锁回归、恋爱与完整生态", null) };
                }
                else
                {
                    st.ended = true;
                    st.endingTitle = "🌧️ 练习生淘汰结局";
                    res.ModalTitle = "🌧️ 出道选拔落选";
                    res.ModalBody = $"综合实力 ({st.abilities.Overall:0.0}) 或公司评价 ({st.companyEval:0.0}) 未达出道线，遗憾止步练习生期。";
                    res.ModalChoices = new List<(string, string, Action)> { ("重振旗鼓", "可在设置/档案重开一局", null) };
                }
            }
            else
            {
                if (st.stage == 2 && st.week >= 105) st.stage = 3;
                else if (st.stage == 3 && st.week >= 209) st.stage = 4;
                else if (st.stage == 4 && st.week >= 341) st.stage = 5;

                if (st.debuted && !st.hasComeback && st.stage < 5 && st.week >= st.nextComebackWeek)
                {
                    var c1 = GameConfig.Concepts[UnityEngine.Random.Range(0, GameConfig.Concepts.Length)];
                    var c2 = GameConfig.Concepts[(Array.IndexOf(GameConfig.Concepts, c1) + 1) % GameConfig.Concepts.Length];
                    res.ModalTitle = $"💿 新专辑回归企划 #{st.comebackCount + 1}";
                    res.ModalBody = $"企划部发来回归方案！本年度市场风向偏向「{GameConfig.Concepts.First(c => c.Id == st.marketTrend).Name}」。";
                    res.ModalChoices = new List<(string, string, Action)>
                    {
                        ($"选择概念：{c1.Name}", c1.Desc, () => StartComeback(st, c1)),
                        ($"选择概念：{c2.Name}", c2.Desc, () => StartComeback(st, c2))
                    };
                }
            }

            res.Summary = logLine;
            return res;
        }

        private static void CheckOverwork(GameState st, int days, ref int streak, string injuryName, List<string> summary)
        {
            if (days >= 5)
            {
                streak++;
                if (streak >= 3 && !st.injuries.Contains(injuryName) && UnityEngine.Random.value < 0.25f)
                {
                    st.injuries.Add(injuryName);
                    streak = 0;
                    summary.Add($"🩹 连续高强度训练引发「{injuryName}」（训练收益减半，可前往档案理疗）");
                }
            }
            else streak = 0;
        }

        public static void StartComeback(GameState st, GameConfig.ConceptDef concept)
        {
            st.comebackCount++;
            st.hasComeback = true;
            st.comeback = new ComebackState
            {
                conceptId = concept.Id,
                conceptName = concept.Name,
                phase = "prep",
                weeksLeft = 3,
                quality = 56f + st.abilities.Overall * 0.25f,
                matchMult = concept.Id == st.marketTrend ? 1.18f : 0.96f,
                isCenter = st.abilities.stage >= 65f || st.companyEval >= 78f
            };
        }

        private static void TickComeback(GameState st, List<string> summary)
        {
            var cb = st.comeback;
            cb.weeksLeft--;

            if (cb.phase == "prep")
            {
                cb.quality = Mathf.Clamp(cb.quality + UnityEngine.Random.Range(1.5f, 4f), 20f, 100f);
                if (cb.weeksLeft <= 0)
                {
                    cb.phase = "promo";
                    cb.weeksLeft = 4;
                    summary.Add($"💿 新专「{cb.conceptName}」正式发行！可点击主页「🎤 打歌舞台」卡点拿加成");
                }
                return;
            }

            if (cb.phase == "promo")
            {
                var eco = FanEcosystem.Compute(st);
                float power = cb.quality * 0.45f + st.publicFav * 0.3f + st.loyalty * 0.25f
                              + (cb.isCenter ? 6f : 0f) + cb.stagePerfBonus * 0.5f + (eco.casual - 30) * 0.08f;

                if (!cb.fansiteViralDone && UnityEngine.Random.value < Mathf.Clamp(eco.fansite / 100f * 0.75f, 0.08f, 0.32f))
                {
                    cb.fansiteViralDone = true;
                    st.publicFav = Mathf.Clamp(st.publicFav + 3f, 0, 100);
                    st.fans += 2800;
                    AddNews(st, "美谈", "营销号", $"【站姐神图出圈】{st.name} 打歌高清直拍刷屏韩网！", "氛围感直接封神。", 3);
                    summary.Add("📸 站姐神图出圈！路人缘+3，粉丝+2,800");
                }

                float topRival = st.rivals.Max(r => r.pop);
                int rank = Mathf.Clamp(Mathf.RoundToInt(35f - power * 0.35f + UnityEngine.Random.Range(-3f, 3f)), 1, 50);
                cb.peakRank = Mathf.Min(cb.peakRank, rank);
                if (power + UnityEngine.Random.Range(-6f, 8f) >= topRival * 0.88f)
                {
                    cb.wins++;
                    st.totalWins++;
                    st.mood = Mathf.Clamp(st.mood + 10f, 0, 100);
                    st.companyEval = Mathf.Clamp(st.companyEval + 4f, 0, 100);
                    summary.Add($"🏆 斩获音乐节目一位！（本次 {cb.wins} 冠）");
                }

                int weeklySales = Mathf.RoundToInt(st.fans * (0.35f + st.loyalty / 140f) * cb.matchMult);
                cb.sales += weeklySales;
                st.fans += 950 + Mathf.RoundToInt(power * 28f);

                if (cb.weeksLeft <= 0) { cb.phase = "settle"; cb.weeksLeft = 1; }
                return;
            }

            if (cb.phase == "settle" && cb.weeksLeft <= 0)
            {
                int totalSales = Mathf.Max(8000, cb.sales);
                st.totalSales += totalSales;
                int rev = Mathf.RoundToInt(totalSales * 0.45f * st.split);
                AddIncome(st, rev);
                st.nextComebackWeek = st.week + 14;
                st.timeline.Insert(0, $"💿 第{st.comebackCount}次回归「{cb.conceptName}」收官：销量 {GameConfig.FormatNum(totalSales)}、{cb.wins} 冠");
                summary.Add($"💿 回归收官！销量 {GameConfig.FormatNum(totalSales)}，分成 +{GameConfig.FormatMoney(rev)}");
                st.hasComeback = false;
            }
        }

        public static void AddIncome(GameState st, int gross)
        {
            if (gross <= 0) return;
            if (st.debt > 0)
            {
                int pay = Mathf.Min(st.debt, gross);
                st.debt -= pay;
                st.cash += (gross - pay);
            }
            else st.cash += gross;
        }

        public static void AddNews(GameState st, string tag, string cred, string title, string body, int impact)
        {
            st.entNews.Insert(0, new NewsItem { tag = tag, cred = cred, title = title, body = body, week = st.week, impact = impact });
            if (st.entNews.Count > 30) st.entNews.RemoveAt(st.entNews.Count - 1);
            st.sentiment = Mathf.Clamp(st.sentiment + impact, 0f, 100f);
        }

        public static string SendBubble(GameState st, string text)
        {
            st.bubbleActedThisWeek = true;
            st.bubbleStreak++;
            st.bubbleMessages.Add(new BubbleMessage { sender = st.name, text = text, isPlayer = true });
            st.bubbleMessages.Add(new BubbleMessage { sender = $"{st.fandomName} 弹幕", text = "呜呜呜宝宝太宠粉了！一定好好吃饭哦💗", isPlayer = false });
            if (st.bubbleMessages.Count > 24) st.bubbleMessages.RemoveRange(0, st.bubbleMessages.Count - 24);
            st.loyalty = Mathf.Clamp(st.loyalty + 2.5f, 0, 100);
            st.fans += 220;
            st.mood = Mathf.Clamp(st.mood + 3f, 0, 100);
            return $"💌 泡泡营业成功！连续 {st.bubbleStreak} 周";
        }

        public static string LaunchSoloUnit(GameState st, string mode, string conceptId, string partnerName, int cost)
        {
            if (st.stage < 3) return "Stage 3（回归期）解锁";
            if (st.hasSoloProject) return "已有企划筹备中";
            if (st.soloProjectCooldown > 0) return $"冷却中（剩余 {st.soloProjectCooldown} 周）";
            if (st.cash < cost) return $"现金不足 {GameConfig.FormatMoney(cost)}";

            st.cash -= cost;
            var c = GameConfig.Concepts.FirstOrDefault(x => x.Id == conceptId);
            if (string.IsNullOrEmpty(c.Id)) c = GameConfig.Concepts[0];
            string[] titles = { "Starlight Echo", "Velvet Midnight", "Neon Mirage", "Afterglow", "Crystal Pulse" };
            float syn = 0f;
            if (mode == "unit" && !string.IsNullOrEmpty(partnerName))
            {
                var p = st.peers.FirstOrDefault(x => x.name == partnerName);
                bool isLover = st.romance.status == "dating" && st.romance.isTeammate && st.romance.partnerName == partnerName;
                syn = (p != null ? p.affinity * 0.1f : 5f) + (isLover ? 12f : 0f);
            }
            st.hasSoloProject = true;
            st.soloProject = new SoloProjectState
            {
                mode = mode,
                conceptId = c.Id,
                conceptName = c.Name,
                partnerName = partnerName ?? "",
                title = titles[UnityEngine.Random.Range(0, titles.Length)],
                weeksLeft = 4,
                quality = 58f,
                synergy = syn
            };
            return $"🌟 已启动{(mode == "unit" ? $"小分队（与 {partnerName}）" : "个人 Solo")}《{st.soloProject.title}》！";
        }

        public static string TreatInjury(GameState st)
        {
            if (st.injuries.Count == 0) return "当前无伤病";
            if (st.lastPhysioWeek == st.week) return "本周已完成过理疗";
            if (st.cash < 2000) return "现金不足 ₩2,000";
            st.cash -= 2000;
            st.lastPhysioWeek = st.week;
            string healed = st.injuries[0];
            st.injuries.RemoveAt(0);
            st.health = Mathf.Clamp(st.health + 6f, 0, 100);
            return $"🏥 专业理疗见效！{healed}已康复";
        }
    }
}
