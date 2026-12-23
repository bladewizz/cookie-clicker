using System;
using System.Collections.Generic;
using UnityEngine;

namespace CookieClicker
{
    public enum UpgradeKind
    {
        AddCookiesPerTap,
        MultiplyTapPower,
        MultiplyAutoSpeed,
        MultiplySinglePerk,
        AddCpsPercentToTap
    }

    public enum OrbitRingStyle
    {
        MiniCookies = 0,
        ChocChips = 1,
        SparkleStars = 2,
        BakeryWhisks = 3,
        Off = 4
    }

    [Serializable]
    public class AutoClickerPerk
    {
        public string id;
        public string displayName;
        public string description;
        public string badgeText;
        public Color badgeColor;
        public double baseCost;
        public double costMultiplier = 1.15;
        public double baseCookiesPerSecond;
        public float visualAutoClicksPerSecond = 0.5f;

        public double GetSingleCost(int owned)
        {
            return Math.Ceiling(baseCost * Math.Pow(costMultiplier, owned));
        }

        public double GetBulkCost(int owned, int count)
        {
            if (count <= 0) return 0;
            if (count == 1) return GetSingleCost(owned);

            double r = costMultiplier;
            double first = baseCost * Math.Pow(r, owned);
            double total = first * (Math.Pow(r, count) - 1.0) / (r - 1.0);
            return Math.Ceiling(total);
        }

        public int GetMaxAffordable(int owned, double cookies)
        {
            double first = baseCost * Math.Pow(costMultiplier, owned);
            if (cookies < Math.Ceiling(first)) return 0;

            double r = costMultiplier;
            double raw = Math.Log(1.0 + cookies * (r - 1.0) / first) / Math.Log(r);
            int count = Math.Max(1, (int)Math.Floor(raw));

            while (count > 0 && GetBulkCost(owned, count) > cookies) count--;
            while (GetBulkCost(owned, count + 1) <= cookies) count++;
            return count;
        }
    }

    [Serializable]
    public class ClickUpgradePerk
    {
        public string id;
        public string displayName;
        public string description;
        public string badgeText;
        public Color badgeColor;
        public double cost;
        public UpgradeKind kind;
        public double value;
        public string targetPerkId;
    }

