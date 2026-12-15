using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PocketArcade.Core
{
    /// <summary>
    /// Renders the Pocket Arcade Hub launcher, in-game top bar HUD, and Game Over / Victory modal.
    /// </summary>
    public class HubUI
    {
        private readonly GameManager _manager;
        private readonly RectTransform _canvasRoot;

        private RectTransform _hubRoot;
        private RectTransform _hudRoot;
        private RectTransform _modalRoot;

        private Text _hubCoinsText;
        private Text _hudTitleText;
        private Text _hudScoreText;
        private Text _hudStatusText;
        private Text _muteBtnLabel;
        private Text _modalTitleText;
        private Text _modalBodyText;

        private readonly Dictionary<string, Text> _cardStatsTexts = new Dictionary<string, Text>();

        public HubUI(GameManager manager, RectTransform canvasRoot)
        {
            _manager = manager;
            _canvasRoot = canvasRoot;
            BuildHubView();
            BuildInGameHud();
            BuildModalOverlay();
        }

        private void BuildHubView()
        {
            Image bg = UIBuilder.CreatePanel("HubRoot", _canvasRoot, new Color(0.06f, 0.08f, 0.14f, 1f), false);
            _hubRoot = UIBuilder.StretchFill(bg.rectTransform);

            // Header bar
            Image header = UIBuilder.CreatePanel("Header", _hubRoot, new Color(0.10f, 0.13f, 0.22f, 1f), false);
            header.rectTransform.anchorMin = new Vector2(0f, 1f);
            header.rectTransform.anchorMax = new Vector2(1f, 1f);
            header.rectTransform.pivot = new Vector2(0.5f, 1f);
            header.rectTransform.sizeDelta = new Vector2(0f, 210f);

            Text title = UIBuilder.CreateText(
                "Title",
                header.transform,
                "POCKET ARCADE",
                52,
                new Color(0.95f, 0.97f, 1f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.45f);
            title.rectTransform.anchorMax = new Vector2(0.75f, 0.92f);
            title.rectTransform.offsetMin = new Vector2(44f, 0f);
            title.rectTransform.offsetMax = new Vector2(0f, 0f);

            Text subtitle = UIBuilder.CreateText(
                "Subtitle",
                header.transform,
                "隙間時間に遊べる2D & 3Dミニゲーム集",
                26,
                new Color(0.62f, 0.72f, 0.88f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            subtitle.rectTransform.anchorMin = new Vector2(0f, 0.1f);
            subtitle.rectTransform.anchorMax = new Vector2(0.72f, 0.48f);
            subtitle.rectTransform.offsetMin = new Vector2(44f, 0f);
            subtitle.rectTransform.offsetMax = new Vector2(0f, 0f);

            // Coins badge
            Image coinBadge = UIBuilder.CreatePanel("CoinBadge", header.transform, new Color(0.18f, 0.22f, 0.34f, 1f), true);
            coinBadge.rectTransform.anchorMin = new Vector2(1f, 0.52f);
            coinBadge.rectTransform.anchorMax = new Vector2(1f, 0.88f);
            coinBadge.rectTransform.pivot = new Vector2(1f, 0.5f);
            coinBadge.rectTransform.anchoredPosition = new Vector2(-36f, 0f);
            coinBadge.rectTransform.sizeDelta = new Vector2(230f, 64f);

            _hubCoinsText = UIBuilder.CreateText(
                "CoinsText",
                coinBadge.transform,
                "COINS: 0",
                28,
                new Color(1f, 0.84f, 0.28f, 1f),
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            UIBuilder.StretchFill(_hubCoinsText.rectTransform);

            // Scrollable Game Grid
            RectTransform scrollArea = UIBuilder.CreateRect("ScrollArea", _hubRoot);
            scrollArea.anchorMin = Vector2.zero;
            scrollArea.anchorMax = Vector2.one;
            scrollArea.offsetMin = new Vector2(36f, 36f);
            scrollArea.offsetMax = new Vector2(-36f, -236f);

            ScrollRect scroll = scrollArea.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scrollArea.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UIBuilder.CreateRect("Content", scrollArea);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(0f, 1500f);

            VerticalLayoutGroup vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 28f;
            vlg.padding = new RectOffset(8, 8, 8, 24);
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.content = content;

            foreach (IMiniGame game in _manager.RegisteredGames)
            {
                CreateGameCard(content, game.Info);
            }
        }

        private void CreateGameCard(Transform parent, MiniGameInfo info)
        {
            Image cardBg = UIBuilder.CreatePanel("Card_" + info.Id, parent, new Color(0.12f, 0.16f, 0.26f, 1f), true);
            cardBg.rectTransform.sizeDelta = new Vector2(0f, 235f);

            // Left accent stripe
            Image stripe = UIBuilder.CreatePanel("Stripe", cardBg.transform, info.AccentColor, true);
            stripe.rectTransform.anchorMin = new Vector2(0f, 0f);
            stripe.rectTransform.anchorMax = new Vector2(0f, 1f);
            stripe.rectTransform.pivot = new Vector2(0f, 0.5f);
            stripe.rectTransform.sizeDelta = new Vector2(22f, 0f);

            // Mode badge (2D / 3D)
            Color badgeColor = info.Is3D ? new Color(0.95f, 0.36f, 0.32f, 1f) : new Color(0.24f, 0.62f, 0.96f, 1f);
            Image badge = UIBuilder.CreatePanel("Badge", cardBg.transform, badgeColor, true);
            badge.rectTransform.anchorMin = new Vector2(0f, 1f);
            badge.rectTransform.anchorMax = new Vector2(0f, 1f);
            badge.rectTransform.pivot = new Vector2(0f, 1f);
            badge.rectTransform.anchoredPosition = new Vector2(46f, -22f);
            badge.rectTransform.sizeDelta = new Vector2(120f, 40f);

            Text badgeTxt = UIBuilder.CreateText(
                "BadgeText",
                badge.transform,
                info.Is3D ? "3D GAME" : "2D PUZZLE",
                20,
                Color.white,
                TextAnchor.MiddleCenter,
                FontStyle.Bold);
            UIBuilder.StretchFill(badgeTxt.rectTransform);

            // Tag pill
            Text tagTxt = UIBuilder.CreateText(
                "TagText",
                cardBg.transform,
                info.Tag,
                22,
                new Color(0.75f, 0.82f, 0.94f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            tagTxt.rectTransform.anchorMin = new Vector2(0f, 1f);
            tagTxt.rectTransform.anchorMax = new Vector2(0.7f, 1f);
            tagTxt.rectTransform.pivot = new Vector2(0f, 1f);
            tagTxt.rectTransform.anchoredPosition = new Vector2(184f, -22f);
            tagTxt.rectTransform.sizeDelta = new Vector2(0f, 40f);

            // Game title
            Text titleTxt = UIBuilder.CreateText(
                "Title",
                cardBg.transform,
                info.Title,
                40,
                Color.white,
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.44f);
            titleTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.76f);
            titleTxt.rectTransform.offsetMin = new Vector2(46f, 0f);
            titleTxt.rectTransform.offsetMax = Vector2.zero;

            // Subtitle
            Text subTxt = UIBuilder.CreateText(
                "Subtitle",
                cardBg.transform,
                info.Subtitle,
                24,
                new Color(0.72f, 0.78f, 0.88f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Normal);
            subTxt.rectTransform.anchorMin = new Vector2(0f, 0.22f);
            subTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.45f);
            subTxt.rectTransform.offsetMin = new Vector2(46f, 0f);
            subTxt.rectTransform.offsetMax = Vector2.zero;

            // High score / plays
            Text statsTxt = UIBuilder.CreateText(
                "Stats",
                cardBg.transform,
                "BEST: 0   PLAYS: 0",
                22,
                new Color(1f, 0.86f, 0.40f, 1f),
                TextAnchor.MiddleLeft,
                FontStyle.Bold);
            statsTxt.rectTransform.anchorMin = new Vector2(0f, 0.04f);
            statsTxt.rectTransform.anchorMax = new Vector2(0.72f, 0.22f);
            statsTxt.rectTransform.offsetMin = new Vector2(46f, 0f);
            statsTxt.rectTransform.offsetMax = Vector2.zero;
            _cardStatsTexts[info.Id] = statsTxt;

            // Play button
            Button playBtn = UIBuilder.CreateButton(
                "PlayBtn",
                cardBg.transform,
                "PLAY ▶",
                info.AccentColor,
                Color.white,
                30,
                () =>
                {
                    ProceduralAudio.Instance?.Play(SfxType.Click);
                    _manager.LaunchGame(info.Id);
                });
            RectTransform playRt = playBtn.GetComponent<RectTransform>();
            playRt.anchorMin = new Vector2(1f, 0.5f);
            playRt.anchorMax = new Vector2(1f, 0.5f);
            playRt.pivot = new Vector2(1f, 0.5f);
            playRt.anchoredPosition = new Vector2(-28f, 0f);
            playRt.sizeDelta = new Vector2(210f, 96f);
        }

        private void BuildInGameHud()
        {
            RectTransform hudRoot = UIBuilder.CreateRect("InGameHud", _canvasRoot);
            _hudRoot = UIBuilder.StretchFill(hudRoot);

            Image topBar = UIBuilder.CreatePanel("TopBar", _hudRoot, new Color(0.07f, 0.09f, 0.16f, 0.90f), false);
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.sizeDelta = new Vector2(0f, 130f);

            Button backBtn = UIBuilder.CreateButton(
                "BackBtn",
                topBar.transform,
                "◀ HUB",
                new Color(0.22f, 0.27f, 0.38f, 1f),
                Color.white,
                26,
                () =>
                {
                    ProceduralAudio.Instance?.Play(SfxType.Click);
                    _manager.ReturnToHub();
                });
            RectTransform backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0f, 0.5f);
            backRt.anchorMax = new Vector2(0f, 0.5f);
            backRt.pivot = new Vector2(0f, 0.5f);
            backRt.anchoredPosition = new Vector2(22f, 0f);
            backRt.sizeDelta = new Vector2(150f, 76f);

            _hudTitleText = UIBuilder.CreateText("GameTitle", topBar.transform, "GAME", 32, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _hudTitleText.rectTransform.anchorMin = new Vector2(0.18f, 0.52f);
            _hudTitleText.rectTransform.anchorMax = new Vector2(0.70f, 0.95f);
            _hudTitleText.rectTransform.offsetMin = Vector2.zero;
            _hudTitleText.rectTransform.offsetMax = Vector2.zero;

            _hudScoreText = UIBuilder.CreateText("ScoreText", topBar.transform, "SCORE: 0", 28, new Color(1f, 0.88f, 0.35f, 1f), TextAnchor.MiddleCenter, FontStyle.Bold);
            _hudScoreText.rectTransform.anchorMin = new Vector2(0.18f, 0.06f);
            _hudScoreText.rectTransform.anchorMax = new Vector2(0.70f, 0.52f);
            _hudScoreText.rectTransform.offsetMin = Vector2.zero;
            _hudScoreText.rectTransform.offsetMax = Vector2.zero;

            Button restartBtn = UIBuilder.CreateButton(
                "RestartBtn",
                topBar.transform,
                "↻",
                new Color(0.22f, 0.27f, 0.38f, 1f),
                Color.white,
                36,
                () =>
                {
                    ProceduralAudio.Instance?.Play(SfxType.Click);
                    _manager.RestartActiveGame();
                });
            RectTransform restartRt = restartBtn.GetComponent<RectTransform>();
            restartRt.anchorMin = new Vector2(1f, 0.5f);
            restartRt.anchorMax = new Vector2(1f, 0.5f);
            restartRt.pivot = new Vector2(1f, 0.5f);
            restartRt.anchoredPosition = new Vector2(-126f, 0f);
            restartRt.sizeDelta = new Vector2(88f, 76f);

            Button muteBtn = UIBuilder.CreateButton(
                "MuteBtn",
                topBar.transform,
                SaveManager.IsMuted ? "🔇" : "🔊",
                new Color(0.22f, 0.27f, 0.38f, 1f),
                Color.white,
                32,
                ToggleMute);
            RectTransform muteRt = muteBtn.GetComponent<RectTransform>();
            muteRt.anchorMin = new Vector2(1f, 0.5f);
            muteRt.anchorMax = new Vector2(1f, 0.5f);
            muteRt.pivot = new Vector2(1f, 0.5f);
            muteRt.anchoredPosition = new Vector2(-22f, 0f);
            muteRt.sizeDelta = new Vector2(88f, 76f);
            _muteBtnLabel = muteBtn.GetComponentInChildren<Text>();

            // Sub-status strip just below TopBar
            Image statusBar = UIBuilder.CreatePanel("StatusBar", _hudRoot, new Color(0.05f, 0.07f, 0.13f, 0.72f), false);
            statusBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            statusBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            statusBar.rectTransform.anchoredPosition = new Vector2(0f, -130f);
            statusBar.rectTransform.sizeDelta = new Vector2(0f, 52f);

            _hudStatusText = UIBuilder.CreateText("StatusText", statusBar.transform, "", 24, new Color(0.82f, 0.90f, 1f, 1f), TextAnchor.MiddleCenter, FontStyle.Normal);
            UIBuilder.StretchFill(_hudStatusText.rectTransform, 16f, 0f, 16f, 0f);

            _hudRoot.gameObject.SetActive(false);
        }

        private void BuildModalOverlay()
        {
            Image dim = UIBuilder.CreatePanel("ModalOverlay", _canvasRoot, new Color(0f, 0f, 0f, 0.72f), false);
            _modalRoot = UIBuilder.StretchFill(dim.rectTransform);

            Image box = UIBuilder.CreatePanel("ModalBox", _modalRoot, new Color(0.11f, 0.15f, 0.24f, 1f), true);
            box.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            box.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            box.rectTransform.sizeDelta = new Vector2(760f, 540f);

            _modalTitleText = UIBuilder.CreateText("ModalTitle", box.transform, "RESULT", 48, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _modalTitleText.rectTransform.anchorMin = new Vector2(0.05f, 0.70f);
            _modalTitleText.rectTransform.anchorMax = new Vector2(0.95f, 0.94f);
            _modalTitleText.rectTransform.offsetMin = Vector2.zero;
            _modalTitleText.rectTransform.offsetMax = Vector2.zero;

            _modalBodyText = UIBuilder.CreateText("ModalBody", box.transform, "", 30, new Color(0.85f, 0.92f, 1f, 1f), TextAnchor.MiddleCenter, FontStyle.Normal);
            _modalBodyText.rectTransform.anchorMin = new Vector2(0.08f, 0.34f);
            _modalBodyText.rectTransform.anchorMax = new Vector2(0.92f, 0.68f);
            _modalBodyText.rectTransform.offsetMin = Vector2.zero;
            _modalBodyText.rectTransform.offsetMax = Vector2.zero;

            Button retryBtn = UIBuilder.CreateButton(
                "RetryBtn",
                box.transform,
                "もう一回遊ぶ",
                new Color(0.20f, 0.72f, 0.45f, 1f),
                Color.white,
                30,
                () =>
                {
                    ProceduralAudio.Instance?.Play(SfxType.Click);
                    HideModal();
                    _manager.RestartActiveGame();
                });
            RectTransform retryRt = retryBtn.GetComponent<RectTransform>();
            retryRt.anchorMin = new Vector2(0.52f, 0.08f);
            retryRt.anchorMax = new Vector2(0.93f, 0.26f);
            retryRt.offsetMin = Vector2.zero;
            retryRt.offsetMax = Vector2.zero;

            Button hubBtn = UIBuilder.CreateButton(
                "HubBtn",
                box.transform,
                "HUBへ戻る",
                new Color(0.28f, 0.34f, 0.46f, 1f),
                Color.white,
                30,
                () =>
                {
                    ProceduralAudio.Instance?.Play(SfxType.Click);
                    HideModal();
                    _manager.ReturnToHub();
                });
            RectTransform hubRt = hubBtn.GetComponent<RectTransform>();
            hubRt.anchorMin = new Vector2(0.07f, 0.08f);
            hubRt.anchorMax = new Vector2(0.48f, 0.26f);
            hubRt.offsetMin = Vector2.zero;
            hubRt.offsetMax = Vector2.zero;

            _modalRoot.gameObject.SetActive(false);
        }

        private void ToggleMute()
        {
            if (ProceduralAudio.Instance == null) return;
            ProceduralAudio.Instance.IsMuted = !ProceduralAudio.Instance.IsMuted;
            if (_muteBtnLabel != null)
            {
                _muteBtnLabel.text = ProceduralAudio.Instance.IsMuted ? "🔇" : "🔊";
            }
            if (!ProceduralAudio.Instance.IsMuted)
            {
                ProceduralAudio.Instance.Play(SfxType.Click);
            }
        }

        public void ShowHub()
        {
            RefreshStats();
            _hubRoot.gameObject.SetActive(true);
            _hudRoot.gameObject.SetActive(false);
            _modalRoot.gameObject.SetActive(false);
        }

        public void ShowInGameHud(MiniGameInfo info)
        {
            _hubRoot.gameObject.SetActive(false);
            _hudRoot.gameObject.SetActive(true);
            _modalRoot.gameObject.SetActive(false);
            _hudTitleText.text = info.Title;
            _hudScoreText.text = "SCORE: 0";
            _hudStatusText.text = info.ControlsHint;
        }

        public void UpdateScore(int score, int best)
        {
            if (_hudScoreText != null)
            {
                _hudScoreText.text = $"SCORE: {score}   (BEST: {Mathf.Max(score, best)})";
            }
        }

        public void UpdateStatus(string text)
        {
            if (_hudStatusText != null)
            {
                _hudStatusText.text = text;
            }
        }

        public void ShowModal(string title, string body, bool isVictory)
        {
            _modalTitleText.text = title;
            _modalTitleText.color = isVictory ? new Color(1f, 0.86f, 0.32f, 1f) : new Color(1f, 0.45f, 0.45f, 1f);
            _modalBodyText.text = body;
            _modalRoot.SetAsLastSibling();
            _modalRoot.gameObject.SetActive(true);
        }

        public void HideModal()
        {
            _modalRoot.gameObject.SetActive(false);
        }

        public void RefreshStats()
        {
            if (_hubCoinsText != null)
            {
                _hubCoinsText.text = $"COINS: {SaveManager.TotalCoins}";
            }

            foreach (KeyValuePair<string, Text> kv in _cardStatsTexts)
            {
                int best = SaveManager.GetHighScore(kv.Key);
                int plays = SaveManager.GetPlayCount(kv.Key);
                kv.Value.text = $"BEST: {best}    PLAYS: {plays}";
            }
        }
    }
}
