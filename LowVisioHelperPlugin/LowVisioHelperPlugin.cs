using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Hearthstone_Deck_Tracker.API;
using Hearthstone_Deck_Tracker.Controls;
using Hearthstone_Deck_Tracker.Plugins;
using Hearthstone_Deck_Tracker.Windows;
using HearthDb.Enums;

namespace LowVisioHelperPlugin
{
    public class LowVisioHelperPlugin : IPlugin
    {
        // Atalho global: funciona com o Hearthstone em foco.
        private const int HotkeyId = 0x4C56;
        private const uint VkF8 = 0x77;
        private const uint ModNoRepeat = 0x4000;
        private const int WmHotkey = 0x0312;

        private const double CardScale = 1.8;
        private const double CircleSpacing = 42;
        private const double CircleWidth = 36;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // Os elementos da tela são criados uma vez e reaproveitados.
        private readonly List<TextBlock> _circleTexts = new List<TextBlock>();
        private readonly List<Border> _circles = new List<Border>();
        private readonly List<CardSlot> _cardSlots = new List<CardSlot>();
        private StackPanel _cardRow;
        private Border _cardPanel;

        private MenuItem _menuItem;
        private HwndSource _hotkeyWindow;
        private SpeechSynthesizer _voice;

        public string Name => "Low Vision Helper";
        public string Description => "Helps people with low vision and low visual acuity see core things in the game. F8 reads the opponent's health and deck size aloud.";
        public string ButtonText => "Testar voz (F8)";
        public string Author => "vRestrita";
        public Version Version => new Version(1, 1, 0);

        public MenuItem MenuItem => _menuItem;

        private class CardSlot
        {
            public StackPanel Root;
            public CardMarker Marker;
        }

        public void OnLoad()
        {
            _menuItem = new MenuItem { Header = "Low Vision Helper: ler oponente (F8)" };
            _menuItem.Click += OnMenuClick;

            CreateVoice();
            CreateCircles();
            CreateCardPanel();
            RegisterSpeakHotkey();
        }

        public void OnUnload()
        {
            if (_menuItem != null)
                _menuItem.Click -= OnMenuClick;

            if (_hotkeyWindow != null)
            {
                UnregisterHotKey(_hotkeyWindow.Handle, HotkeyId);
                _hotkeyWindow.RemoveHook(HotkeyHook);
                _hotkeyWindow.Dispose();
                _hotkeyWindow = null;
            }

            _voice?.Dispose();
            _voice = null;

            foreach (var circle in _circles)
                Core.OverlayCanvas.Children.Remove(circle);
            _circles.Clear();
            _circleTexts.Clear();

            if (_cardPanel != null)
                Core.OverlayCanvas.Children.Remove(_cardPanel);
            _cardSlots.Clear();
            _cardRow = null;
            _cardPanel = null;
        }

        // O HDT chama este método várias vezes por segundo: aqui só se atualiza, nunca se cria do zero.
        public void OnUpdate()
        {
            try
            {
                if (Core.Game == null || Core.Game.IsInMenu || Core.OverlayWindow == null)
                {
                    HideAll();
                    return;
                }

                UpdateCardPanel();
                UpdateCircles();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LowVisioHelperPlugin] Error: {ex.Message}");
            }
        }

        public void OnButtonPress()
        {
            SpeakOpponent();
        }

        private void OnMenuClick(object sender, RoutedEventArgs e) => SpeakOpponent();

        // ---------- Fala ----------

