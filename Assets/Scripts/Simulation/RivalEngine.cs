using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SevenYearPact.Core;

namespace SevenYearPact.Simulation
{
    public static class RivalEngine
    {
        public static float GetDimScore(RivalGroup r, string dim, string marketTrend)
        {
            float actBonus = r.activity switch
            {
                "promo" => dim == "sales" ? 8f : 6f,
                "viral" => dim == "digital" || dim == "fancam" ? 10f : 5f,
                "tour" => dim == "sales" ? 7f : 3f,
                "teaser" => 2f,
                "slump" => -6f,
                _ => -1f
            };
            float bias = dim switch
            {
                "digital" => r.biasDigital,
                "sales" => r.biasSales,
                "brand" => r.biasBrand,
                _ => r.biasFancam
            };
            float trend = (r.concept == marketTrend && (dim == "digital" || dim == "brand")) ? 2.5f : 0f;
            return Mathf.Clamp(r.pop + bias + actBonus + trend + r.momentum, 12f, 99f);
        }

        public static void UpdateWeekly(GameState st)
        {
            if (st.rivals == null || st.rivals.Count == 0) return;

            SnapshotRanks(st);

            float avgPop = st.rivals.Average(r => r.pop);
            foreach (var r in st.rivals)
            {
                if (r.status == "disbanded") continue;
                r.nextCb = Mathf.Max(0, r.nextCb - 1);
                float rubber = (avgPop - r.pop) * 0.032f;
                r.momentum = Mathf.Clamp(r.momentum * 0.68f + Random.Range(-2.2f, 2.3f), -6f, 7f);

                if (r.nextCb <= 0)
                {
                    r.activity = Random.value < 0.22f ? "viral" : "promo";
                    r.nextCb = Random.Range(14, 28);
                    r.pop = Mathf.Clamp(r.pop + Random.Range(1.0f, 3.8f), 40f, 98f);
                }
                else if (r.nextCb <= 3)
                {
                    r.activity = "teaser";
                }
                else
                {
                    r.activity = Random.value < 0.15f ? "tour" : (r.momentum < -3.5f ? "slump" : "hiatus");
                    r.pop = Mathf.Clamp(r.pop + rubber + r.momentum * 0.12f, 40f, 98f);
                }
                r.status = r.pop >= 88f ? "peak" : "active";
            }
        }

        private static void SnapshotRanks(GameState st)
        {
            var dims = new[] { "digital", "sales", "brand", "fancam" };
            foreach (var dim in dims)
            {
                var ranked = st.rivals
                    .Where(r => r.status != "disbanded")
                    .OrderByDescending(r => GetDimScore(r, dim, st.marketTrend))
                    .ToList();
                for (int i = 0; i < ranked.Count; i++)
                {
                    int rank = i + 1;
                    if (dim == "digital") ranked[i].prevRankDigital = rank;
                    else if (dim == "sales") ranked[i].prevRankSales = rank;
                    else if (dim == "brand") ranked[i].prevRankBrand = rank;
                    else ranked[i].prevRankFancam = rank;
                }
            }
        }

        public static List<(string name, string agency, float score, int delta, bool isPlayer)> GetChart(GameState st, string dim)
        {
            var list = new List<(string name, string agency, float score, int delta, bool isPlayer)>();
            var active = st.rivals.Where(r => r.status != "disbanded").ToList();
            var ranked = active.OrderByDescending(r => GetDimScore(r, dim, st.marketTrend)).ToList();

            for (int i = 0; i < ranked.Count; i++)
            {
                var r = ranked[i];
                int prev = dim switch
                {
                    "digital" => r.prevRankDigital,
                    "sales" => r.prevRankSales,
                    "brand" => r.prevRankBrand,
                    _ => r.prevRankFancam
                };
                int delta = prev > 0 ? prev - (i + 1) : 0;
                list.Add((r.name, r.agency, GetDimScore(r, dim, st.marketTrend), delta, false));
            }

            if (st.debuted)
            {
                float myScore = dim switch
                {
                    "digital" => Mathf.Clamp(30f + st.publicFav * 0.55f + st.abilities.vocal * 0.15f, 15f, 99f),
                    "sales" => Mathf.Clamp(25f + st.loyalty * 0.50f + Mathf.Min(25f, st.fans / 40000f), 15f, 99f),
                    "brand" => Mathf.Clamp(28f + st.sentiment * 0.45f + st.abilities.visual * 0.25f, 15f, 99f),
                    _ => Mathf.Clamp(28f + st.abilities.stage * 0.45f + st.abilities.dance * 0.25f, 15f, 99f)
                };
                list.Add((st.groupName, st.agencyName, myScore, 0, true));
            }

            return list.OrderByDescending(x => x.score).ToList();
        }
    }
}
