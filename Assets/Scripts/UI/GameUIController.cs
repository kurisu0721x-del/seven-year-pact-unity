using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using SevenYearPact.Core;
using SevenYearPact.Simulation;

namespace SevenYearPact.UI
{
    [RequireComponent(typeof(UIDocument))]
    public class GameUIController : MonoBehaviour
    {
        private UIDocument _uiDoc;
        private LiquidGlassTheme _glassTheme;
        private VisualElement _root;
        private ScrollView _mainScroll;

        private Label _islandTitle, _islandStage, _lblHealth, _lblEnergy, _lblMood, _lblEval, _lblFps, _toastBanner;
        private VisualElement _modalOverlay, _modalCustomHost, _modalChoices;
        private Label _modalTitle, _modalBody;
        private readonly Dictionary<string, Button> _dockBtns = new Dictionary<string, Button>();

        private GameState _state;
        private AppSettingsData _settings;
        private string _currentTab = "home";
        private string _chartDim = "digital";
        private float _toastTimer;
        private StageRhythmMiniGame _activeStageGame;
        private Rect _lastSafeArea;

        private void OnEnable()
        {
            _uiDoc = GetComponent<UIDocument>();
            _glassTheme = GetComponent<LiquidGlassTheme>() ?? gameObject.AddComponent<LiquidGlassTheme>();
            if (PerformanceBootstrap.Instance == null)
            {
                var go = new GameObject("PerformanceBootstrap");
                go.AddComponent<PerformanceBootstrap>();
            }

            _settings = SaveManager.LoadSettings();
            _state = SaveManager.LoadGame(0) ?? CareerSimulator.CreateNewGame("林星晚", "ASTRALIS", "mid", "ENFP", 2007);
            if (string.IsNullOrEmpty(_state.schedule[0])) CareerSimulator.ApplySchedulePreset(_state, "balanced");

            BindElements();
            ApplySafeArea();
            _root.RegisterCallback<GeometryChangedEvent>(_ => ApplySafeArea());
            _glassTheme.ApplyToRoot(_root, _settings);
            PerformanceBootstrap.Instance?.ApplyFrameRate(_settings.fpsTarget);
            RenderAll();
        }

        private void BindElements()
        {
            _root = _uiDoc.rootVisualElement.Q<VisualElement>("appRoot");
            _mainScroll = _root.Q<ScrollView>("mainScroll");
            _islandTitle = _root.Q<Label>("islandTitle");
            _islandStage = _root.Q<Label>("islandStage");
            _lblHealth = _root.Q<Label>("lblHealth");
            _lblEnergy = _root.Q<Label>("lblEnergy");
            _lblMood = _root.Q<Label>("lblMood");
            _lblEval = _root.Q<Label>("lblEval");
            _lblFps = _root.Q<Label>("lblFps");
            _toastBanner = _root.Q<Label>("toastBanner");

            _modalOverlay = _root.Q<VisualElement>("modalOverlay");
            _modalTitle = _root.Q<Label>("modalTitle");
            _modalBody = _root.Q<Label>("modalBody");
            _modalCustomHost = _root.Q<VisualElement>("modalCustomHost");
            _modalChoices = _root.Q<VisualElement>("modalChoices");

            _root.Q<Button>("btnSettings").clicked += OpenSettingsModal;
            _root.Q<Button>("btnTheme").clicked += () =>
            {
                _settings.darkTheme = !_settings.darkTheme;
                SaveManager.SaveSettings(_settings);
                _glassTheme.ApplyToRoot(_root, _settings);
                ShowToast(_settings.darkTheme ? "🌙 已切换深色液态玻璃" : "☀️ 已切换浅色液态玻璃");
            };
            _root.Q<Button>("btnSave").clicked += OpenSaveModal;

            BindTab("home", "tabHome");
            BindTab("signal", "tabSignal");
            BindTab("social", "tabSocial");
            BindTab("charts", "tabCharts");
            BindTab("forum", "tabForum");
            BindTab("profile", "tabProfile");
        }

