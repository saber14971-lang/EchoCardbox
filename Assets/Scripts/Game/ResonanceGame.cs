using System;
using System.Collections;
using System.Collections.Generic;
using EchoCardbox.Core;
using EchoCardbox.Presentation;
using EchoCardbox.UI;
using UnityEngine;

namespace EchoCardbox.Game
{
    public sealed class ResonanceGame : MonoBehaviour
    {
        public static ResonanceGame Instance { get; private set; }

        public PixelArtLibrary Art { get; private set; }
        public Camera WorldCamera { get; private set; }
        public RenderTexture LowResFrame { get; private set; }
        public GameScreen Screen { get; private set; }
        public RunState Run { get; private set; }
        public BattleState Battle { get; private set; }
        public ProgressData Progress { get; private set; }
        public EchoAudio Audio { get; private set; }
        public CharacterActor HeroActor { get; private set; }
        public List<CharacterActor> EnemyActors { get { return _enemyActors; } }
        public bool Busy { get; private set; }
        public bool ShowDeck { get; set; }
        public MenuPage Menu { get; private set; }
        public bool MenuOpen { get { return Menu != MenuPage.Closed; } }
        public bool AutoEndTurn { get; private set; }
        public float BattleSpeed { get; private set; }
        public float MasterVolume { get; private set; }
        public int SelectedEnemy { get; set; }
        public string LastMessage { get; private set; }
        public float TurnToastAt { get; private set; }
        public float MapEnteredAt { get; private set; }
        public float SafeEnteredAt { get; private set; }
        public bool UpgradePickerOpen { get; private set; }
        public bool UpgradeAttackOnly { get; private set; }
        public int UpgradePage { get; set; }
        public int UpgradeSelected { get; set; }
        private string _upgradePrefix = "";

        public List<CardInstance> UpgradeCandidates
        {
            get
            {
                List<CardInstance> list = new List<CardInstance>();
                if (Run == null)
                {
                    return list;
                }
                for (int i = 0; i < Run.Deck.Count; i++)
                {
                    CardInstance card = Run.Deck[i];
                    if (card.Upgraded)
                    {
                        continue;
                    }
                    if (UpgradeAttackOnly && card.Definition.Type != CardType.Attack)
                    {
                        continue;
                    }
                    list.Add(card);
                }
                return list;
            }
        }
        public string EndingTitle { get; private set; }
        public string EndingBody { get; private set; }
        public bool EndingChosen { get; private set; }
        public float ShakeUntil { get; private set; }
        public float ShakeMagnitude { get; private set; }
        public float DamageFlashUntil { get; private set; }
        public float HealFlashUntil { get; private set; }
        public float BannerUntil { get; private set; }
        public string BannerTitle { get; private set; }
        public string BannerSubtitle { get; private set; }
        public float AchievementToastRemaining { get; private set; }
        public string AchievementToastName { get; private set; }
        public string AchievementToastDescription { get; private set; }
        public MenuPage MenuBackTarget { get; private set; }

        private readonly List<CharacterActor> _enemyActors = new List<CharacterActor>();
        private readonly Queue<AchievementDef> _achievementQueue = new Queue<AchievementDef>();
        private DioramaBuilder _diorama;
        private ResonanceHud _hud;
        private Camera _backdropCamera;
        private Transform _worldRoot;
        private Transform _actorRoot;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = 60;
            if (!Application.isEditor)
            {
                Resolution native = UnityEngine.Screen.currentResolution;
                int width = Mathf.Min(1920, native.width);
                int height = Mathf.Min(1080, native.height);
                UnityEngine.Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            }
            LastMessage = "";
            EndingTitle = "";
            EndingBody = "";

            RemoveSceneCamerasAndLights();
            CreateRenderTextureAndCamera();

            _worldRoot = new GameObject("Pixel3D_World").transform;
            _actorRoot = new GameObject("Actors").transform;
            Art = new PixelArtLibrary();
            _diorama = new DioramaBuilder();
            Audio = gameObject.AddComponent<EchoAudio>();
            Audio.Initialize();
            _hud = new ResonanceHud(this);
            LoadProgress();
            LoadSettings();
            ApplyRuntimeSettings();

            string selfTest = CoreSelfTest.Run();
            Debug.Log("[余响牌匣] " + selfTest);

