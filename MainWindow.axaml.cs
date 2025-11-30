using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Polygon_Triangulasi_Demo_App.Controls;
using FluentAvalonia.UI.Controls;

namespace Polygon_Triangulasi_Demo_App;

public partial class MainWindow : Window
{
    private VoronoiView? _voronoi;

    public MainWindow()
    {
        InitializeComponent();
        
        _voronoi = this.FindControl<VoronoiView>("VoronoiCanvas");
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void OnWindowPointerPressed(object? sender, Avalonia.Input.PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && e.GetPosition(this).Y < 50)
        {
            BeginMoveDrag(e);
        }
    }

    private void OnVoronoiClick(object? sender, RoutedEventArgs e)
    {
        _voronoi?.SetModeVoronoi();
    }

    private void OnThiessenClick(object? sender, RoutedEventArgs e)
    {
        _voronoi?.SetModeThiessen();
    }

    private void OnMonotoneClick(object? sender, RoutedEventArgs e)
    {
        _voronoi?.SetModeMonotone();
    }

    private void OnResetClick(object? sender, RoutedEventArgs e)
    {
        _voronoi?.Reset();
    }
}