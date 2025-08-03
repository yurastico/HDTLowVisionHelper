using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Hearthstone_Deck_Tracker.Plugins;
using Hearthstone_Deck_Tracker.API;
using Hearthstone_Deck_Tracker.Controls;
using Hearthstone_Deck_Tracker.Windows;
using Hearthstone_Deck_Tracker.Stats;
using System.Linq;

namespace LowVisioHelperPlugin
{
 
    public class LowVisioHelperPlugin : IPlugin
    {
        private bool _isEnabled = true;
        private MenuItem _menuItem;
        private List<Border> _infoCircles = new List<Border>();
        private Point _customOffset = new Point(0, 0);
    

        public string Name => "Low Vision Helper";
        public string Description => "Helps people with low vision and low visual acuity see core things in the game.";
        public string ButtonText => "do nothing.";
        public string Author => "vRestrita";
        public Version Version => new Version(1, 0, 0);

        public MenuItem MenuItem => _menuItem;
        
        public void OnLoad()
        {
            _clonedCardMarkers = new List<CardMarker>();
     
            _menuItem = new MenuItem();
            GameEvents.OnOpponentDraw.Add(OnUpdate);
            GameEvents.OnInMenu.Add(HideCircles);
            
           
      
           
            
        }

        private void UpdateCircles()
        {

            if (_infoCircles == null) return;

            if (Core.Game == null || Core.Game.Player == null || Core.Game.Opponent == null || Core.OverlayWindow == null)
                return;

            var player = Core.Game.Player;
            var opp = Core.Game.Opponent;

            var hero = opp.Board?.FirstOrDefault(x => x?.IsHero == true);
            if (hero == null)
                return;

            try
            {
                // Remove existing
                foreach (var circle in _infoCircles)
                    Core.OverlayCanvas.Children.Remove(circle);
                _infoCircles.Clear();

             
                var fullHealth = hero.Health + hero.GetTag(HearthDb.Enums.GameTag.ARMOR);


                var infoList = new List<(string Text, Brush Color)>
                {
               
                                    // Opponent mana
                    (opp.DeckCount.ToString(), Brushes.Gold),                       // Opponent deck
                    (player.DeckCount.ToString(), Brushes.Gold),                    // Player deck
                    ((fullHealth).ToString(), Brushes.Red)   // Opponent HP + Armor
            };

                double spacing = 42;
                double circleWidth = 36;

                double totalWidth = infoList.Count * circleWidth + (infoList.Count - 1) * (spacing - circleWidth);
                double startX = (Core.OverlayWindow.Width - totalWidth) / 2;
                double baseY = Core.OverlayWindow.Height - 500; // Distance from bottom

                for (int i = 0; i < infoList.Count; i++)
                {
                    var (text, color) = infoList[i];
                    var circle = CreateInfoCircle(text, color);

                    if (circle == null) return;

                    _infoCircles.Add(circle);
                    Core.OverlayCanvas.Children.Add(circle);

                    double x = startX + i * spacing;
                    Canvas.SetLeft(circle, x);
                    Canvas.SetTop(circle, baseY);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LowVisioHelperPlugin] UpdateCircles error: {ex.Message}");
            }


        }



        public void OnUnload()
        {
           
        }



        private void HideCircles()
        {
            foreach (Border circle in _infoCircles) {
                circle.Visibility = Visibility.Hidden;

            }
        }
     

        public void OnUpdate()
        {
            UpdateOurCardMarks();
            UpdateCircles();
        }

        private List<CardMarker> _clonedCardMarkers;

        private void UpdateOurCardMarks()
        {
            try
            {
                var overlay = Core.OverlayWindow;
                if (overlay == null) return;

                var originalCardMarks = GetCardMarks(overlay);
                if (originalCardMarks == null || originalCardMarks.Count == 0) return;

            
              
                    foreach (var existing in _clonedCardMarkers)
                        Core.OverlayCanvas.Children.Remove(existing); // Remove old ones

                    _clonedCardMarkers.Clear();

                    foreach (var cardMark in originalCardMarks)
                    {
                        var clone = CloneCardMark(cardMark);
                        _clonedCardMarkers.Add(clone);
                        Core.OverlayCanvas.Children.Add(clone);
                    }
                

                var positions = CalculatePositions(overlay.Width, overlay.Height, _clonedCardMarkers.Count);

                for (int i = 0; i < _clonedCardMarkers.Count && i < positions.Count; i++)
                {
                    
                    Canvas.SetLeft(_clonedCardMarkers[i], positions[i].X);
                    Canvas.SetTop(_clonedCardMarkers[i], positions[i].Y * 0.7);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[LowVisioHelperPlugin] Error: {ex.Message}");
            }
        }

     

     

        private List<Point> CalculatePositions(double overlayWidth, double overlayHeight, int cardMarkCount)
        {
            var positions = new List<Point>();
            double cardMarkWidth = 36;
            double cardMarkHeight = 34;
            double spacing = 10;


            // Horizontal line in center
            double totalWidth = (cardMarkCount * cardMarkWidth) + ((cardMarkCount - 1) * spacing);
             double startX = (overlayWidth / 2) - (totalWidth / 2);
                    double centerY = overlayHeight / 2;
                    
                    for (int i = 0; i < cardMarkCount; i++)
                    {
                        double x = startX + (i * (cardMarkWidth + spacing));
                        double y = centerY - (cardMarkHeight / 2);
                        positions.Add(new Point(x, y));
                    }

            return positions;
        }

        private List<CardMarker> GetCardMarks(OverlayWindow overlay)
        {
            try
            {
                var cardMarksField = overlay.GetType().GetField("_cardMarks", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                return cardMarksField?.GetValue(overlay) as List<CardMarker>;



            }
            catch
            {
                return null;
            }
        }


        private CardMarker CloneCardMark(CardMarker original)
        {
            return new CardMarker
            {
                Visibility = original.Visibility,
                Width = original.Width,
                Height = original.Height,
                Background = original.Background,
                BorderBrush = original.BorderBrush,
                BorderThickness = original.BorderThickness,
                Opacity = original.Opacity,
                Icon = original.Icon,
                SourceCardBitmap = original.SourceCardBitmap,
                CostReductionVisibility = original.CostReductionVisibility,
                CostReduction = original.CostReduction,
                ScaleTransform = original.ScaleTransform,
                ZonePosition = original.ZonePosition,
                CardAge = original.CardAge,
                // Add other properties if needed
            };
        }

        private Border CreateInfoCircle(string text, Brush background)
        {
            return new Border
            {
                Width = 32,
                Height = 32,
                Background = background,
                CornerRadius = new CornerRadius(14),
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Child = new TextBlock
                {
                    Text = text,
                    Foreground = Brushes.White,
                    FontSize = 26,
                    FontWeight = FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    TextAlignment = TextAlignment.Center
                }
            };
        }

        public void OnButtonPress()
        {
            
        }
    }
} 