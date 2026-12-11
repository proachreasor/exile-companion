using ExileCompanion.Desktop.Models;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace ExileCompanion.Desktop.Views;

public sealed class PassiveTreeCanvas : FrameworkElement
{
    public static readonly DependencyProperty TreeProperty = DependencyProperty.Register(
        nameof(Tree), typeof(PassiveTree), typeof(PassiveTreeCanvas),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnTreeChanged));
    public static readonly DependencyProperty SelectedNodeProperty = DependencyProperty.Register(
        nameof(SelectedNode), typeof(PassiveNode), typeof(PassiveTreeCanvas),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault | FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Brush NormalBrush = Brushes.SlateGray;
    private static readonly Brush NotableBrush = Brushes.Goldenrod;
    private static readonly Brush KeystoneBrush = Brushes.Orange;
    private static readonly Pen ConnectionPen = CreateConnectionPen();
    private double _zoom = 1;
    private Vector _pan;
    private Point _mouseDown;
    private Point _lastMouse;
    private bool _dragged;

    public PassiveTree? Tree { get => (PassiveTree?)GetValue(TreeProperty); set => SetValue(TreeProperty, value); }
    public PassiveNode? SelectedNode { get => (PassiveNode?)GetValue(SelectedNodeProperty); set => SetValue(SelectedNodeProperty, value); }

    private static Pen CreateConnectionPen()
    {
        var pen = new Pen(Brushes.DimGray, 1);
        pen.Freeze();
        return pen;
    }

    private static void OnTreeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
    {
        var canvas = (PassiveTreeCanvas)sender;
        canvas._zoom = 1;
        canvas._pan = new Vector();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));
        if (Tree is not { Nodes.Count: > 0 } tree || ActualWidth <= 0 || ActualHeight <= 0)
            return;
        var (scale, center) = GetTransform(tree);
        Point Project(PassiveNode node) => new((node.X - center.X) * scale + ActualWidth / 2 + _pan.X, (node.Y - center.Y) * scale + ActualHeight / 2 + _pan.Y);
        dc.PushClip(new RectangleGeometry(new Rect(RenderSize)));
        foreach (var edge in tree.Connections)
        {
            if (edge.IsVisible)
                dc.DrawLine(ConnectionPen, Project(edge.From), Project(edge.To));
        }
        foreach (var node in tree.Nodes)
        {
            Point point = Project(node);
            if (point.X < -10 || point.Y < -10 || point.X > ActualWidth + 10 || point.Y > ActualHeight + 10)
                continue;
            double radius = Math.Clamp((node.IsKeystone ? 95 : node.IsNotable ? 70 : 42) * scale, 1.1, 9);
            Brush color = node.IsKeystone ? KeystoneBrush : node.IsNotable || node.IsJewelSocket ? NotableBrush : NormalBrush;
            dc.DrawEllipse(color, node == SelectedNode ? new Pen(Brushes.White, 2) : null, point, radius, radius);
        }
        dc.Pop();
    }

    private (double Scale, Point Center) GetTransform(PassiveTree tree)
    {
        double minX = tree.Nodes.Min(n => n.X), maxX = tree.Nodes.Max(n => n.X);
        double minY = tree.Nodes.Min(n => n.Y), maxY = tree.Nodes.Max(n => n.Y);
        double fit = Math.Min(Math.Max(ActualWidth - 30, 1) / Math.Max(maxX - minX, 1), Math.Max(ActualHeight - 30, 1) / Math.Max(maxY - minY, 1));
        return (fit * _zoom, new Point((minX + maxX) / 2, (minY + maxY) / 2));
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (Tree is null) return;
        double oldZoom = _zoom;
        _zoom = Math.Clamp(_zoom * (e.Delta > 0 ? 1.25 : 0.8), 1, 100);
        Point mouse = e.GetPosition(this);
        var offset = mouse - new Point(ActualWidth / 2, ActualHeight / 2);
        _pan = offset - (offset - _pan) * (_zoom / oldZoom);
        InvalidateVisual();
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        _mouseDown = _lastMouse = e.GetPosition(this);
        _dragged = false;
        CaptureMouse();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!IsMouseCaptured || e.LeftButton != MouseButtonState.Pressed) return;
        Point position = e.GetPosition(this);
        if ((position - _mouseDown).Length > 3) _dragged = true;
        if (_dragged)
        {
            _pan += position - _lastMouse;
            InvalidateVisual();
        }
        _lastMouse = position;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (!IsMouseCaptured) return;
        ReleaseMouseCapture();
        if (_dragged || Tree is not { Nodes.Count: > 0 } tree) return;
        var (scale, center) = GetTransform(tree);
        Point mouse = e.GetPosition(this);
        double x = (mouse.X - ActualWidth / 2 - _pan.X) / scale + center.X;
        double y = (mouse.Y - ActualHeight / 2 - _pan.Y) / scale + center.Y;
        var nearest = tree.Nodes.MinBy(n => (n.X - x) * (n.X - x) + (n.Y - y) * (n.Y - y));
        if (nearest is not null && Math.Sqrt((nearest.X - x) * (nearest.X - x) + (nearest.Y - y) * (nearest.Y - y)) * scale <= 10)
            SetCurrentValue(SelectedNodeProperty, nearest);
        else
            SetCurrentValue(SelectedNodeProperty, null);
    }
}
