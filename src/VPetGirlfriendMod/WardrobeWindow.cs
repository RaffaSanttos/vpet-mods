using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Panuon.WPF.UI;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPetGirlfriendMod;

public class WardrobeWindow : WindowX
{
    private readonly IMainWindow _mw;

    public WardrobeWindow(IMainWindow mw)
    {
        _mw = mw;
        Title = "👗 Guarda-Roupa - Escolha o Look";
        Width = 620;
        Height = 490;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        Background = new SolidColorBrush(Color.FromRgb(30, 30, 35));

        var rootGrid = new Grid { Margin = new Thickness(15) };
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var header = new TextBlock
        {
            Text = "Escolha a roupa / aparência para ela:",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            Margin = new Thickness(0, 0, 0, 15)
        };
        Grid.SetRow(header, 0);
        rootGrid.Children.Add(header);

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetRow(scroll, 1);

        var wrapPanel = new WrapPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        scroll.Content = wrapPanel;
        rootGrid.Children.Add(scroll);

        Content = rootGrid;

        LoadOutfits(wrapPanel);
    }

    private void LoadOutfits(WrapPanel panel)
    {
        string modPetDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "mod", "VPetGirlfriendMod", "pet");
        if (!Directory.Exists(modPetDir)) return;

        var dirs = Directory.GetDirectories(modPetDir);
        foreach (var dir in dirs)
        {
            string outfitKey = Path.GetFileName(dir);
            string previewPath = Path.Combine(dir, "preview.png");
            if (!File.Exists(previewPath))
            {
                var firstPng = Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories).FirstOrDefault();
                if (firstPng != null) previewPath = firstPng;
            }

            string displayName = outfitKey;
            string lpsPath = Path.Combine(modPetDir, outfitKey + ".lps");
            if (File.Exists(lpsPath))
            {
                var lines = File.ReadAllLines(lpsPath);
                var petLine = lines.FirstOrDefault(l => l.StartsWith("pet#"));
                if (petLine != null)
                {
                    var parts = petLine.Split(':');
                    var firstPart = parts[0];
                    if (firstPart.Contains('#'))
                    {
                        displayName = firstPart.Split('#')[1];
                    }
                }
            }

            var card = CreateOutfitCard(outfitKey, displayName, previewPath);
            panel.Children.Add(card);
        }
    }

    private Border CreateOutfitCard(string outfitKey, string displayName, string previewPath)
    {
        var border = new Border
        {
            Width = 170,
            Height = 210,
            Margin = new Thickness(8),
            Background = new SolidColorBrush(Color.FromRgb(45, 45, 52)),
            CornerRadius = new CornerRadius(10),
            BorderBrush = new SolidColorBrush(Color.FromRgb(70, 70, 80)),
            BorderThickness = new Thickness(1.5),
            Cursor = System.Windows.Input.Cursors.Hand
        };

        var stack = new StackPanel { Margin = new Thickness(8) };

        var img = new Image
        {
            Width = 120,
            Height = 135,
            Stretch = Stretch.Uniform,
            Margin = new Thickness(0, 0, 0, 8)
        };

        if (File.Exists(previewPath))
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(previewPath, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                img.Source = bmp;
            }
            catch { }
        }

        var label = new TextBlock
        {
            Text = displayName,
            FontSize = 13,
            FontWeight = FontWeights.SemiBold,
            Foreground = Brushes.White,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxHeight = 35
        };

        stack.Children.Add(img);
        stack.Children.Add(label);
        border.Child = stack;

        border.MouseEnter += (s, e) =>
        {
            border.Background = new SolidColorBrush(Color.FromRgb(60, 60, 72));
            border.BorderBrush = new SolidColorBrush(Color.FromRgb(255, 140, 170));
        };
        border.MouseLeave += (s, e) =>
        {
            border.Background = new SolidColorBrush(Color.FromRgb(45, 45, 52));
            border.BorderBrush = new SolidColorBrush(Color.FromRgb(70, 70, 80));
        };

        border.MouseLeftButtonUp += (s, e) =>
        {
            ApplyOutfit(displayName);
        };

        return border;
    }

    private void ApplyOutfit(string petName)
    {
        try
        {
            var petLoader = _mw.Pets.FirstOrDefault(p => p.Name == petName || p.PetName == petName);
            if (petLoader != null)
            {
                // Altera a propriedade PetGraph via reflexão ou dynamic se ISetting for read-only na interface
                try
                {
                    var prop = _mw.Set.GetType().GetProperty("PetGraph");
                    if (prop != null && prop.CanWrite)
                    {
                        prop.SetValue(_mw.Set, petLoader.Name);
                    }
                }
                catch { }

                // Carrega os novos gráficos no GraphCore
                _mw.Core.Graph = petLoader.Graph(_mw.Set.Resolution, Dispatcher);
                _mw.Main.DisplayToNomal();

                MessageBox.Show($"Roupa trocada com sucesso para: {petName}!", "Guarda-Roupa", MessageBoxButton.OK, MessageBoxImage.Information);
                Close();
            }
            else
            {
                MessageBox.Show($"Look '{petName}' não encontrado na lista carregada do jogo. Reinicie o jogo se acabou de adicioná-lo.", "Aviso");
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Falha ao trocar roupa: {ex.Message}", "Erro");
        }
    }
}
