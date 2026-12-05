using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace ZombieEscape
{
    /// <summary>
    /// All screens: main menu, HUD (health, stamina, objective, prompt, crosshair, timer, wave warning,
    /// subtitles, toasts, held item), document reader, journal, pause, settings, game over and victory.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager I { get; private set; }

        RectTransform hud, menuRoot, pauseRoot, settingsRoot, gameOverRoot, victoryRoot, docRoot, journalRoot, journalList;
        Image crosshair, healthFill, staminaFill, fade, overlay;
        Text prompt, objective, subObjective, timer, toast, subtitle, wave, held, keyItems, docTitle, docBody, docCaption, gameOverInfo, victoryTime, victoryBest, victoryExtra, menuBest, journalMemories;
        Text bigText, caption;
        CanvasGroup toastCg, subtitleCg, waveCg, staminaCg, hudCg, bigCg, captionCg;
        float bigT, bigDur, captionT;
        Color overlayFrom, overlayTo; float overlayT, overlayDur;
        bool cinematic;
        RectTransform docSymbols, menuContent;
        float toastT, subT, waveT, fadeT;
        int docOpenFrame;
        bool returnToJournal;
        GameState settingsReturn;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { I = null; }

        public static UIManager Create()
        {
            var go = new GameObject("UI");
            var ui = go.AddComponent<UIManager>();
            ui.Build();
            return ui;
        }

        void Awake() { I = this; }
        void OnDestroy() { if (I == this) I = null; }

        void Start()
        {
            GameManager.I.StateChanged += OnState;
            OnState(GameManager.I.State);
        }

        // ------------------------------------------------------------------ public API

        public void Toast(string msg, float dur = 3.2f)
        {
            if (toast == null) return;
            toast.text = msg;
            toastT = dur;
        }

        public void Subtitle(string speaker, string line, float dur)
        {
            if (subtitle == null) return;
            subtitle.text = string.IsNullOrEmpty(speaker) ? line : $"<color=#F2B86B>{speaker}:</color> {line}";
            subT = dur;
        }

        /// <summary>Hides the HUD for the ending cinematic.</summary>
        public void SetCinematic(bool on) { cinematic = on; }

        /// <summary>Full-screen colour fade used by the ending (white / black), above the HUD.</summary>
        public void Overlay(Color c, float fromAlpha, float toAlpha, float seconds)
        {
            overlayFrom = new Color(c.r, c.g, c.b, fromAlpha);
            overlayTo = new Color(c.r, c.g, c.b, toAlpha);
            overlayDur = Mathf.Max(0.01f, seconds);
            overlayT = 0;
            overlay.gameObject.SetActive(true);
            overlay.color = overlayFrom;
        }

        /// <summary>Large centred words over everything (the ending's last lines).</summary>
        public void BigText(string text, Color c, float seconds)
        {
            bigText.text = text;
            bigText.color = c;
            bigDur = seconds;
            bigT = seconds;
        }

        /// <summary>Lower-third description used in the cinematic (what the player notices).</summary>
        public void Caption(string text, float seconds)
        {
            caption.text = text;
            captionT = seconds;
        }

        public void WaveWarning(string msg)
        {
            if (wave == null) return;
            wave.text = msg;
            waveT = 4.5f;
        }

        public void ShowDocument(Document d, bool isNew)
        {
            var gm = GameManager.I;
            if (gm.State == GameState.Playing) gm.BeginReading();
            if (gm.State != GameState.Reading) return;
            journalRoot.gameObject.SetActive(false);
            docRoot.gameObject.SetActive(true);
            docOpenFrame = Time.frameCount;
            docTitle.text = d.Title;
            docBody.text = d.Body;
            foreach (Transform c in docSymbols) Destroy(c.gameObject);
            bool hasSyms = d.Symbols != null && d.Symbols.Length > 0;
            docCaption.text = hasSyms ? d.SymbolCaption ?? "" : "";
            docSymbols.gameObject.SetActive(hasSyms);
            if (hasSyms)
            {
                int n = d.Symbols.Length;
                float w = 120, gap = 50;
                float start = -(n - 1) * (w + gap) / 2f;
                for (int i = 0; i < n; i++)
                {
                    var ri = UIF.Rect("Sym" + i, docSymbols).gameObject.AddComponent<RawImage>();
                    ri.texture = Tex.SymbolTex(d.Symbols[i], UIF.Ink, UIF.PaperCol, 128);
                    ri.raycastTarget = false;
                    UIF.Place(ri.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(start + i * (w + gap), 12), new Vector2(w, w));
                    if (n > 1)
                    {
                        var num = UIF.Txt(docSymbols, "Num" + i, $"{i + 1}. {Tex.SymbolName(d.Symbols[i])}", 20, UIF.Ink);
                        UIF.Place(num.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(start + i * (w + gap), -68), new Vector2(170, 30));
                        if (i < n - 1)
                        {
                            var arrow = UIF.Txt(docSymbols, "Arrow" + i, ">", 40, UIF.Ink);
                            UIF.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(start + i * (w + gap) + (w + gap) / 2, 12), new Vector2(40, 60));
                        }
                    }
                }
            }
            if (isNew) Toast("Added to your journal (Tab).", 2.5f);
        }

        // ------------------------------------------------------------------ state

        void OnState(GameState s)
        {
            menuRoot.gameObject.SetActive(s == GameState.Menu);
            hud.gameObject.SetActive(s == GameState.Playing || s == GameState.Reading || s == GameState.Paused);
            pauseRoot.gameObject.SetActive(s == GameState.Paused);
            gameOverRoot.gameObject.SetActive(s == GameState.GameOver);
            victoryRoot.gameObject.SetActive(s == GameState.Victory);
            settingsRoot.gameObject.SetActive(false);
            if (s != GameState.Reading)
            {
                docRoot.gameObject.SetActive(false);
                journalRoot.gameObject.SetActive(false);
            }
            var gm = GameManager.I;
            if (s == GameState.Menu)
                menuBest.text = GameSettings.BestTime > 0 ? "Best escape: " + GameSettings.FormatTime(GameSettings.BestTime) : "";
            if (s == GameState.GameOver)
                gameOverInfo.text = "You lasted " + GameSettings.FormatTime(gm.ElapsedTime) + ".\nThe building will still be here when you come back.";
            if (s == GameState.Victory)
            {
                victoryTime.text = "Completion time:  <color=#F2B86B>" + GameSettings.FormatTime(gm.ElapsedTime) + "</color>";
                string best = gm.NewBestTime ? "New best time!" : "Best: " + GameSettings.FormatTime(GameSettings.BestTime);
                int hints = HintSystem.I != null ? HintSystem.I.HintsUsed : 0;
                victoryBest.text = $"{best}      Memories found: {Journal.CollectibleCount}/{Journal.CollectibleTotal}      Hints used: {hints}";
                victoryExtra.text = Progression.Has(Flag.AllCollectibles)
                    ? "There is a receipt in your pocket. Two coffees, one tea. It is dated tomorrow."
                    : "";
                overlay.gameObject.SetActive(false);
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (gm == null) return;
            float dt = Time.unscaledDeltaTime;
            var kb = Keyboard.current;

            if (fadeT > 0)
            {
                fadeT -= dt;
                fade.color = new Color(0, 0, 0, Mathf.Clamp01(fadeT / 2.5f));
                fade.gameObject.SetActive(fadeT > 0);
            }

            // ending overlays (unscaled so they also run while the world is paused)
            if (overlay.gameObject.activeSelf && overlayT < overlayDur)
            {
                overlayT += dt;
                overlay.color = Color.Lerp(overlayFrom, overlayTo, Mathf.SmoothStep(0, 1, overlayT / overlayDur));
                if (overlayT >= overlayDur && overlayTo.a <= 0.001f) overlay.gameObject.SetActive(false);
            }
            bigT -= dt; captionT -= dt;
            bigCg.alpha = bigT > 0 ? Mathf.Clamp01(Mathf.Min((bigDur - bigT) / 0.8f, bigT / 0.8f)) : 0f;
            captionCg.alpha = Mathf.Clamp01(captionT * 1.5f);
            hudCg.alpha = Mathf.MoveTowards(hudCg.alpha, cinematic ? 0f : 1f, dt * 2f);
            FitMenu();

            if (hud.gameObject.activeSelf)
            {
                var it = gm.Interactor;
                string p = it != null ? it.FocusPrompt : null;
                prompt.text = p != null && gm.State == GameState.Playing ? "Press <b><color=#F2B86B>E</color></b> to " + p : "";
                float cs = p != null ? 12f : 6f;
                crosshair.rectTransform.sizeDelta = Vector2.Lerp(crosshair.rectTransform.sizeDelta, new Vector2(cs, cs), dt * 15f);
                crosshair.color = p != null ? UIF.Accent : new Color(1, 1, 1, 0.75f);
                objective.text = Progression.Objective;
                subObjective.text = Progression.SubObjective;
                if (Inventory.Items.Count > 0)
                {
                    var sb = new System.Text.StringBuilder("<size=18><color=#9A948A>CARRYING</color></size>\n");
                    foreach (var k in Inventory.Items) sb.Append("<color=#F2B86B>•</color> ").Append(Inventory.Name(k)).Append('\n');
                    keyItems.text = sb.ToString();
                }
                else keyItems.text = "";
                timer.text = GameSettings.FormatTime(gm.ElapsedTime);
                if (gm.Health != null) SetBar(healthFill, gm.Health.Health01);
                if (gm.Player != null)
                {
                    SetBar(staminaFill, gm.Player.Stamina01);
                    staminaCg.alpha = Mathf.MoveTowards(staminaCg.alpha, gm.Player.Stamina01 < 0.999f ? 1f : 0f, dt * 2f);
                }
                held.text = it != null && it.Held != null
                    ? $"Holding: <color=#F2B86B>{it.Held.DisplayName}</color>\n<size=18>LMB  throw     Q  drop</size>"
                    : "";
            }

            toastT -= dt; subT -= dt; waveT -= dt;
            toastCg.alpha = Mathf.Clamp01(toastT * 2f);
            subtitleCg.alpha = Mathf.Clamp01(subT * 2f);
            waveCg.alpha = Mathf.Clamp01(waveT) * (0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f));

            if (kb == null) return;
            if (cinematic) return;
            if (gm.State == GameState.Reading && Time.frameCount != docOpenFrame)
            {
                bool close = kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
                bool tab = kb.tabKey.wasPressedThisFrame;
                if (docRoot.gameObject.activeSelf && (close || tab))
                {
                    docRoot.gameObject.SetActive(false);
                    if (returnToJournal || tab) { OpenJournal(); }
                    else gm.EndReading();
                }
                else if (journalRoot.gameObject.activeSelf && (close || tab))
                {
                    journalRoot.gameObject.SetActive(false);
                    returnToJournal = false;
                    gm.EndReading();
                }
            }
            else if (gm.State == GameState.Playing && kb.tabKey.wasPressedThisFrame && gm.LastStateChangeFrame != Time.frameCount)
            {
                if (Journal.Entries.Count == 0) Toast("Your journal is empty. Read notes and documents to collect clues.");
                else { gm.BeginReading(); OpenJournal(); }
            }
        }

        static void SetBar(Image fill, float v)
        {
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(v), 1);
        }

        void OpenJournal()
        {
            docOpenFrame = Time.frameCount;
            returnToJournal = true;
            journalRoot.gameObject.SetActive(true);
            foreach (Transform c in journalList) Destroy(c.gameObject);
            journalMemories.text = $"Memories found: {Journal.CollectibleCount} / {Journal.CollectibleTotal}";
            for (int i = 0; i < Journal.Entries.Count; i++)
            {
                var d = Journal.Entries[i];
                int col = i / 9, row = i % 9;
                UIF.Btn(journalList, (d.Collectible ? "◆ " : "") + d.Title, () =>
                {
                    journalRoot.gameObject.SetActive(false);
                    ShowDocument(d, false);
                    docOpenFrame = Time.frameCount;
                }, new Vector2(-290 + col * 580, 250 - row * 62), new Vector2(540, 54));
            }
        }

        public void FadeIn(float seconds = 2.5f)
        {
            fadeT = seconds;
            fade.gameObject.SetActive(true);
            fade.color = Color.black;
        }

        // ------------------------------------------------------------------ construction

        void Build()
        {
            var cgo = new GameObject("Canvas");
            cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = cgo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<GraphicRaycaster>();
            var ct = cgo.transform;

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                var mod = es.AddComponent<InputSystemUIInputModule>();
                mod.AssignDefaultActions();
            }

            BuildHud(ct);
            BuildDocument(ct);
            BuildJournal(ct);
            BuildMenu(ct);
            BuildPause(ct);
            BuildSettings(ct);
            BuildGameOver(ct);
            BuildVictory(ct);

            fade = UIF.Img(ct, "Fade", Color.black);
            UIF.Stretch(fade.rectTransform);
            fade.gameObject.SetActive(false);

            // ending layers: overlay colour, big words, captions (on top of everything)
            overlay = UIF.Img(ct, "EndingOverlay", Color.clear);
            UIF.Stretch(overlay.rectTransform);
            overlay.raycastTarget = false;
            overlay.gameObject.SetActive(false);
            var bigRoot = UIF.Rect("BigText", ct);
            UIF.Stretch(bigRoot);
            bigCg = bigRoot.gameObject.AddComponent<CanvasGroup>();
            bigCg.alpha = 0; bigCg.blocksRaycasts = false;
            bigText = UIF.Txt(bigRoot, "Text", "", 76, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIF.Stretch(bigText.rectTransform);
            var capRoot = UIF.Rect("Caption", ct);
            UIF.Place(capRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(1500, 110));
            captionCg = capRoot.gameObject.AddComponent<CanvasGroup>();
            captionCg.alpha = 0; captionCg.blocksRaycasts = false;
            caption = UIF.Shadowed(UIF.Txt(capRoot, "Text", "", 30, new Color(0.96f, 0.94f, 0.9f), TextAnchor.MiddleCenter, FontStyle.Italic), 1f);
            UIF.Stretch(caption.rectTransform);
        }

        RectTransform FullPanel(Transform parent, string name, Color c)
        {
            var img = UIF.Img(parent, name, c, true);
            UIF.Stretch(img.rectTransform);
            return img.rectTransform;
        }

        void BuildHud(Transform ct)
        {
            hud = UIF.Stretch(UIF.Rect("HUD", ct));
            hudCg = hud.gameObject.AddComponent<CanvasGroup>();
            crosshair = UIF.Img(hud, "Crosshair", Color.white);
            UIF.Place(crosshair.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6));

            prompt = UIF.Shadowed(UIF.Txt(hud, "Prompt", "", 28, UIF.TextCol));
            UIF.Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), new Vector2(0, -36), new Vector2(900, 50));

            var objCap = UIF.Shadowed(UIF.Txt(hud, "ObjectiveCaption", "OBJECTIVE", 18, UIF.Accent, TextAnchor.UpperLeft, FontStyle.Bold));
            UIF.Place(objCap.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -30), new Vector2(700, 30));
            objective = UIF.Shadowed(UIF.Txt(hud, "Objective", "", 24, UIF.TextCol, TextAnchor.UpperLeft));
            UIF.Place(objective.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -56), new Vector2(640, 64));
            subObjective = UIF.Shadowed(UIF.Txt(hud, "SubObjective", "", 19, UIF.Muted, TextAnchor.UpperLeft, FontStyle.Italic));
            UIF.Place(subObjective.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -118), new Vector2(640, 50));
            var hintLabel = UIF.Shadowed(UIF.Txt(hud, "HintLabel", "<color=#F2B86B>F</color>  flashlight     <color=#F2B86B>H</color>  hint     <color=#F2B86B>Tab</color>  journal", 17, UIF.Muted, TextAnchor.UpperRight));
            UIF.Place(hintLabel.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -66), new Vector2(560, 30));
            keyItems = UIF.Shadowed(UIF.Txt(hud, "KeyItems", "", 21, UIF.TextCol, TextAnchor.LowerRight));
            UIF.Place(keyItems.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 130), new Vector2(500, 130));

            timer = UIF.Shadowed(UIF.Txt(hud, "Timer", "", 24, UIF.Muted, TextAnchor.UpperRight));
            UIF.Place(timer.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -30), new Vector2(300, 40));

            // health + stamina
            var hcap = UIF.Shadowed(UIF.Txt(hud, "HealthCaption", "HEALTH", 18, UIF.Muted, TextAnchor.LowerLeft, FontStyle.Bold));
            UIF.Place(hcap.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 74), new Vector2(200, 26));
            var hbg = UIF.Img(hud, "HealthBg", new Color(0, 0, 0, 0.6f));
            UIF.Place(hbg.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 52), new Vector2(320, 18));
            healthFill = UIF.Img(hbg.transform, "Fill", UIF.Danger);
            UIF.Stretch(healthFill.rectTransform, 2, 2, 2, 2);
            healthFill.rectTransform.anchorMax = Vector2.one;
            var sRoot = UIF.Rect("Stamina", hud);
            UIF.Place(sRoot, new Vector2(0, 0), new Vector2(0, 0), new Vector2(40, 38), new Vector2(320, 6));
            staminaCg = sRoot.gameObject.AddComponent<CanvasGroup>();
            var sbg = UIF.Img(sRoot, "Bg", new Color(0, 0, 0, 0.5f));
            UIF.Stretch(sbg.rectTransform);
            staminaFill = UIF.Img(sbg.transform, "Fill", new Color(0.85f, 0.85f, 0.75f, 0.9f));
            UIF.Stretch(staminaFill.rectTransform);

            held = UIF.Shadowed(UIF.Txt(hud, "Held", "", 24, UIF.TextCol, TextAnchor.LowerRight));
            UIF.Place(held.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 36), new Vector2(600, 80));

            var waveRoot = UIF.Rect("Wave", hud);
            UIF.Place(waveRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -150), new Vector2(1400, 70));
            waveCg = waveRoot.gameObject.AddComponent<CanvasGroup>();
            wave = UIF.Shadowed(UIF.Txt(waveRoot, "Text", "", 40, new Color(0.95f, 0.35f, 0.3f), TextAnchor.MiddleCenter, FontStyle.Bold), 1f);
            UIF.Stretch(wave.rectTransform);

            var toastRoot = UIF.Rect("Toast", hud);
            UIF.Place(toastRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 250), new Vector2(1200, 70));
            toastCg = toastRoot.gameObject.AddComponent<CanvasGroup>();
            var tbg = UIF.Img(toastRoot, "Bg", new Color(0, 0, 0, 0.55f));
            UIF.Stretch(tbg.rectTransform);
            toast = UIF.Txt(toastRoot, "Text", "", 26, UIF.TextCol);
            UIF.Stretch(toast.rectTransform, 20, 0, 20, 0);
            toastCg.alpha = 0;

            var subRoot = UIF.Rect("Subtitle", ct);   // not under the HUD: subtitles stay visible in the ending
            UIF.Place(subRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(1300, 70));
            subtitleCg = subRoot.gameObject.AddComponent<CanvasGroup>();
            subtitle = UIF.Shadowed(UIF.Txt(subRoot, "Text", "", 30, Color.white), 1f);
            UIF.Stretch(subtitle.rectTransform);
            subtitleCg.alpha = 0;
        }

        void BuildDocument(Transform ct)
        {
            docRoot = FullPanel(ct, "Document", new Color(0, 0, 0, 0.6f));
            var paper = UIF.Img(docRoot, "Paper", UIF.PaperCol);
            UIF.Place(paper.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(980, 900));
            docTitle = UIF.Txt(paper.transform, "Title", "", 36, UIF.Ink, TextAnchor.UpperCenter, FontStyle.Bold);
            UIF.Place(docTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(880, 50));
            docBody = UIF.Txt(paper.transform, "Body", "", 25, UIF.Ink, TextAnchor.UpperLeft);
            UIF.Place(docBody.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(860, 500));
            docCaption = UIF.Txt(paper.transform, "Caption", "", 22, new Color(0.35f, 0.3f, 0.28f), TextAnchor.MiddleCenter, FontStyle.Italic);
            UIF.Place(docCaption.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 245), new Vector2(860, 36));
            docSymbols = UIF.Rect("Symbols", paper.transform);
            UIF.Place(docSymbols, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 75), new Vector2(860, 170));
            var hint = UIF.Txt(paper.transform, "Hint", "E / Esc  close        Tab  journal", 20, new Color(0.4f, 0.37f, 0.34f));
            UIF.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(860, 30));
            docRoot.gameObject.SetActive(false);
        }

        void BuildJournal(Transform ct)
        {
            journalRoot = FullPanel(ct, "Journal", new Color(0, 0, 0, 0.75f));
            var t = UIF.Txt(journalRoot, "Title", "JOURNAL", 44, UIF.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIF.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 330), new Vector2(800, 60));
            journalMemories = UIF.Txt(journalRoot, "Memories", "", 22, UIF.Muted, TextAnchor.MiddleCenter, FontStyle.Italic);
            UIF.Place(journalMemories.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 290), new Vector2(800, 34));
            journalList = UIF.Rect("List", journalRoot);
            UIF.Place(journalList, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600, 600));
            var hint = UIF.Txt(journalRoot, "Hint", "Click an entry to reread it.     Tab / Esc  close", 22, UIF.Muted);
            UIF.Place(hint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(900, 40));
            journalRoot.gameObject.SetActive(false);
        }

        void BuildMenu(Transform ct)
        {
            menuRoot = FullPanel(ct, "MainMenu", new Color(0.01f, 0.01f, 0.015f, 0.55f));
            var vign = UIF.Img(menuRoot, "LeftShade", new Color(0, 0, 0, 0.55f));
            vign.rectTransform.anchorMin = new Vector2(0, 0);
            vign.rectTransform.anchorMax = new Vector2(0, 1);
            vign.rectTransform.pivot = new Vector2(0, 0.5f);
            vign.rectTransform.sizeDelta = new Vector2(900, 0);
            vign.rectTransform.anchoredPosition = Vector2.zero;

            // Everything else is laid out on a fixed 1920x1080 board that is scaled down to fit the window
            // (see FitMenu), so the buttons can never slide up over the title on short or wide screens.
            menuContent = UIF.Rect("Content", menuRoot);
            UIF.Place(menuContent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080));

            var title = UIF.Shadowed(UIF.Txt(menuContent, "Title", "ZOMBIE PUZZLE\nESCAPE ROOM", 84, UIF.TextCol, TextAnchor.UpperLeft, FontStyle.Bold), 1f);
            UIF.Place(title.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -120), new Vector2(1000, 220));
            var tag = UIF.Shadowed(UIF.Txt(menuContent, "Tagline", "Same café. Same order. Same morning.", 30, UIF.Accent, TextAnchor.UpperLeft, FontStyle.Italic));
            UIF.Place(tag.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(114, -350), new Vector2(1000, 50));

            var col = UIF.Rect("Buttons", menuContent);
            UIF.Place(col, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -450), new Vector2(380, 240));
            UIF.Btn(col, "Play", () => { GameManager.I.StartGame(); FadeIn(); Toast("...you must have dozed off for a second.", 4f); }, new Vector2(0, 80));
            UIF.Btn(col, "Settings", () => OpenSettings(GameState.Menu), new Vector2(0, 0));
            UIF.Btn(col, "Quit", () => GameManager.I.Quit(), new Vector2(0, -80));

            menuBest = UIF.Txt(menuContent, "Best", "", 24, UIF.Muted, TextAnchor.MiddleLeft);
            UIF.Place(menuBest.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -715), new Vector2(600, 40));

            var note = UIF.Txt(menuContent, "Note", "You can't kill them. You can only slow them down. Escape before they overwhelm you.", 22, UIF.Muted, TextAnchor.LowerLeft, FontStyle.Italic);
            UIF.Place(note.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 140), new Vector2(1700, 40));
            var controls = UIF.Txt(menuContent, "Controls",
                "<color=#F2B86B>WASD</color>  move      <color=#F2B86B>Mouse</color>  look      <color=#F2B86B>Shift</color>  sprint      " +
                "<color=#F2B86B>E</color>  interact, pick up, read      <color=#F2B86B>Left click</color>  throw      <color=#F2B86B>Q</color>  drop\n" +
                "<color=#F2B86B>E / Right click</color>  turn dials forward / back      <color=#F2B86B>F</color>  flashlight      " +
                "<color=#F2B86B>Tab</color>  journal      <color=#F2B86B>H</color>  hint      <color=#F2B86B>Esc</color>  pause",
                22, UIF.TextCol, TextAnchor.LowerLeft);
            UIF.Place(controls.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 50), new Vector2(1700, 70));
        }

        /// <summary>Scales the 1920x1080 menu board down so all of it fits inside the canvas.</summary>
        void FitMenu()
        {
            if (menuContent == null || !menuRoot.gameObject.activeInHierarchy) return;
            var size = menuRoot.rect.size;
            if (size.x <= 0 || size.y <= 0) return;
            float k = Mathf.Min(1f, size.x / 1920f, size.y / 1080f);
            menuContent.localScale = new Vector3(k, k, 1f);
        }

        void BuildPause(Transform ct)
        {
            pauseRoot = FullPanel(ct, "Pause", new Color(0, 0, 0, 0.7f));
            var t = UIF.Txt(pauseRoot, "Title", "PAUSED", 60, UIF.TextCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIF.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(800, 90));
            UIF.Btn(pauseRoot, "Resume", () => GameManager.I.Resume(), new Vector2(0, 90));
            UIF.Btn(pauseRoot, "Restart", () => GameManager.I.Restart(), new Vector2(0, 10));
            UIF.Btn(pauseRoot, "Settings", () => OpenSettings(GameState.Paused), new Vector2(0, -70));
            UIF.Btn(pauseRoot, "Main Menu", () => GameManager.I.ToMainMenu(), new Vector2(0, -150));
            pauseRoot.gameObject.SetActive(false);
        }

        void BuildSettings(Transform ct)
        {
            settingsRoot = FullPanel(ct, "Settings", new Color(0.02f, 0.02f, 0.03f, 0.94f));
            var t = UIF.Txt(settingsRoot, "Title", "SETTINGS", 56, UIF.TextCol, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIF.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(800, 80));
            UIF.Sld(settingsRoot, "Mouse sensitivity", 0.2f, 3f, GameSettings.Sensitivity, v => v.ToString("0.00"), v => GameSettings.Sensitivity = v, new Vector2(0, 120));
            UIF.Sld(settingsRoot, "Volume", 0f, 1f, GameSettings.Volume, v => Mathf.RoundToInt(v * 100) + "%", v => GameSettings.Volume = v, new Vector2(0, 40));
            UIF.Sld(settingsRoot, "Field of view", 60f, 100f, GameSettings.Fov, v => Mathf.RoundToInt(v).ToString(), v => GameSettings.Fov = v, new Vector2(0, -40));
            UIF.Sld(settingsRoot, "Brightness", -0.5f, 1.5f, GameSettings.Brightness, v => (v >= 0 ? "+" : "") + v.ToString("0.0"), v => GameSettings.Brightness = v, new Vector2(0, -120));
            UIF.Btn(settingsRoot, "Back", () =>
            {
                settingsRoot.gameObject.SetActive(false);
                if (settingsReturn == GameState.Paused) pauseRoot.gameObject.SetActive(true);
                else menuRoot.gameObject.SetActive(true);
                PlayerPrefs.Save();
            }, new Vector2(0, -230));
            settingsRoot.gameObject.SetActive(false);
        }

        void OpenSettings(GameState from)
        {
            settingsReturn = from;
            pauseRoot.gameObject.SetActive(false);
            menuRoot.gameObject.SetActive(false);
            settingsRoot.gameObject.SetActive(true);
        }

        void BuildGameOver(Transform ct)
        {
            gameOverRoot = FullPanel(ct, "GameOver", new Color(0.12f, 0f, 0f, 0.82f));
            var t = UIF.Shadowed(UIF.Txt(gameOverRoot, "Title", "The zombies caught you.", 72, UIF.Danger, TextAnchor.MiddleCenter, FontStyle.Bold), 1f);
            UIF.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 200), new Vector2(1400, 100));
            gameOverInfo = UIF.Txt(gameOverRoot, "Info", "", 28, UIF.TextCol);
            UIF.Place(gameOverInfo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1200, 90));
            UIF.Btn(gameOverRoot, "Restart", () => GameManager.I.Restart(), new Vector2(0, -40));
            UIF.Btn(gameOverRoot, "Main Menu", () => GameManager.I.ToMainMenu(), new Vector2(0, -120));
            gameOverRoot.gameObject.SetActive(false);
        }

        void BuildVictory(Transform ct)
        {
            // shown after "YOU WOKE UP." / "OR DID YOU?" - just the numbers, no explanation
            victoryRoot = FullPanel(ct, "Victory", new Color(0.015f, 0.014f, 0.013f, 1f));
            var t = UIF.Txt(victoryRoot, "Title", "ZOMBIE PUZZLE ESCAPE ROOM", 30, new Color(0.55f, 0.52f, 0.48f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIF.Place(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 260), new Vector2(1400, 50));
            victoryTime = UIF.Txt(victoryRoot, "Time", "", 38, UIF.TextCol);
            UIF.Place(victoryTime.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1200, 60));
            victoryBest = UIF.Txt(victoryRoot, "Best", "", 24, UIF.Muted);
            UIF.Place(victoryBest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 105), new Vector2(1400, 40));
            victoryExtra = UIF.Txt(victoryRoot, "Extra", "", 24, new Color(0.8f, 0.72f, 0.6f), TextAnchor.MiddleCenter, FontStyle.Italic);
            UIF.Place(victoryExtra.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 45), new Vector2(1400, 40));
            UIF.Btn(victoryRoot, "Play Again", () => GameManager.I.Restart(), new Vector2(0, -70));
            UIF.Btn(victoryRoot, "Main Menu", () => GameManager.I.ToMainMenu(), new Vector2(0, -150));
            victoryRoot.gameObject.SetActive(false);
        }
    }
}
