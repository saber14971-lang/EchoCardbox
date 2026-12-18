using System;
using System.Collections.Generic;
using EchoCardbox.Core;
using EchoCardbox.Game;
using EchoCardbox.Presentation;
using UnityEngine;

namespace EchoCardbox.UI
{
    public sealed class ResonanceHud
    {
        private const float VirtualWidth = 1600f;
        private const float VirtualHeight = 900f;
        private const int CardW = 168;
        private const int CardH = 268;

        private readonly ResonanceGame _game;
        private readonly PixelArtLibrary _art;
        private float _scale = 1f;
        private float _offsetX;
        private float _offsetY;
        private bool _stylesReady;
        private bool _inputBlocked;

        private Font _bodyFont;
        private Font _bodyBoldFont;
        private Font _displayFont;
        private GUIStyle _label;
        private GUIStyle _labelBold;
        private GUIStyle _headingSmall;
        private GUIStyle _lead;
        private GUIStyle _homeNumber;
        private GUIStyle _small;
        private GUIStyle _tiny;
        private GUIStyle _tinyBold;
        private GUIStyle _center;
        private GUIStyle _centerBold;
        private GUIStyle _right;
        private GUIStyle _wrap;
        private GUIStyle _wrapSmall;
        private GUIStyle _title;
        private GUIStyle _panelTitle;
        private GUIStyle _cardTitle;
        private GUIStyle _cardTitleCompact;
        private GUIStyle _cardTitleLong;
        private GUIStyle _cardTitleCompactLong;
        private GUIStyle _cardLatin;
        private GUIStyle _cardBody;
        private GUIStyle _cardFlavor;
        private GUIStyle _button;
        private GUIStyle _buttonLarge;
        private GUIStyle _endTurnButton;
        private GUIStyle _log;
        private GUIStyle _hpBig;
        private GUIStyle _hpMid;
        private GUIStyle _intent;
        private GUIStyle _statLine;
        private GUIStyle _barText;
        private GUIStyle _ghost;

        private static readonly Color Ink = new Color(0.027f, 0.063f, 0.14f, 1f);
        private static readonly Color InkSoft = new Color(0.055f, 0.115f, 0.235f, 1f);
        private static readonly Color Navy = new Color(0.075f, 0.16f, 0.31f, 1f);
        private static readonly Color Copper = new Color(0.75f, 0.43f, 0.25f, 1f);
        private static readonly Color Brass = new Color(0.87f, 0.63f, 0.3f, 1f);
        private static readonly Color Gold = new Color(0.96f, 0.78f, 0.36f, 1f);
        private static readonly Color Bone = new Color(0.95f, 0.89f, 0.76f, 1f);
        private static readonly Color BoneDim = new Color(0.88f, 0.85f, 0.79f, 1f);
        private static readonly Color Teal = new Color(0.23f, 0.71f, 0.64f, 1f);
        private static readonly Color TealDim = new Color(0.16f, 0.42f, 0.44f, 1f);
        private static readonly Color Crimson = new Color(0.66f, 0.21f, 0.3f, 1f);
        private static readonly Color Red = new Color(0.88f, 0.3f, 0.35f, 1f);
        private static readonly Color Ember = new Color(0.92f, 0.37f, 0.22f, 1f);
        private static readonly Color Muted = new Color(0.74f, 0.81f, 0.87f, 1f);

        public ResonanceHud(ResonanceGame game)
        {
            _game = game;
            _art = game.Art;
        }

        private Vector2 Mouse
        {
            get
            {
                return new Vector2(
                    (Input.mousePosition.x - _offsetX) / _scale,
                    ((Screen.height - Input.mousePosition.y) - _offsetY) / _scale);
            }
        }

        public void Draw()
        {
            _scale = Mathf.Min(Screen.width / VirtualWidth, Screen.height / VirtualHeight);
            if (_scale <= 0f)
            {
                _scale = 0.01f;
            }
            _offsetX = (Screen.width - VirtualWidth * _scale) * 0.5f;
            _offsetY = (Screen.height - VirtualHeight * _scale) * 0.5f;

            Matrix4x4 oldMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(_offsetX, _offsetY, 0f), Quaternion.identity, new Vector3(_scale, _scale, 1f));
            Color oldColor = GUI.color;
            GUI.color = Color.white;
            EnsureStyles();
            Fill(new Rect(-2000f, -2000f, 6000f, 5000f), Color.black);
            DrawWorldFrame();
            _inputBlocked = _game.ShowDeck || _game.MenuOpen;
            DrawScreen();
            _inputBlocked = false;
            DrawBanner();
            if (_game.ShowDeck)
            {
                _inputBlocked = false;
                DrawDeckOverlay();
                _inputBlocked = true;
            }
            if (_game.MenuOpen)
            {
                _inputBlocked = false;
                DrawMenuOverlay();
            }
            DrawAchievementToast();
            GUI.color = oldColor;
            GUI.matrix = oldMatrix;
        }