    public static class PerkCatalog
    {
        public static List<AutoClickerPerk> CreateDefaultAutoPerks()
        {
            return new List<AutoClickerPerk>
            {
                new AutoClickerPerk
                {
                    id = "auto_cursor", displayName = "Auto Tapper",
                    description = "Gently taps the cookie automatically.",
                    badgeText = "TAP", badgeColor = new Color(0.95f, 0.56f, 0.22f, 1f),
                    baseCost = 15, costMultiplier = 1.15, baseCookiesPerSecond = 0.5, visualAutoClicksPerSecond = 0.5f
                },
                new AutoClickerPerk
                {
                    id = "fast_tapper", displayName = "Fast Finger",
                    description = "Spring-loaded mechanical tapper for steady clicks.",
                    badgeText = "FNG", badgeColor = new Color(0.96f, 0.39f, 0.44f, 1f),
                    baseCost = 120, costMultiplier = 1.15, baseCookiesPerSecond = 3.0, visualAutoClicksPerSecond = 0.9f
                },
                new AutoClickerPerk
                {
                    id = "grandma_oven", displayName = "Grandma's Oven",
                    description = "Bakes warm chocolate-chip batches nonstop.",
                    badgeText = "OVN", badgeColor = new Color(0.65f, 0.43f, 0.90f, 1f),
                    baseCost = 750, costMultiplier = 1.15, baseCookiesPerSecond = 14.0, visualAutoClicksPerSecond = 1.3f
                },
                new AutoClickerPerk
                {
                    id = "dough_press", displayName = "Cookie Press",
                    description = "Stamps fresh brown-butter dough in rapid bursts.",
                    badgeText = "PRS", badgeColor = new Color(0.24f, 0.69f, 0.84f, 1f),
                    baseCost = 4500, costMultiplier = 1.15, baseCookiesPerSecond = 65.0, visualAutoClicksPerSecond = 1.8f
                },
                new AutoClickerPerk
                {
                    id = "bakery_line", displayName = "Bakery Conveyor",
                    description = "Automated warm bakery production belt.",
                    badgeText = "BKY", badgeColor = new Color(0.28f, 0.72f, 0.44f, 1f),
                    baseCost = 28000, costMultiplier = 1.15, baseCookiesPerSecond = 310.0, visualAutoClicksPerSecond = 2.2f
                },
                new AutoClickerPerk
                {
                    id = "mega_factory", displayName = "Cookie Factory",
                    description = "High-speed industrial cookie powerhouse.",
                    badgeText = "FAC", badgeColor = new Color(0.42f, 0.46f, 0.82f, 1f),
                    baseCost = 180000, costMultiplier = 1.15, baseCookiesPerSecond = 1500.0, visualAutoClicksPerSecond = 2.6f
                },
                new AutoClickerPerk
                {
                    id = "robo_chef", displayName = "Robo-Chef Fleet",
                    description = "Precision robotic pastry arms working 24/7.",
                    badgeText = "BOT", badgeColor = new Color(0.18f, 0.56f, 0.84f, 1f),
                    baseCost = 1200000, costMultiplier = 1.15, baseCookiesPerSecond = 7500.0, visualAutoClicksPerSecond = 3.2f
                },
                new AutoClickerPerk
                {
                    id = "quantum_oven", displayName = "Quantum Oven",
                    description = "Bakes cookies across parallel timelines.",
                    badgeText = "QTM", badgeColor = new Color(0.86f, 0.62f, 0.16f, 1f),
                    baseCost = 8500000, costMultiplier = 1.15, baseCookiesPerSecond = 42000.0, visualAutoClicksPerSecond = 3.8f
                },
                new AutoClickerPerk
                {
                    id = "orbital_station", displayName = "Orbital Bake Station",
                    description = "Zero-gravity solar ovens beaming down cookies.",
                    badgeText = "ORB", badgeColor = new Color(0.20f, 0.68f, 0.66f, 1f),
                    baseCost = 65000000, costMultiplier = 1.15, baseCookiesPerSecond = 240000.0, visualAutoClicksPerSecond = 4.4f
                },
                new AutoClickerPerk
                {
                    id = "choco_singularity", displayName = "Choco Singularity",
                    description = "Condenses dark matter into molten chocolate chunks.",
                    badgeText = "SNG", badgeColor = new Color(0.48f, 0.26f, 0.68f, 1f),
                    baseCost = 520000000, costMultiplier = 1.15, baseCookiesPerSecond = 1400000.0, visualAutoClicksPerSecond = 5.0f
                },
                new AutoClickerPerk
                {
                    id = "butter_reactor", displayName = "Brown-Butter Reactor",
                    description = "Fusion core caramelizing butter at cosmic scale.",
                    badgeText = "RCT", badgeColor = new Color(0.92f, 0.44f, 0.18f, 1f),
                    baseCost = 4500000000, costMultiplier = 1.15, baseCookiesPerSecond = 8500000.0, visualAutoClicksPerSecond = 5.8f
                },
                new AutoClickerPerk
                {
                    id = "galactic_patisserie", displayName = "Galactic Patisserie",
                    description = "Star-system franchise baking golden batches nonstop.",
                    badgeText = "GAL", badgeColor = new Color(0.84f, 0.30f, 0.56f, 1f),
                    baseCost = 42000000000, costMultiplier = 1.15, baseCookiesPerSecond = 55000000.0, visualAutoClicksPerSecond = 6.6f
                },
                new AutoClickerPerk
                {
                    id = "time_dough_loop", displayName = "Time-Fold Dough Loop",
                    description = "Harvests cookies baked five minutes in the future.",
                    badgeText = "TIM", badgeColor = new Color(0.22f, 0.44f, 0.78f, 1f),
                    baseCost = 400000000000, costMultiplier = 1.15, baseCookiesPerSecond = 380000000.0, visualAutoClicksPerSecond = 7.5f
                },
                new AutoClickerPerk
                {
                    id = "multiverse_oven", displayName = "Golden Multiverse Oven",
                    description = "Infinite gilded bakeries converging on one cookie.",
                    badgeText = "MLT", badgeColor = new Color(0.92f, 0.72f, 0.14f, 1f),
                    baseCost = 4000000000000, costMultiplier = 1.15, baseCookiesPerSecond = 2800000000.0, visualAutoClicksPerSecond = 8.5f
                }
            };
        }

