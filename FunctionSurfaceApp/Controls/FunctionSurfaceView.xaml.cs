using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace FunctionSurfaceApp.Controls;

public partial class FunctionSurfaceView : UserControl
{
    public static readonly DependencyProperty SurfacePointsProperty =
        DependencyProperty.Register(
            nameof(SurfacePoints),
            typeof(Point3D[,]?),
            typeof(FunctionSurfaceView),
            new PropertyMetadata(null, OnSurfacePointsChanged));

    public static readonly DependencyProperty GradientStopsProperty =
        DependencyProperty.Register(
            nameof(GradientStops),
            typeof(GradientStopCollection),
            typeof(FunctionSurfaceView),
            new PropertyMetadata(CreateDefaultGradientStops(), OnGradientStopsChanged));

    private readonly MeshGeometry3D _mesh = new();
    private readonly GeometryModel3D _surfaceModel;
    private readonly AxisAngleRotation3D _xRotation = new(new Vector3D(1, 0, 0), -30);
    private readonly AxisAngleRotation3D _yRotation = new(new Vector3D(0, 1, 0), 30);
    private readonly Transform3DGroup _transformGroup = new();
    private bool _isDragging;
    private Point _lastDragPoint;

    public FunctionSurfaceView()
    {
        InitializeComponent();

        SurfaceViewport.MouseRightButtonDown += OnViewportMouseRightButtonDown;
        SurfaceViewport.MouseRightButtonUp += OnViewportMouseRightButtonUp;
        SurfaceViewport.MouseMove += OnViewportMouseMove;
        SurfaceViewport.MouseLeave += OnViewportMouseLeave;

        _transformGroup.Children.Add(new RotateTransform3D(_xRotation));
        _transformGroup.Children.Add(new RotateTransform3D(_yRotation));

        _surfaceModel = new GeometryModel3D
        {
            Geometry = _mesh,
            Transform = _transformGroup
        };

        SurfaceVisual.Content = new Model3DGroup
        {
            Children =
            {
                _surfaceModel
            }
        };

        UpdateSurfaceMaterial();
    }

    public Point3D[,]? SurfacePoints
    {
        get => (Point3D[,]?)GetValue(SurfacePointsProperty);
        set => SetValue(SurfacePointsProperty, value);
    }

    public GradientStopCollection GradientStops
    {
        get => (GradientStopCollection)GetValue(GradientStopsProperty);
        set => SetValue(GradientStopsProperty, value);
    }