        private void EnsureStyles()
        {
            if (_stylesReady)
            {
                return;
            }
            _stylesReady = true;
            string[] bodyFonts = { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "PingFang SC", "Arial" };
            string[] bodyBoldFonts = { "Microsoft YaHei UI Bold", "Microsoft YaHei Bold", "SimHei", "Microsoft YaHei", "Arial" };
            string[] displayFonts = { "KaiTi", "STKaiti", "SimSun", "Songti SC", "Microsoft YaHei" };
            _bodyFont = Font.CreateDynamicFontFromOSFont(bodyFonts, 24);
            _bodyBoldFont = Font.CreateDynamicFontFromOSFont(bodyBoldFonts, 24);
            _displayFont = Font.CreateDynamicFontFromOSFont(displayFonts, 48);

            _label = MakeStyle(_bodyFont, 21, Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
            _labelBold = MakeStyle(_bodyBoldFont, 21, Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
            _headingSmall = MakeStyle(_bodyBoldFont, 24, Teal, TextAnchor.MiddleLeft, FontStyle.Normal);
            _lead = MakeStyle(_bodyFont, 22, Bone, TextAnchor.UpperLeft, FontStyle.Normal);
            _lead.wordWrap = true;
            _homeNumber = MakeStyle(_displayFont, 46, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            _small = MakeStyle(_bodyFont, 17, BoneDim, TextAnchor.MiddleLeft, FontStyle.Normal);
            _tiny = MakeStyle(_bodyFont, 14, Muted, TextAnchor.MiddleLeft, FontStyle.Normal);
            _tinyBold = MakeStyle(_bodyBoldFont, 14, Gold, TextAnchor.MiddleLeft, FontStyle.Normal);
            _center = MakeStyle(_bodyFont, 21, Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _centerBold = MakeStyle(_bodyBoldFont, 21, Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _right = MakeStyle(_bodyFont, 18, BoneDim, TextAnchor.MiddleRight, FontStyle.Normal);
            _wrap = MakeStyle(_bodyFont, 21, Bone, TextAnchor.UpperLeft, FontStyle.Normal);
            _wrap.wordWrap = true;
            _wrapSmall = MakeStyle(_bodyFont, 17, BoneDim, TextAnchor.UpperLeft, FontStyle.Normal);
            _wrapSmall.wordWrap = true;
            _title = MakeStyle(_displayFont, 96, Bone, TextAnchor.MiddleLeft, FontStyle.Bold);
            _panelTitle = MakeStyle(_displayFont, 46, Bone, TextAnchor.MiddleCenter, FontStyle.Bold);
            _cardTitle = MakeStyle(_bodyBoldFont, 22, Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
            _cardTitleCompact = MakeStyle(_bodyBoldFont, 17, Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
            _cardTitleLong = MakeStyle(_bodyBoldFont, 20, Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
            _cardTitleCompactLong = MakeStyle(_bodyBoldFont, 15, Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
            _cardLatin = MakeStyle(_bodyFont, 8, BoneDim, TextAnchor.MiddleLeft, FontStyle.Normal);
            _cardBody = MakeStyle(_bodyFont, 17, Bone, TextAnchor.UpperLeft, FontStyle.Normal);
            _cardBody.wordWrap = true;
            _cardFlavor = MakeStyle(_bodyFont, 10, BoneDim, TextAnchor.LowerLeft, FontStyle.Italic);
            _cardFlavor.wordWrap = true;
            _button = MakeStyle(_bodyBoldFont, 21, Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _buttonLarge = MakeStyle(_bodyBoldFont, 26, Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _endTurnButton = MakeStyle(_bodyBoldFont, 20, Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _log = MakeStyle(_bodyFont, 17, Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _hpBig = MakeStyle(_bodyBoldFont, 28, Bone, TextAnchor.MiddleRight, FontStyle.Normal);
            _hpMid = MakeStyle(_bodyBoldFont, 22, Bone, TextAnchor.MiddleRight, FontStyle.Normal);
            _intent = MakeStyle(_bodyBoldFont, 18, Bone, TextAnchor.MiddleLeft, FontStyle.Normal);
            _statLine = MakeStyle(_bodyFont, 16, BoneDim, TextAnchor.MiddleLeft, FontStyle.Normal);
            _barText = MakeStyle(_bodyBoldFont, 16, Bone, TextAnchor.MiddleCenter, FontStyle.Normal);
            _ghost = MakeStyle(_bodyBoldFont, 20, BoneDim, TextAnchor.MiddleCenter, FontStyle.Normal);
        }

        private static GUIStyle MakeStyle(Font font, int size, Color color, TextAnchor anchor, FontStyle fontStyle)
        {
            GUIStyle style = new GUIStyle();
            style.font = font;
            style.fontSize = size;
            style.fontStyle = fontStyle;
            style.alignment = anchor;
            style.normal.textColor = color;
            style.richText = false;
            style.clipping = TextClipping.Clip;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            return style;
        }

        private void DrawWorldFrame()
        {
            float shakeX = 0f;
            float shakeY = 0f;
            if (Time.unscaledTime < _game.ShakeUntil)
            {
                float remaining = Mathf.Clamp01((_game.ShakeUntil - Time.unscaledTime) / 0.25f);
                float amount = _game.ShakeMagnitude * remaining;
                shakeX = Mathf.Sin(Time.unscaledTime * 96f) * amount * 82f;
                shakeY = Mathf.Cos(Time.unscaledTime * 77f) * amount * 52f;
            }

            float overscan = Time.unscaledTime < _game.ShakeUntil ? 18f : 0f;
            GUI.DrawTexture(
                new Rect(shakeX - overscan, shakeY - overscan, VirtualWidth + overscan * 2f, VirtualHeight + overscan * 2f),
                _game.LowResFrame,
                ScaleMode.StretchToFill,
                false);

            if (Time.unscaledTime < _game.DamageFlashUntil)
            {
                float alpha = Mathf.Clamp01((_game.DamageFlashUntil - Time.unscaledTime) / 0.24f) * 0.22f;
                Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.88f, 0.12f, 0.23f, alpha));
            }
            if (Time.unscaledTime < _game.HealFlashUntil)
            {
                float alpha = Mathf.Clamp01((_game.HealFlashUntil - Time.unscaledTime) / 0.3f) * 0.16f;
                Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.35f, 0.92f, 0.68f, alpha));
            }
        }

        private void DrawScreen()
        {
            switch (_game.Screen)
            {
                case GameScreen.Title:
                    DrawTitle();
                    break;
                case GameScreen.Map:
                    DrawMap();
                    break;
                case GameScreen.Battle:
                    DrawBattleHud();
                    break;
                case GameScreen.Reward:
                    DrawReward();
                    break;
                case GameScreen.SafeNode:
                    DrawSafeNode();
                    break;
                case GameScreen.Victory:
                    DrawVictory();
                    break;
                case GameScreen.Defeat:
                    DrawDefeat();
                    break;
            }
        }

        private void DrawTitle()
        {
            float t = Time.realtimeSinceStartup;
            // One continuous cinematic image: an ink scrim holds the text column, then fades into the live diorama.
            const int bands = 40;
            const float fadeEnd = 1000f;
            float bandW = fadeEnd / bands;
            for (int i = 0; i < bands; i++)
            {
                float x = bandW * i;
                float a = x < 700f
                    ? 0.97f - 0.17f * (x / 700f)
                    : 0.80f * Mathf.Pow(1f - (x - 700f) / 300f, 1.6f);
                Fill(new Rect(x, 0f, bandW + 1f, VirtualHeight), new Color(0.012f, 0.03f, 0.07f, a));
            }
            Fill(new Rect(0f, 0f, VirtualWidth, 90f), new Color(0.01f, 0.025f, 0.06f, 0.5f));
            Fill(new Rect(0f, VirtualHeight - 110f, VirtualWidth, 110f), new Color(0.01f, 0.025f, 0.06f, 0.55f));

            Label(new Rect(72f, 88f, 600f, 24f), "RESONANCE CARD BOX  ·  PIXEL 3D ROGUELIKE", _tinyBold, new Color(0.85f, 0.7f, 0.46f, 1f));
            Label(new Rect(62f, 120f, 560f, 122f), "余响牌匣", _title, Bone);

            // Red seal stamp beside the title.
            Rect seal = new Rect(472f, 132f, 72f, 72f);
            float sealPulse = 0.86f + 0.14f * Mathf.Sin(t * 1.6f);
            Fill(seal, new Color(Crimson.r, Crimson.g, Crimson.b, sealPulse));
            Outline(seal, new Color(Bone.r, Bone.g, Bone.b, 0.55f), 2);
            Outline(new Rect(seal.x + 5f, seal.y + 5f, seal.width - 10f, seal.height - 10f), new Color(Bone.r, Bone.g, Bone.b, 0.35f), 1);
            Label(new Rect(seal.x, seal.y + 6f, seal.width, seal.height - 12f), "余\n响", _centerBold, Bone);

            Label(new Rect(72f, 252f, 620f, 36f), "在静默潮中，重写记忆的牌局。", _headingSmall, Teal);
            Label(
                new Rect(72f, 300f, 600f, 88f),
                "扮演拾响人，穿越余响城四区。\n构筑残响牌组，在钟楼核心决定循环的命运。",
                _lead,
                Bone);

            // Animated gold sweep along the copper rule.
            Fill(new Rect(72f, 418f, 320f, 2f), new Color(Copper.r, Copper.g, Copper.b, 0.55f));
            float sweep = Mathf.PingPong(t * 46f, 260f);
            Fill(new Rect(72f + sweep, 417f, 60f, 4f), new Color(Gold.r, Gold.g, Gold.b, 0.85f));

            Rect startRect = new Rect(72f, 452f, 320f, 76f);
            bool startHover = startRect.Contains(Mouse);
            if (startHover)
            {
                Fill(new Rect(startRect.x - 6f, startRect.y - 6f, startRect.width + 12f, startRect.height + 12f), new Color(Gold.r, Gold.g, Gold.b, 0.12f));
            }
            Color bracket = startHover ? Gold : Copper;
            const float bl = 14f;
            Fill(new Rect(startRect.x - 6f, startRect.y - 6f, bl, 3f), bracket);
            Fill(new Rect(startRect.x - 6f, startRect.y - 6f, 3f, bl), bracket);
            Fill(new Rect(startRect.xMax + 6f - bl, startRect.y - 6f, bl, 3f), bracket);
            Fill(new Rect(startRect.xMax + 3f, startRect.y - 6f, 3f, bl), bracket);
            Fill(new Rect(startRect.x - 6f, startRect.yMax + 3f, bl, 3f), bracket);
            Fill(new Rect(startRect.x - 6f, startRect.yMax + 6f - bl, 3f, bl), bracket);
            Fill(new Rect(startRect.xMax + 6f - bl, startRect.yMax + 3f, bl, 3f), bracket);
            Fill(new Rect(startRect.xMax + 3f, startRect.yMax + 6f - bl, 3f, bl), bracket);
            if (PixelButton(startRect, "开始拾响", Crimson, true, _buttonLarge))
            {
                _game.StartNewRun();
                Event.current.Use();
                return;
            }
            if (GhostLink(new Rect(72f, 560f, 140f, 40f), "玩法说明"))
            {
                _game.ShowMenuPage(MenuPage.Help);
                Event.current.Use();
                return;
            }
            if (GhostLink(new Rect(228f, 560f, 96f, 40f), "设置"))
            {
                _game.ShowMenuPage(MenuPage.Settings);
                Event.current.Use();
                return;
            }
            if (GhostLink(new Rect(340f, 560f, 96f, 40f), "成就"))
            {
                _game.ShowMenuPage(MenuPage.Achievements);
                Event.current.Use();
                return;
            }

            Rect ledger = new Rect(72f, 646f, 560f, 42f);
            Fill(ledger, new Color(0.02f, 0.05f, 0.11f, 0.55f));
            Outline(ledger, new Color(Copper.r, Copper.g, Copper.b, 0.35f), 1);
            Label(
                new Rect(ledger.x + 16f, ledger.y, ledger.width - 32f, ledger.height),
                "钟楼印记 " + _game.Progress.EchoMarks.ToString("00") +
                "   ·   完成 " + _game.Progress.CompletedRuns.ToString("00") + " 轮" +
                "   ·   最远 " + _game.Progress.BestFloor + "/8" +
                "   ·   成就 " + AchievementDatabase.UnlockedCount(_game.Progress) + "/" + AchievementDatabase.Count,
                _small,
                BoneDim);
        }

        private bool GhostLink(Rect rect, string text)
        {
            bool hover = rect.Contains(Mouse);
            Fill(new Rect(rect.x, rect.y + rect.height * 0.5f - 3f, 6f, 6f), hover ? Gold : Copper);
            Rect textRect = new Rect(rect.x + 14f, rect.y, rect.width - 14f, rect.height);
            Label(textRect, text, _ghost, hover ? Bone : BoneDim, TextAnchor.MiddleLeft);
            if (hover)
            {
                Fill(new Rect(textRect.x, rect.y + rect.height - 6f, textRect.width - 8f, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.8f));
            }
            return hover && Clicked();
        }

        private void DrawMap()
        {
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.015f, 0.035f, 0.085f, 0.62f));
            DrawRunSummary();
            DrawDeckToolbar();

            RegionId region = _game.Run.Region;
            Label(new Rect(0f, 44f, VirtualWidth, 26f), GameText.RegionName(region) + "  /  第 " + (_game.Run.Floor + 1) + " / 8 页", _centerBold, Gold);
            Label(new Rect(0f, 74f, VirtualWidth, 62f), "第 " + (_game.Run.Floor + 1) + " 页  ·  " + _game.Run.StoryTitle, _panelTitle, Bone);

            // Borderless narration: a soft center-weighted scrim plus flanking copper ornaments.
            const int narrationBands = 36;
            float narrationW = 1260f;
            float narrationX = (VirtualWidth - narrationW) * 0.5f;
            float bandW = narrationW / narrationBands;
            for (int i = 0; i < narrationBands; i++)
            {
                float t = (i + 0.5f) / narrationBands;
                float a = 0.5f * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 1.5f);
                Fill(new Rect(narrationX + bandW * i, 132f, bandW + 1f, 64f), new Color(0.015f, 0.035f, 0.085f, a));
            }
            Label(new Rect(0f, 134f, VirtualWidth, 18f), "旅途旁白", _tinyBold, new Color(Copper.r, Copper.g, Copper.b, 0.9f), TextAnchor.MiddleCenter);
            Label(new Rect(170f, 152f, 1260f, 34f), _game.Run.StoryNarration, _center, Bone);
            float ornamentY = 166f;
            Fill(new Rect(narrationX + 40f, ornamentY, 6f, 6f), new Color(Copper.r, Copper.g, Copper.b, 0.8f));
            Fill(new Rect(narrationX + narrationW - 46f, ornamentY, 6f, 6f), new Color(Copper.r, Copper.g, Copper.b, 0.8f));
            Fill(new Rect(narrationX + 52f, ornamentY + 2f, 90f, 1f), new Color(Copper.r, Copper.g, Copper.b, 0.35f));
            Fill(new Rect(narrationX + narrationW - 142f, ornamentY + 2f, 90f, 1f), new Color(Copper.r, Copper.g, Copper.b, 0.35f));
            DrawFloorPips(new Rect(VirtualWidth * 0.5f - 170f, 198f, 340f, 18f), _game.Run.Floor);

            List<MapNodeOption> options = _game.Run.Options;
            int count = options.Count;
            float cardW = count >= 5 ? 300f : (count >= 4 ? 340f : 390f);
            float cardH = 454f;
            float gap = count >= 5 ? 16f : (count >= 4 ? 20f : 34f);
            float totalW = count * cardW + (count - 1) * gap;
            float startX = (VirtualWidth - totalW) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Rect rect = new Rect(startX + i * (cardW + gap), 234f + (i % 2) * 10f, cardW, cardH);
                if (DrawNodeCard(rect, options[i], i))
                {
                    _game.ChooseNode(i);
                    Event.current.Use();
                    return;
                }
            }

            Label(new Rect(0f, 722f, VirtualWidth, 30f), "固定节点提供关键遭遇；普通战斗、敌人与奖励会随静默潮重新排列。", _center, BoneDim);
        }

        private bool DrawNodeCard(Rect rect, MapNodeOption node, int index)
        {
            float now = Time.unscaledTime;
            float enter = Mathf.Clamp01((now - _game.MapEnteredAt - index * 0.07f) / 0.4f);
            float ease = 1f - Mathf.Pow(1f - enter, 3f);
            bool hover = rect.Contains(Mouse) && enter >= 1f;
            float idle = Mathf.Sin(now * 1.1f + index * 1.7f) * 3f;
            float slide = (1f - ease) * 34f;
            float lift = hover ? -10f : 0f;
            Rect baseRect = new Rect(rect.x, rect.y + slide + idle * 0.35f, rect.width, rect.height);
            Rect drawRect = new Rect(rect.x, rect.y + slide + idle + lift, rect.width, rect.height);
            Color accent = NodeAccent(node.Type, node.HardMode, node.Elite);

            Matrix4x4 oldMatrix = GUI.matrix;
            float tilt = (hover ? 1.1f : 0.45f) * Mathf.Sin(now * 0.9f + index * 2.1f);
            GUIUtility.RotateAroundPivot(tilt, new Vector2(drawRect.x + drawRect.width * 0.5f, drawRect.y + drawRect.height * 0.5f));

            Fill(new Rect(baseRect.x + 10f, baseRect.y + 12f, baseRect.width, baseRect.height), new Color(0f, 0f, 0f, hover ? 0.5f : 0.4f));
            Fill(new Rect(drawRect.x + 6f, drawRect.y + 7f, drawRect.width, drawRect.height), new Color(accent.r * 0.22f, accent.g * 0.22f, accent.b * 0.22f, 0.95f));
            Fill(drawRect, hover ? new Color(0.075f, 0.17f, 0.3f, 0.99f) : new Color(0.045f, 0.105f, 0.22f, 0.98f));
            float pulse = 0.6f + 0.4f * Mathf.Sin(now * 3f + index);
            Outline(drawRect, hover ? new Color(Gold.r, Gold.g, Gold.b, pulse) : new Color(accent.r, accent.g, accent.b, 0.72f), hover ? 2 : 1);
            Fill(new Rect(drawRect.x, drawRect.y, drawRect.width, 7f), accent);
            float shimmer = Mathf.PingPong(now * 70f + index * 53f, drawRect.width - 70f);
            Fill(new Rect(drawRect.x + shimmer, drawRect.y, 70f, 7f), new Color(1f, 1f, 1f, 0.28f));
            Fill(new Rect(drawRect.x, drawRect.y + 7f, drawRect.width, 2f), new Color(1f, 1f, 1f, 0.1f));
            Fill(new Rect(drawRect.x, drawRect.y + 7f, 8f, drawRect.height - 7f), new Color(accent.r, accent.g, accent.b, 0.62f));
            Fill(new Rect(drawRect.x, drawRect.y + drawRect.height - 3f, drawRect.width, 3f), new Color(0f, 0f, 0f, 0.3f));

            float iconBob = Mathf.Sin(now * 1.6f + index * 1.3f) * 2f;
            Rect iconBox = new Rect(drawRect.x + 26f, drawRect.y + 28f + iconBob, 70f, 70f);
            Fill(iconBox, new Color(0.025f, 0.06f, 0.13f, 1f));
            Outline(iconBox, accent, 2);
            DrawTextureCentered(new Rect(iconBox.x + 8f, iconBox.y + 8f, 54f, 54f), node.IconKey);
            Label(new Rect(drawRect.x + 116f, drawRect.y + 30f, drawRect.width - 140f, 24f), NodeTypeName(node.Type), _tinyBold, accent);
            string tier;
            Color tierColor;
            if (node.Elite)
            {
                tier = "精英";
                tierColor = Red;
            }
            else if (node.HardMode)
            {
                tier = "旧日牌局";
                tierColor = Red;
            }
            else if (node.Type == NodeType.Boss)
            {
                tier = "守响者";
                tierColor = Gold;
            }
            else if (node.Type == NodeType.Event)
            {
                tier = "记忆抉择";
                tierColor = Teal;
            }
            else if (node.Type == NodeType.Rest)
            {
                tier = "休整";
                tierColor = Gold;
            }
            else
            {
                tier = "常规";
                tierColor = BoneDim;
            }
            Label(new Rect(drawRect.x + 116f, drawRect.y + 55f, drawRect.width - 140f, 34f), tier, _labelBold, tierColor);
            Label(new Rect(drawRect.x + 28f, drawRect.y + 120f, drawRect.width - 56f, 42f), node.Title, _cardTitle, Bone);
            Label(new Rect(drawRect.x + 28f, drawRect.y + 168f, drawRect.width - 56f, 52f), node.Subtitle, _wrapSmall, accent);
            Fill(new Rect(drawRect.x + 28f, drawRect.y + 230f, drawRect.width - 56f, 1f), new Color(1f, 1f, 1f, 0.1f));
            Label(new Rect(drawRect.x + 28f, drawRect.y + 248f, drawRect.width - 56f, 108f), node.Hint, _wrap, Bone);

            Fill(new Rect(drawRect.x + 28f, drawRect.y + 382f, drawRect.width - 56f, 42f), new Color(accent.r, accent.g, accent.b, hover ? 0.28f + 0.1f * pulse : 0.14f));
            Outline(new Rect(drawRect.x + 28f, drawRect.y + 382f, drawRect.width - 56f, 42f), new Color(accent.r, accent.g, accent.b, hover ? 0.8f : 0.5f), 1);
            Label(new Rect(drawRect.x + 28f, drawRect.y + 382f, drawRect.width - 56f, 42f), "进入此页", _centerBold, Bone);
            GUI.matrix = oldMatrix;
            return hover && Clicked();
        }

        private void DrawBattleHud()
        {
            BattleState battle = _game.Battle;
            if (battle == null)
            {
                return;
            }

            DrawPlayerPanel(new Rect(24f, 20f, 404f, 116f));
            DrawBattleHeader();
            DrawEnemyMarkers();
            DrawBattleMessage();
            DrawTurnToast();
            DrawEnergyRing();
            DrawHand(battle);
            DrawEndTurnButton(battle);
            DrawBattleToolbar();
        }

        private void DrawPlayerPanel(Rect rect)
        {
            BattleState battle = _game.Battle;
            if (battle == null)
            {
                return;
            }
            Fill(new Rect(rect.x + 6f, rect.y + 7f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.42f));
            Fill(rect, new Color(0.035f, 0.08f, 0.17f, 0.95f));
            Outline(rect, new Color(Copper.r, Copper.g, Copper.b, 0.7f), 1);
            Fill(new Rect(rect.x, rect.y, 5f, rect.height), Crimson);

            Fill(new Rect(rect.x + 14f, rect.y + 13f, 68f, 78f), Ink);
            Outline(new Rect(rect.x + 14f, rect.y + 13f, 68f, 78f), Copper, 1);
            GUI.DrawTexture(new Rect(rect.x + 18f, rect.y + 17f, 60f, 70f), _art.Texture("hero"), ScaleMode.ScaleToFit, true);

            Label(new Rect(rect.x + 96f, rect.y + 8f, 140f, 26f), "拾响人", _labelBold, Bone);
            Label(new Rect(rect.x + 240f, rect.y + 10f, 64f, 22f), "格挡 " + battle.PlayerBlock, _small, battle.PlayerBlock > 0 ? Teal : Muted);
            Label(new Rect(rect.x + rect.width - 96f, rect.y + 10f, 84f, 22f), "第 " + battle.Turn + " 回合", _small, Copper, TextAnchor.MiddleRight);
            DrawHealthRow(new Rect(rect.x + 96f, rect.y + 40f, rect.width - 112f, 26f), battle.PlayerHp, battle.PlayerMaxHp, Red, _hpBig);

            DrawStatusChips(new Rect(rect.x + 96f, rect.y + 72f, rect.width - 112f, 22f), true, battle, null);
        }

        private void DrawHealthRow(Rect rect, int value, int max, Color fill, GUIStyle numberStyle)
        {
            float ratio = max > 0 ? Mathf.Clamp01(value / (float)max) : 0f;
            bool low = ratio <= 0.3f;
            Color barFill = low ? Color.Lerp(fill, new Color(1f, 0.45f, 0.4f, 1f), 0.5f) : fill;
            Rect bar = new Rect(rect.x, rect.y + rect.height * 0.5f - 7f, rect.width * 0.60f, 14f);
            Fill(bar, Ink);
            if (ratio > 0f)
            {
                Fill(new Rect(bar.x, bar.y, bar.width * ratio, bar.height), barFill);
                Fill(new Rect(bar.x, bar.y, bar.width * ratio, 3f), new Color(1f, 1f, 1f, 0.2f));
            }
            Outline(bar, new Color(0.85f, 0.75f, 0.58f, 0.45f), 1);
            Rect num = new Rect(rect.x + rect.width * 0.62f, rect.y, rect.width * 0.38f, rect.height);
            Label(num, value + " / " + max, numberStyle, low ? new Color(1f, 0.62f, 0.56f, 1f) : Bone);
        }

        private static Color IntentColor(EnemyActionKind kind)
        {
            switch (kind)
            {
                case EnemyActionKind.Defend:
                case EnemyActionKind.AttackDefend:
                case EnemyActionKind.DefendBuff:
                case EnemyActionKind.Heal:
                case EnemyActionKind.Regen:
                case EnemyActionKind.Cleanse:
                    return Teal;
                case EnemyActionKind.Debuff:
                case EnemyActionKind.Curse:
                case EnemyActionKind.Drain:
                    return new Color(0.8f, 0.55f, 0.95f, 1f);
                case EnemyActionKind.Buff:
                case EnemyActionKind.Thorns:
                    return Gold;
                default:
                    return new Color(1f, 0.48f, 0.42f, 1f);
            }
        }

        private void DrawBattleHeader()
        {
            RegionId region = _game.Run.Region;
            Rect header = new Rect(VirtualWidth * 0.5f - 210f, 13f, 420f, 62f);
            Fill(header, new Color(0.025f, 0.06f, 0.135f, 0.9f));
            Outline(header, new Color(Copper.r, Copper.g, Copper.b, 0.36f), 1);
            Label(new Rect(header.x + 10f, 16f, header.width - 20f, 28f), GameText.RegionName(region) + "  /  第 " + (_game.Run.Floor + 1) + " 页", _centerBold, Gold);
            Label(new Rect(header.x + 10f, 43f, header.width - 20f, 26f), GameText.RegionMotto(region), _center, Bone);
        }

        private void DrawBattleMessage()
        {
            if (string.IsNullOrEmpty(_game.LastMessage) || _game.LastMessage == "你的回合")
            {
                return;
            }
            Rect rect = new Rect(470f, 79f, 660f, 40f);
            Fill(rect, new Color(0.025f, 0.06f, 0.13f, 0.94f));
            Outline(rect, new Color(Brass.r, Brass.g, Brass.b, 0.46f), 1);
            Label(rect, _game.LastMessage, _log, Bone);
        }

        private void DrawTurnToast()
        {
            float t = Time.unscaledTime - _game.TurnToastAt;
            if (_game.TurnToastAt <= 0f || t < 0f || t > 1.7f)
            {
                return;
            }
            float alpha = t < 0.25f ? t / 0.25f : (t > 1.1f ? Mathf.Clamp01((1.7f - t) / 0.6f) : 1f);
            Rect rect = new Rect(470f, 252f, 660f, 60f);
            Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), "你的回合", _panelTitle, new Color(0f, 0f, 0f, 0.5f * alpha));
            Label(rect, "你的回合", _panelTitle, new Color(Bone.r, Bone.g, Bone.b, alpha));
            Fill(new Rect(rect.x + rect.width * 0.5f - 60f, rect.y + 56f, 120f, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.7f * alpha));
        }

        private void DrawTooltip(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            Vector2 m = Mouse;
            float w = _small.CalcSize(new GUIContent(text)).x + 24f;
            Rect r = new Rect(
                Mathf.Min(m.x + 14f, VirtualWidth - w - 12f),
                Mathf.Min(m.y + 18f, VirtualHeight - 40f),
                w,
                32f);
            Fill(new Rect(r.x + 3f, r.y + 3f, r.width, r.height), new Color(0f, 0f, 0f, 0.4f));
            Fill(r, new Color(0.04f, 0.08f, 0.16f, 0.97f));
            Outline(r, new Color(Gold.r, Gold.g, Gold.b, 0.6f), 1);
            Label(r, text, _small, Bone, TextAnchor.MiddleCenter);
        }

        private void DrawStatusChips(Rect rect, bool isPlayer, BattleState battle, EnemyState enemy)
        {
            float x = rect.x;
            string hoverTip = null;
            if (isPlayer)
            {
                if (battle.PlayerStrength > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_strength", battle.PlayerStrength, Gold, "力量：你的攻击伤害 +" + battle.PlayerStrength) ?? hoverTip;
                if (battle.PlayerWeak > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_weak", battle.PlayerWeak, new Color(0.8f, 0.55f, 0.95f, 1f), "虚弱：你的攻击伤害 -25%（剩 " + battle.PlayerWeak + " 回合）") ?? hoverTip;
                if (battle.PlayerVulnerable > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_vulnerable", battle.PlayerVulnerable, Red, "易伤：你受到的攻击伤害 +50%（剩 " + battle.PlayerVulnerable + " 回合）") ?? hoverTip;
            }
            else
            {
                if (enemy.Block > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_block", enemy.Block, Teal, "格挡：抵消 " + enemy.Block + " 点伤害") ?? hoverTip;
                if (enemy.Strength > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_strength", enemy.Strength, Gold, "力量：它的攻击伤害 +" + enemy.Strength) ?? hoverTip;
                if (enemy.Weak > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_weak", enemy.Weak, new Color(0.8f, 0.55f, 0.95f, 1f), "虚弱：它的攻击伤害 -25%（剩 " + enemy.Weak + " 回合）") ?? hoverTip;
                if (enemy.Vulnerable > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_vulnerable", enemy.Vulnerable, Red, "易伤：它受到的攻击伤害 +50%（剩 " + enemy.Vulnerable + " 回合）") ?? hoverTip;
                if (enemy.Regen > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_regen", enemy.Regen, Teal, "再生：它每回合回复 " + enemy.Regen + " 点生命") ?? hoverTip;
                if (enemy.Thorns > 0) hoverTip = DrawStatusChip(ref x, rect.y, "status_thorns", enemy.Thorns, Ember, "荆棘：攻击它时反刺 " + enemy.Thorns + " 点") ?? hoverTip;
            }
            if (x <= rect.x + 0.5f)
            {
                Label(rect, isPlayer ? "状态稳定  ·  记忆未散" : "无附加状态", _statLine, BoneDim);
            }
            if (hoverTip != null)
            {
                DrawTooltip(hoverTip);
            }
        }

        private string DrawStatusChip(ref float x, float y, string icon, int count, Color color, string tip)
        {
            const float w = 46f;
            Rect r = new Rect(x, y, w, 22f);
            bool hover = r.Contains(Mouse);
            Fill(r, new Color(0.02f, 0.05f, 0.11f, 0.85f));
            Outline(r, new Color(color.r, color.g, color.b, hover ? 0.9f : 0.4f), 1);
            GUI.DrawTexture(new Rect(r.x + 3f, r.y + 3f, 16f, 16f), _art.Texture(icon), ScaleMode.ScaleToFit, true);
            Label(new Rect(r.x + 21f, r.y, w - 23f, r.height), count.ToString(), _tinyBold, Bone);
            x += w + 4f;
            return hover ? tip : null;
        }

        private void DrawBattleToolbar()
        {
            BattleState battle = _game.Battle;
            if (battle == null)
            {
                return;
            }
            float x = 1312f;
            DrawIconCounter(new Rect(x, 22f, 84f, 36f), "ui_draw", battle.DrawPile.Count, Teal, "牌堆：剩余可抽的牌");
            DrawIconCounter(new Rect(x + 90f, 22f, 84f, 36f), "ui_discard", battle.DiscardPile.Count, Copper, "弃牌堆：打出或弃置的牌");
            DrawIconCounter(new Rect(x + 180f, 22f, 84f, 36f), "ui_exhaust", battle.ExhaustPile.Count, Red, "消耗堆：本场不再回库的牌");
            if (IconButton(new Rect(1408f, 64f, 52f, 34f), "ui_menu", "菜单", -1))
            {
                _game.OpenMenu();
                Event.current.Use();
            }
            if (IconButton(new Rect(1468f, 64f, 108f, 34f), "ui_deck", "牌匣", _game.Run != null ? _game.Run.Deck.Count : -1))
            {
                _game.ToggleDeck();
                Event.current.Use();
            }
        }

        private void DrawIconCounter(Rect rect, string icon, int value, Color accent, string tip)
        {
            bool hover = rect.Contains(Mouse);
            Fill(rect, new Color(0.025f, 0.06f, 0.14f, 0.88f));
            Outline(rect, new Color(accent.r, accent.g, accent.b, hover ? 0.85f : 0.42f), 1);
            Fill(new Rect(rect.x, rect.y, 4f, rect.height), accent);
            GUI.DrawTexture(new Rect(rect.x + 10f, rect.y + 8f, 20f, 20f), _art.Texture(icon), ScaleMode.ScaleToFit, true);
            Label(new Rect(rect.x + 34f, rect.y, rect.width - 40f, rect.height), value.ToString(), _centerBold, Bone);
            if (hover)
            {
                DrawTooltip(tip);
            }
        }

        private bool IconButton(Rect rect, string icon, string tip, int count)
        {
            bool hover = rect.Contains(Mouse);
            Fill(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.4f));
            Fill(rect, hover ? Color.Lerp(InkSoft, Gold, 0.16f) : InkSoft);
            Outline(rect, hover ? Gold : new Color(Copper.r, Copper.g, Copper.b, 0.6f), hover ? 2 : 1);
            float iconSize = 22f;
            float iconX = count >= 0 ? rect.x + 10f : rect.x + rect.width * 0.5f - iconSize * 0.5f;
            GUI.DrawTexture(new Rect(iconX, rect.y + rect.height * 0.5f - iconSize * 0.5f, iconSize, iconSize), _art.Texture(icon), ScaleMode.ScaleToFit, true);
            if (count >= 0)
            {
                Label(new Rect(rect.x + 36f, rect.y, rect.width - 42f, rect.height), count.ToString(), _centerBold, Bone);
            }
            if (hover)
            {
                DrawTooltip(tip);
            }
            return hover && Clicked();
        }

        private void DrawEndTurnButton(BattleState battle)
        {
            bool canEnd = battle.Phase == BattlePhase.PlayerTurn && !_game.Busy;
            Rect buttonRect = new Rect(1408f, 782f, 168f, 60f);
            if (canEnd && PixelButton(buttonRect, "结束回合", Crimson, true, _endTurnButton))
            {
                _game.EndTurn();
                Event.current.Use();
                return;
            }
            if (!canEnd)
            {
                Fill(new Rect(buttonRect.x + 4f, buttonRect.y + 5f, buttonRect.width, buttonRect.height), new Color(0f, 0f, 0f, 0.36f));
                Fill(buttonRect, new Color(0.08f, 0.12f, 0.2f, 0.9f));
                Outline(buttonRect, new Color(0.35f, 0.42f, 0.5f, 0.55f), 1);
                Label(buttonRect, "敌方行动中", _endTurnButton, BoneDim);
            }
            string autoText = _game.AutoEndTurn ? "自动结束：开启" : "自动结束：关闭";
            Label(new Rect(1368f, 846f, 228f, 22f), autoText, _tiny, _game.AutoEndTurn ? Teal : Muted, TextAnchor.MiddleCenter);
        }

        private void DrawEnemyMarkers()
        {
            BattleState battle = _game.Battle;
            if (battle == null || _game.WorldCamera == null)
            {
                return;
            }

            for (int i = 0; i < battle.Enemies.Count; i++)
            {
                EnemyState enemy = battle.Enemies[i];
                if (!enemy.Alive)
                {
                    continue;
                }
                CharacterActor actor = _game.GetEnemyActor(i);
                if (actor == null)
                {
                    continue;
                }
                Vector3 viewport = _game.WorldCamera.WorldToViewportPoint(actor.HeadPosition);
                float centerX = viewport.x * VirtualWidth;
                float centerY = (1f - viewport.y) * VirtualHeight;
                float width = enemy.Def.Boss ? 270f : 250f;
                float height = 108f;
                Rect rect = new Rect(
                    Mathf.Clamp(centerX - width * 0.5f, 20f, VirtualWidth - width - 20f),
                    Mathf.Clamp(centerY - height + 6f, 82f, 470f),
                    width,
                    height);

                bool selected = _game.SelectedEnemy == i;
                bool hover = rect.Contains(Mouse);
                Fill(new Rect(rect.x + 4f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.38f));
                Fill(rect, new Color(0.035f, 0.07f, 0.15f, 0.92f));
                Outline(rect, selected ? Gold : new Color(Copper.r, Copper.g, Copper.b, hover ? 0.9f : 0.45f), selected ? 2 : 1);
                if (selected)
                {
                    Fill(new Rect(rect.x - 8f, rect.y + 18f, 5f, rect.height - 36f), Gold);
                }

                Label(new Rect(rect.x + 12f, rect.y + 6f, rect.width - 110f, 26f), enemy.Def.Name, _labelBold, Bone);
                Label(new Rect(rect.x + rect.width - 100f, rect.y + 8f, 88f, 20f), enemy.Enraged ? "狂响" : (enemy.Def.Boss ? "守响者" : "墨印"), _tiny, enemy.Enraged ? Red : Copper, TextAnchor.MiddleRight);
                DrawHealthRow(new Rect(rect.x + 12f, rect.y + 36f, rect.width - 24f, 22f), enemy.Hp, enemy.MaxHp, enemy.Def.Boss ? Crimson : Red, _hpMid);

                string intent = battle.DescribeIntent(enemy);
                Label(new Rect(rect.x + 12f, rect.y + 60f, rect.width - 24f, 24f), "意图  " + intent, _intent, IntentColor(battle.GetIntent(enemy).Kind));
                DrawStatusChips(new Rect(rect.x + 12f, rect.y + 84f, rect.width - 24f, 22f), false, battle, enemy);

                if (hover && Clicked())
                {
                    _game.SelectEnemy(i);
                    Event.current.Use();
                }
            }
        }

        private void DrawEnergyRing()
        {
            BattleState battle = _game.Battle;
            if (battle == null)
            {
                return;
            }
            Rect ringRect = new Rect(62f, 650f, 132f, 132f);
            GUI.DrawTexture(ringRect, _art.Texture("resonance_ring"), ScaleMode.ScaleToFit, true);
            Label(new Rect(ringRect.x, ringRect.y + 34f, ringRect.width, 38f), battle.Energy + " / " + battle.MaxEnergy, _centerBold, Bone);
            Label(new Rect(ringRect.x, ringRect.y + 68f, ringRect.width, 20f), "共鸣", _tiny, Gold, TextAnchor.MiddleCenter);
        }

        private void DrawHand(BattleState battle)
        {
            int count = battle.Hand.Count;
            if (count == 0)
            {
                Label(new Rect(400f, 714f, 800f, 44f), "手牌已空 · 点击右侧按钮结束回合", _center, BoneDim);
                return;
            }

            float spacing = Mathf.Min(174f, 960f / Mathf.Max(1, count - 1));
            float total = spacing * (count - 1);
            float startX = 842f - total * 0.5f;
            float center = (count - 1) * 0.5f;
            int hovered = -1;
            Rect[] baseRects = new Rect[count];
            for (int i = 0; i < count; i++)
            {
                float cx = startX + i * spacing;
                float arc = Mathf.Abs(i - center);
                float bottomY = 886f - arc * 5f;
                Rect hit = new Rect(cx - CardW * 0.5f, bottomY - CardH - 28f, CardW, CardH + 30f);
                baseRects[i] = new Rect(cx - CardW * 0.5f, bottomY - CardH, CardW, CardH);
                if (hit.Contains(Mouse) && !_game.Busy)
                {
                    hovered = i;
                }
            }

            for (int i = 0; i < count; i++)
            {
                if (i == hovered)
                {
                    continue;
                }
                DrawHandCard(i, battle, baseRects[i], (i - center) * 1.8f, false);
            }
            if (hovered >= 0)
            {
                Rect target = baseRects[hovered];
                target.y -= 28f;
                bool canPlay = battle.CanPlayCard(hovered);
                DrawHandCard(hovered, battle, target, (hovered - center) * 0.7f, false);
                if (canPlay && Clicked())
                {
                    _game.ClickCard(hovered);
                    Event.current.Use();
                }
            }
        }

        private void DrawHandCard(int index, BattleState battle, Rect rect, float angle, bool compact)
        {
            Matrix4x4 oldMatrix = GUI.matrix;
            Vector2 pivot = new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height);
            GUIUtility.RotateAroundPivot(angle, pivot);
            bool canPlay = battle.CanPlayCard(index) && !_game.Busy;
            DrawCard(rect, battle.Hand[index], canPlay, compact);
            GUI.matrix = oldMatrix;
        }

        private void DrawReward()
        {
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.015f, 0.035f, 0.085f, 0.62f));
            DrawRunSummary();
            DrawDeckToolbar();
            Label(new Rect(0f, 44f, VirtualWidth, 26f), GameText.RegionName(_game.Run.Region) + "  /  战后余响", _centerBold, Gold);
            Label(new Rect(0f, 74f, VirtualWidth, 62f), "挑一张残响", _panelTitle, Bone);

            const int bands = 30;
            float stripW = 900f;
            float stripX = (VirtualWidth - stripW) * 0.5f;
            float bandW = stripW / bands;
            for (int i = 0; i < bands; i++)
            {
                float t = (i + 0.5f) / bands;
                float a = 0.45f * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 1.5f);
                Fill(new Rect(stripX + bandW * i, 140f, bandW + 1f, 40f), new Color(0.015f, 0.035f, 0.085f, a));
            }
            Label(new Rect(0f, 146f, VirtualWidth, 30f), "把它加入牌匣，或者保持记忆精简。", _center, Bone);

            int count = _game.Run.RewardChoices.Count;
            int cardW = 230;
            int cardH = 334;
            float gap = 34f;
            float total = count * cardW + Mathf.Max(0, count - 1) * gap;
            float startX = (VirtualWidth - total) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Rect rect = new Rect(startX + i * (cardW + gap), 214f, cardW, cardH);
                bool hover = rect.Contains(Mouse);
                Rect drawRect = new Rect(rect.x, rect.y - (hover ? 12f : 0f), rect.width, rect.height);
                DrawCard(drawRect, _game.Run.RewardChoices[i], true, false);
                Label(new Rect(rect.x, 572f, rect.width, 28f), "选择", _centerBold, hover ? Gold : Bone);
                if (hover && Clicked())
                {
                    _game.ChooseReward(i);
                    Event.current.Use();
                    return;
                }
            }

            if (CenterLink(new Rect(700f, 636f, 200f, 40f), "跳过奖励"))
            {
                _game.SkipReward();
                Event.current.Use();
            }
            Label(new Rect(0f, 700f, VirtualWidth, 24f), "高难度旧日牌局的第一张奖励必定已铭刻。", _small, BoneDim, TextAnchor.MiddleCenter);
        }

        private bool CenterLink(Rect rect, string text)
        {
            bool hover = rect.Contains(Mouse);
            Label(rect, text, _ghost, hover ? Bone : BoneDim);
            if (hover)
            {
                Fill(new Rect(rect.x + rect.width * 0.5f - 40f, rect.y + rect.height - 6f, 80f, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.8f));
            }
            return hover && Clicked();
        }

        private void DrawSafeNode()
        {
            RunState run = _game.Run;
            if (run == null)
            {
                return;
            }
            if (_game.UpgradePickerOpen)
            {
                DrawUpgradePicker();
                return;
            }
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.015f, 0.035f, 0.085f, 0.62f));
            DrawRunSummary();
            DrawDeckToolbar();

            bool rest = run.ActiveNode != null && run.ActiveNode.Type == NodeType.Rest;
            Color accent = rest ? Teal : Gold;
            Label(new Rect(0f, 44f, VirtualWidth, 26f), GameText.RegionName(run.Region) + "  /  " + (rest ? "共鸣锚点" : "记忆事件"), _centerBold, accent);
            Label(new Rect(0f, 74f, VirtualWidth, 62f), run.SafeTitle, _panelTitle, Bone);
            Fill(new Rect(VirtualWidth * 0.5f - 160f, 150f, 320f, 2f), new Color(Copper.r, Copper.g, Copper.b, 0.5f));
            Label(new Rect(280f, 176f, 1040f, 110f), run.SafeBody, _wrap, Bone);

            if (!run.SafeResolved)
            {
                for (int i = 0; i < run.SafeChoices.Count; i++)
                {
                    SafeChoice choice = run.SafeChoices[i];
                    Rect choiceRect = new Rect(450f, 320f + i * 112f, 700f, 88f);
                    if (DrawChoiceCard(choiceRect, choice.Label, choice.Hint, accent, i))
                    {
                        _game.ChooseSafe(i);
                        Event.current.Use();
                        return;
                    }
                }
                Label(new Rect(0f, 560f, VirtualWidth, 24f), "选择会立即生效。", _small, BoneDim, TextAnchor.MiddleCenter);
            }
            else
            {
                Rect outcomeRect = new Rect(398f, 320f, 804f, 138f);
                Fill(new Rect(outcomeRect.x + 5f, outcomeRect.y + 6f, outcomeRect.width, outcomeRect.height), new Color(0f, 0f, 0f, 0.36f));
                Fill(outcomeRect, new Color(0.03f, 0.07f, 0.15f, 0.92f));
                Fill(new Rect(outcomeRect.x, outcomeRect.y, 5f, outcomeRect.height), accent);
                Label(new Rect(outcomeRect.x + 28f, outcomeRect.y + 22f, outcomeRect.width - 56f, 92f), run.SafeOutcome, _wrap, Bone);
                if (PixelButton(new Rect(660f, 500f, 280f, 58f), "继续远征", Crimson, true, _buttonLarge))
                {
                    _game.ContinueAfterSafe();
                    Event.current.Use();
                }
            }
        }

        private void DrawUpgradePicker()
        {
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.01f, 0.025f, 0.06f, 0.8f));
            Rect panel = new Rect(120f, 60f, 1360f, 780f);
            DrawPanel(panel);
            Label(new Rect(panel.x, panel.y + 26f, panel.width, 56f), "选择要铭刻的牌", _panelTitle, Bone);
            Label(new Rect(panel.x, panel.y + 86f, panel.width, 26f), "左侧挑一张牌，右侧对比铭刻前后的效果。", _center, BoneDim);

            List<CardInstance> candidates = _game.UpgradeCandidates;
            const int perPage = 8;
            int pages = Mathf.Max(1, Mathf.CeilToInt(candidates.Count / (float)perPage));
            int page = Mathf.Clamp(_game.UpgradePage, 0, pages - 1);
            _game.UpgradePage = page;
            float listX = panel.x + 40f;
            float listY = panel.y + 130f;
            const float rowH = 62f;
            for (int r = 0; r < perPage; r++)
            {
                int idx = page * perPage + r;
                if (idx >= candidates.Count)
                {
                    break;
                }
                Rect row = new Rect(listX, listY + r * rowH, 430f, rowH - 6f);
                bool sel = _game.UpgradeSelected == idx;
                bool hover = row.Contains(Mouse);
                Fill(row, sel ? new Color(0.1f, 0.22f, 0.36f, 0.98f) : hover ? new Color(0.07f, 0.16f, 0.28f, 0.96f) : new Color(0.04f, 0.09f, 0.19f, 0.94f));
                if (sel)
                {
                    Fill(new Rect(row.x, row.y, 5f, row.height), Gold);
                }
                CardDef def = candidates[idx].Definition;
                Label(new Rect(row.x + 16f, row.y + 6f, row.width - 110f, 26f), def.Name, _labelBold, Bone);
                Label(new Rect(row.x + row.width - 88f, row.y + 6f, 76f, 26f), "费 " + def.GetCost(false), _small, Gold, TextAnchor.MiddleRight);
                Label(new Rect(row.x + 16f, row.y + 32f, row.width - 32f, 22f), GameText.CardTypeName(def.Type) + " · " + GameText.RarityName(def.Rarity), _tiny, BoneDim);
                if (hover && Clicked())
                {
                    _game.UpgradeSelected = idx;
                    Event.current.Use();
                }
            }
            float pageY = listY + perPage * rowH + 6f;
            if (PixelButton(new Rect(listX, pageY, 96f, 36f), "上一页", InkSoft, false, _small))
            {
                if (page > 0)
                {
                    _game.UpgradePage = page - 1;
                }
                Event.current.Use();
            }
            if (PixelButton(new Rect(listX + 104f, pageY, 96f, 36f), "下一页", InkSoft, false, _small))
            {
                if (page < pages - 1)
                {
                    _game.UpgradePage = page + 1;
                }
                Event.current.Use();
            }
            Label(new Rect(listX + 210f, pageY, 220f, 36f), (page + 1) + " / " + pages + " 页 · 共 " + candidates.Count + " 张可选", _small, BoneDim);

            float cardY = panel.y + 150f;
            Rect baseRect = new Rect(640f, cardY, 230f, 334f);
            Rect upRect = new Rect(900f, cardY, 230f, 334f);
            Label(new Rect(baseRect.x, cardY - 30f, baseRect.width, 26f), "当前", _centerBold, BoneDim);
            Label(new Rect(upRect.x, cardY - 30f, upRect.width, 26f), "铭刻后", _centerBold, Gold);
            bool canConfirm = _game.UpgradeSelected >= 0 && _game.UpgradeSelected < candidates.Count;
            if (canConfirm)
            {
                CardInstance sel = candidates[_game.UpgradeSelected];
                DrawCard(baseRect, new CardInstance(sel.DefId, false), true, false);
                DrawCard(upRect, new CardInstance(sel.DefId, true), true, false);
                Label(new Rect(640f, cardY + 344f, 490f, 40f), "铭刻会提升数值或降低费用，牌面插图不变。", _small, BoneDim);
            }
            else
            {
                Fill(baseRect, new Color(0.03f, 0.07f, 0.15f, 0.6f));
                Fill(upRect, new Color(0.03f, 0.07f, 0.15f, 0.6f));
                Label(new Rect(640f, cardY + 140f, 490f, 40f), "在左侧选择一张牌以对比效果", _center, BoneDim);
            }
            Rect confirmRect = new Rect(640f, panel.y + 640f, 230f, 54f);
            if (canConfirm)
            {
                if (PixelButton(confirmRect, "铭刻此牌", Crimson, true, _buttonLarge))
                {
                    _game.ConfirmUpgrade();
                    Event.current.Use();
                    return;
                }
            }
            else
            {
                Fill(confirmRect, new Color(0.08f, 0.12f, 0.2f, 0.9f));
                Outline(confirmRect, new Color(0.35f, 0.42f, 0.5f, 0.55f), 1);
                Label(confirmRect, "铭刻此牌", _buttonLarge, BoneDim);
            }
            if (PixelButton(new Rect(900f, panel.y + 640f, 230f, 54f), "返回", InkSoft, false, _buttonLarge))
            {
                _game.CancelUpgrade();
                Event.current.Use();
            }
        }

        private bool DrawChoiceCard(Rect rect, string title, string hint, Color accent, int index)
        {
            float now = Time.unscaledTime;
            float enter = Mathf.Clamp01((now - _game.SafeEnteredAt - index * 0.06f) / 0.35f);
            float ease = 1f - Mathf.Pow(1f - enter, 3f);
            bool hover = rect.Contains(Mouse) && enter >= 1f;
            float idle = Mathf.Sin(now * 1.3f + index * 2.3f) * 1.5f;
            float slide = (1f - ease) * 22f;
            Rect drawRect = new Rect(rect.x, rect.y + slide + idle + (hover ? -4f : 0f), rect.width, rect.height);
            Matrix4x4 oldMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot((hover ? 0.7f : 0.3f) * Mathf.Sin(now * 1.1f + index), new Vector2(drawRect.x + drawRect.width * 0.5f, drawRect.y + drawRect.height * 0.5f));
            Fill(new Rect(drawRect.x + 6f, drawRect.y + 7f, drawRect.width, drawRect.height), new Color(0f, 0f, 0f, hover ? 0.44f : 0.36f));
            Fill(new Rect(drawRect.x + 4f, drawRect.y + 5f, drawRect.width, drawRect.height), new Color(accent.r * 0.2f, accent.g * 0.2f, accent.b * 0.2f, 0.9f));
            Fill(drawRect, hover ? new Color(0.08f, 0.18f, 0.31f, 0.98f) : new Color(0.045f, 0.1f, 0.2f, 0.96f));
            float barPulse = 0.7f + 0.3f * Mathf.Sin(now * 2.6f + index * 1.9f);
            Fill(new Rect(drawRect.x, drawRect.y, 5f, drawRect.height), hover ? Gold : new Color(accent.r, accent.g, accent.b, barPulse));
            Label(new Rect(drawRect.x + 26f, drawRect.y + 12f, drawRect.width - 52f, 28f), title, _labelBold, Bone);
            Label(new Rect(drawRect.x + 26f, drawRect.y + 43f, drawRect.width - 52f, 30f), hint, _small, BoneDim);
            if (hover)
            {
                Fill(new Rect(drawRect.x + 26f, drawRect.y + drawRect.height - 8f, drawRect.width - 52f, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
            }
            GUI.matrix = oldMatrix;
            return hover && Clicked();
        }

        private void DrawVictory()
        {
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.012f, 0.03f, 0.075f, 0.62f));
            Label(new Rect(0f, 44f, VirtualWidth, 26f), "最后一页  /  终局", _centerBold, Gold);
            Label(new Rect(0f, 74f, VirtualWidth, 62f), "钟楼沉默下来", _panelTitle, Bone);
            Fill(new Rect(VirtualWidth * 0.5f - 160f, 150f, 320f, 2f), new Color(Copper.r, Copper.g, Copper.b, 0.5f));
            DrawSoftStrip(176f, 56f, 1100f);
            Label(new Rect(250f, 182f, 1100f, 50f), "四枚原初牌已回到牌匣。你听见齿轮停下，也听见整座城市在等待你的最后决定。", _center, Bone);

            if (!_game.EndingChosen)
            {
                string[] labels = { "修复循环", "打破循环", "重铸钟楼" };
                string[] hints =
                {
                    "让城市继续以循环延缓消亡。安全、稳定，也意味着一切仍会重复。",
                    "让记忆失去稳定。城市可能褪色，但人终于能够走向明天。",
                    "用自己的牌匣替代旧钟。你修复了城市，也接过守响者的位置。"
                };
                Color[] accents = { Teal, Crimson, Gold };
                for (int i = 0; i < 3; i++)
                {
                    Rect choice = new Rect(450f, 280f + i * 116f, 700f, 100f);
                    if (DrawChoiceCard(choice, labels[i], hints[i], accents[i], i))
                    {
                        _game.ResolveEnding(i);
                        Event.current.Use();
                        return;
                    }
                }
                Label(new Rect(0f, 640f, VirtualWidth, 24f), "结局不会自动替你决定。", _small, BoneDim, TextAnchor.MiddleCenter);
            }
            else
            {
                Rect endingRect = new Rect(350f, 270f, 900f, 210f);
                Fill(new Rect(endingRect.x + 6f, endingRect.y + 7f, endingRect.width, endingRect.height), new Color(0f, 0f, 0f, 0.36f));
                Fill(endingRect, new Color(0.03f, 0.07f, 0.15f, 0.92f));
                Fill(new Rect(endingRect.x, endingRect.y, 5f, endingRect.height), Gold);
                Label(new Rect(endingRect.x + 40f, endingRect.y + 26f, endingRect.width - 80f, 56f), _game.EndingTitle, _panelTitle, Gold);
                Label(new Rect(endingRect.x + 60f, endingRect.y + 94f, endingRect.width - 120f, 100f), _game.EndingBody, _wrap, Bone);
                if (PixelButton(new Rect(640f, 520f, 320f, 62f), "再次拾响", Crimson, true, _buttonLarge))
                {
                    _game.RestartFromEnd();
                    Event.current.Use();
                }
                Rect ledger = new Rect(400f, 610f, 800f, 44f);
                Fill(ledger, new Color(0.02f, 0.05f, 0.11f, 0.55f));
                Outline(ledger, new Color(Copper.r, Copper.g, Copper.b, 0.35f), 1);
                Label(new Rect(ledger.x + 16f, ledger.y, ledger.width - 32f, ledger.height), "本轮统计  ·  " + BuildRunStats(_game.Run), _small, BoneDim);
            }
        }

        private void DrawSoftStrip(float y, float height, float width)
        {
            const int bands = 30;
            float x = (VirtualWidth - width) * 0.5f;
            float bandW = width / bands;
            for (int i = 0; i < bands; i++)
            {
                float t = (i + 0.5f) / bands;
                float a = 0.45f * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 1.5f);
                Fill(new Rect(x + bandW * i, y, bandW + 1f, height), new Color(0.015f, 0.035f, 0.085f, a));
            }
        }

