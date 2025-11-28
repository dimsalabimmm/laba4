using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace FunctionSurfaceApp.Models;

public class SurfaceDefinition
{
    public SurfaceDefinition(string title, Point3D[,] points, GradientStopCollection gradientStops)
    {
        Title = title;
        Points = points;
        GradientStops = gradientStops;
    }

    public string Title { get; }

    public Point3D[,] Points { get; }

    public GradientStopCollection GradientStops { get; }
}

