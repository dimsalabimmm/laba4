using System;
using System.Windows.Media.Media3D;

namespace FunctionSurfaceApp.Services;

public static class SurfaceSampler
{
    public static Point3D[,] Sample(
        Func<double, double, double> function,
        double xMin,
        double xMax,
        double yMin,
        double yMax,
        int xSegments = 60,
        int ySegments = 60)
    {
        if (xSegments < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(xSegments), "xSegments must be at least 2.");
        }

        if (ySegments < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(ySegments), "ySegments must be at least 2.");
        }

        var points = new Point3D[ySegments, xSegments];

        for (var row = 0; row < ySegments; row++)
        {
            var yFraction = ySegments == 1 ? 0 : (double)row / (ySegments - 1);
            var y = Lerp(yMin, yMax, yFraction);

            for (var col = 0; col < xSegments; col++)
            {
                var xFraction = xSegments == 1 ? 0 : (double)col / (xSegments - 1);
                var x = Lerp(xMin, xMax, xFraction);
                var z = function(x, y);

                points[row, col] = new Point3D(x, y, z);
            }
        }

        return points;
    }

    private static double Lerp(double start, double end, double fraction) =>
        start + (end - start) * fraction;
}