    private static void OnSurfacePointsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FunctionSurfaceView view)
        {
            view.UpdateSurfaceGeometry();
        }
    }

    private static void OnGradientStopsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FunctionSurfaceView view)
        {
            view.UpdateSurfaceMaterial();
        }
    }

    private void UpdateSurfaceGeometry()
    {
        var points = SurfacePoints;
        if (points == null)
        {
            _mesh.Positions.Clear();
            _mesh.TriangleIndices.Clear();
            _mesh.TextureCoordinates.Clear();
            _mesh.Normals.Clear();
            return;
        }

        var rows = points.GetLength(0);
        var cols = points.GetLength(1);

        if (rows < 2 || cols < 2)
        {
            _mesh.Positions.Clear();
            _mesh.TriangleIndices.Clear();
            _mesh.TextureCoordinates.Clear();
            _mesh.Normals.Clear();
            return;
        }

        var minZ = double.MaxValue;
        var maxZ = double.MinValue;

        foreach (var pt in points)
        {
            minZ = Math.Min(minZ, pt.Z);
            maxZ = Math.Max(maxZ, pt.Z);
        }

        var range = Math.Max(1e-6, maxZ - minZ);

        var positions = new Point3DCollection(rows * cols);
        var textureCoords = new PointCollection(rows * cols);

        for (var i = 0; i < rows; i++)
        {
            for (var j = 0; j < cols; j++)
            {
                var point = points[i, j];
                positions.Add(point);

                var normalized = 1.0 - (point.Z - minZ) / range;
                var u = cols <= 1 ? 0 : (double)j / (cols - 1);
                textureCoords.Add(new Point(u, normalized));
            }
        }

        var indices = new Int32Collection((rows - 1) * (cols - 1) * 6);

        for (var i = 0; i < rows - 1; i++)
        {
            for (var j = 0; j < cols - 1; j++)
            {
                var topLeft = i * cols + j;
                var topRight = topLeft + 1;
                var bottomLeft = topLeft + cols;
                var bottomRight = bottomLeft + 1;

                indices.Add(topLeft);
                indices.Add(bottomLeft);
                indices.Add(topRight);

                indices.Add(topRight);
                indices.Add(bottomLeft);
                indices.Add(bottomRight);
            }
        }

        var normals = BuildNormalCollection(points);

        _mesh.Positions = positions;
        _mesh.TriangleIndices = indices;
        _mesh.TextureCoordinates = textureCoords;
        _mesh.Normals = normals;
    }

    private void UpdateSurfaceMaterial()
    {
        var gradientBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0.5, 1),
            EndPoint = new Point(0.5, 0)
        };

        var stops = GradientStops ?? CreateDefaultGradientStops();
        gradientBrush.GradientStops = stops.CloneCurrentValue();
        gradientBrush.Freeze();

        var material = new DiffuseMaterial(gradientBrush);

        _surfaceModel.Material = material;
        _surfaceModel.BackMaterial = material;
    }

    private static Vector3DCollection BuildNormalCollection(Point3D[,] points)
    {
        var rows = points.GetLength(0);
        var cols = points.GetLength(1);
        var normals = new Vector3DCollection(rows * cols);

        for (var i = 0; i < rows; i++)
        {
            for (var j = 0; j < cols; j++)
            {
                var left = points[i, Math.Max(0, j - 1)];
                var right = points[i, Math.Min(cols - 1, j + 1)];
                var up = points[Math.Max(0, i - 1), j];
                var down = points[Math.Min(rows - 1, i + 1), j];

                var dx = PointDelta(left, right);
                var dy = PointDelta(up, down);

                var normal = Vector3D.CrossProduct(dy, dx);

                if (normal.LengthSquared > 1e-12)
                {
                    normal.Normalize();
                }
                else
                {
                    normal = new Vector3D(0, 0, 1);
                }

                normals.Add(normal);
            }
        }

        return normals;
    }

    private static Vector3D PointDelta(Point3D a, Point3D b) =>
        new(b.X - a.X, b.Y - a.Y, b.Z - a.Z);

    private static GradientStopCollection CreateDefaultGradientStops() =>
        new()
        {
            new GradientStop(Colors.DarkBlue, 0),
            new GradientStop(Colors.DodgerBlue, 0.35),
            new GradientStop(Colors.LimeGreen, 0.65),
            new GradientStop(Colors.OrangeRed, 1)
        };

    private void OnViewportMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        _isDragging = true;
        _lastDragPoint = e.GetPosition(this);
        SurfaceViewport.CaptureMouse();
        SurfaceViewport.Cursor = Cursors.SizeAll;
    }

    private void OnViewportMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        SurfaceViewport.ReleaseMouseCapture();
        SurfaceViewport.Cursor = Cursors.Arrow;
    }

    private void OnViewportMouseLeave(object sender, MouseEventArgs e)
    {
        if (_isDragging)
        {
            _isDragging = false;
            SurfaceViewport.ReleaseMouseCapture();
            SurfaceViewport.Cursor = Cursors.Arrow;
        }
    }

    private void OnViewportMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        var current = e.GetPosition(this);
        var delta = current - _lastDragPoint;
        _lastDragPoint = current;

        const double rotationSpeed = 0.5;

        _yRotation.Angle += delta.X * rotationSpeed;
        _xRotation.Angle += delta.Y * rotationSpeed;
    }
}

