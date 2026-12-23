using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CookieClicker
{
    public class CookieClickerUI : MonoBehaviour
    {
        [Header("Core")]
        public CookieClickerManager Manager;

        [Header("Top Coral HUD")]
        public Text CookieCountText;
        public Text CpsText;
        public Text CpcText;
        public Text EvolutionTierText;
        public Image EvolutionProgressFill;
        public Text MuteButtonText;
        public Text ResetButtonText;
        public Button MuteButton;
        public Button ResetButton;
        public Button OrbitStyleButton;
        public Text OrbitStyleButtonText;

        [Header("Layout 2 · Floating Quick-Buy Bar")]
        public Image QuickBuyBadgeBg;
        public Text QuickBuyBadgeText;
        public Text QuickBuyTitleText;
        public Text QuickBuySubText;
        public Text QuickBuyOwnedText;
        public Button QuickBuyButton;
        public Image QuickBuyButtonBg;
        public Text QuickBuyButtonText;

        [Header("Layout 2 · Bottom Dock")]
        public Button DockAutoButton;
        public Button DockUpgradesButton;
        public Text DockAutoText;
        public Text DockUpgradesText;

        [Header("Expandable Shop Sheet Drawer")]
        public GameObject ShopModalRoot;
        public Button ShopBackdropButton;
        public Button ShopCloseButton;
        public Button AutoPerksTabButton;
        public Button UpgradesTabButton;
        public Image AutoPerksTabBg;
        public Image UpgradesTabBg;
        public Text AutoPerksTabLabel;
        public Text UpgradesTabLabel;
        public Button BuyX1Button;
        public Button BuyX10Button;
        public Button BuyMaxButton;
        public Image BuyX1Bg;
        public Image BuyX10Bg;
        public Image BuyMaxBg;
        public GameObject BuyModeBar;
        public Transform ShopListContent;

        [Header("Shared Sprites & Font")]
        public Sprite CardSprite;
        public Sprite PillSprite;
        public Sprite CircleSprite;
        public Font UiFont;

        public enum ShopTab
        {
            AutoClickers,
            Upgrades
        }

        private ShopTab _activeTab = ShopTab.AutoClickers;
        private bool _resetArmed;
        private float _resetArmTimer;
        private AutoClickerPerk _currentQuickBuyPerk;

        private readonly List<AutoPerkRowView> _autoRows = new List<AutoPerkRowView>();
        private readonly List<UpgradeRowView> _upgradeRows = new List<UpgradeRowView>();

        // Bright Candy Arcade palette
        private static readonly Color CoralActive = new Color(1.00f, 0.42f, 0.38f, 1f);
        private static readonly Color AmberActive = new Color(1.00f, 0.68f, 0.23f, 1f);
        private static readonly Color TabInactiveBg = new Color(0.68f, 0.63f, 0.59f, 1f);
        private static readonly Color TabInactiveText = new Color(1f, 0.98f, 0.96f, 1f);
        private static readonly Color CardBgColor = Color.white;
        private static readonly Color CardOwnedColor = new Color(0.93f, 0.94f, 0.96f, 1f);
        private static readonly Color BuyGreen = new Color(0.30f, 0.81f, 0.38f, 1f);
        private static readonly Color BuyDisabled = new Color(0.74f, 0.78f, 0.83f, 1f);
        private static readonly Color SlateDark = new Color(0.19f, 0.22f, 0.28f, 1f);
        private static readonly Color SlateMuted = new Color(0.46f, 0.50f, 0.57f, 1f);
        private static readonly Color OwnedCoral = new Color(0.95f, 0.40f, 0.34f, 1f);

        private class AutoPerkRowView
        {
            public AutoClickerPerk Perk;
            public GameObject Root;
            public Text OwnedText;
            public Text RateText;
            public Button BuyButton;
            public Image BuyButtonBg;
            public Text BuyButtonLabel;
        }

        private class UpgradeRowView
        {
            public ClickUpgradePerk Upgrade;
            public GameObject Root;
            public Image CardBg;
            public Button BuyButton;
            public Image BuyButtonBg;
            public Text BuyButtonLabel;
        }

        private void Awake()
        {
            if (UiFont == null)
            {
                UiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        private void OnEnable()
        {
            if (Manager != null)
            {
                Manager.OnCurrencyChanged += RefreshHudAndAffordability;
                Manager.OnShopChanged += RefreshShopState;
                Manager.OnOrbitStyleChanged += RefreshOrbitStyleButton;
            }

            if (MuteButton != null) MuteButton.onClick.AddListener(ToggleMute);
            if (ResetButton != null) ResetButton.onClick.AddListener(HandleResetClicked);
            if (OrbitStyleButton != null) OrbitStyleButton.onClick.AddListener(() => Manager?.CycleOrbitStyle());
            if (QuickBuyButton != null) QuickBuyButton.onClick.AddListener(HandleQuickBuyClicked);

            if (DockAutoButton != null) DockAutoButton.onClick.AddListener(() => OpenShop(ShopTab.AutoClickers));
            if (DockUpgradesButton != null) DockUpgradesButton.onClick.AddListener(() => OpenShop(ShopTab.Upgrades));
            if (ShopBackdropButton != null) ShopBackdropButton.onClick.AddListener(CloseShop);
            if (ShopCloseButton != null) ShopCloseButton.onClick.AddListener(CloseShop);

            if (AutoPerksTabButton != null) AutoPerksTabButton.onClick.AddListener(() => SelectTab(ShopTab.AutoClickers));
            if (UpgradesTabButton != null) UpgradesTabButton.onClick.AddListener(() => SelectTab(ShopTab.Upgrades));
            if (BuyX1Button != null) BuyX1Button.onClick.AddListener(() => Manager?.SetBuyMode(1));
            if (BuyX10Button != null) BuyX10Button.onClick.AddListener(() => Manager?.SetBuyMode(10));
            if (BuyMaxButton != null) BuyMaxButton.onClick.AddListener(() => Manager?.SetBuyMode(-1));
        }

        private void OnDisable()
        {
            if (Manager != null)
            {
                Manager.OnCurrencyChanged -= RefreshHudAndAffordability;
                Manager.OnShopChanged -= RefreshShopState;
                Manager.OnOrbitStyleChanged -= RefreshOrbitStyleButton;
            }

            if (MuteButton != null) MuteButton.onClick.RemoveAllListeners();
            if (ResetButton != null) ResetButton.onClick.RemoveAllListeners();
            if (OrbitStyleButton != null) OrbitStyleButton.onClick.RemoveAllListeners();
            if (QuickBuyButton != null) QuickBuyButton.onClick.RemoveAllListeners();
            if (DockAutoButton != null) DockAutoButton.onClick.RemoveAllListeners();
            if (DockUpgradesButton != null) DockUpgradesButton.onClick.RemoveAllListeners();
            if (ShopBackdropButton != null) ShopBackdropButton.onClick.RemoveAllListeners();
            if (ShopCloseButton != null) ShopCloseButton.onClick.RemoveAllListeners();
            if (AutoPerksTabButton != null) AutoPerksTabButton.onClick.RemoveAllListeners();
            if (UpgradesTabButton != null) UpgradesTabButton.onClick.RemoveAllListeners();
            if (BuyX1Button != null) BuyX1Button.onClick.RemoveAllListeners();
            if (BuyX10Button != null) BuyX10Button.onClick.RemoveAllListeners();
            if (BuyMaxButton != null) BuyMaxButton.onClick.RemoveAllListeners();
        }

        private void Start()
        {
            BuildShopRows();
            SelectTab(ShopTab.AutoClickers);
            CloseShop();
            if (Manager != null) RefreshOrbitStyleButton(Manager.OrbitStyle);
            RefreshHudAndAffordability();
            RefreshShopState();
        }

        private void Update()
        {
            if (_resetArmed)
            {
                _resetArmTimer -= Time.unscaledDeltaTime;
                if (_resetArmTimer <= 0f)
                {
                    _resetArmed = false;
                    if (ResetButtonText != null) ResetButtonText.text = "RESET";
                }
            }

            // Smoothly update evolution progress bar & tier badge (shows next CPS milestone)
            if (Manager != null)
            {
                if (EvolutionTierText != null)
                {
                    EvolutionTierText.text = Manager.EvolutionHudLabel;
                }
                if (EvolutionProgressFill != null)
                {
                    EvolutionProgressFill.fillAmount = Mathf.Max(0.05f, Manager.EvolutionCurrentTierFraction);
                }
            }
        }

        public void OpenShop(ShopTab tab)
        {
            if (ShopModalRoot != null) ShopModalRoot.SetActive(true);
            SelectTab(tab);
        }

        public void CloseShop()
        {
            if (ShopModalRoot != null) ShopModalRoot.SetActive(false);
        }

        private void HandleQuickBuyClicked()
        {
            if (Manager == null || _currentQuickBuyPerk == null) return;
            Manager.TryBuySingleAutoPerk(_currentQuickBuyPerk);
        }

        private void RefreshOrbitStyleButton(OrbitRingStyle style)
        {
            if (OrbitStyleButtonText != null)
            {
                OrbitStyleButtonText.text = CookieClickerManager.GetOrbitStyleLabel(style);
            }
        }

        private void ToggleMute()
        {
            if (Manager == null || Manager.AudioSynth == null) return;
            bool next = !Manager.AudioSynth.IsMuted;
            Manager.AudioSynth.SetMuted(next);
            if (MuteButtonText != null)
            {
                MuteButtonText.text = next ? "SFX OFF" : "SFX ON";
            }
        }

        private void HandleResetClicked()
        {
            if (!_resetArmed)
            {
                _resetArmed = true;
                _resetArmTimer = 3f;
                if (ResetButtonText != null) ResetButtonText.text = "CONFIRM?";
                return;
            }

            _resetArmed = false;
            if (ResetButtonText != null) ResetButtonText.text = "RESET";
            Manager?.ResetProgress();
        }

        private void SelectTab(ShopTab tab)
        {
            _activeTab = tab;

            if (AutoPerksTabBg != null) AutoPerksTabBg.color = tab == ShopTab.AutoClickers ? CoralActive : TabInactiveBg;
            if (UpgradesTabBg != null) UpgradesTabBg.color = tab == ShopTab.Upgrades ? AmberActive : TabInactiveBg;
            if (AutoPerksTabLabel != null) AutoPerksTabLabel.color = tab == ShopTab.AutoClickers ? Color.white : TabInactiveText;
            if (UpgradesTabLabel != null) UpgradesTabLabel.color = tab == ShopTab.Upgrades ? Color.white : TabInactiveText;
            if (BuyModeBar != null) BuyModeBar.SetActive(tab == ShopTab.AutoClickers);

            foreach (var row in _autoRows)
            {
                row.Root.SetActive(tab == ShopTab.AutoClickers);
            }
            foreach (var row in _upgradeRows)
            {
                row.Root.SetActive(tab == ShopTab.Upgrades);
            }

            RefreshShopState();
        }

        private void BuildShopRows()
        {
            if (ShopListContent == null || Manager == null) return;

            for (int i = ShopListContent.childCount - 1; i >= 0; i--)
            {
                Destroy(ShopListContent.GetChild(i).gameObject);
            }
            _autoRows.Clear();
            _upgradeRows.Clear();

            foreach (var perk in Manager.AutoPerks)
            {
                _autoRows.Add(CreateAutoPerkRow(perk));
            }
            foreach (var upgrade in Manager.Upgrades)
            {
                _upgradeRows.Add(CreateUpgradeRow(upgrade));
            }
        }

        private AutoPerkRowView CreateAutoPerkRow(AutoClickerPerk perk)
        {
            var card = CreateCardShell($"Perk_{perk.id}", perk.badgeText, perk.badgeColor, perk.displayName, perk.description,
                out Text titleRightBadge, out Text subRateText, out Button buyBtn, out Image buyBg, out Text buyLabel);

            buyBtn.onClick.AddListener(() => Manager.TryBuyAutoPerk(perk));

            return new AutoPerkRowView
            {
                Perk = perk,
                Root = card,
                OwnedText = titleRightBadge,
                RateText = subRateText,
                BuyButton = buyBtn,
                BuyButtonBg = buyBg,
                BuyButtonLabel = buyLabel
            };
        }

        private UpgradeRowView CreateUpgradeRow(ClickUpgradePerk upgrade)
        {
            var card = CreateCardShell($"Upgrade_{upgrade.id}", upgrade.badgeText, upgrade.badgeColor, upgrade.displayName, upgrade.description,
                out Text titleRightBadge, out Text subRateText, out Button buyBtn, out Image buyBg, out Text buyLabel);

            titleRightBadge.text = "BOOST";
            subRateText.text = upgrade.description;
            buyBtn.onClick.AddListener(() => Manager.TryBuyUpgrade(upgrade));

            return new UpgradeRowView
            {
                Upgrade = upgrade,
                Root = card,
                CardBg = card.GetComponent<Image>(),
                BuyButton = buyBtn,
                BuyButtonBg = buyBg,
                BuyButtonLabel = buyLabel
            };
        }

        private GameObject CreateCardShell(
            string objName,
            string badgeText,
            Color badgeColor,
            string title,
            string subtitle,
            out Text ownedLabel,
            out Text rateLabel,
            out Button buyButton,
            out Image buyButtonBg,
            out Text buyButtonText)
        {
            var card = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            card.transform.SetParent(ShopListContent, false);

            var cardImg = card.GetComponent<Image>();
            cardImg.sprite = CardSprite;
            cardImg.type = CardSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            cardImg.color = CardBgColor;

            var layout = card.GetComponent<LayoutElement>();
            layout.preferredHeight = 148f;
            layout.minHeight = 148f;

            // Left circular stylized badge
            var badgeObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(card.transform, false);
            var badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0f, 0.5f);
            badgeRt.anchorMax = new Vector2(0f, 0.5f);
            badgeRt.pivot = new Vector2(0f, 0.5f);
            badgeRt.anchoredPosition = new Vector2(22f, 0f);
            badgeRt.sizeDelta = new Vector2(98f, 98f);
            var badgeImg = badgeObj.GetComponent<Image>();
            badgeImg.sprite = CircleSprite;
            badgeImg.color = badgeColor;

            var badgeLabel = CreateUiText("BadgeText", badgeObj.transform, badgeText, 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchRect(badgeLabel.rectTransform, 4f, 4f, 4f, 4f);

            // Title text
            var titleText = CreateUiText("Title", card.transform, title, 34, FontStyle.Bold, SlateDark, TextAnchor.MiddleLeft);
            var titleRt = titleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.5f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(140f, 4f);
            titleRt.offsetMax = new Vector2(-345f, -14f);

            // Owned badge text
            ownedLabel = CreateUiText("Owned", card.transform, "x0", 28, FontStyle.Bold, OwnedCoral, TextAnchor.MiddleRight);
            var ownedRt = ownedLabel.rectTransform;
            ownedRt.anchorMin = new Vector2(1f, 0.5f);
            ownedRt.anchorMax = new Vector2(1f, 1f);
            ownedRt.offsetMin = new Vector2(-350f, 4f);
            ownedRt.offsetMax = new Vector2(-252f, -14f);

            // Subtitle / CPS rate
            rateLabel = CreateUiText("SubRate", card.transform, subtitle, 24, FontStyle.Normal, SlateMuted, TextAnchor.MiddleLeft);
            var rateRt = rateLabel.rectTransform;
            rateRt.anchorMin = new Vector2(0f, 0f);
            rateRt.anchorMax = new Vector2(1f, 0.5f);
            rateRt.offsetMin = new Vector2(140f, 16f);
            rateRt.offsetMax = new Vector2(-252f, -4f);

            // Right Buy button
            var btnObj = new GameObject("BuyButton", typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(card.transform, false);
            var btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0.5f);
            btnRt.anchorMax = new Vector2(1f, 0.5f);
            btnRt.pivot = new Vector2(1f, 0.5f);
            btnRt.anchoredPosition = new Vector2(-22f, 0f);
            btnRt.sizeDelta = new Vector2(216f, 98f);

            buyButtonBg = btnObj.GetComponent<Image>();
            buyButtonBg.sprite = PillSprite != null ? PillSprite : CardSprite;
            buyButtonBg.type = buyButtonBg.sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            buyButtonBg.color = BuyDisabled;

            buyButton = btnObj.GetComponent<Button>();
            buyButton.targetGraphic = buyButtonBg;

            buyButtonText = CreateUiText("BuyLabel", btnObj.transform, "15\nBUY", 26, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            StretchRect(buyButtonText.rectTransform, 10f, 6f, 10f, 6f);

            return card;
        }

        private void RefreshHudAndAffordability()
        {
            if (Manager == null) return;

            if (CookieCountText != null)
            {
                CookieCountText.text = NumberFormatter.FormatCookies(Manager.Cookies);
            }
            if (CpsText != null)
            {
                CpsText.text = $"{NumberFormatter.FormatRate(Manager.CookiesPerSecond)} / sec";
            }
            if (CpcText != null)
            {
                CpcText.text = $"+{NumberFormatter.FormatRate(Manager.CookiesPerTap)} / tap";
            }

            // Refresh Layout 2 Quick-Buy floating card
            _currentQuickBuyPerk = Manager.GetRecommendedQuickBuyPerk();
            if (_currentQuickBuyPerk != null)
            {
                int owned = Manager.GetOwnedCount(_currentQuickBuyPerk.id);
                double cost = _currentQuickBuyPerk.GetSingleCost(owned);
                double eachCps = Manager.GetEffectivePerkCps(_currentQuickBuyPerk);
                bool canAfford = Manager.Cookies + 1e-6 >= cost;

                if (QuickBuyBadgeBg != null) QuickBuyBadgeBg.color = _currentQuickBuyPerk.badgeColor;
                if (QuickBuyBadgeText != null) QuickBuyBadgeText.text = _currentQuickBuyPerk.badgeText;
                if (QuickBuyTitleText != null) QuickBuyTitleText.text = _currentQuickBuyPerk.displayName;
                if (QuickBuyOwnedText != null) QuickBuyOwnedText.text = $"x{owned}";
                if (QuickBuySubText != null) QuickBuySubText.text = $"+{NumberFormatter.FormatRate(eachCps)}/s  •  Tap to auto-click faster";
                if (QuickBuyButton != null) QuickBuyButton.interactable = canAfford;
                if (QuickBuyButtonBg != null) QuickBuyButtonBg.color = canAfford ? BuyGreen : BuyDisabled;
                if (QuickBuyButtonText != null) QuickBuyButtonText.text = $"{NumberFormatter.FormatCookies(cost)}\nBUY";
            }

            // Update Dock Badges
            if (DockAutoText != null)
            {
                DockAutoText.text = $"AUTO-CLICKERS ({Manager.TotalAutoClickersOwned})";
            }
            if (DockUpgradesText != null)
            {
                int readyUpgrades = Manager.GetAffordableUpgradeCount();
                DockUpgradesText.text = readyUpgrades > 0 ? $"UPGRADES ({readyUpgrades} NEW!)" : $"UPGRADES ({Manager.TotalUpgradesOwned}/{Manager.Upgrades.Count})";
            }

            if (ShopModalRoot == null || !ShopModalRoot.activeSelf) return;

            if (_activeTab == ShopTab.AutoClickers)
            {
                foreach (var row in _autoRows)
                {
                    bool canBuy = Manager.CanAffordAutoPerk(row.Perk);
                    int qty = Manager.GetPlannedBuyCount(row.Perk);
                    double cost = Manager.GetPlannedBuyCost(row.Perk);

                    row.BuyButton.interactable = canBuy;
                    row.BuyButtonBg.color = canBuy ? BuyGreen : BuyDisabled;
                    string qtyTag = Manager.BuyMode == 1 ? "" : $" (+{qty})";
                    row.BuyButtonLabel.text = $"{NumberFormatter.FormatCookies(cost)}{qtyTag}\nBUY";
                }
            }
            else
            {
                foreach (var row in _upgradeRows)
                {
                    bool bought = Manager.IsUpgradePurchased(row.Upgrade.id);
                    if (bought)
                    {
                        row.BuyButton.interactable = false;
                        row.BuyButtonBg.color = new Color(0.55f, 0.60f, 0.66f, 0.85f);
                        row.BuyButtonLabel.text = "OWNED";
                        row.CardBg.color = CardOwnedColor;
                    }
                    else
                    {
                        bool canBuy = Manager.CanAffordUpgrade(row.Upgrade);
                        row.BuyButton.interactable = canBuy;
                        row.BuyButtonBg.color = canBuy ? BuyGreen : BuyDisabled;
                        row.BuyButtonLabel.text = $"{NumberFormatter.FormatCookies(row.Upgrade.cost)}\nUNLOCK";
                        row.CardBg.color = CardBgColor;
                    }
                }
            }
        }

        private void RefreshShopState()
        {
            if (Manager == null) return;

            if (BuyX1Bg != null) BuyX1Bg.color = Manager.BuyMode == 1 ? AmberActive : TabInactiveBg;
            if (BuyX10Bg != null) BuyX10Bg.color = Manager.BuyMode == 10 ? AmberActive : TabInactiveBg;
            if (BuyMaxBg != null) BuyMaxBg.color = Manager.BuyMode == -1 ? AmberActive : TabInactiveBg;

            foreach (var row in _autoRows)
            {
                int owned = Manager.GetOwnedCount(row.Perk.id);
                double eachCps = Manager.GetEffectivePerkCps(row.Perk);
                double totalCps = owned * eachCps;
                row.OwnedText.text = $"x{owned}";
                row.RateText.text = owned > 0
                    ? $"+{NumberFormatter.FormatRate(eachCps)}/s each  •  Total {NumberFormatter.FormatRate(totalCps)}/s"
                    : $"+{NumberFormatter.FormatRate(eachCps)} cookies / sec";
            }

            // Sort Upgrades so unowned upgrades stay at top and purchased ones settle at the bottom
            int siblingIdx = _autoRows.Count;
            foreach (var row in _upgradeRows)
            {
                if (!Manager.IsUpgradePurchased(row.Upgrade.id))
                {
                    row.Root.transform.SetSiblingIndex(siblingIdx++);
                }
            }
            foreach (var row in _upgradeRows)
            {
                if (Manager.IsUpgradePurchased(row.Upgrade.id))
                {
                    row.Root.transform.SetSiblingIndex(siblingIdx++);
                }
            }

            RefreshHudAndAffordability();
        }

        private Text CreateUiText(string name, Transform parent, string text, int fontSize, FontStyle style, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<Text>();
            label.font = UiFont;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = style;
            label.color = color;
            label.alignment = anchor;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static void StretchRect(RectTransform rt, float left, float bottom, float right, float top)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }
    }
}
