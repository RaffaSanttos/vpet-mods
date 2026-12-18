using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using VPet_Simulator.Core;
using VPet_Simulator.Windows.Interface;

namespace VPetGirlfriendMod;

public class VPetGirlfriendPlugin : MainPlugin
{
    public override string PluginName => "VPetGirlfriendMod";

    private Border? _overlayButton;

    public VPetGirlfriendPlugin(IMainWindow mainwin) : base(mainwin)
    {
    }

    public override void LoadPlugin()
    {
    }

    public override void GameLoaded()
    {
        Application.Current?.Dispatcher?.Invoke(() =>
        {
            try
            {
                CreateOverlayButton();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[VPetGirlfriendMod] Erro ao criar botão de overlay: {ex.Message}");
            }
        });
    }

    private void CreateOverlayButton()
    {
        if (MW.Main?.UIGrid == null) return;

        _overlayButton = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Background = new SolidColorBrush(Color.FromArgb(200, 35, 35, 45)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(230, 255, 160, 180)),
            BorderThickness = new Thickness(1.5),
            Cursor = Cursors.Hand,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 15, 60),
            ToolTip = "👗 Guarda-Roupa (Clique para trocar de look / aparência)"
        };

        var text = new TextBlock
        {
            Text = "👗",
            FontSize = 18,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _overlayButton.Child = text;

        _overlayButton.MouseEnter += (s, e) =>
        {
            _overlayButton.Background = new SolidColorBrush(Color.FromArgb(240, 255, 140, 170));
            _overlayButton.BorderBrush = Brushes.White;
        };
        _overlayButton.MouseLeave += (s, e) =>
        {
            _overlayButton.Background = new SolidColorBrush(Color.FromArgb(200, 35, 35, 45));
            _overlayButton.BorderBrush = new SolidColorBrush(Color.FromArgb(230, 255, 160, 180));
        };

        _overlayButton.MouseLeftButtonUp += (s, e) =>
        {
            OpenWardrobeWindow();
            e.Handled = true;
        };

        // ContextMenu no botão também
        var contextMenu = new ContextMenu();
        var miOpen = new MenuItem { Header = "👗 Abrir Guarda-Roupa" };
        miOpen.Click += (s, e) => OpenWardrobeWindow();
        contextMenu.Items.Add(miOpen);
        _overlayButton.ContextMenu = contextMenu;

        MW.Main.UIGrid.Children.Add(_overlayButton);
    }

    public override void Setting()
    {
        OpenWardrobeWindow();
    }

    public void OpenWardrobeWindow()
    {
        Application.Current?.Dispatcher?.Invoke(() =>
        {
            try
            {
                var win = new WardrobeWindow(MW);
                win.Show();
                win.Activate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao abrir guarda-roupa: {ex.Message}", "Guarda-Roupa");
            }
        });
    }

    public override void Save()
    {
    }

    public override void EndGame()
    {
        Application.Current?.Dispatcher?.Invoke(() =>
        {
            if (_overlayButton != null && MW.Main?.UIGrid != null)
            {
                MW.Main.UIGrid.Children.Remove(_overlayButton);
            }
        });
    }
}
