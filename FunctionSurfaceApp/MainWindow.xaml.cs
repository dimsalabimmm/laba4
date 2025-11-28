using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using FunctionSurfaceApp.Models;
using FunctionSurfaceApp.Services;

namespace FunctionSurfaceApp;

public partial class MainWindow : Window
{
    public ObservableCollection<SurfaceDefinition> SurfaceDefinitions { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        BuildSurfaceCollection();
    }

    private void BuildSurfaceCollection()
    {
        SurfaceDefinitions.Add(new SurfaceDefinition(
            "Ripple: z = sin(r)/r",
            SurfaceSampler.Sample((x, y) =>
            {
                var r = Math.Sqrt(x * x + y * y);
                return r < 1e-4 ? 1 : Math.Sin(r) / r;
            }, -6, 6, -6, 6, 90, 90),
            CreateGradientStops(
                (0, Color.FromRgb(8, 26, 64)),
                (0.35, Color.FromRgb(30, 144, 255)),
                (0.7, Color.FromRgb(144, 238, 144)),
                (1, Color.FromRgb(255, 215, 0)))));

        SurfaceDefinitions.Add(new SurfaceDefinition(
            "Saddle: z = x² - y²",
            SurfaceSampler.Sample((x, y) => (x * x - y * y) / 10.0, -4, 4, -4, 4, 70, 70),
            CreateGradientStops(
                (0, Color.FromRgb(50, 0, 80)),
                (0.45, Color.FromRgb(138, 43, 226)),
                (0.55, Color.FromRgb(255, 192, 203)),
                (1, Color.FromRgb(255, 255, 255)))));

        SurfaceDefinitions.Add(new SurfaceDefinition(
            "Waves: z = 0.5·sin(x)·cos(y)",
            SurfaceSampler.Sample((x, y) => 0.5 * Math.Sin(x) * Math.Cos(y), -Math.PI * 2, Math.PI * 2, -Math.PI * 2, Math.PI * 2, 80, 80),
            CreateGradientStops(
                (0, Color.FromRgb(0, 43, 54)),
                (0.3, Color.FromRgb(38, 139, 210)),
                (0.6, Color.FromRgb(133, 153, 0)),
                (1, Color.FromRgb(203, 75, 22)))));
    }

    private static GradientStopCollection CreateGradientStops(params (double Offset, Color Color)[] stops)
    {
        var collection = new GradientStopCollection();

        foreach (var (offset, color) in stops)
        {
            collection.Add(new GradientStop(color, offset));
        }

        return collection;
    }
}

