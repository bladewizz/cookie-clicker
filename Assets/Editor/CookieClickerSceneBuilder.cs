#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookieClicker.Editor
{
    [InitializeOnLoad]
    public static class CookieClickerSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/MainScene.unity";
        private const int SceneSchemaVersion = 2;
        private const string SchemaPrefKey = "CookieClicker_SceneSchemaVersion";

        static CookieClickerSceneBuilder()
        {
            EditorApplication.delayCall += AutoBuildIfMissing;
        }

        private static void AutoBuildIfMissing()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool needsUpgrade = EditorPrefs.GetInt(SchemaPrefKey, 0) < SceneSchemaVersion;
            if (File.Exists(ScenePath) && !needsUpgrade) return;

            BuildMobileScene();
            EditorPrefs.SetInt(SchemaPrefKey, SceneSchemaVersion);

            // Auto-launch the game in Play Mode once on initial build
            if (!SessionState.GetBool("CookieClicker_AutoLaunched", false))
            {
                SessionState.SetBool("CookieClicker_AutoLaunched", true);
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlaying)
                    {
                        EditorApplication.isPlaying = true;
                    }
                };
            }
        }

        [MenuItem("Tools/Cookie Clicker/Rebuild Mobile Scene")]
        public static void BuildMobileScene()
        {
            EnsureSpritesImported();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Load sprites
            Sprite bgGradient = LoadSprite("Assets/Sprites/bg_candy_gradient.png");
            Sprite sunburst = LoadSprite("Assets/Sprites/sunburst_glow.png");
            Sprite goldenAura = LoadSprite("Assets/Sprites/golden_aura.png");
            Sprite goldenSheen = LoadSprite("Assets/Sprites/golden_sheen.png");
            Sprite sparkleStar = LoadSprite("Assets/Sprites/sparkle_star.png");
            Sprite crumbSprite = LoadSprite("Assets/Sprites/cookie_crumb.png");
            Sprite cursorSprite = LoadSprite("Assets/Sprites/icon_cursor.png");
            Sprite cardSprite = LoadSprite("Assets/Sprites/ui_card_rounded.png");
            Sprite pillSprite = LoadSprite("Assets/Sprites/ui_pill_rounded.png");
            Sprite circleSprite = LoadSprite("Assets/Sprites/ui_circle.png");

            Sprite[] evolutionSprites =
            {
                LoadSprite("Assets/Sprites/cookie_tier1_flat.png"),
                LoadSprite("Assets/Sprites/cookie_tier2_cartoon.png"),
                LoadSprite("Assets/Sprites/cookie_tier3_painted.png"),
                LoadSprite("Assets/Sprites/cookie_tier4_craggy_realistic.png"),
                LoadSprite("Assets/Sprites/cookie_tier5_golden.png")
            };

            Sprite[] orbitStyleSprites =
            {
                LoadSprite("Assets/Sprites/orbit_mini_cookie.png"),
                LoadSprite("Assets/Sprites/orbit_choc_chip.png"),
                LoadSprite("Assets/Sprites/sparkle_star.png"),
                LoadSprite("Assets/Sprites/orbit_whisk.png")
            };

            // Main Camera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.46f, 0.84f, 0.97f, 1f);

            // EventSystem
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            // Core Game Manager + Audio Synthesizer
            var managerGo = new GameObject("CookieClickerManager", typeof(AudioSource), typeof(CookieAudioSynth), typeof(CookieClickerManager));
            var audioSynth = managerGo.GetComponent<CookieAudioSynth>();
            var manager = managerGo.GetComponent<CookieClickerManager>();
            manager.AudioSynth = audioSynth;
            manager.AutoPerks = PerkCatalog.CreateDefaultAutoPerks();
            manager.Upgrades = PerkCatalog.CreateDefaultUpgrades();

            // Portrait 9:16 Mobile Canvas (1080x1920 reference)
            var canvasGo = new GameObject("MobileCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var ui = canvasGo.AddComponent<CookieClickerUI>();
            ui.Manager = manager;
            ui.CardSprite = cardSprite;
            ui.PillSprite = pillSprite;
            ui.CircleSprite = circleSprite;
            ui.UiFont = uiFont;

            // Full-bleed Bright Candy sky-to-mint backdrop
            var bgGo = CreateImage("BackgroundGradient", canvasGo.transform, bgGradient, Color.white, false);
            Stretch(bgGo.rectTransform);

            // Rotating white sunburst rays behind cookie stage
            var raysGo = CreateImage("SunburstRays", canvasGo.transform, sunburst, new Color(1f, 1f, 1f, 0.85f), false);
            raysGo.rectTransform.anchorMin = new Vector2(0.5f, 0.52f);
            raysGo.rectTransform.anchorMax = new Vector2(0.5f, 0.52f);
            raysGo.rectTransform.sizeDelta = new Vector2(1550f, 1550f);

            // Mobile Safe Area Container
            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform), typeof(MobileSafeArea));
            safeGo.transform.SetParent(canvasGo.transform, false);
            var safeRt = safeGo.GetComponent<RectTransform>();
            Stretch(safeRt);

            // =========================================================
            // 1. TOP CORAL HUD CARD
            // =========================================================
            var hudFrame = CreateSlicedImage("TopHudCardFrame", safeRt, cardSprite, Color.white, false);
            hudFrame.rectTransform.anchorMin = new Vector2(0f, 1f);
            hudFrame.rectTransform.anchorMax = new Vector2(1f, 1f);
            hudFrame.rectTransform.pivot = new Vector2(0.5f, 1f);
            hudFrame.rectTransform.offsetMin = new Vector2(34f, -342f);
            hudFrame.rectTransform.offsetMax = new Vector2(-34f, -26f);

            var hudFill = CreateSlicedImage("TopHudCardFill", hudFrame.transform, cardSprite, new Color(0.98f, 0.39f, 0.37f, 1f), false);
            Stretch(hudFill.rectTransform, 8f, 8f, 8f, 8f);

            // SFX & RESET mini pills inside HUD top corners
            var sfxBtn = CreatePillButton("SfxButton", hudFill.transform, pillSprite, uiFont, "SFX ON", 24,
                new Color(1f, 1f, 1f, 0.28f), Color.white, out Text sfxTxt);
            var sfxRt = sfxBtn.GetComponent<RectTransform>();
            sfxRt.anchorMin = new Vector2(0f, 1f);
            sfxRt.anchorMax = new Vector2(0f, 1f);
            sfxRt.pivot = new Vector2(0f, 1f);
            sfxRt.anchoredPosition = new Vector2(24f, -20f);
            sfxRt.sizeDelta = new Vector2(156f, 54f);
            ui.MuteButton = sfxBtn;
            ui.MuteButtonText = sfxTxt;

            var resetBtn = CreatePillButton("ResetButton", hudFill.transform, pillSprite, uiFont, "RESET", 24,
                new Color(1f, 1f, 1f, 0.28f), Color.white, out Text resetTxt);
            var resetRt = resetBtn.GetComponent<RectTransform>();
            resetRt.anchorMin = new Vector2(1f, 1f);
            resetRt.anchorMax = new Vector2(1f, 1f);
            resetRt.pivot = new Vector2(1f, 1f);
            resetRt.anchoredPosition = new Vector2(-24f, -20f);
            resetRt.sizeDelta = new Vector2(166f, 54f);
            ui.ResetButton = resetBtn;
            ui.ResetButtonText = resetTxt;

            // Main Cookie Counter
            var countTxt = CreateText("CookieCountText", hudFill.transform, uiFont, "0", 86, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            var countRt = countTxt.rectTransform;
            countRt.anchorMin = new Vector2(0f, 1f);
            countRt.anchorMax = new Vector2(1f, 1f);
            countRt.pivot = new Vector2(0.5f, 1f);
            countRt.anchoredPosition = new Vector2(0f, -26f);
            countRt.sizeDelta = new Vector2(-360f, 110f);
            ui.CookieCountText = countTxt;

            // Cream CPS & Per-Tap pills
            var cpsPill = CreateSlicedImage("CpsPill", hudFill.transform, pillSprite, new Color(1f, 0.96f, 0.84f, 1f), false);
            cpsPill.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            cpsPill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            cpsPill.rectTransform.anchoredPosition = new Vector2(-180f, -172f);
            cpsPill.rectTransform.sizeDelta = new Vector2(332f, 66f);
            var cpsTxt = CreateText("CpsText", cpsPill.transform, uiFont, "0 / sec", 30, FontStyle.Bold, new Color(0.84f, 0.28f, 0.27f, 1f), TextAnchor.MiddleCenter);
            Stretch(cpsTxt.rectTransform);
            ui.CpsText = cpsTxt;

            var cpcPill = CreateSlicedImage("CpcPill", hudFill.transform, pillSprite, new Color(1f, 0.96f, 0.84f, 1f), false);
            cpcPill.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            cpcPill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            cpcPill.rectTransform.anchoredPosition = new Vector2(180f, -172f);
            cpcPill.rectTransform.sizeDelta = new Vector2(332f, 66f);
            var cpcTxt = CreateText("CpcText", cpcPill.transform, uiFont, "+1 / tap", 30, FontStyle.Bold, new Color(0.84f, 0.28f, 0.27f, 1f), TextAnchor.MiddleCenter);
            Stretch(cpcTxt.rectTransform);
            ui.CpcText = cpcTxt;

            // Evolution Tier Progress Strip inside bottom of HUD
            var evoBarBg = CreateSlicedImage("EvolutionBarBg", hudFill.transform, pillSprite, new Color(0.62f, 0.16f, 0.16f, 0.55f), false);
            evoBarBg.rectTransform.anchorMin = new Vector2(0f, 0f);
            evoBarBg.rectTransform.anchorMax = new Vector2(1f, 0f);
            evoBarBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            evoBarBg.rectTransform.offsetMin = new Vector2(32f, 20f);
            evoBarBg.rectTransform.offsetMax = new Vector2(-32f, 68f);

            var evoFill = CreateImage("EvolutionBarFill", evoBarBg.transform, pillSprite, new Color(1f, 0.84f, 0.28f, 1f), false);
            evoFill.type = Image.Type.Filled;
            evoFill.fillMethod = Image.FillMethod.Horizontal;
            evoFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            evoFill.fillAmount = 0.05f;
            Stretch(evoFill.rectTransform, 4f, 4f, 4f, 4f);
            ui.EvolutionProgressFill = evoFill;

            var evoTxt = CreateText("EvolutionTierText", evoBarBg.transform, uiFont, "Tier 1 · Flat 2D (0%)  •  Next: 15/s", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            var evoOutline = evoTxt.gameObject.AddComponent<Outline>();
            evoOutline.effectColor = new Color(0.45f, 0.14f, 0.10f, 0.85f);
            evoOutline.effectDistance = new Vector2(1.5f, -1.5f);
            Stretch(evoTxt.rectTransform);
            ui.EvolutionTierText = evoTxt;

            // Orbit Ring Style Toggle Pill right below HUD top-right
            var orbitBtn = CreatePillButton("OrbitStyleButton", safeRt, pillSprite, uiFont, "ORBIT: COOKIES", 23,
                new Color(1f, 1f, 1f, 0.88f), new Color(0.24f, 0.44f, 0.54f, 1f), out Text orbitTxt);
            var orbitBtnRt = orbitBtn.GetComponent<RectTransform>();
            orbitBtnRt.anchorMin = new Vector2(1f, 1f);
            orbitBtnRt.anchorMax = new Vector2(1f, 1f);
            orbitBtnRt.pivot = new Vector2(1f, 1f);
            orbitBtnRt.anchoredPosition = new Vector2(-38f, -360f);
            orbitBtnRt.sizeDelta = new Vector2(268f, 56f);
            ui.OrbitStyleButton = orbitBtn;
            ui.OrbitStyleButtonText = orbitTxt;

            // =========================================================
            // 2. GIANT DEAD-CENTER COOKIE STAGE (Layout 2 Hero!)
            // =========================================================
            var stageGo = new GameObject("CookieCenterStage", typeof(RectTransform));
            stageGo.transform.SetParent(safeRt, false);
            var stageRt = stageGo.GetComponent<RectTransform>();
            stageRt.anchorMin = new Vector2(0.5f, 0.53f);
            stageRt.anchorMax = new Vector2(0.5f, 0.53f);
            stageRt.sizeDelta = new Vector2(760f, 760f);

            // Golden evolution aura bloom behind cookie
            var auraImg = CreateImage("GoldenAura", stageRt, goldenAura, new Color(1f, 0.88f, 0.36f, 0f), false);
            auraImg.rectTransform.sizeDelta = new Vector2(760f, 760f);

            // Orbiting mini auto-clicker cursors ring
            var orbitGo = new GameObject("OrbitRingRoot", typeof(RectTransform));
            orbitGo.transform.SetParent(stageRt, false);
            var orbitRt = orbitGo.GetComponent<RectTransform>();
            orbitRt.sizeDelta = new Vector2(720f, 720f);

            // Tactile Cookie Hit Target & Visual Wrapper
            var cookieBtnGo = new GameObject("CookieTapTarget", typeof(RectTransform), typeof(Image), typeof(CookieButtonFeedback));
            cookieBtnGo.transform.SetParent(stageRt, false);
            var cookieBtnRt = cookieBtnGo.GetComponent<RectTransform>();
            cookieBtnRt.sizeDelta = new Vector2(610f, 610f);
            var hitImg = cookieBtnGo.GetComponent<Image>();
            hitImg.sprite = circleSprite;
            hitImg.color = new Color(1f, 1f, 1f, 0.004f); // Invisible circular tap hitbox

            var cookieVisualGo = new GameObject("CookieVisual", typeof(RectTransform));
            cookieVisualGo.transform.SetParent(cookieBtnRt, false);
            var cookieVisualRt = cookieVisualGo.GetComponent<RectTransform>();
            Stretch(cookieVisualRt);

            // Subtle grounded drop shadow beneath cookie
            var cookieShadow = CreateImage("CookieShadow", cookieVisualRt, circleSprite, new Color(0.14f, 0.28f, 0.38f, 0.24f), false);
            cookieShadow.rectTransform.anchoredPosition = new Vector2(0f, -24f);
            cookieShadow.rectTransform.sizeDelta = new Vector2(530f, 515f);

            // Base Tier Cookie Sprite + Smooth Blend Overlay Sprite
            var baseCookieImg = CreateImage("CookieBaseSprite", cookieVisualRt, evolutionSprites[0], Color.white, false);
            baseCookieImg.preserveAspect = true;
            Stretch(baseCookieImg.rectTransform, 14f, 14f, 14f, 14f);

            var blendCookieImg = CreateImage("CookieBlendSprite", cookieVisualRt, evolutionSprites[1], new Color(1f, 1f, 1f, 0f), false);
            blendCookieImg.preserveAspect = true;
            Stretch(blendCookieImg.rectTransform, 14f, 14f, 14f, 14f);

            // Circular Mask + Sweeping Glossy Golden Sheen
            var sheenMaskGo = new GameObject("GoldenSheenMask", typeof(RectTransform), typeof(Image), typeof(Mask));
            sheenMaskGo.transform.SetParent(cookieVisualRt, false);
            var sheenMaskRt = sheenMaskGo.GetComponent<RectTransform>();
            Stretch(sheenMaskRt, 36f, 36f, 36f, 36f);
            var sheenMaskImg = sheenMaskGo.GetComponent<Image>();
            sheenMaskImg.sprite = circleSprite;
            sheenMaskImg.raycastTarget = false;
            sheenMaskGo.GetComponent<Mask>().showMaskGraphic = false;

            var sheenImg = CreateImage("GoldenSheenSweep", sheenMaskRt, goldenSheen, new Color(1f, 0.95f, 0.72f, 0f), false);
            sheenImg.rectTransform.sizeDelta = new Vector2(360f, 640f);

            // Effects layer for flying crumbs, golden sparkles & floating +N popups
            var fxGo = new GameObject("EffectsLayer", typeof(RectTransform));
            fxGo.transform.SetParent(stageRt, false);
            var fxRt = fxGo.GetComponent<RectTransform>();
            Stretch(fxRt);

            var feedback = cookieBtnGo.GetComponent<CookieButtonFeedback>();
            feedback.Manager = manager;
            feedback.CookieVisual = cookieVisualRt;
            feedback.CookieBaseImage = baseCookieImg;
            feedback.CookieBlendImage = blendCookieImg;
            feedback.GoldenAuraImage = auraImg;
            feedback.GoldenSheenRect = sheenImg.rectTransform;
            feedback.GoldenSheenImage = sheenImg;
            feedback.SunburstGlow = raysGo.rectTransform;
            feedback.OrbitRingRoot = orbitRt;
            feedback.EffectsLayer = fxRt;
            feedback.EvolutionSprites = evolutionSprites;
            feedback.OrbitStyleSprites = orbitStyleSprites;
            feedback.CrumbSprite = crumbSprite;
            feedback.CursorSprite = cursorSprite;
            feedback.SparkleSprite = sparkleStar;
            feedback.PopupFont = uiFont;

            // =========================================================
            // 3. LAYOUT 2 · FLOATING QUICK-BUY NEXT PERK CARD
            // =========================================================
            var qbHeader = CreateText("QuickBuyHeader", safeRt, uiFont, "QUICK BUY NEXT PERK", 24, FontStyle.Bold, new Color(0.24f, 0.45f, 0.53f, 1f), TextAnchor.MiddleLeft);
            qbHeader.rectTransform.anchorMin = new Vector2(0f, 0f);
            qbHeader.rectTransform.anchorMax = new Vector2(1f, 0f);
            qbHeader.rectTransform.offsetMin = new Vector2(54f, 388f);
            qbHeader.rectTransform.offsetMax = new Vector2(-54f, 428f);

            var qbCard = CreateSlicedImage("QuickBuyCard", safeRt, cardSprite, Color.white, false);
            qbCard.rectTransform.anchorMin = new Vector2(0f, 0f);
            qbCard.rectTransform.anchorMax = new Vector2(1f, 0f);
            qbCard.rectTransform.offsetMin = new Vector2(34f, 226f);
            qbCard.rectTransform.offsetMax = new Vector2(-34f, 382f);

            var qbBadge = CreateImage("QuickBuyBadge", qbCard.transform, circleSprite, new Color(0.95f, 0.54f, 0.22f, 1f), false);
            qbBadge.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            qbBadge.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            qbBadge.rectTransform.pivot = new Vector2(0f, 0.5f);
            qbBadge.rectTransform.anchoredPosition = new Vector2(24f, 0f);
            qbBadge.rectTransform.sizeDelta = new Vector2(104f, 104f);
            var qbBadgeTxt = CreateText("QuickBuyBadgeText", qbBadge.transform, uiFont, "CUR", 28, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Stretch(qbBadgeTxt.rectTransform);

            var qbTitle = CreateText("QuickBuyTitle", qbCard.transform, uiFont, "Auto Cursor", 34, FontStyle.Bold, new Color(0.19f, 0.22f, 0.28f, 1f), TextAnchor.MiddleLeft);
            qbTitle.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            qbTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            qbTitle.rectTransform.offsetMin = new Vector2(148f, 6f);
            qbTitle.rectTransform.offsetMax = new Vector2(-350f, -14f);

            var qbOwned = CreateText("QuickBuyOwned", qbCard.transform, uiFont, "x0", 28, FontStyle.Bold, new Color(0.95f, 0.40f, 0.34f, 1f), TextAnchor.MiddleRight);
            qbOwned.rectTransform.anchorMin = new Vector2(1f, 0.5f);
            qbOwned.rectTransform.anchorMax = new Vector2(1f, 1f);
            qbOwned.rectTransform.offsetMin = new Vector2(-356f, 6f);
            qbOwned.rectTransform.offsetMax = new Vector2(-262f, -14f);

            var qbSub = CreateText("QuickBuySub", qbCard.transform, uiFont, "+0.5/s  •  Tap to auto-click faster", 24, FontStyle.Normal, new Color(0.46f, 0.50f, 0.57f, 1f), TextAnchor.MiddleLeft);
            qbSub.rectTransform.anchorMin = new Vector2(0f, 0f);
            qbSub.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            qbSub.rectTransform.offsetMin = new Vector2(148f, 16f);
            qbSub.rectTransform.offsetMax = new Vector2(-262f, -4f);

            var qbBtn = CreatePillButton("QuickBuyButton", qbCard.transform, pillSprite, uiFont, "15\nBUY", 28,
                new Color(0.74f, 0.78f, 0.83f, 1f), Color.white, out Text qbBtnTxt);
            var qbBtnRt = qbBtn.GetComponent<RectTransform>();
            qbBtnRt.anchorMin = new Vector2(1f, 0.5f);
            qbBtnRt.anchorMax = new Vector2(1f, 0.5f);
            qbBtnRt.pivot = new Vector2(1f, 0.5f);
            qbBtnRt.anchoredPosition = new Vector2(-24f, 0f);
            qbBtnRt.sizeDelta = new Vector2(220f, 102f);

            ui.QuickBuyBadgeBg = qbBadge;
            ui.QuickBuyBadgeText = qbBadgeTxt;
            ui.QuickBuyTitleText = qbTitle;
            ui.QuickBuyOwnedText = qbOwned;
            ui.QuickBuySubText = qbSub;
            ui.QuickBuyButton = qbBtn;
            ui.QuickBuyButtonBg = qbBtn.GetComponent<Image>();
            ui.QuickBuyButtonText = qbBtnTxt;

            // =========================================================
            // 4. LAYOUT 2 · FLOATING BOTTOM DOCK
            // =========================================================
            var dockCard = CreateSlicedImage("BottomDock", safeRt, cardSprite, Color.white, false);
            dockCard.rectTransform.anchorMin = new Vector2(0f, 0f);
            dockCard.rectTransform.anchorMax = new Vector2(1f, 0f);
            dockCard.rectTransform.offsetMin = new Vector2(34f, 34f);
            dockCard.rectTransform.offsetMax = new Vector2(-34f, 196f);

            var dockAutoBtn = CreatePillButton("DockAutoClickersButton", dockCard.transform, pillSprite, uiFont, "AUTO-CLICKERS (0)", 30,
                new Color(1.00f, 0.42f, 0.38f, 1f), Color.white, out Text dockAutoTxt);
            var dockAutoRt = dockAutoBtn.GetComponent<RectTransform>();
            dockAutoRt.anchorMin = new Vector2(0f, 0f);
            dockAutoRt.anchorMax = new Vector2(0.5f, 1f);
            dockAutoRt.offsetMin = new Vector2(24f, 24f);
            dockAutoRt.offsetMax = new Vector2(-12f, -24f);
            ui.DockAutoButton = dockAutoBtn;
            ui.DockAutoText = dockAutoTxt;

            var dockUpgBtn = CreatePillButton("DockUpgradesButton", dockCard.transform, pillSprite, uiFont, "UPGRADES (0/8)", 30,
                new Color(1.00f, 0.68f, 0.23f, 1f), Color.white, out Text dockUpgTxt);
            var dockUpgRt = dockUpgBtn.GetComponent<RectTransform>();
            dockUpgRt.anchorMin = new Vector2(0.5f, 0f);
            dockUpgRt.anchorMax = new Vector2(1f, 1f);
            dockUpgRt.offsetMin = new Vector2(12f, 24f);
            dockUpgRt.offsetMax = new Vector2(-24f, -24f);
            ui.DockUpgradesButton = dockUpgBtn;
            ui.DockUpgradesText = dockUpgTxt;

            // =========================================================
            // 5. EXPANDABLE SHOP SHEET DRAWER (MODAL OVERLAY)
            // =========================================================
            var modalRoot = new GameObject("ShopModalDrawer", typeof(RectTransform));
            modalRoot.transform.SetParent(safeRt, false);
            var modalRt = modalRoot.GetComponent<RectTransform>();
            Stretch(modalRt);
            ui.ShopModalRoot = modalRoot;

            // Tap-outside backdrop scrim
            var backdropGo = new GameObject("BackdropScrim", typeof(RectTransform), typeof(Image), typeof(Button));
            backdropGo.transform.SetParent(modalRt, false);
            var backdropRt = backdropGo.GetComponent<RectTransform>();
            Stretch(backdropRt);
            var backdropImg = backdropGo.GetComponent<Image>();
            backdropImg.color = new Color(0.08f, 0.16f, 0.24f, 0.46f);
            ui.ShopBackdropButton = backdropGo.GetComponent<Button>();

            // Warm cream bottom sheet (covers bottom 66% of phone screen)
            var sheet = CreateSlicedImage("ShopSheetPanel", modalRt, cardSprite, new Color(1.00f, 0.96f, 0.92f, 1f), false);
            sheet.rectTransform.anchorMin = new Vector2(0f, 0f);
            sheet.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            sheet.rectTransform.offsetMin = new Vector2(16f, 16f);
            sheet.rectTransform.offsetMax = new Vector2(-16f, 0f);

            // Top tab row + Close button
            var tabAutoBtn = CreatePillButton("TabAutoClickers", sheet.transform, pillSprite, uiFont, "AUTO-CLICKERS", 28,
                new Color(1.00f, 0.42f, 0.38f, 1f), Color.white, out Text tabAutoTxt);
            var tabAutoRt = tabAutoBtn.GetComponent<RectTransform>();
            tabAutoRt.anchorMin = new Vector2(0f, 1f);
            tabAutoRt.anchorMax = new Vector2(0f, 1f);
            tabAutoRt.pivot = new Vector2(0f, 1f);
            tabAutoRt.anchoredPosition = new Vector2(26f, -28f);
            tabAutoRt.sizeDelta = new Vector2(360f, 80f);
            ui.AutoPerksTabButton = tabAutoBtn;
            ui.AutoPerksTabBg = tabAutoBtn.GetComponent<Image>();
            ui.AutoPerksTabLabel = tabAutoTxt;

            var tabUpgBtn = CreatePillButton("TabUpgrades", sheet.transform, pillSprite, uiFont, "UPGRADES", 28,
                new Color(0.68f, 0.63f, 0.59f, 1f), Color.white, out Text tabUpgTxt);
            var tabUpgRt = tabUpgBtn.GetComponent<RectTransform>();
            tabUpgRt.anchorMin = new Vector2(0f, 1f);
            tabUpgRt.anchorMax = new Vector2(0f, 1f);
            tabUpgRt.pivot = new Vector2(0f, 1f);
            tabUpgRt.anchoredPosition = new Vector2(404f, -28f);
            tabUpgRt.sizeDelta = new Vector2(290f, 80f);
            ui.UpgradesTabButton = tabUpgBtn;
            ui.UpgradesTabBg = tabUpgBtn.GetComponent<Image>();
            ui.UpgradesTabLabel = tabUpgTxt;

            var closeBtn = CreatePillButton("ShopCloseButton", sheet.transform, pillSprite, uiFont, "CLOSE", 26,
                new Color(0.24f, 0.28f, 0.35f, 1f), Color.white, out _);
            var closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-26f, -28f);
            closeRt.sizeDelta = new Vector2(170f, 80f);
            ui.ShopCloseButton = closeBtn;

            // Buy Quantity Bar (x1 / x10 / MAX)
            var buyBarGo = new GameObject("BuyModeBar", typeof(RectTransform));
            buyBarGo.transform.SetParent(sheet.transform, false);
            var buyBarRt = buyBarGo.GetComponent<RectTransform>();
            buyBarRt.anchorMin = new Vector2(0f, 1f);
            buyBarRt.anchorMax = new Vector2(1f, 1f);
            buyBarRt.pivot = new Vector2(0.5f, 1f);
            buyBarRt.anchoredPosition = new Vector2(0f, -124f);
            buyBarRt.sizeDelta = new Vector2(-52f, 64f);
            ui.BuyModeBar = buyBarGo;

            var qtyLabel = CreateText("QtyLabel", buyBarRt, uiFont, "BUY QUANTITY:", 24, FontStyle.Bold, new Color(0.47f, 0.38f, 0.34f, 1f), TextAnchor.MiddleLeft);
            qtyLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            qtyLabel.rectTransform.anchorMax = new Vector2(0.4f, 1f);
            qtyLabel.rectTransform.offsetMin = Vector2.zero;
            qtyLabel.rectTransform.offsetMax = Vector2.zero;

            var bx1 = CreatePillButton("BuyX1", buyBarRt, pillSprite, uiFont, "x1", 26, new Color(1.00f, 0.68f, 0.23f, 1f), Color.white, out _);
            PositionRightPill(bx1.GetComponent<RectTransform>(), -268f, 118f);
            var bx10 = CreatePillButton("BuyX10", buyBarRt, pillSprite, uiFont, "x10", 26, new Color(0.68f, 0.63f, 0.59f, 1f), Color.white, out _);
            PositionRightPill(bx10.GetComponent<RectTransform>(), -138f, 118f);
            var bxMax = CreatePillButton("BuyMax", buyBarRt, pillSprite, uiFont, "MAX", 26, new Color(0.68f, 0.63f, 0.59f, 1f), Color.white, out _);
            PositionRightPill(bxMax.GetComponent<RectTransform>(), 0f, 126f);

            ui.BuyX1Button = bx1; ui.BuyX1Bg = bx1.GetComponent<Image>();
            ui.BuyX10Button = bx10; ui.BuyX10Bg = bx10.GetComponent<Image>();
            ui.BuyMaxButton = bxMax; ui.BuyMaxBg = bxMax.GetComponent<Image>();

            // ScrollView for Perk & Upgrade cards
            var scrollGo = new GameObject("ShopScrollView", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollGo.transform.SetParent(sheet.transform, false);
            var scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(24f, 24f);
            scrollRt.offsetMax = new Vector2(-24f, -206f);
            var scrollBg = scrollGo.GetComponent<Image>();
            scrollBg.color = new Color(1f, 1f, 1f, 0.01f);
            scrollGo.GetComponent<Mask>().showMaskGraphic = false;

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(scrollRt, false);
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.padding = new RectOffset(4, 4, 6, 24);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = scrollGo.GetComponent<ScrollRect>();
            scrollRect.viewport = scrollRt;
            scrollRect.content = contentRt;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.scrollSensitivity = 36f;

            ui.ShopListContent = contentRt;
            modalRoot.SetActive(false);

            // Save scene & register in Build Settings
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            EditorPrefs.SetInt(SchemaPrefKey, SceneSchemaVersion);
            AssetDatabase.Refresh();

            Debug.Log("[CookieClicker] Mobile 9:16 Layout 2 scene built with 5-tier Cookie Evolution! Set Game view to 9:16 Portrait (1080x1920) and press Play.");
        }

        private static void EnsureSpritesImported()
        {
            string[] spriteFiles = Directory.GetFiles("Assets/Sprites", "*.png");
            foreach (string path in spriteFiles)
            {
                string norm = path.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(norm) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.mipmapEnabled = false;
                    importer.alphaIsTransparency = true;
                    if (norm.EndsWith("ui_card_rounded.png") || norm.EndsWith("ui_pill_rounded.png"))
                    {
                        importer.spriteBorder = new Vector4(28f, 28f, 28f, 28f);
                    }
                    importer.SaveAndReimport();
                }
            }
        }

        private static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static Image CreateSlicedImage(string name, Transform parent, Sprite sprite, Color color, bool raycast)
        {
            var img = CreateImage(name, parent, sprite, color, raycast);
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            return img;
        }

        private static Text CreateText(string name, Transform parent, Font font, string text, int fontSize, FontStyle style, Color color, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            return t;
        }

        private static Button CreatePillButton(string name, Transform parent, Sprite pill, Font font, string label, int fontSize, Color bgColor, Color textColor, out Text outText)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = pill;
            img.type = pill != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = bgColor;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            outText = CreateText("Label", go.transform, font, label, fontSize, FontStyle.Bold, textColor, TextAnchor.MiddleCenter);
            Stretch(outText.rectTransform, 10f, 4f, 10f, 4f);
            return btn;
        }

        private static void PositionRightPill(RectTransform rt, float rightOffset, float width)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = new Vector2(rightOffset, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
        }

        private static void Stretch(RectTransform rt, float l = 0f, float b = 0f, float r = 0f, float t = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
        }
    }
}
#endif
