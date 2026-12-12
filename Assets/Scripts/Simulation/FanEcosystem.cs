using UnityEngine;
using SevenYearPact.Core;

namespace SevenYearPact.Simulation
{
    public static class FanEcosystem
    {
        public static FanEcosystemSnapshot Compute(GameState st)
        {
            if (st == null)
                return new FanEcosystemSnapshot { core = 30, fansite = 15, casual = 45, anti = 10 };

            float rawCore = Mathf.Clamp(18f + st.loyalty * 0.42f + st.bigFans * 4f, 12f, 65f);
            float rawFansite = Mathf.Clamp(6f + Mathf.Min(24f, st.fansiteCount * 1.1f) + (st.debuted ? 4f : 0f), 5f, 28f);
            float rawCasual = Mathf.Clamp(16f + st.publicFav * 0.48f, 12f, 62f);
            float rawAnti = Mathf.Clamp(24f - st.sentiment * 0.24f, 5f, 38f);

            float total = rawCore + rawFansite + rawCasual + rawAnti;
            int core = Mathf.RoundToInt((rawCore / total) * 100f);
            int fansite = Mathf.RoundToInt((rawFansite / total) * 100f);
            int casual = Mathf.RoundToInt((rawCasual / total) * 100f);
            int anti = Mathf.Max(4, 100 - core - fansite - casual);

            return new FanEcosystemSnapshot { core = core, fansite = fansite, casual = casual, anti = anti };
        }
    }
}
