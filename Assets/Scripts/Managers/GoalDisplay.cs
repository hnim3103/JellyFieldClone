using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GoalDisplay : MonoBehaviour {
    [SerializeField] private ScoreManager scoreManager;
    [SerializeField] private RectTransform goalContainer;

    [Header("Sprites & Assets")]
    [SerializeField] private Sprite checkSprite;
    [Tooltip("9-sliced white rounded rect, tinted per element")]
    [SerializeField] private Sprite roundedSprite;
    [SerializeField] private TMP_FontAsset fontAsset;

    [Header("UI Layout & Aesthetics")]
    [SerializeField] private float cardWidth = 96f;
    [SerializeField] private float cardHeight = 124f;
    [SerializeField] private float blockSize = 60f;
    [SerializeField] private float spacing = 14f;
    [SerializeField] private float countFontSize = 30f;

    private class GoalCard {
        public RectTransform root;
        public Image background;
        public RectTransform block;
        public Image blockImage;
        public Image check;
        public TextMeshProUGUI count;
        public RectTransform progressFill;
        public int total;
        public int lastRemaining;
    }

    private readonly Dictionary<JellyColor, GoalCard> cards = new Dictionary<JellyColor, GoalCard>();

    private static readonly Color CardColor = new Color(0.13f, 0.08f, 0.24f, 0.88f);
    private static readonly Color CardDoneColor = new Color(0.08f, 0.32f, 0.18f, 0.9f);

    // Vibrant, rich jelly color palette for UI
    private static readonly Dictionary<JellyColor, Color> ColorMap = new Dictionary<JellyColor, Color> {
        { JellyColor.Aquamarine, new Color(0.12f, 0.88f, 0.75f) }, // Vibrant Teal/Cyan
        { JellyColor.Emerald, new Color(0.15f, 0.82f, 0.40f) }, // Rich Green
        { JellyColor.Ruby, new Color(0.95f, 0.26f, 0.28f) }, // Vibrant Red
        { JellyColor.Sapphire, new Color(0.22f, 0.58f, 0.95f) }, // Bright Blue
        { JellyColor.Topaz, new Color(1.00f, 0.76f, 0.08f) }, // Warm Amber Yellow
    };

    private void Awake() {
        if (goalContainer == null) {
            goalContainer = transform as RectTransform;
        }
    }

    public void Initialize(LevelTarget[] targets) {

        ClearAll();

        if (targets == null || targets.Length == 0) return;

        EnsureLayoutGroup();

        for (int i = 0; i < targets.Length; i++) {
            JellyColor color = (JellyColor)targets[i].color;
            CreateGoalCard(color, targets[i].count);
        }

        RefreshUI();
    }

    private void ClearAll() {
        if (goalContainer == null) return;

        for (int i = goalContainer.childCount - 1; i >= 0; i--) {
            Destroy(goalContainer.GetChild(i).gameObject);
        }
        cards.Clear();
    }

    private void EnsureLayoutGroup() {
        if (goalContainer == null) return;

        HorizontalLayoutGroup hlg = goalContainer.GetComponent<HorizontalLayoutGroup>();
        if (hlg == null) {
            hlg = goalContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
        }
        hlg.spacing = spacing;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.padding = new RectOffset(24, 24, 18, 18);

        ContentSizeFitter csf = goalContainer.GetComponent<ContentSizeFitter>();
        if (csf == null) {
            csf = goalContainer.gameObject.AddComponent<ContentSizeFitter>();
        }
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private Image CreateRounded(string name, Transform parent, Color color, float cornerScale = 1f) {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image img = obj.GetComponent<Image>();
        img.sprite = roundedSprite;
        img.type = Image.Type.Sliced;
        // Higher multiplier = smaller on-screen corner radius
        img.pixelsPerUnitMultiplier = cornerScale;
        img.color = color;
        return img;
    }

    private static RectTransform Place(Image img, Vector2 anchor, Vector2 size, Vector2 pos) {
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    private void CreateGoalCard(JellyColor jellyColor, int count) {
        GoalCard card = new GoalCard { total = Mathf.Max(1, count), lastRemaining = count };
        Color uiColor = ColorMap.TryGetValue(jellyColor, out Color c) ? c : Color.white;

        // Card body with a soft drop shadow
        card.background = CreateRounded($"GoalCard_{jellyColor}", goalContainer, CardColor);
        card.root = card.background.rectTransform;
        card.root.sizeDelta = new Vector2(cardWidth, cardHeight);
        LayoutElement le = card.root.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = cardWidth;
        le.preferredHeight = cardHeight;
        Shadow shadow = card.root.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.35f);
        shadow.effectDistance = new Vector2(0f, -4f);

        // Jelly swatch: darker rim + colored body + glossy highlight
        Image rim = CreateRounded("BlockRim", card.root, uiColor * 0.65f + new Color(0, 0, 0, 0.35f), 1.2f);
        card.block = Place(rim, new Vector2(0.5f, 1f), new Vector2(blockSize, blockSize), new Vector2(0f, -10f));
        card.blockImage = CreateRounded("ColorBlock", card.block, uiColor, 1.4f);
        RectTransform body = card.blockImage.rectTransform;
        body.anchorMin = Vector2.zero;
        body.anchorMax = Vector2.one;
        body.offsetMin = new Vector2(0f, 4f);
        body.offsetMax = Vector2.zero;
        Image gloss = CreateRounded("Gloss", body, new Color(1f, 1f, 1f, 0.35f), 3f);
        Place(gloss, new Vector2(0.5f, 1f), new Vector2(blockSize * 0.6f, blockSize * 0.18f), new Vector2(0f, -6f));

        //  Checkmark Icon over the swatch
        GameObject checkObj = new GameObject("CheckIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        card.check = checkObj.GetComponent<Image>();
        checkObj.transform.SetParent(card.block, false);
        Place(card.check, new Vector2(0.5f, 0.5f), new Vector2(blockSize * 0.7f, blockSize * 0.7f), Vector2.zero);
        if (checkSprite != null) {
            card.check.sprite = checkSprite;
        }
        checkObj.SetActive(false);

        // Remaining Count Text
        GameObject textObj = new GameObject("CountText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.SetParent(card.root, false);
        textRect.anchorMin = textRect.anchorMax = textRect.pivot = new Vector2(0.5f, 0f);
        textRect.sizeDelta = new Vector2(cardWidth, countFontSize + 4f);
        textRect.anchoredPosition = new Vector2(0f, 17f);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();

        // Copy font asset if null
        TMP_FontAsset fontToUse = fontAsset;
        if (fontToUse == null) {
            TextMeshProUGUI existingText = FindAnyObjectByType<TextMeshProUGUI>();
            if (existingText != null && existingText.font != null) {
                fontToUse = existingText.font;
            }
        }
        if (fontToUse != null) {
            tmp.font = fontToUse;
        }

        tmp.text = count.ToString();
        tmp.fontSize = countFontSize;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.fontStyle = FontStyles.Bold;
        tmp.enableAutoSizing = false;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = new Color32(30, 15, 50, 255);
        card.count = tmp;

        // Progress bar along the bottom
        Image track = CreateRounded("ProgressTrack", card.root, new Color(0f, 0f, 0f, 0.35f), 4f);
        RectTransform trackRect = Place(track, new Vector2(0.5f, 0f), new Vector2(cardWidth - 20f, 8f), new Vector2(0f, 9f));
        Image fill = CreateRounded("ProgressFill", trackRect, uiColor, 4f);
        card.progressFill = fill.rectTransform;
        card.progressFill.anchorMin = Vector2.zero;
        card.progressFill.anchorMax = new Vector2(0f, 1f);
        card.progressFill.pivot = new Vector2(0f, 0.5f);
        card.progressFill.offsetMin = card.progressFill.offsetMax = Vector2.zero;

        cards[jellyColor] = card;
    }

    public void RefreshUI() {
        if (scoreManager == null) return;

        foreach (var kvp in cards) {
            GoalCard card = kvp.Value;
            int remaining = scoreManager.GetRemaining(kvp.Key);
            bool done = remaining <= 0;

            if (remaining != card.lastRemaining) {
                if (done) Sfx.Play("goal");
                StartCoroutine(Punch(done ? card.block : card.root, done ? 1.35f : 1.15f));
                card.lastRemaining = remaining;
            }

            card.count.gameObject.SetActive(!done);
            card.count.text = remaining.ToString();
            card.check.gameObject.SetActive(done);
            card.background.color = done ? CardDoneColor : CardColor;
            card.progressFill.anchorMax = new Vector2(1f - Mathf.Clamp01((float)remaining / card.total), 1f);
        }
    }

    private static IEnumerator Punch(RectTransform target, float peak) {
        const float duration = 0.3f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime) {
            if (target == null) yield break;
            // Quick overshoot then a damped settle back to 1
            float n = t / duration;
            float s = 1f + (peak - 1f) * Mathf.Sin(n * Mathf.PI) * (1f - n * 0.5f);
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if (target != null) target.localScale = Vector3.one;
    }
}
