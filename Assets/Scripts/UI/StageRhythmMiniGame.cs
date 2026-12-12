using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace SevenYearPact.UI
{
    /// <summary>
    /// v3.4 8-Beat K-pop Comeback Stage Rhythm Mini-Game for UI Toolkit.
    /// Supports Tap button, Spacebar, and instant Auto-Perform fallback.
    /// </summary>
    public class StageRhythmMiniGame
    {
        private readonly VisualElement _host;
        private readonly Action<bool, int> _onComplete; // (isAuto, accuracyPct)

        private VisualElement _noteEl;
        private Label _statusEl;
        private int _beatIdx;
        private const int TotalBeats = 8;
        private float _hits;
        private int _combo;
        private float _posPct = 4f;
        private bool _active;

        public bool IsActive => _active;

        public StageRhythmMiniGame(VisualElement host, Action<bool, int> onComplete)
        {
            _host = host;
            _onComplete = onComplete;
            BuildUI();
        }

        private void BuildUI()
        {
            _host.Clear();
            _active = true;

            var track = new VisualElement();
            track.AddToClassList("rhythm-track");

            var zone = new VisualElement();
            zone.AddToClassList("rhythm-zone");
            track.Add(zone);

            _noteEl = new Label("✦");
            _noteEl.AddToClassList("rhythm-note");
            _noteEl.style.left = Length.Percent(_posPct);
            track.Add(_noteEl);

            _statusEl = new Label("准备中 · 第 1/8 拍 | Combo 0");
            _statusEl.AddToClassList("sub-text");

            var tapBtn = new Button(HandleTap) { text = "✦ 卡点全开麦 TAP（空格）✦" };
            tapBtn.AddToClassList("btn");
            tapBtn.AddToClassList("btn-primary");

            var autoBtn = new Button(() => Finish(true)) { text = "⚡ 自动演出（按实力稳定结算）" };
            autoBtn.AddToClassList("btn");

            _host.Add(track);
            _host.Add(_statusEl);
            _host.Add(tapBtn);
            _host.Add(autoBtn);
        }

        public void Tick(float dt)
        {
            if (!_active) return;
            if (Input.GetKeyDown(KeyCode.Space)) { HandleTap(); return; }

            _posPct += 78f * Mathf.Min(dt, 0.05f);
            if (_posPct > 98f)
            {
                _combo = 0;
                _beatIdx++;
                _posPct = 4f;
                _statusEl.text = $"💦 漏拍 · 第 {Mathf.Min(_beatIdx + 1, TotalBeats)}/{TotalBeats} 拍 | Combo 0";
                if (_beatIdx >= TotalBeats) { Finish(false); return; }
            }
            _noteEl.style.left = Length.Percent(_posPct);
        }

        private void HandleTap()
        {
            if (!_active) return;
            if (_posPct >= 70f && _posPct <= 84f) { _hits += 1f; _combo++; _statusEl.text = $"🔥 PERFECT! Combo {_combo}"; }
            else if (_posPct >= 60f && _posPct <= 92f) { _hits += 0.7f; _combo++; _statusEl.text = $"✨ GOOD! Combo {_combo}"; }
            else { _combo = 0; _statusEl.text = "💦 MISS · Combo 0"; }

            _beatIdx++;
            _posPct = 4f;
            if (_beatIdx >= TotalBeats) Finish(false);
        }

        private void Finish(bool isAuto)
        {
            if (!_active) return;
            _active = false;
            int pct = isAuto ? 60 : Mathf.RoundToInt((_hits / TotalBeats) * 100f);
            _host.Clear();
            _onComplete?.Invoke(isAuto, pct);
        }
    }
}