        private void CreateVoice()
        {
            try
            {
                _voice = new SpeechSynthesizer { Rate = 2 };
                _voice.SetOutputToDefaultAudioDevice();
                // Se não houver voz em português instalada, fica a voz padrão do Windows.
                _voice.SelectVoiceByHints(VoiceGender.NotSet, VoiceAge.NotSet, 0, new CultureInfo("pt-BR"));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LowVisioHelperPlugin] Voice error: {ex.Message}");
            }
        }

        private void RegisterSpeakHotkey()
        {
            _hotkeyWindow = new HwndSource(new HwndSourceParameters("LowVisionHelperHotkey") { Width = 0, Height = 0, WindowStyle = 0 });
            _hotkeyWindow.AddHook(HotkeyHook);

            if (!RegisterHotKey(_hotkeyWindow.Handle, HotkeyId, ModNoRepeat, VkF8))
                System.Diagnostics.Debug.WriteLine("[LowVisioHelperPlugin] F8 is already in use by another program.");
        }

        private IntPtr HotkeyHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
            {
                SpeakOpponent();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void SpeakOpponent()
        {
            if (_voice == null) return;

            try
            {
                var health = GetOpponentHealth();
                var text = health == null || Core.Game.IsInMenu
                    ? "Nenhuma partida em andamento."
                    : $"Vida do oponente: {health}. Cartas no deck: {Core.Game.Opponent.DeckCount}.";

                _voice.SpeakAsyncCancelAll();
                _voice.SpeakAsync(text);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LowVisioHelperPlugin] Speak error: {ex.Message}");
            }
        }

        // Vida atual (já descontado o dano) mais armadura.
        private int? GetOpponentHealth()
        {
            var hero = Core.Game?.Opponent?.Board?.FirstOrDefault(x => x?.IsHero == true);
            if (hero == null) return null;

            return hero.GetTag(GameTag.HEALTH) - hero.GetTag(GameTag.DAMAGE) + hero.GetTag(GameTag.ARMOR);
        }

        // ---------- Círculos: deck do oponente, seu deck, vida do oponente ----------

        private void CreateCircles()
        {
            foreach (var color in new[] { Brushes.Gold, Brushes.Gold, Brushes.Red })
            {
                var text = new TextBlock
                {
                    Foreground = Brushes.White,
                    FontSize = 26,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                };
                var circle = new Border
                {
                    Width = 32,
                    Height = 32,
                    Background = color,
                    CornerRadius = new CornerRadius(14),
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    Child = text,
                    Visibility = Visibility.Hidden
                };
                _circleTexts.Add(text);
                _circles.Add(circle);
                Core.OverlayCanvas.Children.Add(circle);
            }
        }

        private void UpdateCircles()
        {
            var health = GetOpponentHealth();
            if (health == null || _circles.Count == 0)
            {
                SetCirclesVisibility(Visibility.Hidden);
                return;
            }

            var values = new[] { Core.Game.Opponent.DeckCount, Core.Game.Player.DeckCount, health.Value };

            double totalWidth = values.Length * CircleWidth + (values.Length - 1) * (CircleSpacing - CircleWidth);
            double startX = (Core.OverlayWindow.Width - totalWidth) / 2;
            double top = Core.OverlayWindow.Height - 500;

            for (int i = 0; i < values.Length; i++)
            {
                _circleTexts[i].Text = values[i].ToString();
                _circles[i].Visibility = Visibility.Visible;
                Canvas.SetLeft(_circles[i], startX + i * CircleSpacing);
                Canvas.SetTop(_circles[i], top);
            }
        }

        // ---------- Card count ----------

        private void CreateCardPanel()
        {
            _cardRow = new StackPanel { Orientation = Orientation.Horizontal };
            _cardPanel = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(220, 16, 16, 20)),
                BorderBrush = Brushes.Gold,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(8),
                Child = _cardRow,
                Visibility = Visibility.Hidden,
                IsHitTestVisible = false
            };
            Core.OverlayCanvas.Children.Add(_cardPanel);
        }

        private CardSlot CreateCardSlot(int position)
        {
            var marker = new CardMarker();
            var scaled = new Grid { LayoutTransform = new ScaleTransform(CardScale, CardScale) };
            scaled.Children.Add(marker);

            var root = new StackPanel { Margin = new Thickness(5, 0, 5, 0) };
            root.Children.Add(scaled);
            // Posição da carta na mão, da esquerda para a direita.
            root.Children.Add(new TextBlock
            {
                Text = position.ToString(),
                Foreground = Brushes.White,
                FontSize = 22,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            });

            _cardRow.Children.Add(root);
            return new CardSlot { Root = root, Marker = marker };
        }

        private void UpdateCardPanel()
        {
            if (_cardPanel == null) return;

            var originals = GetCardMarks(Core.OverlayWindow);
            if (originals == null)
            {
                _cardPanel.Visibility = Visibility.Hidden;
                return;
            }

            while (_cardSlots.Count < originals.Count)
                _cardSlots.Add(CreateCardSlot(_cardSlots.Count + 1));

            var anyVisible = false;
            for (int i = 0; i < _cardSlots.Count; i++)
            {
                var visible = i < originals.Count && originals[i].Visibility == Visibility.Visible;
                _cardSlots[i].Root.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (!visible) continue;

                CopyCardMark(originals[i], _cardSlots[i].Marker);
                anyVisible = true;
            }

            _cardPanel.Visibility = anyVisible ? Visibility.Visible : Visibility.Hidden;
            if (!anyVisible) return;

            _cardPanel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(_cardPanel, (Core.OverlayWindow.Width - _cardPanel.DesiredSize.Width) / 2);
            Canvas.SetTop(_cardPanel, (Core.OverlayWindow.Height / 2 - 17) * 0.7);
        }

        private static List<CardMarker> GetCardMarks(OverlayWindow overlay)
        {
            var field = overlay.GetType().GetField("_cardMarks",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return field?.GetValue(overlay) as List<CardMarker>;
        }

        private static void CopyCardMark(CardMarker original, CardMarker copy)
        {
            copy.Width = original.Width;
            copy.Height = original.Height;
            copy.Background = original.Background;
            copy.BorderBrush = original.BorderBrush;
            copy.BorderThickness = original.BorderThickness;
            copy.Opacity = original.Opacity;
            copy.Icon = original.Icon;
            copy.SourceCardBitmap = original.SourceCardBitmap;
            copy.CostReductionVisibility = original.CostReductionVisibility;
            copy.CostReduction = original.CostReduction;
            copy.ScaleTransform = original.ScaleTransform;
            copy.ZonePosition = original.ZonePosition;
            copy.CardAge = original.CardAge;
        }

        // ---------- Geral ----------

        private void HideAll()
        {
            SetCirclesVisibility(Visibility.Hidden);
            if (_cardPanel != null)
                _cardPanel.Visibility = Visibility.Hidden;
        }

        private void SetCirclesVisibility(Visibility visibility)
        {
            foreach (var circle in _circles)
                circle.Visibility = visibility;
        }
    }
}
