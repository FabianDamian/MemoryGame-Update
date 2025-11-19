using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;

namespace MemoryGame
{
    public partial class MainWindow : Window
    {
        Button firstCard = null;
        Button secondCard = null;

        bool canClick = true;
        int moves = 0;
        int matched = 0;

        List<string> images;

        public MainWindow()
        {
            InitializeComponent();
            StartGame();
        }

        private void StartGame()
        {
            Board.Children.Clear();
            moves = 0;
            matched = 0;
            MovesText.Text = "0";
            WinScreen.Visibility = Visibility.Hidden;

            canClick = true;
            firstCard = null;
            secondCard = null;

            // Pobierz obrazy z folderu "images"
            string imagesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "images");

            if (!Directory.Exists(imagesPath))
            {
                MessageBox.Show($"Nie znaleziono folderu z obrazami: {imagesPath}", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Pobierz pliki obrazów (jpg, png, jfif)
            images = Directory.GetFiles(imagesPath)
                .Where(f => f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                         || f.EndsWith(".jfif", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (images.Count < 8)
            {
                MessageBox.Show("Potrzebujesz co najmniej 8 zdjęć (8 par) w folderze images.", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Weź tylko pierwsze 8 zdjęć (8 par)
            images = images.Take(8).ToList();

            // Duplikuj obrazy, by mieć pary
            var pairedImages = new List<string>();
            foreach (var img in images)
            {
                pairedImages.Add(img);
                pairedImages.Add(img);
            }

            // Tasuj listę kart
            Random rand = new Random();
            var shuffled = pairedImages.OrderBy(x => rand.Next()).ToList();

            // Twórz przyciski kart i dodaj do planszy
            foreach (var imgPath in shuffled)
            {
                Button card = new Button();
                card.Style = (Style)FindResource("CardStyle");

                card.Tag = imgPath;
                card.Content = null;

                card.Background = new SolidColorBrush(Color.FromRgb(60, 60, 90));
                card.Click += Card_Click;

                Board.Children.Add(card);
            }
        }

        private async void Card_Click(object sender, RoutedEventArgs e)
        {
            if (!canClick) return;

            Button clicked = sender as Button;

            if (clicked.Content != null) return; // karta już odwrócona

            await Flip(clicked, true);

            if (firstCard == null)
            {
                firstCard = clicked;
                return;
            }

            secondCard = clicked;
            canClick = false;

            moves++;
            MovesText.Text = moves.ToString();

            if (firstCard.Tag.ToString() == secondCard.Tag.ToString())
            {
                matched++;

                PlayFlash(firstCard);
                PlayFlash(secondCard);

                firstCard = null;
                secondCard = null;
                canClick = true;

                if (matched == images.Count) // images.Count to liczba unikalnych zdjęć, więc pary to images.Count
                    ShowWinAnimation();

                return;
            }

            await Task.Delay(600);

            await Flip(firstCard, false);
            await Flip(secondCard, false);

            firstCard = null;
            secondCard = null;
            canClick = true;
        }

        private async Task Flip(Button card, bool show)
        {
            await Task.Delay(150);

            if (show)
            {
                Image img = new Image();
                img.Source = new BitmapImage(new Uri(card.Tag.ToString(), UriKind.Absolute));
                img.Stretch = Stretch.Uniform;

                card.Content = img;
                card.Background = new SolidColorBrush(Color.FromRgb(255, 150, 50));
            }
            else
            {
                card.Content = null;
                card.Background = new SolidColorBrush(Color.FromRgb(60, 60, 90));
            }
        }

        private void PlayFlash(Button card)
        {
            Storyboard flash = (Storyboard)FindResource("FlashEffect");
            Border border = (Border)card.Template.FindName("Border", card);

            flash.Begin(border);
        }

        private void ShowWinAnimation()
        {
            WinScreen.Visibility = Visibility.Visible;
            WinText.Text = $"🏆 WYGRAŁEŚ!\nWykonałeś {moves} ruchów";

            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(500));
            WinText.BeginAnimation(OpacityProperty, fade);

            DoubleAnimation pulse = new DoubleAnimation(1, 1.2,
                TimeSpan.FromMilliseconds(700))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };

            WinText.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
            WinText.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);

            canClick = false;
        }

        private void Restart_Click(object sender, RoutedEventArgs e)
        {
            StartGame();
        }
    }
}
