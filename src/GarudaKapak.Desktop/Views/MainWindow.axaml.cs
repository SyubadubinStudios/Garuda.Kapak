using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Blitz.Net.Audio.OpenAL;
using Blitz.Net.Avalonia;
using GarudaKapak.Core.Audio;
using GarudaKapak.Core.Combat;
using GarudaKapak.Core.Data;
using GarudaKapak.Core.Engine;
using GarudaKapak.Core.Progression;

namespace GarudaKapak.Desktop.Views;

public sealed partial class MainWindow : Window
{
    private readonly GarudaKapakGame _game;
    private readonly DispatcherTimer _storyTimer;
    private HeroId _selectedHero = HeroId.WiroSableng;
    private readonly List<HeroId> _selectedCompanions = [HeroId.JoniStm];
    private GameModeKind _selectedMode = GameModeKind.StoryCampaign;
    private int _selectedStageIndex = 0;
    private HeroId _upgradeHero = HeroId.WiroSableng;
    private int _storySlideIndex = 0;
    private float _storySlideElapsed = 0f;
    private GameOverlayEventKind _lastOverlayEvent = GameOverlayEventKind.None;

    public MainWindow()
    {
        InitializeComponent();

        _game = new GarudaKapakGame(enableDiskPersistence: !Program.CaptureScreenshotsMode);
        if (!Program.CaptureScreenshotsMode)
        {
            var audioOut = OpenALAudioOutput.CreateOrFallback(_game.Audio.Mixer);
            _game.Audio.AttachOutput(audioOut);
        }

        GameBlitzView.Game = _game;
        GameBlitzView.Ticked += OnGameTicked;
        _game.TogglePauseRequested += () => Dispatcher.UIThread.Post(TogglePauseMenu);
        _game.ExitCreditsRequested += () => Dispatcher.UIThread.Post(ShowTitleScreen);

        // Window-level keyboard forwarding ensures ultra-responsive zero-focus-loss beat-'em-up controls!
        KeyDown += OnWindowKeyDown;
        KeyUp += OnWindowKeyUp;
        Closed += (_, _) => _game.Dispose();

        _storyTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _storyTimer.Tick += OnStoryCinemaTick;

        TitleBackdropImage.Source = ArtCache.Get("title_keyart.png");
        HeroSelectBg.Source = ArtCache.Get("bg_borobudur.png");
        ImgNusantaraMap.Source = ArtCache.Get("map_nusantara.png");

        RefreshLocalizedChrome();
        BuildHeroSelectUi();
        BuildStageMapUi();
        BuildUpgradesUi();
        PopulateBestiary("HEROES");
        RefreshCoopRoster();
        ShowTitleScreen();
    }

    // =========================================================================
    // INPUT FORWARDING TO BLITZ.NET (Responsive Beat 'em Up Controls!)
    // =========================================================================
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (StoryCinemaPanel.IsVisible)
        {
            if (e.Key is Key.Enter or Key.Space) { OnNextStorySlide(null, null); e.Handled = true; }
            else if (e.Key == Key.Escape) { OnSkipStory(null, null); e.Handled = true; }
            return;
        }

        if (!GameViewportLayer.IsVisible) return;

        if (e.Key == Key.F11)
        {
            WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
            e.Handled = true;
            return;
        }

