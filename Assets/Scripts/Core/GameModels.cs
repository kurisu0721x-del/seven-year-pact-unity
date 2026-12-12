using System;
using System.Collections.Generic;
using UnityEngine;

namespace SevenYearPact.Core
{
    [Serializable]
    public class Abilities
    {
        public float vocal = 42f;
        public float dance = 42f;
        public float stage = 40f;
        public float visual = 45f;
        public float variety = 38f;
        public float compose = 30f;

        public float Overall => (vocal + dance + stage + visual + variety + compose) / 6f;
    }

    [Serializable]
    public class PeerMember
    {
        public string name;
        public string role;
        public string personality;
        public string mbti;
        public float affinity = 50f;
        public float popularity = 50f;
        public int compat = 70;
        public int storyStage = 0; // 0..3
        public bool isTeammate = true;
        public bool departed = false;
        public string weeklyNote = "专注练习中";
        public int popDelta = 0;
    }

    [Serializable]
    public class RivalGroup
    {
        public string name;
        public string agency;
        public string concept;
        public float pop = 70f;
        public float momentum = 0f;
        public int nextCb = 12;
        public string activity = "hiatus"; // promo | viral | tour | teaser | hiatus | slump
        public string status = "active";   // active | peak | disbanded
        public float biasDigital;
        public float biasSales;
        public float biasBrand;
        public float biasFancam;
        public int prevRankDigital;
        public int prevRankSales;
        public int prevRankBrand;
        public int prevRankFancam;
    }

    [Serializable]
    public class ComebackState
    {
        public string conceptId;
        public string conceptName;
        public string phase = "prep"; // prep | promo | settle
        public int weeksLeft = 3;
        public float quality = 62f;
        public float matchMult = 1.0f;
        public bool isCenter = false;
        public int wins = 0;
        public int sales = 0;
        public int peakRank = 50;
        public bool stagePlayed = false;
        public float stagePerfBonus = 0f;
        public bool fansiteViralDone = false;
    }

    [Serializable]
    public class SoloProjectState
    {
        public string mode = "solo"; // solo | unit
        public string conceptId;
        public string conceptName;
        public string partnerName = "";
        public string title;
        public int weeksLeft = 4;
        public float quality = 58f;
        public float synergy = 0f;
    }

    [Serializable]
    public class ExposureChainState
    {
        public bool active = false;
        public int stage = 1; // 1..3
        public int buyoffCost = 5000;
        public int startedWeek = 0;
    }

    [Serializable]
    public class RomanceState
    {
        public string status = "single"; // single | dating
        public string partnerType = "";
        public string partnerName = "";
        public float affection = 0f;
        public float intimacy = 20f;
        public float longing = 30f;
        public float trust = 60f;
        public float exposureRisk = 0f;
        public int dateCount = 0;
        public int startWeek = 0;
        public int partnerAge = 20;
        public string style = "浪漫型"; // 浪漫型 | 热烈型 | 克制型
        public bool styleKnown = false;
        public int intimateCountWeek = 0;
        public int intimateCountTotal = 0;
        public int lastIntimateWeek = 0;
        public int lastDateWeek = 0;
        public int lastCoverWeek = 0;
        public int lastCohabWeek = 0;
        public int tripCooldown = 0;
        public int jealousyCd = 0;
        public int triangleCd = 0;
        public bool isPublic = false;
        public bool engaged = false;
        public bool isTeammate = false;
        public bool coupleItem = false;
        public bool protection = false;
        public bool protectionTrustGiven = false;
        public ExposureChainState exposureChain = new ExposureChainState();
    }

    [Serializable]
    public class ExRomanceState
    {
        public bool exists = false;
        public string name = "";
        public string partnerType = "";
        public bool isTeammate = false;
        public float affection = 50f;
        public float intimacy = 20f;
        public int partnerAge = 20;
        public string style = "浪漫型";
        public bool amicable = true;
        public int cd = 8;
    }

    [Serializable]
    public class PetState
    {
        public bool adopted = false;
        public string id = "";
        public string ico = "";
        public string label = "";
        public string name = "";
        public int adoptedWeek = 0;
    }