        private void BindTab(string key, string btnName)
        {
            var btn = _root.Q<Button>(btnName);
            if (btn == null) return;
            _dockBtns[key] = btn;
            btn.clicked += () => { _currentTab = key; RenderAll(); };
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.unscaledDeltaTime;
                if (_toastTimer <= 0f) _toastBanner.AddToClassList("hidden");
            }
            if (_lblFps != null && PerformanceBootstrap.Instance != null)
                _lblFps.text = $"{Mathf.RoundToInt(PerformanceBootstrap.Instance.MeasuredFps)} FPS";

            if (_activeStageGame != null && _activeStageGame.IsActive)
                _activeStageGame.Tick(Time.unscaledDeltaTime);

            if (Screen.safeArea != _lastSafeArea)
                ApplySafeArea();

            // Android system Back gesture / Escape key closes active modal cleanly
            if (Input.GetKeyDown(KeyCode.Escape) && _modalOverlay != null && !_modalOverlay.ClassListContains("hidden"))
            {
                _modalOverlay.AddToClassList("hidden");
            }
        }

        private void ApplySafeArea()
        {
            if (_root == null || Screen.width <= 0 || Screen.height <= 0) return;
            _lastSafeArea = Screen.safeArea;
            var sa = _lastSafeArea;
            float panelW = _root.resolvedStyle.width;
            float panelH = _root.resolvedStyle.height;
            if (float.IsNaN(panelW) || panelW <= 0f) panelW = 430f;
            if (float.IsNaN(panelH) || panelH <= 0f) panelH = 932f;

            float topPx = (Screen.height - (sa.y + sa.height)) / Screen.height * panelH;
            float bottomPx = sa.y / Screen.height * panelH;
            float leftPx = sa.x / Screen.width * panelW;
            float rightPx = (Screen.width - (sa.x + sa.width)) / Screen.width * panelW;

            _root.style.paddingTop = Mathf.Max(0f, topPx);
            _root.style.paddingBottom = Mathf.Max(0f, bottomPx);
            _root.style.paddingLeft = Mathf.Max(0f, leftPx);
            _root.style.paddingRight = Mathf.Max(0f, rightPx);
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && _state != null)
                SaveManager.SaveGame(0, _state);
        }

        private void OnApplicationQuit()
        {
            if (_state != null)
                SaveManager.SaveGame(0, _state);
        }

        private void ShowToast(string msg)
        {
            _toastBanner.text = msg;
            _toastBanner.RemoveFromClassList("hidden");
            _toastTimer = 2.6f;
        }

        private void ShowModal(string title, string body, List<(string label, string hint, Action act)> choices)
        {
            _modalTitle.text = title;
            _modalBody.text = body;
            _modalCustomHost.Clear();
            _modalChoices.Clear();

            if (choices != null)
            {
                foreach (var c in choices)
                {
                    var btn = new Button(() =>
                    {
                        _modalOverlay.AddToClassList("hidden");
                        c.act?.Invoke();
                        SaveManager.SaveGame(0, _state);
                        RenderAll();
                    })
                    { text = string.IsNullOrEmpty(c.hint) ? c.label : $"{c.label}\n({c.hint})" };
                    btn.AddToClassList("btn");
                    _modalChoices.Add(btn);
                }
            }
            _modalOverlay.RemoveFromClassList("hidden");
        }

        private void RenderAll()
        {
            if (_state == null || _mainScroll == null) return;
            string[] stageNames = { "", "练习生", "新人期", "回归期", "巅峰期", "合约终局" };
            _islandTitle.text = GameConfig.FormatDate(_state.week);
            _islandStage.text = _state.stage >= 1 && _state.stage <= 5 ? stageNames[_state.stage] : "偶像";

            _lblHealth.text = $"❤️ 健康 {Mathf.RoundToInt(_state.health)}";
            _lblEnergy.text = $"⚡ 体力 {Mathf.RoundToInt(_state.energy)}";
            _lblMood.text = $"✨ 心情 {Mathf.RoundToInt(_state.mood)}";
            _lblEval.text = $"🏢 评价 {Mathf.RoundToInt(_state.companyEval)}";

            foreach (var kv in _dockBtns)
                kv.Value.EnableInClassList("active", kv.Key == _currentTab);

            _mainScroll.Clear();
            switch (_currentTab)
            {
                case "home": RenderHome(); break;
                case "signal": RenderSignal(); break;
                case "social": RenderSocial(); break;
                case "charts": RenderCharts(); break;
                case "forum": RenderForum(); break;
                case "profile": RenderProfile(); break;
            }
        }

        private VisualElement MakeCard(string title)
        {
            var card = new VisualElement();
            card.AddToClassList("glass");
            if (!string.IsNullOrEmpty(title))
            {
                var lbl = new Label(title);
                lbl.AddToClassList("section-title");
                card.Add(lbl);
            }
            return card;
        }

        private Button MakeBtn(string text, Action onClick, bool primary = false)
        {
            var b = new Button(onClick) { text = text };
            b.AddToClassList("btn");
            if (primary) b.AddToClassList("btn-primary");
            return b;
        }

        private Label MakeSubLabel(string text)
        {
            var l = new Label(text);
            l.AddToClassList("sub-text");
            return l;
        }

        private void RenderHome()
        {
            var hero = MakeCard($"✨ {_state.name} · {(_state.debuted ? _state.groupName : "练习生")}（{_state.PlayerAge}岁）");
            hero.Add(new Label($"{_state.agencyName} · 粉丝 {GameConfig.FormatNum(_state.fans)} · 忠诚 {Mathf.RoundToInt(_state.loyalty)} · 路人 {Mathf.RoundToInt(_state.publicFav)} · 存款 {GameConfig.FormatMoney(_state.cash)}") { name = "heroSub" });
            hero.Q<Label>("heroSub").AddToClassList("sub-text");
            _mainScroll.Add(hero);

            if (_state.hasComeback)
            {
                var cb = _state.comeback;
                var cbCard = MakeCard($"💿 回归战役：{cb.conceptName} · {(cb.phase == "prep" ? "筹备期" : cb.phase == "promo" ? "打歌宣传期" : "结算期")}");
                cbCard.Add(MakeSubLabel($"品质 {Mathf.RoundToInt(cb.quality)} · 剩 {cb.weeksLeft} 周 · 一位 {cb.wins} 冠"));
                if (cb.phase == "promo" && !cb.stagePlayed)
                    cbCard.Add(MakeBtn("🎤 进入打歌舞台节奏小游戏", OpenStageMiniGame, true));
                _mainScroll.Add(cbCard);
            }

            var sched = MakeCard("🗓️ 本周 7 日行程安排");
            string daysStr = string.Join(" / ", _state.schedule.Select(id =>
            {
                var a = GameConfig.ScheduleActions.FirstOrDefault(x => x.Id == id);
                return string.IsNullOrEmpty(a.Id) ? "🛌休" : a.Icon;
            }));
            sched.Add(MakeSubLabel($"当前排班：{daysStr}"));

            var row = new VisualElement(); row.AddToClassList("btn-row");
            row.Add(MakeBtn("⚖️ 均衡推荐", () => { CareerSimulator.ApplySchedulePreset(_state, "balanced"); RenderAll(); }));
            row.Add(MakeBtn("🎤 声乐冲刺", () => { CareerSimulator.ApplySchedulePreset(_state, "vocal"); RenderAll(); }));
            row.Add(MakeBtn("💃 舞台刀群", () => { CareerSimulator.ApplySchedulePreset(_state, "dance"); RenderAll(); }));
            row.Add(MakeBtn("🛌 轻度休养", () => { CareerSimulator.ApplySchedulePreset(_state, "chill"); RenderAll(); }));
            sched.Add(row);

            sched.Add(MakeBtn("▶ 推进本周日程（自动存档）", () => AdvanceWeeks(1), true));
            sched.Add(MakeBtn("⏩ 连续推进 4 周", () => AdvanceWeeks(4)));
            _mainScroll.Add(sched);

            var logCard = MakeCard("📜 近期动态");
            foreach (var l in _state.logs.Take(6))
                logCard.Add(MakeSubLabel("• " + l));
            _mainScroll.Add(logCard);
        }

        private void AdvanceWeeks(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var res = CareerSimulator.ExecuteWeek(_state, _settings);
                SaveManager.SaveGame(0, _state);
                if (res.HasModal)
                {
                    RenderAll();
                    ShowModal(res.ModalTitle, res.ModalBody, res.ModalChoices);
                    return;
                }
            }
            ShowToast($"已推进至 {GameConfig.FormatDate(_state.week)}");
            RenderAll();
        }

        private void OpenStageMiniGame()
        {
            if (!_state.hasComeback || _state.comeback.stagePlayed) return;
            _modalTitle.text = $"🎤 回归打歌舞台 · {_state.comeback.conceptName}";
            _modalBody.text = "当粉色发光音符进入高光区时，点击下方按钮（或按空格键）完成 8 拍卡点！";
            _modalChoices.Clear();
            _modalOverlay.RemoveFromClassList("hidden");

            _activeStageGame = new StageRhythmMiniGame(_modalCustomHost, (isAuto, pct) =>
            {
                _modalOverlay.AddToClassList("hidden");
                var cb = _state.comeback;
                cb.stagePlayed = true;
                if (isAuto) { cb.stagePerfBonus = 4f; ShowToast("⚡ 已按实力自动演出（竞争力 +4%）"); }
                else if (pct >= 75)
                {
                    cb.stagePerfBonus = 15f;
                    _state.fans += 3500;
                    _state.publicFav = Mathf.Clamp(_state.publicFav + 4f, 0, 100);
                    CareerSimulator.AddNews(_state, "爆", "官方", $"【百万直拍封神】{_state.name} 打歌舞台全开麦杀疯了！", "直拍 24 小时破百万。", 4);
                    ShowToast($"🔥 封神直拍（准确率 {pct}%）！一位竞争力 +15%");
                }
                else if (pct >= 45) { cb.stagePerfBonus = 5f; ShowToast($"✨ 稳定发挥（准确率 {pct}%），竞争力 +5%"); }
                else { cb.stagePerfBonus = -8f; _state.stress = Mathf.Clamp(_state.stress + 6f, 0, 100); ShowToast($"💦 节奏微失误（{pct}%），竞争力 -8%"); }

                SaveManager.SaveGame(0, _state);
                RenderAll();
            });
        }

        private void RenderSignal()
        {
            var card = MakeCard($"💬 心动讯号 HeartSignal · 连续营业 {_state.bubbleStreak} 周");
            var row = new VisualElement(); row.AddToClassList("btn-row");
            row.Add(MakeBtn("📸 发练习室自拍营业", () => { ShowToast(CareerSimulator.SendBubble(_state, "刚练完舞拍一张给你们看～今晚也要早点睡哦！")); RenderAll(); }, true));
            row.Add(MakeBtn("🎧 发晚安语音宠粉", () => { ShowToast(CareerSimulator.SendBubble(_state, "今天辛苦啦，耳机里放着我们的新歌陪你入睡✨")); RenderAll(); }));
            card.Add(row);
            foreach (var m in _state.bubbleMessages.Skip(Mathf.Max(0, _state.bubbleMessages.Count - 8)))
                card.Add(MakeSubLabel($"{(m.isPlayer ? "💗 " : "💬 ")}{m.sender}：{m.text}"));
            _mainScroll.Add(card);
        }

        private void RenderSocial()
        {
            var peersCard = MakeCard($"🤝 队友关系（本周剩余互动 {_state.socialActsLeft}/2）");
            foreach (var p in _state.peers.Where(x => !x.departed))
            {
                peersCard.Add(MakeSubLabel($"{p.name}（{p.role} · {p.mbti} · {p.personality}）| 好感 {Mathf.RoundToInt(p.affinity)} · 相性 {p.compat}% · 剧情 {p.storyStage}/3"));
                var r = new VisualElement(); r.AddToClassList("btn-row");
                r.Add(MakeBtn("☕ 深夜谈心", () =>
                {
                    if (_state.socialActsLeft <= 0) { ShowToast("本周互动点已用完"); return; }
                    _state.socialActsLeft--;
                    p.affinity = Mathf.Clamp(p.affinity + 10f, 0, 100);
                    _state.mood = Mathf.Clamp(_state.mood + 6f, 0, 100);
                    ShowToast($"☕ 与 {p.name} 深夜畅聊，好感 +10");
                    RenderAll();
                }));
                if (_state.stage >= 2 && _state.romance.status != "dating" && p.affinity >= 78f && p.compat >= 70)
                    r.Add(MakeBtn("💗 告白确认恋情", () => { ShowToast(PeerRomanceEngine.ConfessToPeer(_state, p.name)); RenderAll(); }, true));
                peersCard.Add(r);
            }
            _mainScroll.Add(peersCard);

            // Romance Card
            var rom = _state.romance;
            var romCard = MakeCard($"💕 恋爱关系 · {(rom.status == "dating" ? $"{rom.partnerName}（{PeerRomanceEngine.GetRomanceStage(_state, _settings).name}）" : "单身专注事业")}");
            if (rom.status == "dating")
            {
                romCard.Add(MakeSubLabel($"甜蜜 {Mathf.RoundToInt(rom.affection)} · 亲密 {Mathf.RoundToInt(rom.intimacy)} · 信任 {Mathf.RoundToInt(rom.trust)} · 曝光风险 {Mathf.RoundToInt(rom.exposureRisk)}%"));
                var rr = new VisualElement(); rr.AddToClassList("btn-row");
                rr.Add(MakeBtn("🌙 深夜约会", () => { ShowToast(PeerRomanceEngine.DatePartner(_state, "secret")); RenderAll(); }, true));
                rr.Add(MakeBtn("✈️ 海外度假 (-₩6k)", () => { ShowToast(PeerRomanceEngine.DatePartner(_state, "trip")); RenderAll(); }));
                rr.Add(MakeBtn("🛡️ 反狗仔 (-₩2.5k)", () => { ShowToast(PeerRomanceEngine.DatePartner(_state, "cover")); RenderAll(); }));
                if (PeerRomanceEngine.IsAdultRomanceAllowed(_state, _settings))
                    rr.Add(MakeBtn(rom.protection ? "🛡️ 防护：开" : "🛡️ 防护：关", () => { ShowToast(PeerRomanceEngine.ToggleProtection(_state, _settings)); RenderAll(); }));
                romCard.Add(rr);
            }
            _mainScroll.Add(romCard);

            // Dorm & Pet Card (v3.4 #14)
            var petCard = MakeCard($"🐱 宿舍日常与治愈宠物 · {(_state.pet.adopted ? $"{_state.pet.ico} {_state.pet.name}" : "暂未养宠")}");
            var pr = new VisualElement(); pr.AddToClassList("btn-row");
            if (!_state.pet.adopted)
            {
                foreach (var sp in GameConfig.PetSpecies)
                {
                    pr.Add(MakeBtn($"{sp.Ico} 领养{sp.Label} (-₩1.2k)", () =>
                    {
                        if (_state.cash < 1200) { ShowToast("现金不足 ₩1,200"); return; }
                        _state.cash -= 1200;
                        _state.pet = new PetState { adopted = true, id = sp.Id, ico = sp.Ico, label = sp.Label, name = sp.DefaultName, adoptedWeek = _state.week };
                        _state.mood = Mathf.Clamp(_state.mood + 10f, 0, 100);
                        ShowToast($"{sp.Ico} 欢迎「{sp.DefaultName}」来到宿舍！");
                        RenderAll();
                    }));
                }
            }
            else
            {
                pr.Add(MakeBtn($"{_state.pet.ico} 撸宠营业", () =>
                {
                    if (_state.lastPetWeek == _state.week) { ShowToast("本周已经撸过啦"); return; }
                    _state.lastPetWeek = _state.week;
                    _state.mood = Mathf.Clamp(_state.mood + 4f, 0, 100);
                    _state.stress = Mathf.Clamp(_state.stress - 4f, 0, 100);
                    _state.fans += 180;
                    ShowToast($"{_state.pet.ico} 晒出「{_state.pet.name}」萌照，心情+4 压力-4");
                    RenderAll();
                }, true));
            }
            pr.Add(MakeBtn("🍲 宿舍火锅夜 (-₩400)", () =>
            {
                if (_state.socialActsLeft <= 0 || _state.lastDormPartyWeek == _state.week || _state.cash < 400) { ShowToast("行动点/现金不足或本周已举办"); return; }
                _state.socialActsLeft--; _state.cash -= 400; _state.lastDormPartyWeek = _state.week;
                foreach (var p in _state.peers.Where(x => !x.departed)) p.affinity = Mathf.Clamp(p.affinity + 4f, 0, 100);
                _state.stress = Mathf.Clamp(_state.stress - 6f, 0, 100);
                ShowToast("🍲 宿舍火锅夜！全体队友好感 +4");
                RenderAll();
            }));
            petCard.Add(pr);
            _mainScroll.Add(petCard);
        }

        private void RenderCharts()
        {
            var card = MakeCard("🏆 18 组女团动态生态榜单");
            var row = new VisualElement(); row.AddToClassList("btn-row");
            row.Add(MakeBtn("🎵 音源榜", () => { _chartDim = "digital"; RenderAll(); }, _chartDim == "digital"));
            row.Add(MakeBtn("💿 销量榜", () => { _chartDim = "sales"; RenderAll(); }, _chartDim == "sales"));
            row.Add(MakeBtn("💎 品牌榜", () => { _chartDim = "brand"; RenderAll(); }, _chartDim == "brand"));
            row.Add(MakeBtn("🎬 直拍榜", () => { _chartDim = "fancam"; RenderAll(); }, _chartDim == "fancam"));
            card.Add(row);

            var chart = RivalEngine.GetChart(_state, _chartDim);
            for (int i = 0; i < Mathf.Min(12, chart.Count); i++)
            {
                var item = chart[i];
                string dStr = item.delta > 0 ? $"▲{item.delta}" : item.delta < 0 ? $"▼{Mathf.Abs(item.delta)}" : "—";
                card.Add(MakeSubLabel($"#{i + 1:00} {(item.isPlayer ? "⭐ " : "")}{item.name} ({item.agency}) · {Mathf.RoundToInt(item.score)}分 · {dStr}"));
            }
            _mainScroll.Add(card);
        }

        private void RenderForum()
        {
            var eco = FanEcosystem.Compute(_state);
            var ecoCard = MakeCard($"🧬 粉丝生态四层结构 · {(eco.ShieldAdvantage >= 0 ? $"🛡️ 护盘 +{eco.ShieldAdvantage}%" : $"⚠️ 黑粉 {eco.ShieldAdvantage}%")}");
            var bar = new VisualElement(); bar.AddToClassList("eco-bar");
            AddSeg(bar, "eco-core", eco.core);
            AddSeg(bar, "eco-fansite", eco.fansite);
            AddSeg(bar, "eco-casual", eco.casual);
            AddSeg(bar, "eco-anti", eco.anti);
            ecoCard.Add(bar);
            ecoCard.Add(MakeSubLabel($"👑 死忠 {eco.core}% · 📸 站姐 {eco.fansite}% · 🎧 路人 {eco.casual}% · 💢 黑粉 {eco.anti}%"));
            _mainScroll.Add(ecoCard);

            var newsCard = MakeCard($"📰 韩娱快讯（当前舆情 {Mathf.RoundToInt(_state.sentiment)}/100）");
            foreach (var n in _state.entNews.Take(8))
                newsCard.Add(MakeSubLabel($"[{n.tag}/{n.cred}] {n.title}\n{n.body}"));
            _mainScroll.Add(newsCard);
        }

        private void AddSeg(VisualElement bar, string cls, int pct)
        {
            var seg = new VisualElement();
            seg.AddToClassList(cls);
            seg.style.width = Length.Percent(pct);
            bar.Add(seg);
        }

        private void RenderProfile()
        {
            var ab = _state.abilities;
            var statCard = MakeCard($"📊 个人能力与档案（综合 {ab.Overall:0.0}）");
            statCard.Add(MakeSubLabel($"🎤 声乐 {ab.vocal:0.0} · 💃 舞蹈 {ab.dance:0.0} · ✨ 舞台 {ab.stage:0.0}\n🎹 创作 {ab.compose:0.0} · 🎬 综艺 {ab.variety:0.0} · 💎 颜值 {ab.visual:0.0}"));
            statCard.Add(MakeSubLabel($"💰 存款 {GameConfig.FormatMoney(_state.cash)} · 债务 {GameConfig.FormatMoney(_state.debt)} · 分成 {Mathf.RoundToInt(_state.split * 100)}% · 筹码 {Mathf.RoundToInt(_state.contractLeverage)}"));

            if (_state.injuries.Count > 0)
                statCard.Add(MakeBtn($"🏥 专业理疗康复（当前伤病：{string.Join("、", _state.injuries)} / -₩2k）", () => { ShowToast(CareerSimulator.TreatInjury(_state)); RenderAll(); }, true));
            _mainScroll.Add(statCard);

            var bizCard = MakeCard("🌟 Solo / 小分队与三轮筹码谈判桌");
            if (_state.stage >= 3 && !_state.hasSoloProject)
            {
                bizCard.Add(MakeBtn("🎤 启动个人 Solo 单曲 (-₩8k)", () => { ShowToast(CareerSimulator.LaunchSoloUnit(_state, "solo", _state.marketTrend, null, 8000)); RenderAll(); }, true));
                var bestPeer = _state.peers.Where(p => !p.departed && p.affinity >= 55f).OrderByDescending(p => p.affinity).FirstOrDefault();
                if (bestPeer != null)
                    bizCard.Add(MakeBtn($"👯 与 {bestPeer.name} 组小分队 (-₩5k)", () => { ShowToast(CareerSimulator.LaunchSoloUnit(_state, "unit", _state.marketTrend, bestPeer.name, 5000)); RenderAll(); }));
            }
            if (_state.debuted && _state.split < 0.60f)
                bizCard.Add(MakeBtn($"💼 进入三轮筹码谈判桌（冷却 {_state.negotiateCooldown}w）", OpenNegotiationModal, true));
            _mainScroll.Add(bizCard);
        }

        private void OpenNegotiationModal()
        {
            if (_state.negotiateCooldown > 0) { ShowToast($"谈判冷却中（剩 {_state.negotiateCooldown} 周）"); return; }
            if (_state.fans < 60000 && _state.contractLeverage < 10f) { ShowToast("需粉丝 ≥ 6万 或 Solo筹码 ≥ 10"); return; }

            float offer = Mathf.Clamp(_state.split + 0.03f, 0.25f, 0.62f);
            int patience = 100;
            int round = 1;

            void RenderRound()
            {
                var choices = new List<(string, string, Action)>();
                if (round <= 3)
                {
                    choices.Add(("🃏 打出实绩筹码施压 (+6% 分成)", "消耗公司耐心约 28%", () =>
                    {
                        patience = Mathf.Max(0, patience - UnityEngine.Random.Range(22, 36));
                        if (patience <= 0)
                        {
                            _state.companyEval = Mathf.Clamp(_state.companyEval - 10f, 0, 100);
                            _state.negotiateCooldown = 20;
                            ShowToast("💥 谈判破裂！评价 -10（20周冷却）");
                            return;
                        }
                        offer = Mathf.Clamp(offer + 0.06f, 0.25f, 0.65f);
                        round++;
                        RenderRound();
                    }));
                }
                choices.Add(($"✅ 见好就收：签署 {Mathf.RoundToInt(offer * 100)}% 分成新约", "立即生效 · 16周冷却", () =>
                {
                    _state.split = Mathf.Max(_state.split, offer);
                    _state.negotiateCooldown = 16;
                    ShowToast($"🎉 签约成功！个人分成升至 {Mathf.RoundToInt(_state.split * 100)}%");
                }));
                ShowModal($"💼 筹码谈判桌 · 第 {Mathf.Min(round, 3)}/3 轮", $"当前分成 {Mathf.RoundToInt(_state.split * 100)}% → 桌上报价 {Mathf.RoundToInt(offer * 100)}%\n公司代表耐心：{patience}%（归零谈崩）", choices);
            }
            RenderRound();
        }

        private void OpenSettingsModal()
        {
            var choices = new List<(string, string, Action)>
            {
                ($"🚀 帧率档位（当前 {_settings.fpsTarget}Hz）→ 切换 60/90/120Hz", "原生无 WebView 限帧", () =>
                {
                    _settings.fpsTarget = _settings.fpsTarget == 60 ? 90 : _settings.fpsTarget == 90 ? 120 : 60;
                    PerformanceBootstrap.Instance?.ApplyFrameRate(_settings.fpsTarget);
                    SaveManager.SaveSettings(_settings);
                    ShowToast($"🚀 已切换至原生 {_settings.fpsTarget}Hz");
                }),
                ($"🫧 玻璃性能档（当前 {_settings.glassQuality}）→ 切换 全开/均衡/流畅", "低端机建议均衡或流畅", () =>
                {
                    _settings.glassQuality = _settings.glassQuality == "full" ? "balanced" : _settings.glassQuality == "balanced" ? "smooth" : "full";
                    SaveManager.SaveSettings(_settings);
                    _glassTheme.ApplyToRoot(_root, _settings);
                    ShowToast($"🫧 玻璃档位：{_settings.glassQuality}");
                }),
                ($"✨ 折射预设（当前 {_settings.lgPreset}）→ 切换 Clear/Regular/Tinted/Prism", "联动 URP LiquidGlassUI Shader", () =>
                {
                    string[] ps = { "clear", "regular", "tinted", "prism" };
                    _settings.lgPreset = ps[(Array.IndexOf(ps, _settings.lgPreset) + 1) % ps.Length];
                    SaveManager.SaveSettings(_settings);
                    _glassTheme.ApplyToRoot(_root, _settings);
                    ShowToast($"✨ 光学预设：{_settings.lgPreset}");
                }),
                ($"🔞 18+ 成年向恋爱开关（当前 {(_settings.matureRomance ? "开" : "关")}）", "仅双方 ≥18 岁生效", () =>
                {
                    _settings.matureRomance = !_settings.matureRomance;
                    SaveManager.SaveSettings(_settings);
                    ShowToast(_settings.matureRomance ? "已开启 18+ 成年向开关" : "已关闭（纯爱模式）");
                }),
                ("关闭设置", "", null)
            };
            ShowModal("⚙️ 系统设置 · Unity 原生 120Hz 版", "全部设置即时生效并保存在本地 persistentDataPath。", choices);
        }

        private void OpenSaveModal()
        {
            var choices = new List<(string, string, Action)>
            {
                ("💾 保存到 槽位 1", SaveManager.HasSave(1) ? "覆盖已有存档" : "空槽位", () => { SaveManager.SaveGame(1, _state); ShowToast("已保存到槽位 1"); }),
                ("📂 读取 槽位 1", SaveManager.HasSave(1) ? "加载存档" : "暂无存档", () => { var s = SaveManager.LoadGame(1); if (s != null) { _state = s; ShowToast("已读取槽位 1"); } else ShowToast("槽位 1 为空"); }),
                ("🆕 开启全新七年星契档案", "重置进度", () => { _state = CareerSimulator.CreateNewGame("林星晚", "ASTRALIS", "mid", "ENFP", 2007); CareerSimulator.ApplySchedulePreset(_state, "balanced"); SaveManager.SaveGame(0, _state); ShowToast("已开启全新星途！"); }),
                ("关闭", "", null)
            };
            ShowModal("💾 存档管理", "自动存档保存在 槽位 0，可随时手动备份至槽位 1。", choices);
        }
    }
}
