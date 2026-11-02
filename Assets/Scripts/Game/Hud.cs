using System;
using System.Collections.Generic;
using GraveShift.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace GraveShift.Game
{
    public enum HudScreen
    {
        Title,
        Playing,
        Shop,
        Paused,
        GameOver,
    }

    /// <summary>
    /// Binds the UI Toolkit HUD (Hud.uxml). Buttons never take keyboard focus: the director reads
    /// keys itself, so a key still held from play cannot press a menu button.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class Hud : MonoBehaviour
    {
        const float FloaterLifetime = 0.9f;

        sealed class Floater
        {
            public Label Label;
            public Vector2 Position;
            public float Age;
        }

        VisualElement root;
        VisualElement floaters;
        VisualElement hurt;
        VisualElement playHud;
        VisualElement hearts;
        VisualElement dashFill;
        Label coins;
        Label wave;
        Label remaining;
        Label multiplier;
        Label score;
        VisualElement comboFill;
        Label best;
        VisualElement boss;
        Label bossName;
        VisualElement bossFill;
        Label hint;
        Label banner;
        VisualElement title;
        Label titleBest;
        VisualElement shop;
        Label shopTitle;
        Label shopCoins;
        Label shopHint;
        Button rerollButton;
        readonly Button[] offers = new Button[Tuning.UpgradeChoices];
        VisualElement pause;
        Label muteStatus;
        VisualElement gameOver;
        Label resultSubtitle;
        Label resultScore;
        Label resultBest;
        Label resultWaves;
        Label resultKills;
        Label resultCombo;
        Label resultNewBest;
        IVisualElementScheduledItem bannerHide;
        readonly List<Floater> active = new List<Floater>();
        readonly List<VisualElement> heartPips = new List<VisualElement>();
        int shownMultiplier = 1;
        float hurtLevel;

        public event Action PlayClicked;
        public event Action PauseClicked;
        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action TitleClicked;
        public event Action RerollClicked;
        public event Action<int> OfferClicked;
        public event Action ButtonPressed;

        void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            floaters = root.Q("floaters");
            hurt = root.Q("hurt");
            playHud = root.Q("play-hud");
            hearts = root.Q("hearts");
            dashFill = root.Q("dash-fill");
            coins = root.Q<Label>("coins");
            wave = root.Q<Label>("wave");
            remaining = root.Q<Label>("remaining");
            multiplier = root.Q<Label>("multiplier");
            score = root.Q<Label>("score");
            comboFill = root.Q("combo-fill");
            best = root.Q<Label>("best");
            boss = root.Q("boss");
            bossName = root.Q<Label>("boss-name");
            bossFill = root.Q("boss-fill");
            hint = root.Q<Label>("hint");
            banner = root.Q<Label>("banner");
            title = root.Q("title");
            titleBest = root.Q<Label>("title-best");
            shop = root.Q("shop");
            shopTitle = root.Q<Label>("shop-title");
            shopCoins = root.Q<Label>("shop-coins");
            shopHint = root.Q<Label>("shop-hint");
            rerollButton = root.Q<Button>("reroll-button");
            pause = root.Q("pause");
            muteStatus = root.Q<Label>("mute-status");
            gameOver = root.Q("game-over");
            resultSubtitle = root.Q<Label>("result-subtitle");
            resultScore = root.Q<Label>("result-score");
            resultBest = root.Q<Label>("result-best");
            resultWaves = root.Q<Label>("result-waves");
            resultKills = root.Q<Label>("result-kills");
            resultCombo = root.Q<Label>("result-combo");
            resultNewBest = root.Q<Label>("result-new-best");

            Bind("play-button", () => PlayClicked?.Invoke());
            Bind("pause-button", () => PauseClicked?.Invoke());
            Bind("resume-button", () => ResumeClicked?.Invoke());
            Bind("restart-button", () => RestartClicked?.Invoke());
            Bind("again-button", () => RestartClicked?.Invoke());
            Bind("pause-title-button", () => TitleClicked?.Invoke());
            Bind("over-title-button", () => TitleClicked?.Invoke());
            Bind("reroll-button", () => RerollClicked?.Invoke());
            for (int i = 0; i < offers.Length; i++)
            {
                int index = i;
                offers[i] = Bind($"offer-{i}", () => OfferClicked?.Invoke(index));
            }
        }

        Button Bind(string name, Action action)
        {
            Button button = root.Q<Button>(name);
            button.focusable = false;
            button.clicked += () =>
            {
                ButtonPressed?.Invoke();
                action();
            };
            return button;
        }

        public void ShowScreen(HudScreen screen)
        {
            SetVisible(title, screen == HudScreen.Title);
            SetVisible(playHud, screen == HudScreen.Playing || screen == HudScreen.Paused || screen == HudScreen.Shop);
            SetVisible(shop, screen == HudScreen.Shop);
            SetVisible(pause, screen == HudScreen.Paused);
            SetVisible(gameOver, screen == HudScreen.GameOver);
            if (screen != HudScreen.Playing)
            {
                ClearFloaters();
            }
        }

        public void SetHealth(int health, int max)
        {
            while (heartPips.Count < max)
            {
                var pip = new VisualElement { pickingMode = PickingMode.Ignore };
                pip.AddToClassList("heart");
                hearts.Add(pip);
                heartPips.Add(pip);
            }
            for (int i = 0; i < heartPips.Count; i++)
            {
                SetVisible(heartPips[i], i < max);
                heartPips[i].EnableInClassList("heart--empty", i >= health);
            }
        }

        public void SetDash(float readiness)
        {
            dashFill.style.width = Length.Percent(100f * Mathf.Clamp01(readiness));
            dashFill.EnableInClassList("dash__fill--ready", readiness >= 1f);
        }

        public void SetCoins(int value) => coins.text = value == 1 ? "1 coin" : $"{value} coins";

        public void SetWave(int number, int left)
        {
            wave.text = $"WAVE {number}";
            remaining.text = left > 0 ? $"{left} left" : "clear";
        }

        public void SetScore(int value, int bestScore, int mult, float combo)
        {
            score.text = value.ToString("N0");
            best.text = $"BEST {Math.Max(bestScore, value):N0}";
            multiplier.text = $"x{mult}";
            multiplier.EnableInClassList("multiplier--idle", mult <= 1);
            if (mult != shownMultiplier)
            {
                if (mult > shownMultiplier)
                {
                    multiplier.AddToClassList("multiplier--pop");
                    multiplier.schedule.Execute(() => multiplier.RemoveFromClassList("multiplier--pop")).ExecuteLater(120);
                }
                shownMultiplier = mult;
            }
            comboFill.style.width = Length.Percent(100f * Mathf.Clamp01(combo));
        }

        public void SetBoss(string name, float fraction)
        {
            bool show = name != null;
            SetVisible(boss, show);
            if (show)
            {
                bossName.text = name.ToUpperInvariant();
                bossFill.style.width = Length.Percent(100f * Mathf.Clamp01(fraction));
            }
        }

        public void SetHint(string text) => hint.text = text;

        public void SetTitleBest(int value) =>
            titleBest.text = value > 0 ? $"Best score {value:N0}" : "No shift survived yet";

        public void SetMuted(bool muted) => muteStatus.text = muted ? "Sound off  [M]" : "Sound on  [M]";

        /// <summary>Flashes the red vignette; stronger hits flash brighter.</summary>
        public void Hurt(float amount) => hurtLevel = Mathf.Max(hurtLevel, Mathf.Clamp01(amount));

        public void ShowShop(int clearedWave, IReadOnlyList<UpgradeKind> offer, Loadout loadout, int selected,
            int rerollCost, int coinCount, bool gamepad)
        {
            shopTitle.text = $"WAVE {clearedWave} CLEARED";
            for (int i = 0; i < offers.Length; i++)
            {
                Button card = offers[i];
                bool has = i < offer.Count;
                SetVisible(card, has);
                if (!has)
                {
                    continue;
                }
                Upgrade upgrade = UpgradeCatalog.Of(offer[i]);
                card.Q<Label>($"offer-{i}-key").text = (i + 1).ToString();
                card.Q<Label>($"offer-{i}-title").text = upgrade.Title;
                card.Q<Label>($"offer-{i}-text").text = upgrade.Description;
                int taken = loadout.StacksOf(upgrade.Kind);
                card.Q<Label>($"offer-{i}-stacks").text = upgrade.MaxStacks > 0 ? $"TAKEN {taken} / {upgrade.MaxStacks}" : "ANY TIME";
                card.EnableInClassList("offer--selected", i == selected);
            }
            rerollButton.text = gamepad ? $"Reroll  ({rerollCost} coins)  [Y]" : $"Reroll  ({rerollCost} coins)  [R]";
            rerollButton.SetEnabled(coinCount >= rerollCost);
            shopCoins.text = coinCount == 1 ? "1 coin" : $"{coinCount} coins";
            shopHint.text = gamepad
                ? "Move with the d-pad and confirm with A"
                : "Click a card, press 1-3, or move with A/D and confirm with Enter";
        }

        public void ShowResult(int wave, ScoreBoard board)
        {
            resultSubtitle.text = wave <= 1
                ? "The dead took the graveyard on the first wave."
                : $"The dead took the graveyard on wave {wave}.";
            resultScore.text = board.Score.ToString("N0");
            resultBest.text = board.Best.ToString("N0");
            resultWaves.text = Math.Max(wave - 1, 0).ToString();
            resultKills.text = board.Kills.ToString();
            resultCombo.text = $"x{board.BestMultiplier}";
            SetVisible(resultNewBest, board.IsNewBest);
        }

        /// <summary>Shows a big centred message for a moment.</summary>
        public void Banner(string text, string style = null, int milliseconds = 1300)
        {
            banner.text = text;
            banner.EnableInClassList("banner--boss", style == "boss");
            banner.EnableInClassList("banner--good", style == "good");
            banner.AddToClassList("banner--show");
            bannerHide?.Pause();
            bannerHide = banner.schedule.Execute(() => banner.RemoveFromClassList("banner--show"));
            bannerHide.ExecuteLater(milliseconds);
        }

        public void HideBanner()
        {
            bannerHide?.Pause();
            banner.RemoveFromClassList("banner--show");
        }

        /// <summary>A number or word that rises from a point in the world and fades.</summary>
        public void Float(Vector3 world, string text, string style = null)
        {
            Camera view = Camera.main;
            if (root?.panel == null || view == null || active.Count > 40)
            {
                return;
            }
            Vector2 position = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, view);
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("floater");
            if (!string.IsNullOrEmpty(style))
            {
                label.AddToClassList("floater--" + style);
            }
            floaters.Add(label);
            active.Add(new Floater { Label = label, Position = position });
            Place(active[active.Count - 1]);
        }

        void ClearFloaters()
        {
            foreach (Floater floater in active)
            {
                floater.Label.RemoveFromHierarchy();
            }
            active.Clear();
        }

        void Update()
        {
            hurtLevel = Mathf.Max(hurtLevel - Time.unscaledDeltaTime * 2.2f, 0f);
            if (hurt != null)
            {
                hurt.style.opacity = hurtLevel;
            }
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Floater floater = active[i];
                floater.Age += Time.unscaledDeltaTime;
                if (floater.Age >= FloaterLifetime)
                {
                    floater.Label.RemoveFromHierarchy();
                    active.RemoveAt(i);
                    continue;
                }
                Place(floater);
            }
        }

        static void Place(Floater floater)
        {
            float t = floater.Age / FloaterLifetime;
            floater.Label.style.left = floater.Position.x;
            floater.Label.style.top = floater.Position.y - 46f * Mathf.Sqrt(t);
            floater.Label.style.opacity = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            float pop = t < 0.12f ? 1f + (0.12f - t) * 4f : 1f;
            floater.Label.style.scale = new Scale(new Vector3(pop, pop, 1f));
        }

        /// <summary>Is a screen position (pixels, origin bottom-left) over an interactive part of the HUD?</summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            if (root?.panel == null)
            {
                return false;
            }
            Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(root.panel,
                new Vector2(screenPosition.x, Screen.height - screenPosition.y));
            VisualElement picked = root.panel.Pick(panelPosition);
            return picked != null && picked != root && picked.pickingMode == PickingMode.Position && picked is not Label;
        }

        static void SetVisible(VisualElement element, bool visible) => element.EnableInClassList("hidden", !visible);
    }
}