    [Serializable]
    public class NewsItem
    {
        public string tag;
        public string cred;
        public string title;
        public string body;
        public int week;
        public int impact;
    }

    [Serializable]
    public class BubbleMessage
    {
        public string sender;
        public string text;
        public bool isPlayer;
    }

    [Serializable]
    public class AwardRecord
    {
        public int week;
        public string name;
    }

    [Serializable]
    public class GameState
    {
        public int saveVersion = 36;
        public string name = "林星晚";
        public string groupName = "ASTRALIS";
        public string fandomName = "STARLIGHT";
        public string agencyId = "mid";
        public string agencyName = "星曜娱乐";
        public string mbti = "ENFP";
        public string positionId = "allround";
        public int birthYear = 2007;

        public int week = 1;
        public int maxWeeks = 364;
        public int stage = 1; // 1:练习生 2:新人 3:回归期 4:巅峰 5:合约终局
        public bool debuted = false;
        public bool ended = false;
        public string endingTitle = "";

        public float health = 92f;
        public float energy = 90f;
        public float mood = 82f;
        public float stress = 14f;
        public float figure = 78f;

        public int fans = 800;
        public float loyalty = 52f;
        public float publicFav = 45f;
        public float sentiment = 65f;
        public float companyEval = 65f;
        public float soloStanRatio = 35f;
        public int fansiteCount = 2;
        public int bigFans = 1;

        public int cash = 6000;
        public int debt = 24000;
        public float split = 0.30f;

        public string marketTrend = "y2k";
        public int nextComebackWeek = 56;
        public int comebackCount = 0;
        public int totalWins = 0;
        public int totalSales = 0;

        public int socialActsLeft = 2;
        public int prCountThisWeek = 0;
        public int bubbleStreak = 0;
        public bool bubbleActedThisWeek = false;
        public int bubblePollCooldown = 0;
        public int hairVoteCooldown = 0;

        // v3.3 - v3.6 Systems
        public Abilities abilities = new Abilities();
        public List<PeerMember> peers = new List<PeerMember>();
        public List<RivalGroup> rivals = new List<RivalGroup>();
        public string[] schedule = new string[7];

        public bool hasComeback = false;
        public ComebackState comeback = new ComebackState();

        public bool hasSoloProject = false;
        public SoloProjectState soloProject = new SoloProjectState();
        public int soloProjectCooldown = 0;
        public int soloHits = 0;
        public float contractLeverage = 0f;
        public int negotiateCooldown = 0;

        public RomanceState romance = new RomanceState();
        public ExRomanceState exRomance = new ExRomanceState();

        public List<string> injuries = new List<string>();
        public int overworkVocal = 0;
        public int overworkDance = 0;
        public int overworkStage = 0;
        public int lastPhysioWeek = 0;

        public PetState pet = new PetState();
        public int lastPetWeek = 0;
        public int lastDormPartyWeek = 0;
        public int lastPeerBdayWeek = 0;

        public List<AwardRecord> awardsWon = new List<AwardRecord>();
        public List<NewsItem> entNews = new List<NewsItem>();
        public List<BubbleMessage> bubbleMessages = new List<BubbleMessage>();
        public List<string> logs = new List<string>();
        public List<string> timeline = new List<string>();

        public int PlayerAge => (2025 - birthYear) + Mathf.FloorToInt((week - 1) / 52f);
    }

    [Serializable]
    public class AppSettingsData
    {
        public int fpsTarget = 60;              // 30 | 60 | 90 | 120
        public string glassQuality = "balanced";// full | balanced | smooth
        public string lgPreset = "regular";     // clear | regular | tinted | prism
        public bool darkTheme = true;
        public bool sound = true;
        public bool matureRomance = false;      // 18+ gate, default OFF
        public string romanceTone = "atmospheric"; // fade | atmospheric
        public string difficulty = "standard";  // casual | standard | realistic
    }

    public struct FanEcosystemSnapshot
    {
        public int core;
        public int fansite;
        public int casual;
        public int anti;
        public int ShieldAdvantage => Mathf.RoundToInt((core - anti) * 0.5f);
    }
}