            EnterTitle();
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }
            Instance = null;
            Time.timeScale = 1f;
            if (_diorama != null)
            {
                _diorama.Dispose();
            }
            if (WorldCamera != null)
            {
                WorldCamera.targetTexture = null;
                Destroy(WorldCamera.gameObject);
            }
            if (_backdropCamera != null)
            {
                Destroy(_backdropCamera.gameObject);
            }
            if (LowResFrame != null)
            {
                LowResFrame.Release();
                Destroy(LowResFrame);
            }
        }

        private void OnGUI()
        {
            if (_hud != null)
            {
                _hud.Draw();
            }
        }

        private void Update()
        {
            if (UpgradePickerOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    CancelUpgrade();
                    return;
                }
                for (int i = 0; i < 8; i++)
                {
                    if (GetNumberKeyDown(i + 1))
                    {
                        int idx = UpgradePage * 8 + i;
                        if (idx < UpgradeCandidates.Count)
                        {
                            UpgradeSelected = idx;
                            Audio.PlayClick();
                        }
                        return;
                    }
                }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    ConfirmUpgrade();
                }
                return;
            }
            if (!MenuOpen)
            {
                if (AchievementToastRemaining > 0f)
                {
                    AchievementToastRemaining -= Time.unscaledDeltaTime;
                    if (AchievementToastRemaining <= 0f)
                    {
                        AchievementToastRemaining = 0f;
                        AchievementToastName = "";
                        AchievementToastDescription = "";
                        ShowNextAchievementToast();
                    }
                }
                else if (_achievementQueue.Count > 0)
                {
                    ShowNextAchievementToast();
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (MenuOpen)
                {
                    NavigateMenuBack();
                }
                else if (ShowDeck)
                {
                    ShowDeck = false;
                    Audio.PlayClick();
                }
                else
                {
                    OpenMenu();
                }
                return;
            }

            if (MenuOpen)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.D) && Screen != GameScreen.Title && Screen != GameScreen.Victory && Screen != GameScreen.Defeat && Run != null)
            {
                ToggleDeck();
                return;
            }

            if (ShowDeck || Busy)
            {
                return;
            }

            if (Screen == GameScreen.Title)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    StartNewRun();
                }
                return;
            }

            if (Screen == GameScreen.Map)
            {
                TryNumberChoice(4, ChooseNode);
                return;
            }

            if (Screen == GameScreen.Battle && Battle != null && Battle.Phase == BattlePhase.PlayerTurn)
            {
                for (int i = 0; i < Battle.Hand.Count && i < BattleState.HandLimit; i++)
                {
                    if (GetNumberKeyDown(i + 1))
                    {
                        ClickCard(i);
                        return;
                    }
                }
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    EndTurn();
                }
                return;
            }

            if (Screen == GameScreen.Reward)
            {
                if (TryNumberChoice(3, ChooseReward))
                {
                    return;
                }
                if (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Space))
                {
                    SkipReward();
                }
                return;
            }

            if (Screen == GameScreen.SafeNode)
            {
                if (Run != null && Run.SafeResolved)
                {
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                    {
                        ContinueAfterSafe();
                    }
                }
                else
                {
                    TryNumberChoice(2, ChooseSafe);
                }
                return;
            }

            if (Screen == GameScreen.Victory)
            {
                if (!EndingChosen)
                {
                    TryNumberChoice(3, ResolveEnding);
                }
                else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    RestartFromEnd();
                }
                return;
            }

            if (Screen == GameScreen.Defeat)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
                {
                    StartNewRun();
                }
            }
        }

        public void StartNewRun()
        {
            if (Busy)
            {
                return;
            }
            Audio.PlayClick();
            int seed = unchecked(Environment.TickCount * 397 ^ DateTime.Now.Millisecond * 7919 ^ (Progress.EchoMarks + 1) * 104729);
            Run = RunGenerator.CreateNewRun(seed, Progress.EchoMarks);
            Battle = null;
            EndingChosen = false;
            EndingTitle = "";
            EndingBody = "";
            LastMessage = "静默潮正在重组城市";
            EnterMap();
        }

        public void ChooseNode(int index)
        {
            if (Screen != GameScreen.Map || Run == null || index < 0 || index >= Run.Options.Count)
            {
                return;
            }
            Audio.PlayClick();
            Run.ActiveNode = Run.Options[index];
            if (Run.ActiveNode.Type == NodeType.Battle || Run.ActiveNode.Type == NodeType.Boss)
            {
                EnterBattle(Run.ActiveNode);
            }
            else
            {
                EnterSafeNode(Run.ActiveNode);
            }
        }

        public void ClickCard(int handIndex)
        {
            if (Screen != GameScreen.Battle || Busy || ShowDeck || Battle == null || Battle.Phase != BattlePhase.PlayerTurn)
            {
                return;
            }

            int target = SelectedEnemy;
            if (target < 0 || target >= Battle.Enemies.Count || !Battle.Enemies[target].Alive)
            {
                target = Battle.FirstAliveEnemyIndex();
            }
            if (target < 0)
            {
                target = 0;
            }

            List<BattleEvent> events = new List<BattleEvent>();
            if (!Battle.PlayCard(handIndex, target, events))
            {
                Audio.PlayFail();
                LastMessage = "共鸣不足，无法打出这张牌";
                return;
            }

            Run.CardsPlayed++;
            if (Battle.MaxCardsPlayedInTurn >= 4)
            {
                UnlockAchievement("combo_architect");
            }
            if (Battle.ExhaustCardsPlayed >= 3)
            {
                UnlockAchievement("exhaust_echo");
            }
            Busy = true;
            StartCoroutine(PlayerActionRoutine(events));
        }

        public void SelectEnemy(int enemyIndex)
        {
            if (Screen != GameScreen.Battle || Busy || Battle == null)
            {
                return;
            }
            if (enemyIndex >= 0 && enemyIndex < Battle.Enemies.Count && Battle.Enemies[enemyIndex].Alive)
            {
                SelectedEnemy = enemyIndex;
                Audio.PlayClick();
            }
        }

        public void EndTurn()
        {
            if (Screen != GameScreen.Battle || Busy || ShowDeck || Battle == null || Battle.Phase != BattlePhase.PlayerTurn)
            {
                return;
            }
            Audio.PlayClick();
            BeginEnemyTurn();
        }

        private void BeginEnemyTurn()
        {
            List<BattleEvent> events = new List<BattleEvent>();
            Battle.EndPlayerTurn(events);
            Run.TurnsTaken++;
            Busy = true;
            LastMessage = "敌方回合";
            StartCoroutine(EnemyTurnRoutine(events));
        }

        public void ChooseReward(int index)
        {
            if (Screen != GameScreen.Reward || Run == null || index < 0 || index >= Run.RewardChoices.Count)
            {
                return;
            }
            CardInstance chosen = Run.RewardChoices[index];
            Run.Deck.Add(chosen);
            if (Run.Deck.Count >= 16)
            {
                UnlockAchievement("collector");
            }
            Run.RewardChoices.Clear();
            Audio.PlayReward();
            LastMessage = "「" + chosen.Definition.Name + "」已收入牌匣";
            AdvanceAfterNode();
        }

        public void SkipReward()
        {
            if (Screen != GameScreen.Reward || Run == null)
            {
                return;
            }
            Run.RewardChoices.Clear();
            Audio.PlayClick();
            AdvanceAfterNode();
        }

        public void ChooseSafe(int index)
        {
            if (Screen != GameScreen.SafeNode || Busy || Run == null || Run.SafeResolved)
            {
                return;
            }
            SafeResolution result = RunGenerator.ApplySafeChoice(Run, index);
            LastMessage = result.Outcome;
            if (!result.Success || Run.Hp <= 0)
            {
                HandleDefeat();
                return;
            }
            if (result.PendingUpgrade)
            {
                OpenUpgradePicker(result.AttackOnly, result.Outcome);
                return;
            }
            if (Run.Deck.Count >= 16)
            {
                UnlockAchievement("collector");
            }
            Audio.PlayReward();
        }

        public void OpenUpgradePicker(bool attackOnly, string prefix)
        {
            UpgradeAttackOnly = attackOnly;
            _upgradePrefix = prefix;
            UpgradePage = 0;
            UpgradeSelected = -1;
            if (UpgradeCandidates.Count == 0)
            {
                Run.Hp = Math.Min(Run.MaxHp, Run.Hp + 8);
                Run.SafeOutcome = prefix + "已经没有可铭刻的牌，改为回复 8 点生命。";
                UpgradePickerOpen = false;
                return;
            }
            UpgradePickerOpen = true;
            Audio.PlayClick();
        }

        public void ConfirmUpgrade()
        {
            List<CardInstance> list = UpgradeCandidates;
            if (!UpgradePickerOpen || UpgradeSelected < 0 || UpgradeSelected >= list.Count)
            {
                return;
            }
            CardInstance card = list[UpgradeSelected];
            card.Upgraded = true;
            Run.CardsUpgraded++;
            Run.SafeOutcome = _upgradePrefix + "「" + card.Definition.Name + "」已铭刻为升级版本。";
            UpgradePickerOpen = false;
            Audio.PlayUpgrade();
        }

        public void CancelUpgrade()
        {
            if (!UpgradePickerOpen)
            {
                return;
            }
            Run.SafeOutcome = _upgradePrefix + "你放下刻刀，没有铭刻任何牌。";
            UpgradePickerOpen = false;
            Audio.PlayClick();
        }

        public void ContinueAfterSafe()
        {
            if (Screen != GameScreen.SafeNode || Run == null || !Run.SafeResolved)
            {
                return;
            }
            Audio.PlayClick();
            AdvanceAfterNode();
        }

        public void ResolveEnding(int endingIndex)
        {
            if (Screen != GameScreen.Victory || EndingChosen || endingIndex < 0 || endingIndex > 2)
            {
                return;
            }
            EndingChosen = true;
            if (endingIndex == 0)
            {
                EndingTitle = "你让钟楼重新报时";
                EndingBody = "城市继续以循环延缓消亡。明天，白页的书里仍会少一页，铜舌仍会记得你死过几次。安全，但每一轮都完全相同。";
            }
            else if (endingIndex == 1)
            {
                EndingTitle = "你敲碎了最后一声钟";
                EndingBody = "记忆不再稳定，街道开始褪色，但人们第一次能够真正告别昨天。静默潮退去时，没有新的循环升起。";
            }
            else
            {
                EndingTitle = "你把自己的牌匣嵌进钟芯";
                EndingBody = "新的钟声以你的名字为频率，余响城重新稳定。旧日牌手的身影散去，而你留在钟楼里，成为下一任守响者。";
            }
            Progress.CompletedRuns++;
            SaveProgress();
            UnlockAchievement("loop_breaker");
            Audio.PlayBell();
        }

        public void RestartFromEnd()
        {
            if (!EndingChosen)
            {
                return;
            }
            Audio.PlayClick();
            EndingChosen = false;
            EndingTitle = "";
            EndingBody = "";
            StartNewRun();
        }

        public void ToggleDeck()
        {
            if (Busy && !ShowDeck)
            {
                return;
            }
            ShowDeck = !ShowDeck;
            Audio.PlayClick();
        }

        public void OpenMenu()
        {
            if (MenuOpen)
            {
                return;
            }
            ShowDeck = false;
            Menu = MenuPage.Root;
            MenuBackTarget = MenuPage.Closed;
            Time.timeScale = 0f;
            Audio.PlayClick();
        }

        public void CloseMenu()
        {
            if (!MenuOpen)
            {
                return;
            }
            Menu = MenuPage.Closed;
            MenuBackTarget = MenuPage.Closed;
            Time.timeScale = BattleSpeed;
            Audio.PlayClick();
        }

        public void ShowMenuPage(MenuPage page)
        {
            if (page == MenuPage.Closed)
            {
                CloseMenu();
                return;
            }
            if (Menu == MenuPage.Closed)
            {
                MenuBackTarget = MenuPage.Closed;
            }
            else if (Menu == MenuPage.Root)
            {
                MenuBackTarget = MenuPage.Root;
            }
            Menu = page;
            Time.timeScale = 0f;
            Audio.PlayClick();
        }

        public void NavigateMenuBack()
        {
            if (!MenuOpen)
            {
                return;
            }
            if (Menu == MenuPage.Root || MenuBackTarget == MenuPage.Closed)
            {
                CloseMenu();
                return;
            }
            Menu = MenuBackTarget;
            Time.timeScale = 0f;
            Audio.PlayClick();
        }

        public void ToggleAutoEndTurn()
        {
            AutoEndTurn = !AutoEndTurn;
            SaveSettings();
            Audio.PlayClick();
        }

        public void CycleBattleSpeed()
        {
            BattleSpeed = BattleSpeed < 1.25f ? 1.5f : (BattleSpeed < 1.75f ? 2f : 1f);
            SaveSettings();
            if (!MenuOpen)
            {
                Time.timeScale = BattleSpeed;
            }
            Audio.PlayClick();
        }

        public void AdjustVolume(int deltaSteps)
        {
            MasterVolume = Mathf.Clamp01(Mathf.Round((MasterVolume + deltaSteps * 0.1f) * 10f) / 10f);
            Audio.SetVolume(MasterVolume);
            SaveSettings();
            Audio.PlayClick();
        }

        public void ReturnToTitle()
        {
            StopAllCoroutines();
            Busy = false;
            Menu = MenuPage.Closed;
            MenuBackTarget = MenuPage.Closed;
            ShowDeck = false;
            Time.timeScale = BattleSpeed;
            EndingChosen = false;
            EndingTitle = "";
            EndingBody = "";
            Audio.PlayClick();
            EnterTitle();
        }

        public void QuitGame()
        {
            SaveSettings();
            Application.Quit();
        }

        public bool IsEnemyAlive(int index)
        {
            return Battle != null && index >= 0 && index < Battle.Enemies.Count && Battle.Enemies[index].Alive;
        }

        public CharacterActor GetEnemyActor(int index)
        {
            if (index < 0 || index >= _enemyActors.Count)
            {
                return null;
            }
            return _enemyActors[index];
        }

        public void UnlockAchievement(string id)
        {
            AchievementDef unlocked = AchievementDatabase.TryUnlock(Progress, id);
            if (unlocked == null)
            {
                return;
            }
            SaveProgress();
            _achievementQueue.Enqueue(unlocked);
            ShowNextAchievementToast();
        }

        private void ShowNextAchievementToast()
        {
            if (_achievementQueue.Count == 0 || AchievementToastRemaining > 0f || MenuOpen)
            {
                return;
            }
            AchievementDef next = _achievementQueue.Dequeue();
            AchievementToastName = next.Name;
            AchievementToastDescription = next.Description;
            AchievementToastRemaining = 2.8f;
            Audio.PlayReward();
        }

        private void MarkCurrentNpcSeen()
        {
            if (Run == null || string.IsNullOrEmpty(Run.NpcEncounterId))
            {
                return;
            }
            AchievementDatabase.MarkNpcSeen(Progress, Run.NpcEncounterId);
            SaveProgress();
            if (AchievementDatabase.NpcSeenCount(Progress) >= 4)
            {
                UnlockAchievement("city_regular");
            }
        }

        private void EnterTitle()
        {
            Screen = GameScreen.Title;
            Run = null;
            Battle = null;
            Busy = false;
            ShowDeck = false;
            ClearActors();
            _diorama.BuildTitle(_worldRoot);
            WorldCamera.backgroundColor = new Color(0.027f, 0.063f, 0.14f, 1f);
            HeroActor = CreateActor("hero", new Vector3(3.6f, 0.37f, 0.55f), 2.0f, 120, 0.05f);
            BannerUntil = 0f;
            Audio.SetMusic(EchoAudio.MusicKind.Title);
        }

        private void EnterMap()
        {
            Screen = GameScreen.Map;
            Busy = false;
            ShowDeck = false;
            Battle = null;
            RunGenerator.SyncStory(Run);
            Run.Options = RunGenerator.GenerateOptions(Run);
            ClearActors();
            BuildDiorama(Run.Region);
            HeroActor = CreateActor("hero", new Vector3(-3.7f, 0f, 0.55f), 1.55f, 120, 0.045f);
            LastMessage = "选择下一段余响";
            MapEnteredAt = Time.unscaledTime;
            Audio.SetMusic(EchoAudio.MusicKind.Title);
        }

        private void EnterBattle(MapNodeOption option)
        {
            Screen = GameScreen.Battle;
            ShowDeck = false;
            SelectedEnemy = 0;
            Busy = true;
            ClearActors();
            BuildDiorama(option.Region);
            HeroActor = CreateActor("hero", new Vector3(-4.75f, 0f, 0.58f), 1.68f, 120, 0.042f);

            EnemyDef def = ContentDatabase.GetEnemy(option.EnemyKey);
            List<EnemyDef> defs = new List<EnemyDef> { def };
            int enemyHpPercent = option.HardMode ? 125 : (option.Elite ? 140 : 100);
            Battle = new BattleState(
                Run.Deck,
                Run.Hp,
                Run.MaxHp,
                defs,
                Run.Seed + Run.Floor * 997 + (option.HardMode ? 71 : 0),
                enemyHpPercent);

            float scale = def.VisualScale;
            float enemyX = def.Boss ? 3.9f : (def.GroundLift > 0.5f ? 3.32f : 3.55f);
            Color tint;
            if (!ColorUtility.TryParseHtmlString(def.TintHex, out tint))
            {
                tint = Color.white;
            }
            CharacterActor enemyActor = CreateActor(
                def.SpriteKey,
                new Vector3(enemyX, def.GroundLift, 0.28f),
                scale,
                96,
                def.BobHeight,
                tint);
            _enemyActors.Add(enemyActor);
            SelectedEnemy = 0;
            LastMessage = def.Name + "挡住了去路";

            PageStoryDef story = NarrativeDatabase.GetPageStory(Run.Floor);
            string storyLine = def.Boss ? story.BossLine : story.BattleLine;
            if (string.IsNullOrEmpty(storyLine))
            {
                storyLine = def.Epithet;
            }
            ShowBanner(def.Name, storyLine, 2.3f);
            Audio.PlayBell();
            Audio.SetMusic(EchoAudio.MusicKind.Battle);
            StartCoroutine(BeginBattleRoutine());
        }

        private IEnumerator BeginBattleRoutine()
        {
            yield return new WaitForSeconds(1.05f);
            Busy = false;
            LastMessage = "你的回合";
            TurnToastAt = Time.unscaledTime;
        }

        private void EnterSafeNode(MapNodeOption option)
        {
            Screen = GameScreen.SafeNode;
            Busy = false;
            ShowDeck = false;
            RunGenerator.PrepareSafeNode(Run, option);
            if (option.Type == NodeType.Event)
            {
                MarkCurrentNpcSeen();
                Run.BattlesSinceEvent = 0;
                Run.ElitePending = false;
            }
            ClearActors();
            BuildDiorama(option.Region);
            HeroActor = CreateActor("hero", new Vector3(-3.7f, 0f, 0.55f), 1.55f, 120, 0.045f);
            LastMessage = "余响在锚点附近慢了下来";
            SafeEnteredAt = Time.unscaledTime;
            Audio.PlayBell();
            Audio.SetMusic(EchoAudio.MusicKind.Event);
        }

        private void AdvanceAfterNode()
        {
            if (Run == null)
            {
                return;
            }
            Run.Floor++;
            Run.ActiveNode = null;
            Run.RewardChoices.Clear();
            Run.SafeResolved = false;
            Run.SafeOutcome = "";
            if (Run.Floor > RunState.FinalFloor)
            {
                Run.Floor = RunState.FinalFloor;
            }
            Run.Options = RunGenerator.GenerateOptions(Run);
            EnterMap();
        }

        private IEnumerator PlayerActionRoutine(List<BattleEvent> events)
        {
            yield return ApplyEventsVisuals(events);
            Run.Hp = Battle.PlayerHp;
            if (Battle.Phase == BattlePhase.Victory)
            {
                yield return HandleVictoryRoutine();
                yield break;
            }
            if (Battle.Phase == BattlePhase.Defeat)
            {
                HandleDefeat();
                yield break;
            }
            if (AutoEndTurn && !Battle.HasPlayableCard())
            {
                LastMessage = "没有可打出的牌 · 自动结束回合";
                Debug.Log("[余响牌匣] 没有可支付的牌，自动结束回合。");
                yield return new WaitForSeconds(0.42f);
                if (Screen == GameScreen.Battle && Battle != null && Battle.Phase == BattlePhase.PlayerTurn)
                {
                    BeginEnemyTurn();
                }
                yield break;
            }
            Busy = false;
        }

        private IEnumerator EnemyTurnRoutine(List<BattleEvent> openingEvents)
        {
            yield return ApplyEventsVisuals(openingEvents);
            yield return new WaitForSeconds(0.2f);

            for (int i = 0; i < Battle.Enemies.Count; i++)
            {
                if (Battle.Phase == BattlePhase.Defeat)
                {
                    break;
                }
                if (!Battle.Enemies[i].Alive)
                {
                    continue;
                }
                SelectedEnemy = i;
                List<BattleEvent> events = Battle.ExecuteEnemyTurn(i);
                yield return ApplyEventsVisuals(events);
                yield return new WaitForSeconds(0.14f);
            }

            Run.Hp = Battle.PlayerHp;
            if (Battle.Phase == BattlePhase.Defeat)
            {
                HandleDefeat();
                yield break;
            }

            Battle.FinishEnemyTurn();
            List<BattleEvent> newTurnEvents = new List<BattleEvent>();
            Battle.BeginPlayerTurn(newTurnEvents);
            LastMessage = "你的回合";
            TurnToastAt = Time.unscaledTime;
            Audio.PlayBell();
            if (SelectedEnemy < 0 || SelectedEnemy >= Battle.Enemies.Count || !Battle.Enemies[SelectedEnemy].Alive)
            {
                SelectedEnemy = Mathf.Max(0, Battle.FirstAliveEnemyIndex());
            }
            yield return new WaitForSeconds(0.28f);
            Busy = false;
        }

        private IEnumerator HandleVictoryRoutine()
        {
            Busy = true;
            Run.Hp = Battle.PlayerHp;
            Run.BattlesWon++;
            Run.BattlesSinceEvent++;
            if (Run.ActiveNode != null && Run.ActiveNode.Elite)
            {
                Run.ElitesDefeated++;
                Run.ElitePending = true;
            }
            UnlockAchievement("first_echo");
            if (Run.Deck.Count <= 10)
            {
                UnlockAchievement("thin_box");
            }
            bool boss = Run.ActiveNode != null && Run.ActiveNode.Type == NodeType.Boss;
            if (boss)
            {
                Run.BossesDefeated++;
                Progress.EchoMarks++;
                Progress.BestFloor = Mathf.Max(Progress.BestFloor, Run.Floor + 1);
                if (Run.ActiveNode.HardMode)
                {
                    UnlockAchievement("hard_game");
                }
                if (Battle.PlayerDamageTaken == 0)
                {
                    UnlockAchievement("no_damage_warden");
                }
                if (Run.Floor == 1)
                {
                    UnlockAchievement("archive_bound");
                }
                else if (Run.Floor == 3)
                {
                    UnlockAchievement("garden_clear");
                }
                else if (Run.Floor == 5)
                {
                    UnlockAchievement("forge_clear");
                }
                SaveProgress();
            }

            LastMessage = boss ? "守响者归于余响" : "墨印已静";
            Audio.PlayBell();
            yield return new WaitForSeconds(0.82f);

            if (Run.Floor >= RunState.FinalFloor)
            {
                Run.RunWon = true;
                EndingChosen = false;
                EndingTitle = "钟楼沉默下来";
                EndingBody = "四枚原初牌已回到牌匣。共鸣钟等待最后一次选择。";
                Screen = GameScreen.Victory;
                ShowDeck = false;
                Busy = false;
                Audio.SetMusic(EchoAudio.MusicKind.None);
                yield break;
            }

            if (boss)
            {
                Run.Hp = Math.Min(Run.MaxHp, Run.Hp + 12);
            }
            bool hard = Run.ActiveNode != null && Run.ActiveNode.HardMode;
            bool elite = Run.ActiveNode != null && Run.ActiveNode.Elite;
            Run.RewardChoices = RunGenerator.GenerateRewards(Run, boss, hard, elite ? 4 : 3, elite);
            Screen = GameScreen.Reward;
            ShowDeck = false;
            Busy = false;
            Audio.SetMusic(EchoAudio.MusicKind.Event);
            Audio.PlayReward();
        }

        private IEnumerator ApplyEventsVisuals(IList<BattleEvent> events)
        {
            for (int i = 0; i < events.Count; i++)
            {
                BattleEvent item = events[i];
                if (!string.IsNullOrEmpty(item.Text))
                {
                    LastMessage = item.Text;
                }

                CharacterActor enemyActor = GetEnemyActor(item.EnemyIndex);
                switch (item.Kind)
                {
                    case BattleEventKind.CardPlayed:
                        if (HeroActor != null) HeroActor.PlayCast();
                        Audio.PlayCard();
                        yield return new WaitForSeconds(0.1f);
                        break;

                    case BattleEventKind.DamageEnemy:
                        if (enemyActor != null) enemyActor.PlayHit();
                        if (HeroActor != null) HeroActor.PlayAttack(1f, 0.55f, 0.24f);
                        Audio.PlayHit();
                        TriggerShake(0.08f, 0.09f);
                        Run.DamageDealt += item.Amount;
                        yield return new WaitForSeconds(0.13f);
                        break;

                    case BattleEventKind.EnemyBlocked:
                        if (item.Text != null && item.Text.Contains("获得"))
                        {
                            if (enemyActor != null) enemyActor.PlayBlock();
                            Audio.PlayBlock();
                            yield return new WaitForSeconds(0.08f);
                        }
                        else
                        {
                            if (enemyActor != null) enemyActor.PlayHit();
                            if (HeroActor != null) HeroActor.PlayAttack(1f, 0.55f, 0.22f);
                            Audio.PlayHit();
                            yield return new WaitForSeconds(0.12f);
                        }
                        break;

                    case BattleEventKind.EnemyDied:
                        if (enemyActor != null) enemyActor.Die();
                        Audio.PlayBlock();
                        yield return new WaitForSeconds(0.22f);
                        break;

                    case BattleEventKind.PlayerBlock:
                        if (HeroActor != null) HeroActor.PlayBlock();
                        Audio.PlayBlock();
                        yield return new WaitForSeconds(0.07f);
                        break;

                    case BattleEventKind.PlayerDamage:
                        if (HeroActor != null) HeroActor.PlayHit();
                        Audio.PlayHurt();
                        DamageFlashUntil = Time.unscaledTime + 0.24f;
                        TriggerShake(0.2f, 0.24f);
                        yield return new WaitForSeconds(0.15f);
                        break;

                    case BattleEventKind.PlayerHeal:
                        if (HeroActor != null) HeroActor.PlayHeal();
                        HealFlashUntil = Time.unscaledTime + 0.3f;
                        Audio.PlayReward();
                        yield return new WaitForSeconds(0.09f);
                        break;

                    case BattleEventKind.EnemyAttack:
                        if (enemyActor != null) enemyActor.PlayAttack(-1f, 1f, 0.42f);
                        Audio.PlayClick();
                        yield return new WaitForSeconds(0.22f);
                        break;

                    case BattleEventKind.EnemyBuff:
                        if (enemyActor != null) enemyActor.PlayCast();
                        Audio.PlayCard();
                        yield return new WaitForSeconds(0.09f);
                        break;

                    case BattleEventKind.EnemyDebuff:
                        if (enemyActor != null) enemyActor.PlayCast();
                        if (HeroActor != null && item.EnemyIndex < 0) HeroActor.PlayHit();
                        Audio.PlayCard();
                        yield return new WaitForSeconds(0.08f);
                        break;

                    case BattleEventKind.EnemyHeal:
                        if (enemyActor != null) enemyActor.PlayHeal();
                        Audio.PlayReward();
                        yield return new WaitForSeconds(0.09f);
                        break;
                }
            }
        }

        private void HandleDefeat()
        {
            if (Run != null)
            {
                Run.Hp = 0;
                Run.RunLost = true;
                Progress.BestFloor = Mathf.Max(Progress.BestFloor, Run.Floor + 1);
                SaveProgress();
            }
            Screen = GameScreen.Defeat;
            ShowDeck = false;
            Busy = false;
            Audio.SetMusic(EchoAudio.MusicKind.None);
            Audio.PlayFail();
        }

        private void BuildDiorama(RegionId region)
        {
            _diorama.Build(region, _worldRoot);
            if (WorldCamera != null)
            {
                Color bg;
                string hex;
                switch (region)
                {
                    case RegionId.Archive:
                        hex = "#08142E";
                        break;
                    case RegionId.Garden:
                        hex = "#071D24";
                        break;
                    case RegionId.Forge:
                        hex = "#1B0B17";
                        break;
                    default:
                        hex = "#07132D";
                        break;
                }
                WorldCamera.backgroundColor = ColorUtility.TryParseHtmlString(hex, out bg) ? bg : Color.black;
            }
        }

        private CharacterActor CreateActor(string spriteKey, Vector3 position, float scale, int sortingOrder, float bobHeight)
        {
            return CreateActor(spriteKey, position, scale, sortingOrder, bobHeight, Color.white);
        }

        private CharacterActor CreateActor(
            string spriteKey,
            Vector3 position,
            float scale,
            int sortingOrder,
            float bobHeight,
            Color tint)
        {
            GameObject actorObject = new GameObject(spriteKey + "_Actor");
            actorObject.transform.SetParent(_actorRoot, false);
            CharacterActor actor = actorObject.AddComponent<CharacterActor>();
            actor.Setup(Art.GetSprite(spriteKey), WorldCamera, position, scale, sortingOrder, bobHeight, tint, Art.GetSprite("shadow_blob"));
            return actor;
        }

        private void ClearActors()
        {
            if (HeroActor != null)
            {
                Destroy(HeroActor.gameObject);
            }
            for (int i = 0; i < _enemyActors.Count; i++)
            {
                if (_enemyActors[i] != null)
                {
                    Destroy(_enemyActors[i].gameObject);
                }
            }
            _enemyActors.Clear();
            HeroActor = null;
        }

        private void ShowBanner(string title, string subtitle, float seconds)
        {
            BannerTitle = title;
            BannerSubtitle = subtitle;
            BannerUntil = Time.unscaledTime + seconds;
        }

        private void TriggerShake(float magnitude, float duration)
        {
            ShakeMagnitude = magnitude;
            ShakeUntil = Mathf.Max(ShakeUntil, Time.unscaledTime + duration);
        }

        private void LoadProgress()
        {
            Progress = new ProgressData
            {
                EchoMarks = Mathf.Max(0, PlayerPrefs.GetInt("Echo_Marks", 0)),
                CompletedRuns = Mathf.Max(0, PlayerPrefs.GetInt("Echo_CompletedRuns", 0)),
                BestFloor = Mathf.Max(0, PlayerPrefs.GetInt("Echo_BestFloor", 0)),
                AchievementMask = PlayerPrefs.GetInt("Echo_AchievementMask", 0),
                NpcSeenMask = PlayerPrefs.GetInt("Echo_NpcSeenMask", 0)
            };
        }

        private void SaveProgress()
        {
            PlayerPrefs.SetInt("Echo_Marks", Progress.EchoMarks);
            PlayerPrefs.SetInt("Echo_CompletedRuns", Progress.CompletedRuns);
            PlayerPrefs.SetInt("Echo_BestFloor", Progress.BestFloor);
            PlayerPrefs.SetInt("Echo_AchievementMask", Progress.AchievementMask);
            PlayerPrefs.SetInt("Echo_NpcSeenMask", Progress.NpcSeenMask);
            PlayerPrefs.Save();
        }

        private void LoadSettings()
        {
            AutoEndTurn = PlayerPrefs.GetInt("Echo_AutoEndTurn", 1) == 1;
            BattleSpeed = Mathf.Clamp(PlayerPrefs.GetFloat("Echo_BattleSpeed", 1f), 1f, 2f);
            MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat("Echo_MasterVolume", 1f));
        }

        private void ApplyRuntimeSettings()
        {
            Audio.SetVolume(MasterVolume);
            Time.timeScale = BattleSpeed;
        }

        private void SaveSettings()
        {
            PlayerPrefs.SetInt("Echo_AutoEndTurn", AutoEndTurn ? 1 : 0);
            PlayerPrefs.SetFloat("Echo_BattleSpeed", BattleSpeed);
            PlayerPrefs.SetFloat("Echo_MasterVolume", MasterVolume);
            PlayerPrefs.Save();
        }

        private void RemoveSceneCamerasAndLights()
        {
            Camera[] cameras = FindObjectsOfType<Camera>();
            for (int i = 0; i < cameras.Length; i++)
            {
                if (cameras[i] != null && cameras[i].gameObject != gameObject)
                {
                    Destroy(cameras[i].gameObject);
                }
            }
            Light[] lights = FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null)
                {
                    Destroy(lights[i].gameObject);
                }
            }
        }

        private void CreateRenderTextureAndCamera()
        {
            LowResFrame = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32);
            LowResFrame.name = "Pixel3D_1080p_Framebuffer";
            LowResFrame.filterMode = FilterMode.Point;
            LowResFrame.antiAliasing = 1;
            LowResFrame.useMipMap = false;
            LowResFrame.autoGenerateMips = false;
            LowResFrame.Create();

            GameObject cameraObject = new GameObject("Pixel3D_Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 3.05f, -14.4f);
            cameraObject.transform.rotation = Quaternion.Euler(7.3f, 0f, 0f);
            WorldCamera = cameraObject.AddComponent<Camera>();
            WorldCamera.orthographic = true;
            WorldCamera.orthographicSize = 6.05f;
            WorldCamera.nearClipPlane = 0.1f;
            WorldCamera.farClipPlane = 60f;
            WorldCamera.clearFlags = CameraClearFlags.SolidColor;
            WorldCamera.backgroundColor = new Color(0.03f, 0.07f, 0.17f, 1f);
            WorldCamera.allowHDR = false;
            WorldCamera.allowMSAA = false;
            WorldCamera.targetTexture = LowResFrame;
            cameraObject.AddComponent<AudioListener>();

            // The 3D world renders into LowResFrame. This empty camera keeps Unity's Game view
            // from drawing its editor-only "No cameras rendering" message behind the IMGUI layer.
            GameObject backdropObject = new GameObject("Hud Backdrop Camera");
            backdropObject.transform.position = new Vector3(0f, 0f, -20f);
            _backdropCamera = backdropObject.AddComponent<Camera>();
            _backdropCamera.depth = -100f;
            _backdropCamera.cullingMask = 0;
            _backdropCamera.clearFlags = CameraClearFlags.SolidColor;
            _backdropCamera.backgroundColor = Color.black;
            _backdropCamera.orthographic = true;
            _backdropCamera.nearClipPlane = 0.1f;
            _backdropCamera.farClipPlane = 10f;
            _backdropCamera.allowHDR = false;
            _backdropCamera.allowMSAA = false;
        }

        private static bool GetNumberKeyDown(int number)
        {
            if (number < 1 || number > 9)
            {
                return false;
            }
            KeyCode top = (KeyCode)((int)KeyCode.Alpha1 + number - 1);
            KeyCode pad = (KeyCode)((int)KeyCode.Keypad1 + number - 1);
            return Input.GetKeyDown(top) || Input.GetKeyDown(pad);
        }

        private static bool TryNumberChoice(int count, Action<int> handler)
        {
            for (int i = 0; i < count; i++)
            {
                if (GetNumberKeyDown(i + 1))
                {
                    handler(i);
                    return true;
                }
            }
            return false;
        }
    }
}
