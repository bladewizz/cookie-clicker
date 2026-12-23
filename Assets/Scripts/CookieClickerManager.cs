using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookieClicker
{
    public class CookieClickerManager : MonoBehaviour
    {
        private const string SaveKey = "CookieClicker_Save_v3";
        private const string OrbitStylePrefKey = "CookieClicker_OrbitStyle";

        public static readonly string[] EvolutionTierNames =
        {
            "Tier 1 · Flat 2D",
            "Tier 2 · Cartoon",
            "Tier 3 · Hand-Painted",
            "Tier 4 · Realistic Craggy",
            "Tier 5 · Golden Ridged"
        };

        /// <summary>
        /// Steep orders-of-magnitude CPS milestones:
        /// T1->T2: easy (15/s)
        /// T2->T3: slightly harder (1,000/s)
        /// T3->T4: pretty hard (250,000/s)
        /// T4->T5: very hard endgame prestige (250,000,000/s)
        /// </summary>
        public static readonly double[] EvolutionRateThresholds =
        {
            0.0,
            15.0,
            1000.0,
            250000.0,
            250000000.0
        };

        [Header("Core Catalog")]
        public List<AutoClickerPerk> AutoPerks = new List<AutoClickerPerk>();
        public List<ClickUpgradePerk> Upgrades = new List<ClickUpgradePerk>();

        [Header("Audio")]
        public CookieAudioSynth AudioSynth;

        [Header("Orbit Customization")]
        public OrbitRingStyle OrbitStyle = OrbitRingStyle.MiniCookies;

        public double Cookies { get; private set; }
        public double LifetimeCookies { get; private set; }
        public long TotalManualClicks { get; private set; }
        public double BaseCookiesPerTap { get; private set; } = 1.0;
        public double TapMultiplier { get; private set; } = 1.0;
        public double CpsToTapPercent { get; private set; } = 0.0;
        public double AutoSpeedMultiplier { get; private set; } = 1.0;

        /// <summary>1 = x1, 10 = x10, -1 = MAX</summary>
        public int BuyMode { get; private set; } = 1;

        public double CookiesPerTap => (BaseCookiesPerTap * TapMultiplier) + (CookiesPerSecond * CpsToTapPercent);
        public double CookiesPerSecond { get; private set; }
        public float VisualAutoClicksPerSecond { get; private set; }
        public int TotalAutoClickersOwned { get; private set; }
        public int TotalUpgradesOwned => _purchasedUpgrades.Count;

        public float EvolutionProgress { get; private set; }
        public float EvolutionNormalized => Mathf.Clamp01(EvolutionProgress / 4f);
        public int EvolutionTierIndex => Mathf.Clamp(Mathf.FloorToInt(EvolutionProgress + 0.0001f), 0, 4);
        public float EvolutionCurrentTierFraction => EvolutionTierIndex >= 4 ? 1f : Mathf.Clamp01(EvolutionProgress - EvolutionTierIndex);
        /// <summary>Discrete 0, 1, 2, or 3 quarter-step (0%, 25%, 50%, 75%) inside the current tier.</summary>
        public int EvolutionQuarterStep => EvolutionTierIndex >= 4 ? 4 : Mathf.Clamp(Mathf.FloorToInt(EvolutionCurrentTierFraction * 4f), 0, 3);
        public double NextTierTargetCps => EvolutionTierIndex >= 4 ? EvolutionRateThresholds[4] : EvolutionRateThresholds[EvolutionTierIndex + 1];
        public string EvolutionTierName => EvolutionTierNames[EvolutionTierIndex];
        public string EvolutionHudLabel => EvolutionTierIndex >= 4
            ? $"{EvolutionTierName}  •  MAX!"
            : $"{EvolutionTierName} ({Mathf.FloorToInt(EvolutionCurrentTierFraction * 100f)}%)  •  Next: {NumberFormatter.FormatRate(NextTierTargetCps)}/s";
        public float ManualClicksPerSecond { get; private set; }
        public double EffectiveCookieRate => CookiesPerSecond + (ManualClicksPerSecond * CookiesPerTap * 0.2);

        public event Action OnCurrencyChanged;
        public event Action OnShopChanged;
        public event Action<double, Vector2> OnManualCookieClicked;
        public event Action<double> OnAutoCookiePulse;
        public event Action<int> OnTierEvolved;
        public event Action<OrbitRingStyle> OnOrbitStyleChanged;

        private readonly Dictionary<string, int> _ownedPerks = new Dictionary<string, int>();
        private readonly Dictionary<string, double> _singlePerkMultipliers = new Dictionary<string, double>();
        private readonly HashSet<string> _purchasedUpgrades = new HashSet<string>();
        private readonly Queue<float> _recentTapTimes = new Queue<float>();

        private float _saveTimer;
        private float _autoVisualAccumulator;
        private double _autoPulseCookieBuffer;
        private float _targetEvolutionProgress;
        private int _highestAnnouncedTier;

        [Serializable]
        private class SaveEntry
        {
            public string id;
            public int count;
        }

        [Serializable]
        private class SaveData
        {
            public double cookies;
            public double lifetimeCookies;
            public long totalManualClicks;
            public List<SaveEntry> ownedPerks = new List<SaveEntry>();
            public List<string> purchasedUpgrades = new List<string>();
        }

        private void Awake()
        {
            // Always load full expanded catalog so existing serialized scenes pick up new perks/upgrades
            var defaultPerks = PerkCatalog.CreateDefaultAutoPerks();
            if (AutoPerks == null || AutoPerks.Count < defaultPerks.Count)
            {
                AutoPerks = defaultPerks;
            }
            var defaultUpgrades = PerkCatalog.CreateDefaultUpgrades();
            if (Upgrades == null || Upgrades.Count < defaultUpgrades.Count)
            {
                Upgrades = defaultUpgrades;
            }

            if (AudioSynth == null)
            {
                AudioSynth = GetComponent<CookieAudioSynth>();
            }

            OrbitStyle = (OrbitRingStyle)Mathf.Clamp(PlayerPrefs.GetInt(OrbitStylePrefKey, (int)OrbitRingStyle.MiniCookies), 0, 4);

            LoadProgress();
            RecalculateStats();
            EvolutionProgress = _targetEvolutionProgress;
            _highestAnnouncedTier = EvolutionTierIndex;
        }

        private void Start()
        {
            OnCurrencyChanged?.Invoke();
            OnShopChanged?.Invoke();
            OnOrbitStyleChanged?.Invoke(OrbitStyle);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float now = Time.unscaledTime;
            while (_recentTapTimes.Count > 0 && now - _recentTapTimes.Peek() > 1.5f)
            {
                _recentTapTimes.Dequeue();
            }
            ManualClicksPerSecond = _recentTapTimes.Count / 1.5f;

            UpdateTargetEvolution();
            EvolutionProgress = Mathf.MoveTowards(EvolutionProgress, _targetEvolutionProgress, dt * 1.6f);

            int curTier = EvolutionTierIndex;
            if (curTier > _highestAnnouncedTier)
            {
                _highestAnnouncedTier = curTier;
                AudioSynth?.PlayPurchase();
                OnTierEvolved?.Invoke(curTier);
            }

            if (CookiesPerSecond > 0.0)
            {
                double earned = CookiesPerSecond * dt;
                Cookies += earned;
                LifetimeCookies += earned;
                _autoPulseCookieBuffer += earned;

                float pulseRate = Mathf.Clamp(VisualAutoClicksPerSecond, 0.35f, 10f);
                _autoVisualAccumulator += dt * pulseRate;
                if (_autoVisualAccumulator >= 1f)
                {
                    _autoVisualAccumulator -= Mathf.Floor(_autoVisualAccumulator);
                    double pulseAmount = _autoPulseCookieBuffer;
                    _autoPulseCookieBuffer = 0.0;
                    if (pulseAmount > 0.0)
                    {
                        AudioSynth?.PlayAutoPulse();
                        OnAutoCookiePulse?.Invoke(pulseAmount);
                    }
                }

                OnCurrencyChanged?.Invoke();
            }

            _saveTimer += dt;
            if (_saveTimer >= 5f)
            {
                _saveTimer = 0f;
                SaveProgress();
            }
        }

        public void CycleOrbitStyle()
        {
            int next = ((int)OrbitStyle + 1) % 5;
            SetOrbitStyle((OrbitRingStyle)next);
        }

        public void SetOrbitStyle(OrbitRingStyle style)
        {
            OrbitStyle = style;
            PlayerPrefs.SetInt(OrbitStylePrefKey, (int)style);
            PlayerPrefs.Save();
            OnOrbitStyleChanged?.Invoke(style);
        }

        public static string GetOrbitStyleLabel(OrbitRingStyle style)
        {
            switch (style)
            {
                case OrbitRingStyle.MiniCookies: return "ORBIT: COOKIES";
                case OrbitRingStyle.ChocChips: return "ORBIT: CHIPS";
                case OrbitRingStyle.SparkleStars: return "ORBIT: STARS";
                case OrbitRingStyle.BakeryWhisks: return "ORBIT: WHISKS";
                default: return "ORBIT: OFF";
            }
        }

        public void ClickCookie(Vector2 screenPosition)
        {
            double gained = CookiesPerTap;
            Cookies += gained;
            LifetimeCookies += gained;
            TotalManualClicks++;
            _recentTapTimes.Enqueue(Time.unscaledTime);

            AudioSynth?.PlayManualTap();
            OnManualCookieClicked?.Invoke(gained, screenPosition);
            OnCurrencyChanged?.Invoke();
        }

        public void SetBuyMode(int mode)
        {
            if (mode != 1 && mode != 10 && mode != -1) mode = 1;
            BuyMode = mode;
            OnShopChanged?.Invoke();
        }

        public int GetOwnedCount(string perkId)
        {
            return _ownedPerks.TryGetValue(perkId, out int count) ? count : 0;
        }

        public bool IsUpgradePurchased(string upgradeId)
        {
            return _purchasedUpgrades.Contains(upgradeId);
        }

        public int GetPlannedBuyCount(AutoClickerPerk perk)
        {
            int owned = GetOwnedCount(perk.id);
            if (BuyMode == -1)
            {
                int maxCount = perk.GetMaxAffordable(owned, Cookies);
                return Mathf.Max(1, maxCount);
            }
            return BuyMode;
        }

        public double GetPlannedBuyCost(AutoClickerPerk perk)
        {
            int owned = GetOwnedCount(perk.id);
            int count = GetPlannedBuyCount(perk);
            return perk.GetBulkCost(owned, count);
        }

        public bool CanAffordAutoPerk(AutoClickerPerk perk)
        {
            int owned = GetOwnedCount(perk.id);
            if (BuyMode == -1)
            {
                return perk.GetMaxAffordable(owned, Cookies) > 0;
            }
            return Cookies + 1e-6 >= perk.GetBulkCost(owned, BuyMode);
        }

        public AutoClickerPerk GetRecommendedQuickBuyPerk()
        {
            if (AutoPerks == null || AutoPerks.Count == 0) return null;

            AutoClickerPerk bestAffordable = null;
            for (int i = 0; i < AutoPerks.Count; i++)
            {
                var perk = AutoPerks[i];
                double cost = perk.GetSingleCost(GetOwnedCount(perk.id));
                if (Cookies + 1e-6 >= cost)
                {
                    bestAffordable = perk;
                }
            }
            if (bestAffordable != null) return bestAffordable;

            AutoClickerPerk cheapest = AutoPerks[0];
            double cheapestCost = cheapest.GetSingleCost(GetOwnedCount(cheapest.id));
            for (int i = 1; i < AutoPerks.Count; i++)
            {
                var perk = AutoPerks[i];
                double c = perk.GetSingleCost(GetOwnedCount(perk.id));
                if (c < cheapestCost)
                {
                    cheapest = perk;
                    cheapestCost = c;
                }
            }
            return cheapest;
        }

        public bool TryBuySingleAutoPerk(AutoClickerPerk perk)
        {
            if (perk == null) return false;
            int owned = GetOwnedCount(perk.id);
            double cost = perk.GetSingleCost(owned);
            if (Cookies + 1e-6 < cost) return false;

            Cookies = Math.Max(0.0, Cookies - cost);
            _ownedPerks[perk.id] = owned + 1;

            RecalculateStats();
            SaveProgress();
            AudioSynth?.PlayPurchase();
            OnCurrencyChanged?.Invoke();
            OnShopChanged?.Invoke();
            return true;
        }

        public bool TryBuyAutoPerk(AutoClickerPerk perk)
        {
            if (perk == null) return false;
            int owned = GetOwnedCount(perk.id);
            int count = BuyMode == -1 ? perk.GetMaxAffordable(owned, Cookies) : BuyMode;
            if (count <= 0) return false;

            double cost = perk.GetBulkCost(owned, count);
            if (Cookies + 1e-6 < cost) return false;

            Cookies = Math.Max(0.0, Cookies - cost);
            _ownedPerks[perk.id] = owned + count;

            RecalculateStats();
            SaveProgress();
            AudioSynth?.PlayPurchase();
            OnCurrencyChanged?.Invoke();
            OnShopChanged?.Invoke();
            return true;
        }

        public bool CanAffordUpgrade(ClickUpgradePerk upgrade)
        {
            if (upgrade == null || IsUpgradePurchased(upgrade.id)) return false;
            return Cookies + 1e-6 >= upgrade.cost;
        }

        public bool TryBuyUpgrade(ClickUpgradePerk upgrade)
        {
            if (!CanAffordUpgrade(upgrade)) return false;

            Cookies = Math.Max(0.0, Cookies - upgrade.cost);
            _purchasedUpgrades.Add(upgrade.id);

            RecalculateStats();
            SaveProgress();
            AudioSynth?.PlayPurchase();
            OnCurrencyChanged?.Invoke();
            OnShopChanged?.Invoke();
            return true;
        }

        public int GetAffordableUpgradeCount()
        {
            int count = 0;
            foreach (var u in Upgrades)
            {
                if (CanAffordUpgrade(u)) count++;
            }
            return count;
        }

        public double GetSinglePerkMultiplier(string perkId)
        {
            return _singlePerkMultipliers.TryGetValue(perkId, out double m) ? m : 1.0;
        }

        public double GetEffectivePerkCps(AutoClickerPerk perk)
        {
            return perk.baseCookiesPerSecond * GetSinglePerkMultiplier(perk.id) * AutoSpeedMultiplier;
        }

        public void ResetProgress()
        {
            Cookies = 0.0;
            LifetimeCookies = 0.0;
            TotalManualClicks = 0;
            _ownedPerks.Clear();
            _purchasedUpgrades.Clear();
            _recentTapTimes.Clear();
            _autoVisualAccumulator = 0f;
            _autoPulseCookieBuffer = 0.0;
            _highestAnnouncedTier = 0;

            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();

            RecalculateStats();
            EvolutionProgress = 0f;
            OnCurrencyChanged?.Invoke();
            OnShopChanged?.Invoke();
        }

        private void UpdateTargetEvolution()
        {
            double rate = Math.Max(0.0, EffectiveCookieRate);

            // Tier 1 -> Tier 2 (0 -> 15/s): easy early ramp
            if (rate <= EvolutionRateThresholds[1])
            {
                _targetEvolutionProgress = (float)(rate / EvolutionRateThresholds[1]);
                return;
            }

            // Piecewise log10 orders-of-magnitude progression:
            // T2->T3: 15 -> 1,000/s | T3->T4: 1,000 -> 250,000/s | T4->T5: 250,000 -> 250,000,000/s
            for (int tier = 1; tier < EvolutionRateThresholds.Length - 1; tier++)
            {
                double lo = EvolutionRateThresholds[tier];
                double hi = EvolutionRateThresholds[tier + 1];
                if (rate < hi)
                {
                    double logLo = Math.Log10(lo);
                    double logHi = Math.Log10(hi);
                    double logCur = Math.Log10(rate);
                    float segFrac = Mathf.Clamp01((float)((logCur - logLo) / (logHi - logLo)));
                    _targetEvolutionProgress = tier + segFrac;
                    return;
                }
            }

            _targetEvolutionProgress = 4f;
        }

        private void RecalculateStats()
        {
            BaseCookiesPerTap = 1.0;
            TapMultiplier = 1.0;
            CpsToTapPercent = 0.0;
            AutoSpeedMultiplier = 1.0;
            _singlePerkMultipliers.Clear();

            foreach (var upgrade in Upgrades)
            {
                if (!_purchasedUpgrades.Contains(upgrade.id)) continue;

                switch (upgrade.kind)
                {
                    case UpgradeKind.AddCookiesPerTap:
                        BaseCookiesPerTap += upgrade.value;
                        break;
                    case UpgradeKind.MultiplyTapPower:
                        TapMultiplier *= upgrade.value;
                        break;
                    case UpgradeKind.MultiplyAutoSpeed:
                        AutoSpeedMultiplier *= upgrade.value;
                        break;
                    case UpgradeKind.AddCpsPercentToTap:
                        CpsToTapPercent += upgrade.value;
                        break;
                    case UpgradeKind.MultiplySinglePerk:
                        if (!string.IsNullOrEmpty(upgrade.targetPerkId))
                        {
                            double prev = GetSinglePerkMultiplier(upgrade.targetPerkId);
                            _singlePerkMultipliers[upgrade.targetPerkId] = prev * upgrade.value;
                        }
                        break;
                }
            }

            double cps = 0.0;
            float visualRate = 0f;
            int totalOwned = 0;

            foreach (var perk in AutoPerks)
            {
                int owned = GetOwnedCount(perk.id);
                if (owned <= 0) continue;

                totalOwned += owned;
                double mult = GetSinglePerkMultiplier(perk.id) * AutoSpeedMultiplier;
                cps += owned * perk.baseCookiesPerSecond * mult;
                visualRate += owned * perk.visualAutoClicksPerSecond * (float)Math.Sqrt(AutoSpeedMultiplier);
            }

            CookiesPerSecond = cps;
            VisualAutoClicksPerSecond = visualRate;
            TotalAutoClickersOwned = totalOwned;
            UpdateTargetEvolution();
        }

        public void SaveProgress()
        {
            var data = new SaveData
            {
                cookies = Cookies,
                lifetimeCookies = LifetimeCookies,
                totalManualClicks = TotalManualClicks
            };

            foreach (var kv in _ownedPerks)
            {
                if (kv.Value > 0) data.ownedPerks.Add(new SaveEntry { id = kv.Key, count = kv.Value });
            }
            foreach (var id in _purchasedUpgrades)
            {
                data.purchasedUpgrades.Add(id);
            }

            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        private void LoadProgress()
        {
            _ownedPerks.Clear();
            _purchasedUpgrades.Clear();

            if (!PlayerPrefs.HasKey(SaveKey)) return;
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null) return;

                Cookies = Math.Max(0.0, data.cookies);
                LifetimeCookies = Math.Max(Cookies, data.lifetimeCookies);
                TotalManualClicks = Math.Max(0, data.totalManualClicks);

                if (data.ownedPerks != null)
                {
                    foreach (var entry in data.ownedPerks)
                    {
                        if (!string.IsNullOrEmpty(entry.id) && entry.count > 0)
                        {
                            _ownedPerks[entry.id] = entry.count;
                        }
                    }
                }
                if (data.purchasedUpgrades != null)
                {
                    foreach (var id in data.purchasedUpgrades)
                    {
                        if (!string.IsNullOrEmpty(id)) _purchasedUpgrades.Add(id);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[CookieClicker] Save data reset due to parse error: {ex.Message}");
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveProgress();
        }

        private void OnApplicationQuit()
        {
            SaveProgress();
        }
    }
}