        private void DrawDefeat()
        {
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.045f, 0.01f, 0.035f, 0.62f));
            Label(new Rect(0f, 44f, VirtualWidth, 26f), "静默潮  /  远征中断", _centerBold, Red);
            Label(new Rect(0f, 74f, VirtualWidth, 62f), "牌匣被静默潮冲散", _panelTitle, Bone);
            Fill(new Rect(VirtualWidth * 0.5f - 160f, 150f, 320f, 2f), new Color(Red.r, Red.g, Red.b, 0.5f));
            DrawSoftStrip(176f, 70f, 1100f);
            Label(
                new Rect(250f, 182f, 1100f, 70f),
                "这次远征的残响牌已经散回城市，但钟楼印记仍然记得你抵达过哪里。下一次潮汐会重新排列敌人、事件与奖励。",
                _center,
                Bone);

            Rect ledger = new Rect(400f, 300f, 800f, 44f);
            Fill(ledger, new Color(0.02f, 0.05f, 0.11f, 0.55f));
            Outline(ledger, new Color(Red.r, Red.g, Red.b, 0.35f), 1);
            Label(new Rect(ledger.x + 16f, ledger.y, ledger.width - 32f, ledger.height), BuildRunStats(_game.Run), _small, BoneDim);

            if (PixelButton(new Rect(640f, 400f, 320f, 62f), "再次拾响", Crimson, true, _buttonLarge))
            {
                _game.StartNewRun();
                Event.current.Use();
            }
            Label(new Rect(0f, 500f, VirtualWidth, 24f), "钟楼印记仍记得你抵达过哪里。", _small, BoneDim, TextAnchor.MiddleCenter);
        }

        private void DrawMenuOverlay()
        {
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.012f, 0.03f, 0.075f, 0.93f));
            Rect panel = new Rect(356f, 50f, 888f, 800f);
            DrawPanel(panel);
            Label(new Rect(panel.x, panel.y + 30f, panel.width, 24f), "RESONANCE MENU  /  钟声暂歇", _centerBold, Gold);
            switch (_game.Menu)
            {
                case MenuPage.Root:
                    DrawMenuRoot(panel);
                    break;
                case MenuPage.Settings:
                    DrawSettingsPage(panel);
                    break;
                case MenuPage.Help:
                    DrawHelpPage(panel);
                    break;
                case MenuPage.Achievements:
                    DrawAchievementsPage(panel);
                    break;
            }
            Label(new Rect(panel.x, panel.y + panel.height - 38f, panel.width, 22f), "Esc 返回 / 关闭菜单", _center, Muted);
        }

        private void DrawMenuRoot(Rect panel)
        {
            bool onTitle = _game.Screen == GameScreen.Title;
            Label(new Rect(panel.x + 50f, panel.y + 72f, panel.width - 100f, 64f), "余响牌匣", _panelTitle, Bone);
            string subtitle = onTitle
                ? "主菜单"
                : "远征暂停  ·  " + GameText.RegionName(_game.Run.Region) + "  ·  第 " + (_game.Run.Floor + 1) + "/8 页";
            Label(new Rect(panel.x + 60f, panel.y + 140f, panel.width - 120f, 28f), subtitle, _center, Teal);
            Fill(new Rect(panel.x + 150f, panel.y + 184f, panel.width - 300f, 1f), new Color(Copper.r, Copper.g, Copper.b, 0.55f));

            float x = panel.x + 214f;
            float w = panel.width - 428f;
            float y = panel.y + 208f;
            float step = 63f;
            if (MenuButton(new Rect(x, y, w, 54f), onTitle ? "关闭菜单" : "继续游戏", Crimson, true, _button))
            {
                _game.CloseMenu();
            }
            y += step;
            if (MenuButton(new Rect(x, y, w, 54f), "成就  " + AchievementDatabase.UnlockedCount(_game.Progress) + "/" + AchievementDatabase.Count, new Color(0.47f, 0.3f, 0.13f, 1f), false, _button))
            {
                _game.ShowMenuPage(MenuPage.Achievements);
            }
            y += step;
            if (MenuButton(new Rect(x, y, w, 54f), "设置", TealDim, false, _button))
            {
                _game.ShowMenuPage(MenuPage.Settings);
            }
            y += step;
            if (MenuButton(new Rect(x, y, w, 54f), "玩法说明", new Color(0.2f, 0.25f, 0.38f, 1f), false, _button))
            {
                _game.ShowMenuPage(MenuPage.Help);
            }
            if (!onTitle)
            {
                y += step;
                if (MenuButton(new Rect(x, y, w, 54f), "返回标题", new Color(0.25f, 0.28f, 0.38f, 1f), false, _button))
                {
                    _game.ReturnToTitle();
                    return;
                }
            }
            y += step;
            if (MenuButton(new Rect(x, y, w, 54f), "退出游戏", new Color(0.22f, 0.12f, 0.18f, 1f), false, _button))
            {
                _game.Audio.PlayClick();
                _game.QuitGame();
            }

            if (_game.Run != null)
            {
                Label(
                    new Rect(panel.x + 70f, panel.y + 690f, panel.width - 140f, 46f),
                    "当前牌匣 " + _game.Run.Deck.Count + " 张  ·  钟楼印记 " + _game.Progress.EchoMarks + "  ·  自动结束 " + (_game.AutoEndTurn ? "开启" : "关闭"),
                    _center,
                    BoneDim);
            }
        }

        private void DrawAchievementsPage(Rect panel)
        {
            Label(new Rect(panel.x + 50f, panel.y + 72f, panel.width - 100f, 64f), "成就", _panelTitle, Bone);
            Label(
                new Rect(panel.x + 70f, panel.y + 140f, panel.width - 140f, 28f),
                "已解锁 " + AchievementDatabase.UnlockedCount(_game.Progress) + " / " + AchievementDatabase.Count + "  ·  成就进度会永久保存",
                _center,
                BoneDim);
            if (MenuButton(new Rect(panel.x + 670f, panel.y + 78f, 148f, 42f), BackButtonLabel, Crimson, true, _button))
            {
                _game.NavigateMenuBack();
                return;
            }

            float cellW = 378f;
            float cellH = 84f;
            float gapX = 12f;
            float gapY = 9f;
            float startX = panel.x + 60f;
            float startY = panel.y + 184f;
            for (int i = 0; i < AchievementDatabase.All.Count; i++)
            {
                AchievementDef achievement = AchievementDatabase.All[i];
                bool unlocked = AchievementDatabase.IsUnlocked(_game.Progress, achievement.Id);
                int col = i % 2;
                int row = i / 2;
                Rect cell = new Rect(startX + col * (cellW + gapX), startY + row * (cellH + gapY), cellW, cellH);
                Color accent = unlocked ? Gold : new Color(0.34f, 0.42f, 0.52f, 1f);
                Fill(cell, unlocked ? new Color(0.09f, 0.13f, 0.16f, 0.96f) : new Color(0.035f, 0.075f, 0.145f, 0.94f));
                Outline(cell, new Color(accent.r, accent.g, accent.b, unlocked ? 0.72f : 0.34f), 1);
                Fill(new Rect(cell.x, cell.y, 5f, cell.height), accent);
                string title = achievement.Hidden && !unlocked ? "隐藏成就" : achievement.Name;
                string body = unlocked ? achievement.Description : achievement.Hint;
                if (achievement.Hidden && !unlocked)
                {
                    body = "继续远征以解锁这条线索。";
                }
                Label(new Rect(cell.x + 16f, cell.y + 6f, cell.width - 96f, 28f), title, _labelBold, unlocked ? Bone : BoneDim);
                Label(new Rect(cell.x + cell.width - 84f, cell.y + 8f, 68f, 24f), unlocked ? "已解锁" : "未解锁", _tinyBold, accent, TextAnchor.MiddleRight);
                Label(new Rect(cell.x + 16f, cell.y + 38f, cell.width - 32f, 38f), body, _tiny, unlocked ? Bone : Muted);
            }
        }

        private void DrawSettingsPage(Rect panel)
        {
            Label(new Rect(panel.x + 50f, panel.y + 72f, panel.width - 100f, 64f), "设置", _panelTitle, Bone);
            Label(new Rect(panel.x + 70f, panel.y + 142f, panel.width - 140f, 26f), "设置会立即保存，并在下一次启动时恢复。", _center, BoneDim);

            float x = panel.x + 74f;
            float w = panel.width - 148f;
            float y = panel.y + 194f;

            DrawSettingRow(new Rect(x, y, w, 112f), "自动结束回合", "手中没有任何可支付的牌时，自动进入敌方回合；仍可随时手动结束回合。", _game.AutoEndTurn ? "开启" : "关闭", _game.AutoEndTurn ? Teal : Muted);
            if (MenuButton(new Rect(x + w - 154f, y + 26f, 130f, 46f), _game.AutoEndTurn ? "开启" : "关闭", _game.AutoEndTurn ? TealDim : new Color(0.22f, 0.25f, 0.33f, 1f), false, _button))
            {
                _game.ToggleAutoEndTurn();
            }
            y += 128f;

            DrawSettingRow(new Rect(x, y, w, 112f), "战斗速度", "同时加快敌人动作、回合协程与角色动画；不影响菜单操作。", BattleSpeedText(_game.BattleSpeed), _game.BattleSpeed > 1.01f ? Gold : BoneDim);
            if (MenuButton(new Rect(x + w - 154f, y + 26f, 130f, 46f), BattleSpeedText(_game.BattleSpeed), new Color(0.47f, 0.3f, 0.13f, 1f), false, _button))
            {
                _game.CycleBattleSpeed();
            }
            y += 128f;

            DrawSettingRow(new Rect(x, y, w, 112f), "主音量", "控制出牌、受击、钟声与奖励音效。", Mathf.RoundToInt(_game.MasterVolume * 100f) + "%", _game.MasterVolume > 0.01f ? Teal : Muted);
            if (MenuButton(new Rect(x + w - 212f, y + 26f, 86f, 46f), "降低", InkSoft, false, _button))
            {
                _game.AdjustVolume(-1);
            }
            if (MenuButton(new Rect(x + w - 114f, y + 26f, 90f, 46f), "提高", InkSoft, false, _button))
            {
                _game.AdjustVolume(1);
            }
            y += 144f;

            if (MenuButton(new Rect(panel.x + 282f, y, 324f, 58f), BackButtonLabel, Crimson, true, _buttonLarge))
            {
                _game.NavigateMenuBack();
            }
        }

        private void DrawSettingRow(Rect rect, string title, string description, string value, Color valueColor)
        {
            Fill(rect, new Color(0.025f, 0.065f, 0.14f, 0.92f));
            Outline(rect, new Color(Copper.r, Copper.g, Copper.b, 0.34f), 1);
            Fill(new Rect(rect.x, rect.y, 5f, rect.height), valueColor);
            Label(new Rect(rect.x + 22f, rect.y + 14f, rect.width - 210f, 28f), title, _labelBold, Bone);
            Label(new Rect(rect.x + 22f, rect.y + 48f, rect.width - 210f, 48f), description, _wrapSmall, BoneDim);
            Label(new Rect(rect.x + rect.width - 166f, rect.y + 72f, 142f, 22f), value, _tinyBold, valueColor, TextAnchor.MiddleRight);
        }

        private void DrawHelpPage(Rect panel)
        {
            Label(new Rect(panel.x + 50f, panel.y + 72f, panel.width - 100f, 64f), "玩法说明", _panelTitle, Bone);
            Label(new Rect(panel.x + 70f, panel.y + 140f, panel.width - 140f, 26f), "卡牌 Roguelike · 8 页节点远征 · 无探索地图", _center, Gold);

            float x = panel.x + 76f;
            float y = panel.y + 194f;
            DrawHelpRow(new Rect(x, y, 736f, 96f), "路线", Crimson, "每页选择一段余响：普通战斗、事件或共鸣锚点。奇数页进入守响者牌局，最终抵达钟楼核心。");
            y += 108f;
            DrawHelpRow(new Rect(x, y, 736f, 96f), "战斗", TealDim, "每回合抽 5 张牌并获得 3 点共鸣。点击手牌或按 1–9 出牌；点击敌人铭牌切换目标，Enter/Space 可手动结束回合。");
            y += 108f;
            DrawHelpRow(new Rect(x, y, 736f, 96f), "自动结束", new Color(0.47f, 0.3f, 0.13f, 1f), "开启后，当手中剩余牌都无法支付时，会在短暂停顿后自动结束回合。可在“设置”中关闭。");
            y += 108f;
            DrawHelpRow(new Rect(x, y, 736f, 96f), "菜单", new Color(0.25f, 0.28f, 0.38f, 1f), "Esc 打开或关闭菜单，D 查看牌匣。菜单会暂停战斗，可调整自动结束、战斗速度、音量，或返回标题。");

            if (MenuButton(new Rect(panel.x + 282f, panel.y + 682f, 324f, 58f), BackButtonLabel, Crimson, true, _buttonLarge))
            {
                _game.NavigateMenuBack();
            }
        }

        private void DrawHelpRow(Rect rect, string tag, Color accent, string body)
        {
            Fill(rect, new Color(0.025f, 0.065f, 0.14f, 0.9f));
            Outline(rect, new Color(accent.r, accent.g, accent.b, 0.42f), 1);
            Fill(new Rect(rect.x, rect.y, 78f, rect.height), new Color(accent.r, accent.g, accent.b, 0.22f));
            Label(new Rect(rect.x, rect.y, 78f, rect.height), tag, _centerBold, accent == Crimson || accent == TealDim ? Bone : Gold);
            Label(new Rect(rect.x + 96f, rect.y + 10f, rect.width - 116f, rect.height - 20f), body, _wrapSmall, Bone);
        }

        private bool MenuButton(Rect rect, string label, Color accent, bool primary, GUIStyle style)
        {
            if (!PixelButton(rect, label, accent, primary, style))
            {
                return false;
            }
            Event.current.Use();
            return true;
        }

        private string BackButtonLabel
        {
            get { return _game.MenuBackTarget == MenuPage.Closed ? "返回标题" : "返回"; }
        }

        private static string BattleSpeedText(float speed)
        {
            if (speed <= 1.01f)
            {
                return "1.0×";
            }
            return speed <= 1.51f ? "1.5×" : "2.0×";
        }

        private static string BuildRunStats(RunState run)
        {
            if (run == null)
            {
                return "";
            }
            return "抵达 " + (run.Floor + 1) + "/8 页  ·  击败 " + run.BattlesWon + " 场  ·  出牌 " + run.CardsPlayed + "  ·  造成伤害 " + run.DamageDealt;
        }

        private void DrawDeckOverlay()
        {
            Fill(new Rect(0f, 0f, VirtualWidth, VirtualHeight), new Color(0.012f, 0.03f, 0.075f, 0.93f));
            List<CardInstance> deck = _game.Run != null ? _game.Run.Deck : null;
            int count = deck != null ? deck.Count : 0;
            Label(new Rect(0f, 28f, VirtualWidth, 24f), "MEMORY BOX  /  CURRENT DECK", _centerBold, Gold);
            Label(new Rect(0f, 58f, VirtualWidth, 54f), "牌匣 · " + count + " 张", _panelTitle, Bone);
            string closeHint = "点击右上角按钮关闭";
            if (count > 20)
            {
                closeHint += "  ·  仅显示前 20 张";
            }
            Label(new Rect(0f, 110f, VirtualWidth, 24f), closeHint, _center, BoneDim);

            if (deck != null)
            {
                int columns = 5;
                float cardW = 180f;
                float cardH = 182f;
                float gapX = 14f;
                float gapY = 9f;
                int maxVisible = 20;
                int visible = Mathf.Min(count, maxVisible);
                int rows = Mathf.CeilToInt(visible / (float)columns);
                float totalW = columns * cardW + (columns - 1) * gapX;
                float startX = (VirtualWidth - totalW) * 0.5f;
                float startY = 132f;
                for (int i = 0; i < visible; i++)
                {
                    int col = i % columns;
                    int row = i / columns;
                    Rect rect = new Rect(startX + col * (cardW + gapX), startY + row * (cardH + gapY), cardW, cardH);
                    DrawCard(rect, deck[i], true, true);
                }
            }

            if (PixelButton(new Rect(1434f, 30f, 112f, 42f), "关闭", InkSoft, false, _small))
            {
                _game.ShowDeck = false;
                Event.current.Use();
            }
        }

        private void DrawRunSummary()
        {
            if (_game.Run == null)
            {
                return;
            }
            Rect rect = new Rect(24f, 20f, 372f, 92f);
            Fill(rect, new Color(0.03f, 0.07f, 0.155f, 0.94f));
            Outline(rect, new Color(Copper.r, Copper.g, Copper.b, 0.55f), 1);
            Fill(new Rect(rect.x, rect.y, 5f, rect.height), Crimson);
            Label(new Rect(rect.x + 18f, rect.y + 8f, 174f, 24f), "拾响人", _labelBold, Bone);
            Label(new Rect(rect.x + 184f, rect.y + 9f, 166f, 22f), "钟楼印记 " + _game.Progress.EchoMarks, _small, Gold, TextAnchor.MiddleRight);
            DrawBar(new Rect(rect.x + 18f, rect.y + 40f, 326f, 16f), _game.Run.Hp, _game.Run.MaxHp, Red, Ink, "生命 " + _game.Run.Hp + " / " + _game.Run.MaxHp);
            Label(new Rect(rect.x + 18f, rect.y + 63f, 326f, 22f), "牌匣 " + _game.Run.Deck.Count + " 张  ·  当前第 " + (_game.Run.Floor + 1) + " 页", _tiny, BoneDim);
        }

        private void DrawDeckToolbar()
        {
            if (_game.Run == null)
            {
                return;
            }
            if (IconButton(new Rect(1408f, 22f, 52f, 40f), "ui_menu", "菜单", -1))
            {
                _game.OpenMenu();
                Event.current.Use();
                return;
            }
            if (IconButton(new Rect(1468f, 22f, 108f, 40f), "ui_deck", "牌匣", _game.Run.Deck.Count))
            {
                _game.ToggleDeck();
                Event.current.Use();
            }
        }

        private void DrawFloorPips(Rect rect, int currentFloor)
        {
            float gap = 8f;
            float w = (rect.width - gap * 7f) / 8f;
            for (int i = 0; i < 8; i++)
            {
                Rect pip = new Rect(rect.x + i * (w + gap), rect.y, w, 10f);
                Color color = i < currentFloor ? Copper : i == currentFloor ? Gold : new Color(0.2f, 0.28f, 0.37f, 0.85f);
                Fill(pip, color);
                if (i == currentFloor)
                {
                    Fill(new Rect(pip.x, pip.y - 4f, pip.width, 2f), Bone);
                }
            }
        }

        private void DrawAchievementToast()
        {
            if (_game.MenuOpen || _game.AchievementToastRemaining <= 0f || string.IsNullOrEmpty(_game.AchievementToastName))
            {
                return;
            }
            float remaining = _game.AchievementToastRemaining;
            float alpha = Mathf.Clamp01(remaining / 0.35f);
            bool topRight = _game.Screen == GameScreen.Battle
                || _game.Screen == GameScreen.Victory
                || _game.Screen == GameScreen.Defeat;
            Rect rect = topRight
                ? new Rect(1115f, 112f, 430f, 86f)
                : new Rect(1138f, 784f, 430f, 86f);
            Fill(new Rect(rect.x + 5f, rect.y + 6f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.42f * alpha));
            Fill(rect, new Color(0.055f, 0.095f, 0.15f, 0.97f * alpha));
            Outline(rect, new Color(Gold.r, Gold.g, Gold.b, 0.72f * alpha), 2);
            Fill(new Rect(rect.x, rect.y, 6f, rect.height), new Color(Gold.r, Gold.g, Gold.b, alpha));
            Label(new Rect(rect.x + 20f, rect.y + 8f, rect.width - 40f, 22f), "成就解锁", _tinyBold, new Color(Gold.r, Gold.g, Gold.b, alpha));
            Label(new Rect(rect.x + 20f, rect.y + 30f, rect.width - 40f, 26f), _game.AchievementToastName, _labelBold, new Color(Bone.r, Bone.g, Bone.b, alpha));
            Label(new Rect(rect.x + 20f, rect.y + 56f, rect.width - 40f, 24f), _game.AchievementToastDescription, _small, new Color(BoneDim.r, BoneDim.g, BoneDim.b, alpha));
        }

        private void DrawBanner()
        {
            if (Time.unscaledTime >= _game.BannerUntil || string.IsNullOrEmpty(_game.BannerTitle))
            {
                return;
            }
            float remaining = _game.BannerUntil - Time.unscaledTime;
            float alpha = Mathf.Clamp01(remaining / 0.35f);
            bool battle = _game.Screen == GameScreen.Battle;
            float width = battle ? 660f : 600f;
            float y = battle ? 126f : 190f;
            Rect rect = new Rect((VirtualWidth - width) * 0.5f, y, width, 112f);
            Fill(rect, new Color(0.018f, 0.045f, 0.105f, 0.94f * alpha));
            Fill(new Rect(rect.x, rect.y, 5f, rect.height), new Color(Gold.r, Gold.g, Gold.b, alpha));
            Outline(rect, new Color(Copper.r, Copper.g, Copper.b, 0.56f * alpha), 1);
            Label(new Rect(rect.x + 22f, rect.y + 7f, rect.width - 44f, 56f), _game.BannerTitle, _panelTitle, new Color(Bone.r, Bone.g, Bone.b, alpha));
            Label(new Rect(rect.x + 22f, rect.y + 67f, rect.width - 44f, 32f), _game.BannerSubtitle, _center, new Color(Teal.r, Teal.g, Teal.b, alpha));
        }

        private void DrawCard(Rect rect, CardInstance card, bool affordable, bool compact)
        {
            CardDef def = card.Definition;
            string artKey = _art.HasTexture("cardart_" + def.Id) ? "cardart_" + def.Id : def.IconKey;
            Color accent = CardAccent(def.Type);
            Color dark = CardBackground(def.Type);
            float shadow = compact ? 4f : 6f;
            Fill(new Rect(rect.x + shadow, rect.y + shadow, rect.width, rect.height), new Color(0f, 0f, 0f, 0.42f));
            Fill(rect, dark);
            Outline(rect, affordable ? accent : new Color(0.3f, 0.33f, 0.4f, 0.8f), compact ? 1 : 2);
            Fill(new Rect(rect.x, rect.y, rect.width, compact ? 4f : 5f), accent);
            Fill(new Rect(rect.x, rect.y + rect.height - 3f, rect.width, 3f), new Color(accent.r, accent.g, accent.b, compact ? 0.35f : 0.55f));

            int cost = def.GetCost(card.Upgraded);
            float badgeSize = compact ? 28f : 38f;
            Rect costRect = new Rect(rect.x + 8f, rect.y + 10f, badgeSize, badgeSize);
            Fill(costRect, new Color(0.025f, 0.055f, 0.12f, 1f));
            Outline(costRect, accent, 2);
            Label(costRect, cost.ToString(), _centerBold, affordable ? Bone : Red);

            float nameX = rect.x + (compact ? 42f : 52f);
            float nameY = rect.y + (compact ? 6f : 9f);
            GUIStyle titleStyle = compact
                ? (def.Name.Length >= 5 ? _cardTitleCompactLong : _cardTitleCompact)
                : (def.Name.Length >= 5 ? _cardTitleLong : _cardTitle);
            Label(
                new Rect(nameX, nameY, rect.width - (compact ? 92f : 64f), compact ? 24f : 30f),
                def.Name,
                titleStyle,
                Bone);

            if (compact)
            {
                float iconSize = 38f;
                Rect iconRect = new Rect(rect.x + rect.width - iconSize - 10f, rect.y + 9f, iconSize, iconSize);
                Fill(iconRect, Ink);
                Outline(iconRect, new Color(accent.r, accent.g, accent.b, 0.65f), 1);
                DrawTextureCentered(iconRect, artKey);
                Label(new Rect(rect.x + 10f, rect.y + 46f, rect.width - 20f, 88f), def.GetDescription(card.Upgraded), _cardBody, affordable ? Bone : new Color(0.55f, 0.58f, 0.63f, 1f));
                Label(new Rect(rect.x + 10f, rect.y + rect.height - 25f, rect.width - 20f, 18f), GameText.CardTypeName(def.Type) + " · " + GameText.RarityName(def.Rarity), _tiny, accent);
                if (!affordable)
                {
                    Fill(new Rect(rect.x, rect.y, rect.width, rect.height), new Color(0.01f, 0.02f, 0.05f, 0.42f));
                }
                return;
            }

            Rect artRect = new Rect(rect.x + 14f, rect.y + 51f, rect.width - 28f, 84f);
            Fill(artRect, new Color(0.018f, 0.04f, 0.095f, 1f));
            Outline(artRect, new Color(accent.r, accent.g, accent.b, 0.45f), 1);
            DrawTextureCentered(new Rect(artRect.x + artRect.width * 0.5f - 35f, artRect.y + 5f, 70f, 70f), artKey);
            if (card.Upgraded)
            {
                Rect upgradedRect = new Rect(artRect.x + artRect.width - 28f, artRect.y + 6f, 22f, 22f);
                Fill(upgradedRect, new Color(0.47f, 0.3f, 0.13f, 1f));
                Outline(upgradedRect, Gold, 1);
                Label(upgradedRect, "铭", _center, Gold);
            }

            Label(new Rect(rect.x + 16f, rect.y + 142f, rect.width - 32f, 90f), def.GetDescription(card.Upgraded), _cardBody, affordable ? Bone : BoneDim);
            string footer = GameText.CardTypeName(def.Type) + "  ·  " + GameText.RarityName(def.Rarity);
            if (def.GetsExhaust(card.Upgraded))
            {
                footer += "  ·  消耗";
            }
            Label(new Rect(rect.x + 16f, rect.y + rect.height - 32f, rect.width - 32f, 22f), footer, _tinyBold, accent);
            if (!affordable)
            {
                Fill(new Rect(rect.x, rect.y, rect.width, rect.height), new Color(0.01f, 0.02f, 0.05f, 0.48f));
            }
        }

        private static Color CardAccent(CardType type)
        {
            switch (type)
            {
                case CardType.Attack:
                    return new Color(0.94f, 0.43f, 0.39f, 1f);
                case CardType.Skill:
                    return Teal;
                default:
                    return Gold;
            }
        }

        private static Color CardBackground(CardType type)
        {
            switch (type)
            {
                case CardType.Attack:
                    return new Color(0.16f, 0.08f, 0.16f, 1f);
                case CardType.Skill:
                    return new Color(0.055f, 0.13f, 0.21f, 1f);
                default:
                    return new Color(0.17f, 0.115f, 0.07f, 1f);
            }
        }

        private static string CardFooter(CardType type)
        {
            switch (type)
            {
                case CardType.Attack:
                    return "攻击残响";
                case CardType.Skill:
                    return "技艺残响";
                default:
                    return "旧日刻痕";
            }
        }

        private static Color NodeAccent(NodeType type, bool hardMode, bool elite)
        {
            if (elite)
            {
                return Ember;
            }
            if (hardMode)
            {
                return Red;
            }
            switch (type)
            {
                case NodeType.Battle:
                    return new Color(0.85f, 0.38f, 0.34f, 1f);
                case NodeType.Event:
                    return Teal;
                case NodeType.Rest:
                    return Gold;
                default:
                    return Crimson;
            }
        }

        private static string NodeTypeName(NodeType type)
        {
            switch (type)
            {
                case NodeType.Battle:
                    return "战斗残页";
                case NodeType.Event:
                    return "记忆事件";
                case NodeType.Rest:
                    return "共鸣锚点";
                default:
                    return "守响者牌局";
            }
        }

        private void DrawPanel(Rect rect)
        {
            Fill(new Rect(rect.x + 10f, rect.y + 12f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.46f));
            Fill(rect, new Color(0.035f, 0.082f, 0.17f, 0.985f));
            Outline(rect, new Color(Copper.r, Copper.g, Copper.b, 0.7f), 2);
            Fill(new Rect(rect.x + 10f, rect.y + 10f, 28f, 3f), Gold);
            Fill(new Rect(rect.x + 10f, rect.y + 10f, 3f, 28f), Gold);
            Fill(new Rect(rect.x + rect.width - 38f, rect.y + rect.height - 13f, 28f, 3f), Teal);
            Fill(new Rect(rect.x + rect.width - 13f, rect.y + rect.height - 38f, 3f, 28f), Teal);
        }

        private void DrawBar(Rect rect, int value, int max, Color fillColor, Color backgroundColor, string text)
        {
            float ratio = max > 0 ? Mathf.Clamp01(value / (float)max) : 0f;
            Fill(rect, backgroundColor);
            if (ratio > 0f)
            {
                Fill(new Rect(rect.x, rect.y, rect.width * ratio, rect.height), fillColor);
                Fill(new Rect(rect.x, rect.y, rect.width * ratio, Mathf.Min(3f, rect.height * 0.3f)), new Color(1f, 1f, 1f, 0.18f));
            }
            Outline(rect, new Color(0.85f, 0.75f, 0.58f, 0.4f), 1);
            Label(rect, text, _barText, Bone, TextAnchor.MiddleCenter);
        }

        private void DrawTextureCentered(Rect rect, string key)
        {
            Texture2D texture = _art.Texture(key);
            float aspect = texture.width / (float)Mathf.Max(1, texture.height);
            float width = rect.width;
            float height = width / aspect;
            if (height > rect.height)
            {
                height = rect.height;
                width = height * aspect;
            }
            Rect drawRect = new Rect(rect.x + (rect.width - width) * 0.5f, rect.y + (rect.height - height) * 0.5f, width, height);
            GUI.DrawTexture(drawRect, texture, ScaleMode.StretchToFill, true);
        }

        private bool PixelButton(Rect rect, string text, Color accent, bool primary, GUIStyle style)
        {
            bool hover = rect.Contains(Mouse);
            Fill(new Rect(rect.x + 4f, rect.y + 5f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.42f));
            Color background = primary
                ? (hover ? Color.Lerp(accent, Bone, 0.12f) : accent)
                : (hover ? Color.Lerp(InkSoft, accent, 0.24f) : InkSoft);
            Fill(rect, background);
            Outline(rect, hover ? Gold : new Color(accent.r, accent.g, accent.b, 0.72f), hover ? 2 : 1);
            if (primary)
            {
                Fill(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, 2f), new Color(1f, 1f, 1f, 0.2f));
            }
            Label(rect, text, style, Bone);
            return hover && Clicked();
        }

        private bool Clicked()
        {
            if (_inputBlocked)
            {
                return false;
            }
            Event current = Event.current;
            return current != null && current.type == EventType.MouseUp && current.button == 0;
        }

        private void Fill(Rect rect, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void Outline(Rect rect, Color color, float thickness)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y + rect.height - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.x + rect.width - thickness, rect.y, thickness, rect.height), color);
        }

        private void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        private void Label(Rect rect, string text, GUIStyle style, Color color, TextAnchor anchor)
        {
            TextAnchor old = style.alignment;
            style.alignment = anchor;
            Label(rect, text, style, color);
            style.alignment = old;
        }
    }
}