        public static List<ClickUpgradePerk> CreateDefaultUpgrades()
        {
            return new List<ClickUpgradePerk>
            {
                new ClickUpgradePerk
                {
                    id = "tap_plus_1", displayName = "Reinforced Finger",
                    description = "+1 base cookie per manual tap.",
                    badgeText = "+1", badgeColor = new Color(0.92f, 0.54f, 0.20f, 1f),
                    cost = 60, kind = UpgradeKind.AddCookiesPerTap, value = 1
                },
                new ClickUpgradePerk
                {
                    id = "boost_cursor_1", displayName = "Lubricated Tappers",
                    description = "Auto Tappers produce 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.95f, 0.56f, 0.22f, 1f),
                    cost = 250, kind = UpgradeKind.MultiplySinglePerk, value = 2.0, targetPerkId = "auto_cursor"
                },
                new ClickUpgradePerk
                {
                    id = "auto_boost_1", displayName = "Greased Gears",
                    description = "All auto-clickers run 1.4x faster.",
                    badgeText = "1.4x", badgeColor = new Color(0.26f, 0.70f, 0.44f, 1f),
                    cost = 650, kind = UpgradeKind.MultiplyAutoSpeed, value = 1.4
                },
                new ClickUpgradePerk
                {
                    id = "tap_plus_5", displayName = "Double-Chip Glaze",
                    description = "+5 base cookies per manual tap.",
                    badgeText = "+5", badgeColor = new Color(0.92f, 0.38f, 0.34f, 1f),
                    cost = 1500, kind = UpgradeKind.AddCookiesPerTap, value = 5
                },
                new ClickUpgradePerk
                {
                    id = "boost_finger_1", displayName = "Titanium Springs",
                    description = "Fast Fingers produce 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.96f, 0.39f, 0.44f, 1f),
                    cost = 3200, kind = UpgradeKind.MultiplySinglePerk, value = 2.0, targetPerkId = "fast_tapper"
                },
                new ClickUpgradePerk
                {
                    id = "boost_oven_1", displayName = "Cast-Iron Bakeware",
                    description = "Grandma's Ovens produce 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.65f, 0.43f, 0.90f, 1f),
                    cost = 9500, kind = UpgradeKind.MultiplySinglePerk, value = 2.0, targetPerkId = "grandma_oven"
                },
                new ClickUpgradePerk
                {
                    id = "tap_cps_1", displayName = "Butter Synergy I",
                    description = "Manual taps gain +1% of your total CPS.",
                    badgeText = "+1%", badgeColor = new Color(0.94f, 0.66f, 0.16f, 1f),
                    cost = 24000, kind = UpgradeKind.AddCpsPercentToTap, value = 0.01
                },
                new ClickUpgradePerk
                {
                    id = "boost_press_1", displayName = "Hydraulic Cookie Dies",
                    description = "Cookie Presses produce 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.24f, 0.69f, 0.84f, 1f),
                    cost = 55000, kind = UpgradeKind.MultiplySinglePerk, value = 2.0, targetPerkId = "dough_press"
                },
                new ClickUpgradePerk
                {
                    id = "auto_boost_2", displayName = "Turbo Auto-Tappers",
                    description = "All auto-clickers generate 1.75x cookies/sec.",
                    badgeText = "1.75", badgeColor = new Color(0.22f, 0.60f, 0.80f, 1f),
                    cost = 150000, kind = UpgradeKind.MultiplyAutoSpeed, value = 1.75
                },
                new ClickUpgradePerk
                {
                    id = "boost_bakery_1", displayName = "Heated Conveyor Rollers",
                    description = "Bakery Conveyors produce 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.28f, 0.72f, 0.44f, 1f),
                    cost = 420000, kind = UpgradeKind.MultiplySinglePerk, value = 2.0, targetPerkId = "bakery_line"
                },
                new ClickUpgradePerk
                {
                    id = "tap_mult_2", displayName = "Golden Rolling Pin",
                    description = "2x base cookies on every manual tap.",
                    badgeText = "2xT", badgeColor = new Color(0.92f, 0.68f, 0.14f, 1f),
                    cost = 1100000, kind = UpgradeKind.MultiplyTapPower, value = 2.0
                },
                new ClickUpgradePerk
                {
                    id = "boost_factory_1", displayName = "Triple-Deck Megabakers",
                    description = "Cookie Factories produce 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.42f, 0.46f, 0.82f, 1f),
                    cost = 2800000, kind = UpgradeKind.MultiplySinglePerk, value = 2.0, targetPerkId = "mega_factory"
                },
                new ClickUpgradePerk
                {
                    id = "auto_boost_3", displayName = "Overclocked Bakery",
                    description = "All auto-clickers generate 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.62f, 0.36f, 0.76f, 1f),
                    cost = 9500000, kind = UpgradeKind.MultiplyAutoSpeed, value = 2.0
                },
                new ClickUpgradePerk
                {
                    id = "boost_robo_1", displayName = "AI Whisk Precision",
                    description = "Robo-Chef Fleets produce 2x cookies/sec.",
                    badgeText = "2x", badgeColor = new Color(0.18f, 0.56f, 0.84f, 1f),
                    cost = 24000000, kind = UpgradeKind.MultiplySinglePerk, value = 2.0, targetPerkId = "robo_chef"
                },
                new ClickUpgradePerk
                {
                    id = "tap_cps_2", displayName = "Butter Synergy II",
                    description = "Manual taps gain an extra +2% of total CPS.",
                    badgeText = "+2%", badgeColor = new Color(0.95f, 0.54f, 0.18f, 1f),
                    cost = 75000000, kind = UpgradeKind.AddCpsPercentToTap, value = 0.02
                },
                new ClickUpgradePerk
                {
                    id = "boost_quantum_1", displayName = "Quantum Entangled Dough",
                    description = "Quantum Ovens produce 2.5x cookies/sec.",
                    badgeText = "2.5x", badgeColor = new Color(0.86f, 0.62f, 0.16f, 1f),
                    cost = 190000000, kind = UpgradeKind.MultiplySinglePerk, value = 2.5, targetPerkId = "quantum_oven"
                },
                new ClickUpgradePerk
                {
                    id = "auto_boost_4", displayName = "Brown-Butter Infusion",
                    description = "All auto-clickers generate 2.25x cookies/sec.",
                    badgeText = "2.25", badgeColor = new Color(0.84f, 0.44f, 0.18f, 1f),
                    cost = 650000000, kind = UpgradeKind.MultiplyAutoSpeed, value = 2.25
                },
                new ClickUpgradePerk
                {
                    id = "boost_orbital_1", displayName = "Solar Caramel Mirrors",
                    description = "Orbital Bake Stations produce 2.5x cookies/sec.",
                    badgeText = "2.5x", badgeColor = new Color(0.20f, 0.68f, 0.66f, 1f),
                    cost = 1800000000, kind = UpgradeKind.MultiplySinglePerk, value = 2.5, targetPerkId = "orbital_station"
                },
                new ClickUpgradePerk
                {
                    id = "boost_singularity_1", displayName = "Event Horizon Chips",
                    description = "Choco Singularities produce 2.5x cookies/sec.",
                    badgeText = "2.5x", badgeColor = new Color(0.48f, 0.26f, 0.68f, 1f),
                    cost = 14000000000, kind = UpgradeKind.MultiplySinglePerk, value = 2.5, targetPerkId = "choco_singularity"
                },
                new ClickUpgradePerk
                {
                    id = "auto_boost_5", displayName = "Golden Starlight Glaze",
                    description = "All auto-clickers generate 2.5x cookies/sec.",
                    badgeText = "2.5x", badgeColor = new Color(0.94f, 0.72f, 0.14f, 1f),
                    cost = 65000000000, kind = UpgradeKind.MultiplyAutoSpeed, value = 2.5
                },
                new ClickUpgradePerk
                {
                    id = "boost_reactor_1", displayName = "Plasma Sea-Salt Injector",
                    description = "Brown-Butter Reactors produce 3x cookies/sec.",
                    badgeText = "3x", badgeColor = new Color(0.92f, 0.44f, 0.18f, 1f),
                    cost = 180000000000, kind = UpgradeKind.MultiplySinglePerk, value = 3.0, targetPerkId = "butter_reactor"
                },
                new ClickUpgradePerk
                {
                    id = "tap_cps_3", displayName = "Master Baker Synergy",
                    description = "Manual taps gain an extra +4% of total CPS.",
                    badgeText = "+4%", badgeColor = new Color(0.84f, 0.30f, 0.56f, 1f),
                    cost = 900000000000, kind = UpgradeKind.AddCpsPercentToTap, value = 0.04
                },
                new ClickUpgradePerk
                {
                    id = "boost_galactic_1", displayName = "Hyperdrive Delivery Fleet",
                    description = "Galactic Patisseries produce 3x cookies/sec.",
                    badgeText = "3x", badgeColor = new Color(0.84f, 0.30f, 0.56f, 1f),
                    cost = 2500000000000, kind = UpgradeKind.MultiplySinglePerk, value = 3.0, targetPerkId = "galactic_patisserie"
                },
                new ClickUpgradePerk
                {
                    id = "auto_boost_6", displayName = "Cosmic Bake Frenzy",
                    description = "All auto-clickers generate 4x cookies/sec.",
                    badgeText = "4x", badgeColor = new Color(0.95f, 0.76f, 0.12f, 1f),
                    cost = 18000000000000, kind = UpgradeKind.MultiplyAutoSpeed, value = 4.0
                }
            };
        }
    }
}