        var bk = KeyMapper.Map(e.Key);
        if (bk != Blitz.Net.Input.Keys.None)
        {
            _game.Input.SetKey(bk, true);
        }
    }

    private void OnWindowKeyUp(object? sender, KeyEventArgs e)
    {
        if (!GameViewportLayer.IsVisible) return;
        var bk = KeyMapper.Map(e.Key);
        if (bk != Blitz.Net.Input.Keys.None)
            _game.Input.SetKey(bk, false);
    }

    // =========================================================================
    // NAVIGATION & SCREEN SWITCHING
    // =========================================================================
    private void HideAllPanels()
    {
        TitlePanel.IsVisible = false;
        StoryCinemaPanel.IsVisible = false;
        HeroSelectPanel.IsVisible = false;
        StageMapPanel.IsVisible = false;
        UpgradesPanel.IsVisible = false;
        BestiaryPanel.IsVisible = false;
        CoopLobbyPanel.IsVisible = false;
        GameViewportLayer.IsVisible = false;
        CombatHudLayer.IsVisible = false;
        InGameCutsceneOverlay.IsVisible = false;
        RelicDraftOverlay.IsVisible = false;
        PauseOverlay.IsVisible = false;
        BtnExitCredits.IsVisible = false;
        _storyTimer.Stop();
    }

    private void ShowTitleScreen()
    {
        HideAllPanels();
        _game.ReturnToMenuBackdrop();
        GameBlitzView.IsRunning = false;
        TitlePanel.IsVisible = true;
        RefreshLocalizedChrome();
    }

    private void OnBackToTitle(object? s, RoutedEventArgs e)
    {
        _game.Audio.PlaySfx(CombatSfxId.UiConfirm, 0.55f, uiBus: true);
        ShowTitleScreen();
    }

    private void OnToggleLanguage(object? s, RoutedEventArgs e)
    {
        Localization.Current = Localization.Current == Language.Indonesian ? Language.English : Language.Indonesian;
        _game.Audio.PlaySfx(CombatSfxId.UiConfirm, 0.6f, uiBus: true);
        RefreshLocalizedChrome();
        BuildHeroSelectUi();
        BuildStageMapUi();
        BuildUpgradesUi();
    }

    private void OnToggleMute(object? s, RoutedEventArgs e)
    {
        _game.Audio.IsMuted = !_game.Audio.IsMuted;
        BtnAudioToggle.Content = _game.Audio.IsMuted ? "🔇 Muted" : "🔊 Audio";
    }

    private void RefreshLocalizedChrome()
    {
        TxtTitleTagline.Text = Localization.Tagline;
        TxtStudioBadge.Text = Localization.StudioCredit;
        TxtBtnStartStory.Text = Localization.T("MULAI CERITA & ANIMASI PROLOG", "START STORY & OPENING CINEMATIC");
        TxtBtnHeroMode.Text = Localization.T("⚔  Pilih Pendekar & Mode", "⚔  Heroes & Game Modes");
        TxtBtnStageMap.Text = Localization.T("🗺  Peta Nusantara (11)", "🗺  Nusantara Map (11)");
        TxtBtnUpgrades.Text = Localization.T("🔥  Pusaka & Upgrade RPG", "🔥  RPG Armory & Upgrades");
        TxtBtnBestiary.Text = Localization.T("📜  Ensiklopedia Nusantara", "📜  Nusantara Bestiary");
        TxtBtnCoop.Text = Localization.T("🛡  Co-op 4P (LAN / Skuad)", "🛡  4P Co-op (LAN / Squad)");
        TxtBtnCredits.Text = Localization.T("🎬  Kredit Side-Scrolling", "🎬  Side-Scrolling Credits");
        BtnLangToggle.Content = Localization.Current == Language.Indonesian ? "🌐 ID (Bahasa)" : "🌐 EN (English)";
        TxtHeroSelectHeader.Text = Localization.T("PILIH PENDEKAR, SKUAD & MODE", "SELECT HERO, SQUAD & GAME MODE");
        TxtMapHeading.Text = Localization.T("PETA KEPULAUAN NUSANTARA", "NUSANTARA ARCHIPELAGO MAP");
        TxtLaunchFight.Text = Localization.T("TERJUN KE MEDAN LAGA!", "ENTER BATTLE!");
    }

    // =========================================================================
    // ANIMATED OPENING STORY CINEMATIC
    // =========================================================================
    private void OnStartStoryIntro(object? s, RoutedEventArgs e)
    {
        _game.Audio.PlaySfx(CombatSfxId.UiConfirm, 0.7f, uiBus: true);
        _selectedMode = GameModeKind.StoryCampaign;
        _selectedStageIndex = 0;
        HideAllPanels();
        StoryCinemaPanel.IsVisible = true;
        _storySlideIndex = 0;
        LoadStorySlide(0);
        _storyTimer.Start();
    }

    private void LoadStorySlide(int idx)
    {
        var slides = StoryCatalog.OpeningCinematic;
        var slide = slides[Math.Clamp(idx, 0, slides.Length - 1)];
        _storySlideElapsed = 0f;
        StoryArtImage.Source = ArtCache.Get(slide.BackdropAsset);
        TxtStoryChapter.Text = Localization.T(slide.ChapterTag);
        TxtStoryHeadline.Text = Localization.T(slide.Headline);
        TxtStoryNarration.Text = "";
        TxtStoryNext.Text = idx == slides.Length - 1
            ? Localization.T("PILIH PENDEKAR", "CHOOSE HEROES")
            : Localization.T("LANJUT", "NEXT");
        BtnSkipStory.Content = Localization.T("Lewati Prolog ⏭", "Skip Prologue ⏭");

        StoryDotsPanel.Children.Clear();
        for (int i = 0; i < slides.Length; i++)
        {
            StoryDotsPanel.Children.Add(new Border
            {
                Width = i == idx ? 28 : 10,
                Height = 6,
                CornerRadius = new CornerRadius(99),
                Background = i == idx ? Brush.Parse("#F2B705") : Brush.Parse("#44FFFFFF")
            });
        }
    }

    private void OnStoryCinemaTick(object? sender, EventArgs e)
    {
        var slides = StoryCatalog.OpeningCinematic;
        if (_storySlideIndex >= slides.Length) return;
        var slide = slides[_storySlideIndex];
        _storySlideElapsed += 0.033f;

        // Smooth Ken Burns cinematic camera pan & zoom!
        double progress = Math.Clamp(_storySlideElapsed / slide.DurationSeconds, 0.0, 1.0);
        double scale = 1.04 + progress * 0.09;
        double panX = slide.PanDirectionX * (progress - 0.5) * 34.0;
        var group = new TransformGroup();
        group.Children.Add(new ScaleTransform(scale, scale));
        group.Children.Add(new TranslateTransform(panX, 0));
        StoryArtImage.RenderTransform = group;

        // Typewriter narration reveal
        string full = Localization.T(slide.Narration);
        int chars = Math.Min(full.Length, (int)(_storySlideElapsed * 48f));
        TxtStoryNarration.Text = full[..chars];

        if (_storySlideElapsed >= slide.DurationSeconds)
            OnNextStorySlide(null, null);
    }

    private void OnNextStorySlide(object? s, RoutedEventArgs? e)
    {
        _game.Audio.PlaySfx(CombatSfxId.UiHover, 0.65f, uiBus: true);
        _storySlideIndex++;
        if (_storySlideIndex >= StoryCatalog.OpeningCinematic.Length)
        {
            _storyTimer.Stop();
            OnOpenHeroSelect(null, null!);
            return;
        }
        LoadStorySlide(_storySlideIndex);
    }

    private void OnSkipStory(object? s, RoutedEventArgs? e)
    {
        _storyTimer.Stop();
        OnOpenHeroSelect(null, null!);
    }

    // =========================================================================
    // HERO, SQUAD & GAME MODE SELECT
    // =========================================================================
    private void OnOpenHeroSelect(object? s, RoutedEventArgs e)
    {
        HideAllPanels();
        HeroSelectPanel.IsVisible = true;
        BuildHeroSelectUi();
    }

    private void BuildHeroSelectUi()
    {
        TxtHeroGoldBadge.Text = $"🪙 {_game.Progression.Data.Gold:N0} {Localization.T("Emas", "Gold")}";
        var h = HeroCatalog.Get(_selectedHero);
        var prog = _game.Progression.GetHero(_selectedHero);

        ImgSelectedHero.Source = ArtCache.Get(h.PortraitAsset);
        TxtHeroName.Text = $"{h.Name}  (Lv.{prog.Level})";
        TxtHeroTitle.Text = Localization.T(h.Title);
        TxtHeroRole.Text = Localization.T(h.Role).ToUpperInvariant();
        TxtHeroWeapon.Text = $"⚔ {Localization.T(h.Weapon)}";
        TxtHeroLore.Text = Localization.T(h.Lore);

        HeroStatsPanel.Children.Clear();
        AddStatBar(HeroStatsPanel, "HP", _game.Progression.GetHeroMaxHp(h.Id), 320f, "#10B981");
        AddStatBar(HeroStatsPanel, "ATK", _game.Progression.GetHeroAttack(h.Id), 70f, "#E63946");
        AddStatBar(HeroStatsPanel, "MP / CHI", _game.Progression.GetHeroMaxMp(h.Id), 260f, "#38BDF8");
        AddStatBar(HeroStatsPanel, "SPEED", _game.Progression.GetHeroMoveSpeed(h.Id), 210f, "#F2B705");

        HeroSkillsPanel.Children.Clear();
        HeroSkillsPanel.Children.Add(MakeSkillRow("PASSIVE", Localization.T(h.PassiveName), Localization.T(h.PassiveDesc), "#10B981"));
        string[] keys = ["[U]", "[I]", "[O]", "[P]"];
        for (int i = 0; i < h.Skills.Length; i++)
        {
            var sk = h.Skills[i];
            HeroSkillsPanel.Children.Add(MakeSkillRow(keys[i], $"{sk.Name} ({sk.MpCost:0} MP)", Localization.T(sk.Description), "#F2B705"));
        }
        HeroSkillsPanel.Children.Add(MakeSkillRow("[R] ULT", h.UltimateName, Localization.T(h.UltimateDesc), "#E63946"));

        // 5-Hero Roster Buttons
        HeroRosterGrid.Children.Clear();
        foreach (var hero in HeroCatalog.All)
        {
            bool selected = hero.Id == _selectedHero;
            var card = new Button
            {
                Margin = new Thickness(3),
                Padding = new Thickness(4),
                CornerRadius = new CornerRadius(12),
                Background = selected ? Brush.Parse("#44F2B705") : Brush.Parse("#CC191426"),
                BorderBrush = selected ? Brush.Parse("#F2B705") : Brush.Parse("#33FFFFFF"),
                BorderThickness = new Thickness(selected ? 2 : 1),
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var stack = new StackPanel { Spacing = 4 };
            stack.Children.Add(new Border
            {
                Height = 72,
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                Child = new Image { Source = ArtCache.Get(hero.PortraitAsset), Stretch = Stretch.UniformToFill }
            });
            stack.Children.Add(new TextBlock
            {
                Text = hero.Name,
                FontSize = 11,
                FontWeight = FontWeight.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = selected ? Brush.Parse("#F2B705") : Brush.Parse("#F6EFE2")
            });
            card.Content = stack;
            var capturedId = hero.Id;
            card.Click += (_, _) =>
            {
                _selectedHero = capturedId;
                _selectedCompanions.Remove(capturedId);
                _game.Audio.PlaySfx(CombatSfxId.UiHover, 0.65f, uiBus: true);
                BuildHeroSelectUi();
            };
            HeroRosterGrid.Children.Add(card);
        }

        // Companion AI Squad Toggle Pills (up to 4 total heroes!)
        SquadSelectorPanel.Children.Clear();
        TxtSquadCount.Text = $"{1 + _selectedCompanions.Count} / 4 {Localization.T("Pendekar", "Heroes")}";
        foreach (var hero in HeroCatalog.All)
        {
            if (hero.Id == _selectedHero) continue;
            bool inSquad = _selectedCompanions.Contains(hero.Id);
            var btn = new Button
            {
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(12, 6),
                CornerRadius = new CornerRadius(999),
                Background = inSquad ? Brush.Parse("#3810B981") : Brush.Parse("#AA1A1526"),
                BorderBrush = inSquad ? Brush.Parse("#10B981") : Brush.Parse("#33FFFFFF"),
                BorderThickness = new Thickness(1),
                Content = $"{(inSquad ? "✓ " : "+ ")}{hero.Name}",
                Foreground = inSquad ? Brush.Parse("#A7F3D0") : Brush.Parse("#CBD5E1"),
                FontSize = 12,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var cid = hero.Id;
            btn.Click += (_, _) =>
            {
                if (_selectedCompanions.Contains(cid)) _selectedCompanions.Remove(cid);
                else if (_selectedCompanions.Count < 3) _selectedCompanions.Add(cid);
                _game.Audio.PlaySfx(CombatSfxId.UiHover, 0.5f, uiBus: true);
                BuildHeroSelectUi();
            };
            SquadSelectorPanel.Children.Add(btn);
        }

        // Game Mode Switcher Buttons
        ModeButtonsPanel.Children.Clear();
        GameModeKind[] modes =
        [
            GameModeKind.StoryCampaign,
            GameModeKind.SurvivalArena,
            GameModeKind.BossRush,
            GameModeKind.RoguelikeExpedition,
            GameModeKind.NewGamePlus
        ];
        foreach (var m in modes)
        {
            bool active = m == _selectedMode;
            var btn = new Button
            {
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(12, 6),
                CornerRadius = new CornerRadius(999),
                Background = active ? Brush.Parse("#44E63946") : Brush.Parse("#AA1A1526"),
                BorderBrush = active ? Brush.Parse("#E63946") : Brush.Parse("#33FFFFFF"),
                BorderThickness = new Thickness(1),
                Content = Localization.ModeTitle(m),
                Foreground = active ? Brush.Parse("#FDE047") : Brush.Parse("#CBD5E1"),
                FontSize = 11.5,
                FontWeight = active ? FontWeight.Bold : FontWeight.Normal,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var cm = m;
            btn.Click += (_, _) =>
            {
                _selectedMode = cm;
                _game.Audio.PlaySfx(CombatSfxId.UiHover, 0.55f, uiBus: true);
                BuildHeroSelectUi();
            };
            ModeButtonsPanel.Children.Add(btn);
        }
        TxtSelectedModeDesc.Text = Localization.ModeDescription(_selectedMode);
    }

    private static void AddStatBar(Panel host, string label, float val, float max, string hex)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("70,*,44"), Margin = new Thickness(0, 1) };
        grid.Children.Add(new TextBlock { Text = label, FontSize = 11, Foreground = Brush.Parse("#B8AFA1"), VerticalAlignment = VerticalAlignment.Center });
        var track = new Border { Height = 8, CornerRadius = new CornerRadius(99), Background = Brush.Parse("#26FFFFFF"), Margin = new Thickness(6, 0) };
        double pct = Math.Clamp(val / max, 0.08, 1.0);
        track.Child = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 170 * pct, CornerRadius = new CornerRadius(99), Background = Brush.Parse(hex) };
        Grid.SetColumn(track, 1);
        grid.Children.Add(track);
        var num = new TextBlock { Text = $"{val:0}", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Right, Foreground = Brush.Parse("#F6EFE2") };
        Grid.SetColumn(num, 2);
        grid.Children.Add(num);
        host.Children.Add(grid);
    }

    private static Control MakeSkillRow(string tag, string title, string desc, string hex)
    {
        var border = new Border { Background = Brush.Parse("#1A1526"), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 7) };
        var stack = new StackPanel { Spacing = 2 };
        var top = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        top.Children.Add(new Border
        {
            Background = Brush.Parse(hex),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(6, 1),
            Child = new TextBlock { Text = tag, FontSize = 10, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#0B090E") }
        });
        top.Children.Add(new TextBlock { Text = title, FontSize = 12.5, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F6EFE2") });
        stack.Children.Add(top);
        stack.Children.Add(new TextBlock { Text = desc, FontSize = 11.5, Foreground = Brush.Parse("#B8AFA1"), TextWrapping = TextWrapping.Wrap });
        border.Child = stack;
        return border;
    }

    // =========================================================================
    // INTERACTIVE NUSANTARA ARCHIPELAGO STAGE MAP
    // =========================================================================
    private void OnOpenStageMap(object? s, RoutedEventArgs e)
    {
        HideAllPanels();
        StageMapPanel.IsVisible = true;
        BuildStageMapUi();
    }

    private void BuildStageMapUi()
    {
        ArchipelagoMapCanvas.Children.Clear();

        // Draw glowing golden Majapahit expedition path connecting Stages 01 -> 10!
        for (int i = 0; i < 9; i++)
        {
            var a = StageCatalog.All[i];
            var b = StageCatalog.All[i + 1];
            var line = new Avalonia.Controls.Shapes.Line
            {
                StartPoint = new Point(a.MapX * 780, a.MapY * 520),
                EndPoint = new Point(b.MapX * 780, b.MapY * 520),
                Stroke = Brush.Parse("#AAF2B705"),
                StrokeThickness = 2.0,
                StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 5, 4 }
            };
            ArchipelagoMapCanvas.Children.Add(line);
        }

        for (int i = 0; i < StageCatalog.All.Length; i++)
        {
            var st = StageCatalog.All[i];
            bool selected = i == _selectedStageIndex;
            string bgHex = st.IsSecret ? "#9333EA" : st.Number == 10 ? "#DC2626" : selected ? "#F2B705" : "#E6151120";
            string fgHex = selected ? "#0B090E" : "#F6EFE2";

            var pin = new Button
            {
                Classes = { "map-pin" },
                Background = Brush.Parse(bgHex),
                Foreground = Brush.Parse(fgHex),
                BorderBrush = Brush.Parse(selected ? "#FFFFFF" : "#CCF2B705"),
                BorderThickness = new Thickness(selected ? 2.5 : 1.5),
                Content = st.IsSecret ? "★ KAHYANGAN" : $"{st.Number:00}"
            };
            double px = st.MapX * 780 - (st.IsSecret ? 50 : 18);
            double py = st.MapY * 520 - 15;
            Canvas.SetLeft(pin, px);
            Canvas.SetTop(pin, py);
            ToolTip.SetTip(pin, $"Stage {st.Number}: {Localization.T(st.Name)}");

            int captured = i;
            pin.Click += (_, _) =>
            {
                _selectedStageIndex = captured;
                _game.Audio.PlaySfx(CombatSfxId.UiHover, 0.6f, uiBus: true);
                BuildStageMapUi();
            };
            ArchipelagoMapCanvas.Children.Add(pin);
        }

        var cur = StageCatalog.GetByIndex(_selectedStageIndex);
        ImgStagePreview.Source = ArtCache.Get(cur.BackdropAsset);
        TxtStageNumberPill.Text = cur.IsSecret ? "SECRET STAGE · 11" : $"STAGE {cur.Number:00} · LV.{cur.RecommendedLevel}+";
        TxtStageName.Text = Localization.T(cur.Name);
        TxtStageRegion.Text = Localization.T(cur.Region);
        TxtStageStory.Text = $"\"{Localization.T(cur.IntroLine)}\" — {Localization.T(cur.IntroSpeaker)}";
        TxtStageBossInfo.Text = $"☠ Boss: {EnemyCatalog.Get(cur.BossId).Name}";
        TxtStageMountInfo.Text = $"🐎 Mount: {MountCatalog.Get(cur.FeaturedMount).Name}";
        TxtStageWeatherInfo.Text = $"⛅ {Localization.T("Cuaca", "Weather")}: {cur.Weather}";
        TxtStageLaunchBtn.Text = Localization.T($"MULAI STAGE {cur.Number}!", $"LAUNCH STAGE {cur.Number}!");
    }

    private void OnLaunchBattleFromHeroSelect(object? s, RoutedEventArgs e) => LaunchCombat(_selectedMode, _selectedStageIndex);
    private void OnLaunchStageFromMap(object? s, RoutedEventArgs e) => LaunchCombat(_selectedMode, _selectedStageIndex);

    private void LaunchCombat(GameModeKind mode, int stageIndex)
    {
        _game.Audio.PlaySfx(CombatSfxId.UiConfirm, 0.8f, uiBus: true);
        HideAllPanels();
        GameViewportLayer.IsVisible = true;
        CombatHudLayer.IsVisible = true;
        _lastOverlayEvent = GameOverlayEventKind.None;

        _game.StartCombat(mode, stageIndex, _selectedHero, _selectedCompanions.ToArray(), showIntro: true);
        GameBlitzView.IsRunning = true;
        GameBlitzView.Focus();
    }

    // =========================================================================
    // LIVE COMBAT HUD TICK SYNC (Called smoothly on UI thread by BlitzView)
    // =========================================================================
    private void OnGameTicked(Blitz.Net.Game g)
    {
        if (!CombatHudLayer.IsVisible || !_game.IsInCombatMode) return;

        var hud = _game.Simulation.BuildHudSnapshot();

        // Update Top-Right Style Rank & Telemetry
        TxtHudStyleRank.Text = Localization.StyleRankLabel(hud.StyleRank);
        TxtHudFps.Text = $"{_game.Stats.Fps:0} FPS";
        TxtHudCombo.Text = $"{hud.ComboCount} HITS · SCORE {hud.Score:N0}";
        TxtHudStageMeta.Text = $"STG {hud.StageNumber} · WAVE {hud.WaveIndex}/{hud.TotalWaves} · {hud.Weather}";

        // Banner notification
        HudBannerBorder.IsVisible = hud.BannerTimer > 0f && !string.IsNullOrEmpty(hud.BannerNotification);
        if (HudBannerBorder.IsVisible) TxtHudBanner.Text = hud.BannerNotification;

        // Boss Multi-Phase Health Bar
        HudBossContainer.IsVisible = hud.Boss.Active;
        if (hud.Boss.Active)
        {
            TxtHudBossName.Text = hud.Boss.Title;
            TxtHudBossPhase.Text = $"FASE {hud.Boss.Phase}/{hud.Boss.MaxPhases}";
            BarHudBossHp.Width = 510.0 * Math.Clamp(hud.Boss.Hp / MathF.Max(1f, hud.Boss.MaxHp), 0f, 1f);
        }

        // Squad Portrait & HP/MP/ULT Bars
        HudSquadPanel.Children.Clear();
        for (int i = 0; i < hud.Squad.Length; i++)
        {
            var sh = hud.Squad[i];
            if (sh == null) continue;
            HudSquadPanel.Children.Add(BuildHudHeroCard(sh));
        }

        // Sync Interactive In-Game Overlays only when state changes!
        if (hud.OverlayEvent != _lastOverlayEvent)
        {
            _lastOverlayEvent = hud.OverlayEvent;
            SyncInGameOverlay(hud);
        }
    }

    private Control BuildHudHeroCard(HudHeroSnapshot sh)
    {
        bool ultReady = sh.UltimateGauge >= 100f;
        var card = new Border
        {
            Background = Brush.Parse("#D0130F1D"),
            BorderBrush = Brush.Parse(ultReady ? "#F2B705" : sh.IsPlayer ? "#66F2B705" : "#4438BDF8"),
            BorderThickness = new Thickness(ultReady ? 1.8 : 1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(8, 6)
        };
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("42,*"), ColumnSpacing = 8 };
        grid.Children.Add(new Border
        {
            Width = 42,
            Height = 42,
            CornerRadius = new CornerRadius(8),
            ClipToBounds = true,
            Child = new Image { Source = ArtCache.Get(HeroCatalog.Get(sh.HeroId).PortraitAsset), Stretch = Stretch.UniformToFill }
        });

        var info = new StackPanel { Spacing = 3 };
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        top.Children.Add(new TextBlock
        {
            Text = $"{(sh.IsPlayer ? "P1" : $"P{sh.Slot + 1}")} {sh.Name} Lv.{sh.Level}",
            FontSize = 11.5,
            FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#F6EFE2")
        });
        var hpTxt = new TextBlock
        {
            Text = sh.ActiveMount != MountId.None ? $"🐎 {MountCatalog.Get(sh.ActiveMount).Name}" : $"{sh.Hp:0}/{sh.MaxHp:0}",
            FontSize = 10.5,
            Foreground = Brush.Parse(sh.ActiveMount != MountId.None ? "#10B981" : "#B8AFA1")
        };
        Grid.SetColumn(hpTxt, 1);
        top.Children.Add(hpTxt);
        info.Children.Add(top);

        // HP bar with smooth lag-drain ghost bar
        double hpW = 240.0;
        var hpTrack = new Grid { Height = 8, Width = hpW, HorizontalAlignment = HorizontalAlignment.Left, Background = Brush.Parse("#33000000") };
        hpTrack.Children.Add(new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = hpW * Math.Clamp(sh.DisplayHp / MathF.Max(1f, sh.MaxHp), 0, 1), Background = Brush.Parse("#88F59E0B"), CornerRadius = new CornerRadius(3) });
        hpTrack.Children.Add(new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = hpW * Math.Clamp(sh.Hp / MathF.Max(1f, sh.MaxHp), 0, 1), Background = Brush.Parse("#E63946"), CornerRadius = new CornerRadius(3) });
        info.Children.Add(hpTrack);

        // MP + ULT dual strip
        var subGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 4 };
        var mpTrack = new Border { Height = 5, Background = Brush.Parse("#33000000"), CornerRadius = new CornerRadius(3) };
        mpTrack.Child = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 116 * Math.Clamp(sh.Mp / MathF.Max(1f, sh.MaxMp), 0, 1), Background = Brush.Parse("#38BDF8"), CornerRadius = new CornerRadius(3) };
        subGrid.Children.Add(mpTrack);

        var ultTrack = new Border { Height = 5, Background = Brush.Parse("#33000000"), CornerRadius = new CornerRadius(3) };
        ultTrack.Child = new Border { HorizontalAlignment = HorizontalAlignment.Left, Width = 116 * Math.Clamp(sh.UltimateGauge / 100f, 0, 1), Background = Brush.Parse(ultReady ? "#FDE047" : "#F2B705"), CornerRadius = new CornerRadius(3) };
        Grid.SetColumn(ultTrack, 1);
        subGrid.Children.Add(ultTrack);
        info.Children.Add(subGrid);

        Grid.SetColumn(info, 1);
        grid.Children.Add(info);
        card.Child = grid;
        return card;
    }

    private void SyncInGameOverlay(HudSnapshot hud)
    {
        InGameCutsceneOverlay.IsVisible = false;
        RelicDraftOverlay.IsVisible = false;

        if (hud.OverlayEvent == GameOverlayEventKind.None) return;

        if (hud.OverlayEvent == GameOverlayEventKind.RelicDraft && hud.PendingRelicChoices != null)
        {
            RelicDraftOverlay.IsVisible = true;
            RelicChoicesGrid.Children.Clear();
            for (int i = 0; i < hud.PendingRelicChoices.Length; i++)
            {
                var r = hud.PendingRelicChoices[i];
                int idx = i;
                var btn = new Button
                {
                    Margin = new Thickness(8),
                    Padding = new Thickness(16),
                    Width = 270,
                    CornerRadius = new CornerRadius(16),
                    Background = Brush.Parse("#EE1A1429"),
                    BorderBrush = Brush.Parse("#F2B705"),
                    BorderThickness = new Thickness(1.5),
                    Cursor = new Cursor(StandardCursorType.Hand)
                };
                var sp = new StackPanel { Spacing = 8 };
                sp.Children.Add(new TextBlock { Text = "✦ PUSAKA NUSANTARA", FontSize = 10, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F2B705") });
                sp.Children.Add(new TextBlock { Text = Localization.T(r.Name), FontSize = 18, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F6EFE2"), TextWrapping = TextWrapping.Wrap });
                sp.Children.Add(new TextBlock { Text = Localization.T(r.Effect), FontSize = 13, Foreground = Brush.Parse("#10B981"), TextWrapping = TextWrapping.Wrap });
                btn.Content = sp;
                btn.Click += (_, _) => _game.Simulation.SelectRelic(idx);
                RelicChoicesGrid.Children.Add(btn);
            }
            return;
        }

        InGameCutsceneOverlay.IsVisible = true;
        ImgCutsceneArt.Source = ArtCache.Get(hud.OverlayArtAsset);
        TxtCutsceneSpeaker.Text = string.IsNullOrEmpty(hud.OverlaySpeaker) ? "GARUDA KAPAK: LEGENDA NUSANTARA" : hud.OverlaySpeaker.ToUpperInvariant();
        TxtCutsceneTitle.Text = hud.OverlayTitle;
        TxtCutsceneMessage.Text = hud.OverlayMessage;

        BtnCutsceneSecondary.IsVisible = hud.OverlayEvent is GameOverlayEventKind.StageClear or GameOverlayEventKind.VictoryEnding or GameOverlayEventKind.GameOver;
        BtnCutscenePrimary.Content = hud.OverlayEvent switch
        {
            GameOverlayEventKind.StageClear => Localization.T("STAGE BERIKUTNYA ▶", "NEXT STAGE ▶"),
            GameOverlayEventKind.VictoryEnding => Localization.T("TONTON KREDIT SIDE-SCROLLING 🎬", "WATCH SIDE-SCROLLING CREDITS 🎬"),
            GameOverlayEventKind.GameOver => Localization.T("BANGKIT & COBA LAGI ↻", "RISE & RETRY ↻"),
            _ => Localization.T("LANJUT PERTEMPURAN ▶", "CONTINUE BATTLE ▶")
        };
    }

    private void OnCutscenePrimaryAction(object? s, RoutedEventArgs e)
    {
        var ev = _game.Simulation.OverlayEvent;
        if (ev is GameOverlayEventKind.StoryCutscene or GameOverlayEventKind.BossIntro or GameOverlayEventKind.BossPhaseTransform)
        {
            _game.Simulation.DismissOverlay();
            InGameCutsceneOverlay.IsVisible = false;
            _lastOverlayEvent = GameOverlayEventKind.None;
            GameBlitzView.Focus();
        }
        else if (ev == GameOverlayEventKind.StageClear)
        {
            InGameCutsceneOverlay.IsVisible = false;
            _lastOverlayEvent = GameOverlayEventKind.None;
            _game.Simulation.AdvanceToNextStage();
            GameBlitzView.Focus();
        }
        else if (ev == GameOverlayEventKind.VictoryEnding)
        {
            OnOpenCredits(null, e);
        }
        else if (ev == GameOverlayEventKind.GameOver)
        {
            InGameCutsceneOverlay.IsVisible = false;
            _lastOverlayEvent = GameOverlayEventKind.None;
            _game.Simulation.ResetStageWorld(showIntroCutscene: false);
            GameBlitzView.Focus();
        }
    }

    // =========================================================================
    // PAUSE & GRAPHICS SETTINGS
    // =========================================================================
    private void TogglePauseMenu()
    {
        if (!_game.IsInCombatMode) return;
        _game.Simulation.IsPaused = !_game.Simulation.IsPaused;
        PauseOverlay.IsVisible = _game.Simulation.IsPaused;
    }

    private void OnResumeGame(object? s, RoutedEventArgs e)
    {
        _game.Simulation.IsPaused = false;
        PauseOverlay.IsVisible = false;
        GameBlitzView.Focus();
    }

    private void OnRestartStage(object? s, RoutedEventArgs e)
    {
        _game.Simulation.IsPaused = false;
        PauseOverlay.IsVisible = false;
        _game.Simulation.ResetStageWorld(showIntroCutscene: false);
        GameBlitzView.Focus();
    }

    private void OnGraphicsSettingChanged(object? s, RoutedEventArgs e)
    {
        if (_game == null) return;
        _game.EnableDynamicLighting = ChkLighting.IsChecked == true;
        _game.EnablePostEffects = ChkPostFx.IsChecked == true;
        _game.EnableScanlines = ChkScanlines.IsChecked == true;
    }

    private void OnReturnFromGameToMenu(object? s, RoutedEventArgs e) => ShowTitleScreen();

    // =========================================================================
    // RPG ARMORY & UPGRADES
    // =========================================================================
    private void OnOpenUpgrades(object? s, RoutedEventArgs e)
    {
        HideAllPanels();
        UpgradesPanel.IsVisible = true;
        BuildUpgradesUi();
    }

    private void BuildUpgradesUi(string feedback = "")
    {
        TxtUpgradeGold.Text = $"🪙 {_game.Progression.Data.Gold:N0} {Localization.T("Emas", "Gold")}";
        UpgradeHeroList.Children.Clear();
        foreach (var h in HeroCatalog.All)
        {
            var p = _game.Progression.GetHero(h.Id);
            bool sel = h.Id == _upgradeHero;
            var btn = new Button
            {
                Classes = { "cta-glass" },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                BorderBrush = Brush.Parse(sel ? "#F2B705" : "#33FFFFFF"),
                Content = $"{h.Name}  ·  Lv.{p.Level}  ({p.SkillPoints} SP)"
            };
            var cid = h.Id;
            btn.Click += (_, _) => { _upgradeHero = cid; BuildUpgradesUi(); };
            UpgradeHeroList.Children.Add(btn);
        }

        var def = HeroCatalog.Get(_upgradeHero);
        var prog = _game.Progression.GetHero(_upgradeHero);
        ImgUpgradeHero.Source = ArtCache.Get(def.PortraitAsset);
        TxtUpgradeHeroName.Text = def.Name;
        TxtUpgradeHeroLevel.Text = $"Level {prog.Level} · XP {prog.Xp}/{RpgProgressionManager.XpRequiredForNextLevel(prog.Level)} · Skill Points: {prog.SkillPoints}";
        TxtUpgradeFeedback.Text = feedback;

        UpgradeRowsPanel.Children.Clear();
        (string Key, string Label, int Rank, string Desc)[] stats =
        [
            ("ATK", "⚔ Kekuatan Serangan (ATK)", prog.AttackRank, "+3.5 Base Attack per rank"),
            ("HP", "❤ Vitalitas Pendekar (HP)", prog.VitalityRank, "+18 Max HP per rank"),
            ("MP", "💧 Tenaga Dalam / Chi (MP)", prog.ChiRank, "+14 Max MP per rank"),
            ("SPD", "⚡ Kelincahan Langkah (SPD)", prog.AgilityRank, "+5.5 Move Speed per rank"),
            ("ULT", "🔥 Sumpah Garuda (ULT)", prog.UltimateRank, "+12% Ultimate Charge per rank")
        ];

        foreach (var st in stats)
        {
            int goldCost = 75 + st.Rank * 55;
            var row = new Border { Background = Brush.Parse("#1A1428"), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10) };
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 12 };
            var left = new StackPanel();
            left.Children.Add(new TextBlock { Text = $"{st.Label}  [Rank {st.Rank}/10]", FontWeight = FontWeight.Bold, FontSize = 14, Foreground = Brush.Parse("#F6EFE2") });
            left.Children.Add(new TextBlock { Text = st.Desc, FontSize = 12, Foreground = Brush.Parse("#B8AFA1") });
            g.Children.Add(left);

            var upgradeBtn = new Button
            {
                Classes = { "cta-primary" },
                Content = prog.SkillPoints > 0 ? "Upgrade (1 SP)" : $"Tempa ({goldCost} Emas)"
            };
            Grid.SetColumn(upgradeBtn, 2);
            var key = st.Key;
            upgradeBtn.Click += (_, _) =>
            {
                _game.Progression.TryUpgradeStat(_upgradeHero, key, out string msg);
                _game.Audio.PlaySfx(CombatSfxId.PickupGold, 0.7f, uiBus: true);
                BuildUpgradesUi(msg);
            };
            g.Children.Add(upgradeBtn);
            row.Child = g;
            UpgradeRowsPanel.Children.Add(row);
        }
    }

    // =========================================================================
    // ENSIKLOPEDIA / BESTIARY NUSANTARA
    // =========================================================================
    private void OnOpenBestiary(object? s, RoutedEventArgs e)
    {
        HideAllPanels();
        BestiaryPanel.IsVisible = true;
        PopulateBestiary("HEROES");
    }

    private void OnBestiaryTabHeroes(object? s, RoutedEventArgs e) => PopulateBestiary("HEROES");
    private void OnBestiaryTabMounts(object? s, RoutedEventArgs e) => PopulateBestiary("MOUNTS");
    private void OnBestiaryTabGaib(object? s, RoutedEventArgs e) => PopulateBestiary("GAIB");
    private void OnBestiaryTabMitologi(object? s, RoutedEventArgs e) => PopulateBestiary("MITOLOGI");
    private void OnBestiaryTabModern(object? s, RoutedEventArgs e) => PopulateBestiary("MODERN");

    private void PopulateBestiary(string tab)
    {
        BestiaryCardsPanel.Children.Clear();
        if (tab == "HEROES")
        {
            foreach (var h in HeroCatalog.All)
                BestiaryCardsPanel.Children.Add(MakeBestiaryCard(h.Name, $"{Localization.T(h.Role)} · {Localization.T(h.Weapon)}", Localization.T(h.Lore), $"HP {h.BaseHp:0} | ATK {h.BaseAttack:0} | SPD {h.MoveSpeed:0}", h.PortraitAsset, "#F2B705"));
        }
        else if (tab == "MOUNTS")
        {
            foreach (var m in MountCatalog.All)
                BestiaryCardsPanel.Children.Add(MakeBestiaryCard(m.Name, Localization.T(m.Subtitle), Localization.T(m.Lore), $"HP {m.MaxHp:0} | ATK {m.AttackDamage:0} | {Localization.T(m.AttackName)}", "title_keyart.png", "#10B981"));
        }
        else
        {
            foreach (var en in EnemyCatalog.All)
            {
                bool match = tab switch
                {
                    "GAIB" => en.Category == EnemyCategory.MakhlukGaib,
                    "MITOLOGI" => en.Category == EnemyCategory.Mitologi,
                    _ => en.Category is EnemyCategory.MusuhModern or EnemyCategory.FinalBoss
                };
                if (!match) continue;
                string art = en.Id == EnemyId.MaharajaKalaNaga ? "story_kalanaga.png" : "story_rift.png";
                BestiaryCardsPanel.Children.Add(MakeBestiaryCard(en.Name, $"{en.Category} · {en.AiPattern}", Localization.T(en.Lore), $"HP {en.BaseHp:0} | ATK {en.BaseAttack:0} | XP {en.XpReward}", art, en.Id == EnemyId.MaharajaKalaNaga ? "#E63946" : "#C084FC"));
            }
        }
    }

    private static Control MakeBestiaryCard(string title, string sub, string lore, string stats, string art, string hex)
    {
        var outer = new Border { Classes = { "bezel-outer" }, Width = 292, Margin = new Thickness(8) };
        var inner = new Border { Classes = { "bezel-inner" }, Padding = new Thickness(12) };
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(new Border
        {
            Height = 116,
            CornerRadius = new CornerRadius(10),
            ClipToBounds = true,
            Child = new Image { Source = ArtCache.Get(art), Stretch = Stretch.UniformToFill }
        });
        sp.Children.Add(new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#F6EFE2") });
        sp.Children.Add(new TextBlock { Text = sub, FontSize = 11.5, FontWeight = FontWeight.Bold, Foreground = Brush.Parse(hex) });
        sp.Children.Add(new TextBlock { Text = lore, FontSize = 12, Foreground = Brush.Parse("#B8AFA1"), TextWrapping = TextWrapping.Wrap, Height = 58 });
        sp.Children.Add(new TextBlock { Text = stats, FontSize = 11, Foreground = Brush.Parse("#F2B705") });
        inner.Child = sp;
        outer.Child = inner;
        return outer;
    }

    // =========================================================================
    // 4-PLAYER CO-OP LAN / SQUAD LOBBY
    // =========================================================================
    private void OnOpenCoopLobby(object? s, RoutedEventArgs e)
    {
        HideAllPanels();
        CoopLobbyPanel.IsVisible = true;
        RefreshCoopRoster();
    }

    private void OnHostCoop(object? s, RoutedEventArgs e)
    {
        int port = int.TryParse(TxtCoopPort.Text, out int p) ? p : 7777;
        try
        {
            _game.CoopSession.StartHost(port, TxtCoopName.Text ?? "Host", _selectedHero);
        }
        catch (Exception ex)
        {
            TxtCoopStatus.Text = $"UDP Bind Info: {ex.Message}";
            return;
        }
        RefreshCoopRoster();
    }

    private void OnJoinCoop(object? s, RoutedEventArgs e)
    {
        int port = int.TryParse(TxtCoopPort.Text, out int p) ? p : 7777;
        try
        {
            _game.CoopSession.ConnectClient(TxtCoopHostIp.Text ?? "127.0.0.1", port, TxtCoopName.Text ?? "Client", _selectedHero);
        }
        catch (Exception ex)
        {
            TxtCoopStatus.Text = $"Connect Info: {ex.Message}";
            return;
        }
        RefreshCoopRoster();
    }

    private void OnStopCoop(object? s, RoutedEventArgs e)
    {
        _game.CoopSession.Stop();
        RefreshCoopRoster();
    }

    private void RefreshCoopRoster()
    {
        TxtCoopStatus.Text = _game.CoopSession.StatusMessage;
        CoopRosterPanel.Children.Clear();
        var peers = _game.CoopSession.Peers.ToList();
        for (int slot = 0; slot < 4; slot++)
        {
            var peer = peers.FirstOrDefault(p => p.Slot == slot);
            string label = peer != null
                ? $"SLOT P{slot + 1} · {peer.PlayerName} ({HeroCatalog.Get(peer.Hero).Name}) [ONLINE]"
                : slot == 0
                    ? $"SLOT P1 · Local Leader ({HeroCatalog.Get(_selectedHero).Name}) [READY]"
                    : $"SLOT P{slot + 1} · AI Companion ({HeroCatalog.Get((HeroId)((((int)_selectedHero) + slot) % 5)).Name}) [AUTO-FILL]";
            CoopRosterPanel.Children.Add(new Border
            {
                Background = Brush.Parse("#1C162B"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10),
                Child = new TextBlock { Text = label, FontSize = 13, Foreground = Brush.Parse(peer != null || slot == 0 ? "#F2B705" : "#B8AFA1") }
            });
        }
    }

    private void OnLaunchCoopBattle(object? s, RoutedEventArgs e)
    {
        HeroId[] fullSquad = HeroCatalog.All.Where(h => h.Id != _selectedHero).Take(3).Select(h => h.Id).ToArray();
        _selectedCompanions.Clear();
        _selectedCompanions.AddRange(fullSquad);
        LaunchCombat(GameModeKind.CoopMultiplayer, _selectedStageIndex);
    }

    // =========================================================================
    // LIVE SIDE-SCROLLING CREDITS (Ariana Mischa Fadhila — Syubadubin Studios)
    // =========================================================================
    private void OnOpenCredits(object? s, RoutedEventArgs e)
    {
        HideAllPanels();
        GameViewportLayer.IsVisible = true;
        BtnExitCredits.IsVisible = true;
        _game.StartSideScrollingCredits();
        GameBlitzView.IsRunning = true;
        GameBlitzView.Focus();
    }

    // =========================================================================
    // AUTOMATED REAL UI SCREENSHOT CAPTURE (--capture-screenshots)
    // =========================================================================
    public async Task RunAutomatedUiScreenshotCaptureAsync(string outDir)
    {
        Directory.CreateDirectory(outDir);
        await Task.Delay(350);

        // 1. Title Screen
        ShowTitleScreen();
        await CaptureCurrentWindowAsync(Path.Combine(outDir, "ui_title.png"));

        // 2. Animated Opening Story Cinematic
        OnStartStoryIntro(null, null!);
        _storySlideElapsed = 3.2f;
        OnStoryCinemaTick(null, EventArgs.Empty);
        await CaptureCurrentWindowAsync(Path.Combine(outDir, "ui_story_cinematic.png"));
        _storyTimer.Stop();

        // 3. Hero Select & Squad Screen
        _selectedHero = HeroId.WiroSableng;
        OnOpenHeroSelect(null, null!);
        await CaptureCurrentWindowAsync(Path.Combine(outDir, "ui_hero_select.png"));

        // 4. Interactive Nusantara Archipelago Stage Map
        _selectedStageIndex = 9; // Istana Kegelapan
        OnOpenStageMap(null, null!);
        await CaptureCurrentWindowAsync(Path.Combine(outDir, "ui_stage_map.png"));

        // 5. Full Live Avalonia HUD + BlitzView Gameplay Composite!
        _selectedHero = HeroId.WiroSableng;
        _selectedCompanions.Clear();
        _selectedCompanions.AddRange([HeroId.JoniStm, HeroId.Gaban]);
        LaunchCombat(GameModeKind.StoryCampaign, stageIndex: 9);
        _game.Simulation.DismissOverlay();
        InGameCutsceneOverlay.IsVisible = false;
        _lastOverlayEvent = GameOverlayEventKind.None;
        _game.Simulation.SpawnMount(MountId.GarudaMuda, 190f, 290f);
        var boss = _game.Simulation.SpawnEnemy(EnemyId.MaharajaKalaNaga, 465f, 255f, isBoss: true);
        ref var bec = ref _game.Simulation.World.Get<GarudaKapak.Core.Ecs.EnemyComponent>(boss);
        bec.BossPhase = 3;
        for (int f = 0; f < 25; f++)
        {
            _game.Tick(1.0 / 60.0);
        }
        OnGameTicked(_game);
        await CaptureCurrentWindowAsync(Path.Combine(outDir, "ui_gameplay_hud.png"));
        GameBlitzView.IsRunning = false;
    }

    private async Task CaptureCurrentWindowAsync(string filePath)
    {
        int cw = Math.Max(1280, (int)RootGrid.Bounds.Width);
        int ch = Math.Max(720, (int)RootGrid.Bounds.Height);
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            RootGrid.Measure(new Size(cw, ch));
            RootGrid.Arrange(new Rect(0, 0, cw, ch));
            RootGrid.UpdateLayout();
        });
        await Task.Delay(250);

        var pixelSize = new PixelSize(cw, ch);
        using var rtb = new RenderTargetBitmap(pixelSize, new Vector(96, 96));
        rtb.Render(RootGrid);
        rtb.Save(filePath);
    }
}
