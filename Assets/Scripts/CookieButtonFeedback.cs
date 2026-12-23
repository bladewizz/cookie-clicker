using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookieClicker
{
    public class CookieButtonFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [Header("References")]
        public CookieClickerManager Manager;
        public RectTransform CookieVisual;
        public Image CookieBaseImage;
        public Image CookieBlendImage;
        public Image GoldenAuraImage;
        public RectTransform GoldenSheenRect;
        public Image GoldenSheenImage;
        public RectTransform SunburstGlow;
        public RectTransform OrbitRingRoot;
        public RectTransform EffectsLayer;

        [Header("Evolution Sprites (T1 Flat -> T5 Golden Ridged)")]
        public Sprite[] EvolutionSprites = new Sprite[5];

        [Header("Configurable Orbit Ring Sprites (MiniCookie, ChocChip, Sparkle, Whisk)")]
        public Sprite[] OrbitStyleSprites = new Sprite[4];

        [Header("Particles & Icons")]
        public Sprite CrumbSprite;
        public Sprite CursorSprite;
        public Sprite SparkleSprite;
        public Font PopupFont;

        [Header("Juice Tuning")]
        public float PressScale = 0.89f;
        public float ReleaseOvershootScale = 1.07f;
        public float SpringStiffness = 22f;
        public float OrbitRadius = 325f;
        public int MaxOrbitItems = 20;

        private Vector3 _targetScale = Vector3.one;
        private Vector3 _currentScale = Vector3.one;
        private float _idleTime;
        private float _orbitAngle;
        private float _sheenPhase;
        private float _sparkleTimer;
        private bool _isPressed;
        private int _displayedTier = -1;
        private int _displayedQuarterStep = -1;

        private readonly List<RectTransform> _orbitItems = new List<RectTransform>();
        private readonly List<FloatingPopup> _activePopups = new List<FloatingPopup>();
        private readonly List<FlyingCrumb> _activeCrumbs = new List<FlyingCrumb>();
        private readonly List<SparkleFx> _activeSparkles = new List<SparkleFx>();

        private class FloatingPopup
        {
            public RectTransform Rect;
            public Text Label;
            public Vector2 Velocity;
            public float Age;
            public float Lifetime;
            public Color BaseColor;
        }

        private class FlyingCrumb
        {
            public RectTransform Rect;
            public Image Img;
            public Vector2 Velocity;
            public float AngularSpeed;
            public float Age;
            public float Lifetime;
        }

        private class SparkleFx
        {
            public RectTransform Rect;
            public Image Img;
            public float Age;
            public float Lifetime;
            public float MaxScale;
            public float SpinSpeed;
        }

        private void OnEnable()
        {
            if (Manager != null)
            {
                Manager.OnManualCookieClicked += HandleManualClick;
                Manager.OnAutoCookiePulse += HandleAutoPulse;
                Manager.OnShopChanged += RefreshOrbitRing;
                Manager.OnTierEvolved += HandleTierEvolved;
                Manager.OnOrbitStyleChanged += HandleOrbitStyleChanged;
            }
        }

        private void OnDisable()
        {
            if (Manager != null)
            {
                Manager.OnManualCookieClicked -= HandleManualClick;
                Manager.OnAutoCookiePulse -= HandleAutoPulse;
                Manager.OnShopChanged -= RefreshOrbitRing;
                Manager.OnTierEvolved -= HandleTierEvolved;
                Manager.OnOrbitStyleChanged -= HandleOrbitStyleChanged;
            }
        }

        private void Start()
        {
            if (PopupFont == null)
            {
                PopupFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (CookieBlendImage != null)
            {
                // Disable ghostly alpha-morph overlay — always show crisp discrete cookie tiers
                CookieBlendImage.gameObject.SetActive(false);
            }
            UpdateEvolutionVisuals(0f);
            RefreshOrbitRing();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _isPressed = true;
            _targetScale = new Vector3(PressScale, PressScale, 1f);
            Manager?.ClickCookie(eventData.position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
            _currentScale = new Vector3(ReleaseOvershootScale, ReleaseOvershootScale, 1f);
            _targetScale = Vector3.one;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _idleTime += dt;

            float breathe = _isPressed ? 0f : Mathf.Sin(_idleTime * 2.4f) * 0.015f;
            Vector3 desired = _targetScale + new Vector3(breathe, breathe, 0f);
            _currentScale = Vector3.Lerp(_currentScale, desired, 1f - Mathf.Exp(-SpringStiffness * dt));
            if (CookieVisual != null)
            {
                CookieVisual.localScale = _currentScale;
            }

            if (SunburstGlow != null)
            {
                float speedBoost = Manager != null ? Mathf.Min(54f, Mathf.Log10((float)Manager.CookiesPerSecond + 1f) * 14f) : 0f;
                SunburstGlow.Rotate(0f, 0f, -(12f + speedBoost) * dt);
            }

            UpdateEvolutionVisuals(dt);

            if (OrbitRingRoot != null && _orbitItems.Count > 0)
            {
                float orbitSpeed = 24f;
                if (Manager != null)
                {
                    orbitSpeed += Mathf.Min(96f, Manager.VisualAutoClicksPerSecond * 7f);
                }
                _orbitAngle += orbitSpeed * dt;
                UpdateOrbitPositions();
            }

            UpdatePopups(dt);
            UpdateCrumbs(dt);
            UpdateSparkles(dt);
        }

        private void HandleTierEvolved(int newTier)
        {
            _currentScale = new Vector3(1.18f, 1.18f, 1f);
            SpawnPopup($"TIER {newTier + 1} EVOLVED!", new Vector2(0f, 240f), new Color(1f, 0.92f, 0.35f, 1f), 54, 1.45f);
            for (int i = 0; i < 14; i++)
            {
                float a = (i / 14f) * Mathf.PI * 2f;
                SpawnSparkle(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(140f, 280f), Random.Range(42f, 74f));
            }
        }

        private void HandleOrbitStyleChanged(OrbitRingStyle _)
        {
            RefreshOrbitRing();
        }

        private void UpdateEvolutionVisuals(float dt)
        {
            if (Manager == null) return;

            int tierIdx = Manager.EvolutionTierIndex;
            int qStep = Manager.EvolutionQuarterStep; // 0, 1 (25%), 2 (50%), 3 (75%)

            // Clean discrete sprite swap (zero ghostly double-image fade)
            if (tierIdx != _displayedTier && EvolutionSprites != null && tierIdx < EvolutionSprites.Length && CookieBaseImage != null)
            {
                _displayedTier = tierIdx;
                if (EvolutionSprites[tierIdx] != null)
                {
                    CookieBaseImage.sprite = EvolutionSprites[tierIdx];
                }
            }

            // Crisp 25% step feedback inside each tier: subtle warm golden sheen & sparkle ping on each 25% notch
            if (qStep != _displayedQuarterStep)
            {
                bool steppedUp = _displayedQuarterStep >= 0 && qStep > _displayedQuarterStep && tierIdx == _displayedTier;
                _displayedQuarterStep = qStep;
                if (steppedUp)
                {
                    _currentScale = new Vector3(1.09f, 1.09f, 1f);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = Random.Range(0f, Mathf.PI * 2f);
                        SpawnSparkle(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(130f, 240f), Random.Range(32f, 54f));
                    }
                }
            }

            // Quantized 25%-stepped polish intensity (0.0 -> 1.0 across 16 distinct clean milestones)
            float steppedPolish = Mathf.Clamp01((tierIdx + (qStep * 0.25f)) / 4f);

            // Subtle warm golden luster tint on cookie as you advance through each 25% milestone
            if (CookieBaseImage != null)
            {
                float warmth = tierIdx >= 4 ? 0.14f : (qStep * 0.03f + tierIdx * 0.02f);
                CookieBaseImage.color = Color.Lerp(Color.white, new Color(1f, 0.96f, 0.84f, 1f), warmth);
            }

            // Progressive golden aura behind cookie (steps up cleanly every 25%)
            if (GoldenAuraImage != null)
            {
                float auraStrength = Mathf.Clamp01((steppedPolish - 0.18f) / 0.82f);
                float pulse = 0.90f + 0.10f * Mathf.Sin(_idleTime * 3.0f);
                GoldenAuraImage.color = new Color(1f, 0.88f, 0.36f, auraStrength * 0.90f * pulse);
                float auraScale = 0.92f + auraStrength * 0.26f + 0.04f * Mathf.Sin(_idleTime * 2.4f);
                GoldenAuraImage.rectTransform.localScale = new Vector3(auraScale, auraScale, 1f);
            }

            // Sweeping glossy golden sheen across cookie (gets faster & brighter at each 25% step)
            if (GoldenSheenRect != null && GoldenSheenImage != null)
            {
                float sheenStrength = Mathf.Clamp01((steppedPolish - 0.24f) / 0.76f);
                if (sheenStrength > 0.01f)
                {
                    float speed = Mathf.Lerp(0.30f, 0.78f, sheenStrength);
                    _sheenPhase = (_sheenPhase + dt * speed) % 1.45f;
                    float x = Mathf.Lerp(-520f, 520f, Mathf.Clamp01(_sheenPhase));
                    GoldenSheenRect.anchoredPosition = new Vector2(x, 0f);
                    float edgeFade = Mathf.Sin(Mathf.Clamp01(_sheenPhase) * Mathf.PI);
                    GoldenSheenImage.color = new Color(1f, 0.95f, 0.72f, sheenStrength * 0.62f * edgeFade);
                }
                else
                {
                    GoldenSheenImage.color = new Color(1f, 0.95f, 0.72f, 0f);
                }
            }

            // Ambient golden sparkles ramping up cleanly from 25% of Tier 2 onward
            if (steppedPolish >= 0.30f && SparkleSprite != null)
            {
                float rate = Mathf.Lerp(0.7f, 6.0f, (steppedPolish - 0.30f) / 0.70f);
                _sparkleTimer += dt * rate;
                if (_sparkleTimer >= 1f)
                {
                    _sparkleTimer -= 1f;
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    float r = Random.Range(125f, 280f);
                    SpawnSparkle(new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r), Random.Range(28f, 56f));
                }
            }
        }

        private void HandleManualClick(double amount, Vector2 screenPos)
        {
            Vector2 localPos = ScreenToEffectsLocal(screenPos);
            SpawnPopup($"+{NumberFormatter.FormatRate(amount)}", localPos + new Vector2(Random.Range(-22f, 22f), 32f), Color.white, 54, 0.85f);
            SpawnCrumbs(localPos, 5);

            if (Manager != null && Manager.EvolutionTierIndex >= 2)
            {
                SpawnSparkle(localPos + Random.insideUnitCircle * 44f, Random.Range(34f, 60f));
            }
        }

        private void HandleAutoPulse(double amount)
        {
            if (!_isPressed)
            {
                _currentScale = new Vector3(1.036f, 1.036f, 1f);
            }

            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector2 edgePos = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(145f, 235f);
            SpawnPopup($"+{NumberFormatter.FormatRate(amount)}", edgePos, new Color(1f, 0.94f, 0.48f, 1f), 36, 0.72f);
            SpawnCrumbs(edgePos * 0.72f, 2);

            if (Manager != null && Manager.EvolutionTierIndex >= 3)
            {
                SpawnSparkle(edgePos, Random.Range(24f, 44f));
            }
        }

        private Sprite GetActiveOrbitSprite()
        {
            if (Manager == null || Manager.OrbitStyle == OrbitRingStyle.Off) return null;
            int idx = (int)Manager.OrbitStyle;
            if (OrbitStyleSprites != null && idx >= 0 && idx < OrbitStyleSprites.Length && OrbitStyleSprites[idx] != null)
            {
                return OrbitStyleSprites[idx];
            }
            return CrumbSprite != null ? CrumbSprite : CursorSprite;
        }

        private void RefreshOrbitRing()
        {
            if (OrbitRingRoot == null || Manager == null) return;

            Sprite activeSprite = GetActiveOrbitSprite();
            int desiredCount = activeSprite == null ? 0 : Mathf.Min(MaxOrbitItems, Manager.TotalAutoClickersOwned);

            while (_orbitItems.Count < desiredCount)
            {
                var go = new GameObject($"OrbitIcon_{_orbitItems.Count}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(OrbitRingRoot, false);
                var img = go.GetComponent<Image>();
                img.raycastTarget = false;
                var rt = go.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(56f, 56f);
                _orbitItems.Add(rt);
            }

            while (_orbitItems.Count > desiredCount)
            {
                int last = _orbitItems.Count - 1;
                Destroy(_orbitItems[last].gameObject);
                _orbitItems.RemoveAt(last);
            }

            for (int i = 0; i < _orbitItems.Count; i++)
            {
                var img = _orbitItems[i].GetComponent<Image>();
                if (img != null) img.sprite = activeSprite;
            }

            UpdateOrbitPositions();
        }

        private void UpdateOrbitPositions()
        {
            int count = _orbitItems.Count;
            if (count == 0) return;

            float tapFreq = Manager != null ? Mathf.Clamp(2.4f + Manager.VisualAutoClicksPerSecond * 0.55f, 2.4f, 10f) : 3f;
            bool spinSelf = Manager != null && (Manager.OrbitStyle == OrbitRingStyle.MiniCookies || Manager.OrbitStyle == OrbitRingStyle.SparkleStars);

            for (int i = 0; i < count; i++)
            {
                float deg = _orbitAngle + (360f / count) * i;
                float rad = deg * Mathf.Deg2Rad;
                float bob = Mathf.Sin(_idleTime * tapFreq + i * 1.3f) * 14f;
                float r = OrbitRadius + bob;

                Vector2 pos = new Vector2(Mathf.Cos(rad) * r, Mathf.Sin(rad) * r);
                RectTransform rt = _orbitItems[i];
                rt.anchoredPosition = pos;
                rt.localRotation = spinSelf
                    ? Quaternion.Euler(0f, 0f, _idleTime * 65f + i * 30f)
                    : Quaternion.Euler(0f, 0f, deg + 90f);
            }
        }

        private Vector2 ScreenToEffectsLocal(Vector2 screenPos)
        {
            if (EffectsLayer == null) return Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(EffectsLayer, screenPos, null, out Vector2 localPoint);
            return localPoint;
        }

        private void SpawnPopup(string text, Vector2 localPos, Color color, int fontSize, float lifetime)
        {
            if (EffectsLayer == null) return;

            var go = new GameObject("FloatingCookieText", typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(EffectsLayer, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = localPos;
            rt.sizeDelta = new Vector2(460f, 90f);

            var label = go.GetComponent<Text>();
            label.font = PopupFont;
            label.text = text;
            label.fontSize = fontSize;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0.91f, 0.32f, 0.29f, 0.95f);
            outline.effectDistance = new Vector2(3.2f, -3.2f);

            _activePopups.Add(new FloatingPopup
            {
                Rect = rt,
                Label = label,
                Velocity = new Vector2(Random.Range(-42f, 42f), Random.Range(165f, 225f)),
                Age = 0f,
                Lifetime = lifetime,
                BaseColor = color
            });
        }

        private void SpawnCrumbs(Vector2 localPos, int count)
        {
            if (EffectsLayer == null || CrumbSprite == null) return;

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Crumb", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(EffectsLayer, false);

                var rt = go.GetComponent<RectTransform>();
                rt.anchoredPosition = localPos + Random.insideUnitCircle * 26f;
                float size = Random.Range(20f, 34f);
                rt.sizeDelta = new Vector2(size, size);

                var img = go.GetComponent<Image>();
                img.sprite = CrumbSprite;
                img.raycastTarget = false;

                float angle = Random.Range(25f, 155f) * Mathf.Deg2Rad;
                float speed = Random.Range(210f, 420f);

                _activeCrumbs.Add(new FlyingCrumb
                {
                    Rect = rt,
                    Img = img,
                    Velocity = new Vector2(Mathf.Cos(angle) * speed * (Random.value > 0.5f ? 1f : -1f) * 0.65f, Mathf.Abs(Mathf.Sin(angle)) * speed),
                    AngularSpeed = Random.Range(-340f, 340f),
                    Age = 0f,
                    Lifetime = Random.Range(0.55f, 0.85f)
                });
            }
        }

        private void SpawnSparkle(Vector2 localPos, float size)
        {
            if (EffectsLayer == null || SparkleSprite == null) return;

            var go = new GameObject("GoldenSparkle", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(EffectsLayer, false);

            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = localPos;
            rt.sizeDelta = new Vector2(size, size);
            rt.localScale = Vector3.zero;

            var img = go.GetComponent<Image>();
            img.sprite = SparkleSprite;
            img.raycastTarget = false;

            _activeSparkles.Add(new SparkleFx
            {
                Rect = rt,
                Img = img,
                Age = 0f,
                Lifetime = Random.Range(0.55f, 0.95f),
                MaxScale = Random.Range(0.85f, 1.35f),
                SpinSpeed = Random.Range(-110f, 110f)
            });
        }

        private void UpdatePopups(float dt)
        {
            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                var p = _activePopups[i];
                p.Age += dt;
                if (p.Age >= p.Lifetime)
                {
                    Destroy(p.Rect.gameObject);
                    _activePopups.RemoveAt(i);
                    continue;
                }

                float t = p.Age / p.Lifetime;
                p.Rect.anchoredPosition += p.Velocity * dt;
                p.Velocity *= Mathf.Pow(0.28f, dt);

                float scale = t < 0.15f ? Mathf.Lerp(0.75f, 1.14f, t / 0.15f) : Mathf.Lerp(1.14f, 0.92f, (t - 0.15f) / 0.85f);
                p.Rect.localScale = new Vector3(scale, scale, 1f);

                Color c = p.BaseColor;
                c.a = 1f - Mathf.Pow(t, 2f);
                p.Label.color = c;
            }
        }

        private void UpdateCrumbs(float dt)
        {
            for (int i = _activeCrumbs.Count - 1; i >= 0; i--)
            {
                var c = _activeCrumbs[i];
                c.Age += dt;
                if (c.Age >= c.Lifetime)
                {
                    Destroy(c.Rect.gameObject);
                    _activeCrumbs.RemoveAt(i);
                    continue;
                }

                c.Velocity.y -= 980f * dt;
                c.Rect.anchoredPosition += c.Velocity * dt;
                c.Rect.Rotate(0f, 0f, c.AngularSpeed * dt);

                float t = c.Age / c.Lifetime;
                Color col = Color.white;
                col.a = 1f - Mathf.Pow(t, 2.2f);
                c.Img.color = col;
            }
        }

        private void UpdateSparkles(float dt)
        {
            for (int i = _activeSparkles.Count - 1; i >= 0; i--)
            {
                var s = _activeSparkles[i];
                s.Age += dt;
                if (s.Age >= s.Lifetime)
                {
                    Destroy(s.Rect.gameObject);
                    _activeSparkles.RemoveAt(i);
                    continue;
                }

                float t = s.Age / s.Lifetime;
                float bell = Mathf.Sin(t * Mathf.PI);
                float sc = bell * s.MaxScale;
                s.Rect.localScale = new Vector3(sc, sc, 1f);
                s.Rect.Rotate(0f, 0f, s.SpinSpeed * dt);
                s.Img.color = new Color(1f, 0.95f, 0.65f, bell);
            }
        }
    }
}
