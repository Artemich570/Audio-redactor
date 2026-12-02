using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using AudioEditor.Views;

namespace AudioEditor.Audio;

public partial class WaveformControl : UserControl
{
    private WaveformData? _waveformData;
    private Avalonia.Controls.Shapes.Line? _playheadLine;
    private double _playbackPosition;
    private double _playbackDuration;

    public event Action<double>? SeekRequested;
    public event Action<AudioSelection>? SelectionChanged;

    private AudioSelection _selection = new();
    private Avalonia.Controls.Shapes.Rectangle? _selectionRectangle;
    private bool _isSelecting;
    private double _selectionStartX;
    private double _selectionEndX;
    public AudioSelection Selection => _selection;

    private const double SelectionThreshold = 4;

    public event Action? DeleteSelectionRequested;
    public event Action? FadeInRequested;
    public event Action? FadeOutRequested;

    public WaveformControl()
    {
        InitializeComponent();

        WaveformCanvas.SizeChanged += (_, _) => DrawWaveform();

        WaveformCanvas.PointerPressed += (_, e) =>
        {
            var properties = e.GetCurrentPoint(WaveformCanvas).Properties;

            // Контекстное меню по правой кнопке мыши
            if (properties.IsRightButtonPressed)
            {
                var hasSelection = !_selection.IsEmpty;

                var contextMenu = new ContextMenu();

                var deleteItem = new MenuItem
                {
                    Header = "Удалить выделенный фрагмент",
                    IsEnabled = hasSelection
                };

                var fadeInItem = new MenuItem
                {
                    Header = "Fade In",
                    IsEnabled = hasSelection
                };

                var fadeOutItem = new MenuItem
                {
                    Header = "Fade Out",
                    IsEnabled = hasSelection
                };

                var clearItem = new MenuItem
                {
                    Header = "Снять выделение",
                    IsEnabled = hasSelection
                };

                deleteItem.Click += (_, _) =>
                    DeleteSelectionRequested?.Invoke();

                fadeInItem.Click += (_, _) =>
                    FadeInRequested?.Invoke();

                fadeOutItem.Click += (_, _) =>
                    FadeOutRequested?.Invoke();

                clearItem.Click += (_, _) =>
                    ClearSelection();

                contextMenu.Items.Add(deleteItem);
                contextMenu.Items.Add(fadeInItem);
                contextMenu.Items.Add(fadeOutItem);
                contextMenu.Items.Add(new Separator());
                contextMenu.Items.Add(clearItem);

                contextMenu.Open(WaveformCanvas);

                e.Handled = true;
                return;
            }

            if (!e.GetCurrentPoint(WaveformCanvas).Properties.IsLeftButtonPressed)
            {
                return;
            }

            _isSelecting = true;

            _selectionStartX = Math.Clamp(e.GetPosition(WaveformCanvas).X, 0, WaveformCanvas.Bounds.Width);

            _selectionEndX = _selectionStartX;

            UpdateSelection();

            double width = WaveformCanvas.Bounds.Width;

            if (width <= 0 || _playbackDuration <= 0)
            {
                return;
            }

            double x = e.GetPosition(WaveformCanvas).X;
            double ratio = Math.Clamp(x / width, 0, 1);

            double position = ratio * _playbackDuration;
        };


        WaveformCanvas.PointerMoved += (_, e) =>
        {
            if (!_isSelecting)
                return;

            _selectionEndX = Math.Clamp(e.GetPosition(WaveformCanvas).X, 0, WaveformCanvas.Bounds.Width);

            UpdateSelection();
        };

        WaveformCanvas.PointerReleased += (_, e) =>
        {
            if (!_isSelecting)
                return;

            _isSelecting = false;

            _selectionEndX = Math.Clamp(e.GetPosition(WaveformCanvas).X, 0, WaveformCanvas.Bounds.Width);

            double distance = Math.Abs(_selectionEndX - _selectionStartX);

            double width = WaveformCanvas.Bounds.Width;

            if (width <= 0 || _playbackDuration <= 0)
                return;

            // Обычный щелчок — перемещаем курсор
            if (distance < SelectionThreshold)
            {
                _selection = new AudioSelection();

                SelectionChanged?.Invoke(_selection);

                _selectionRectangle!.IsVisible = false;

                double position = _selectionStartX / width * _playbackDuration;

                SeekRequested?.Invoke(position);

                return;
            }

            // Перетаскивание — создаём выделение
            double start = Math.Min(_selectionStartX, _selectionEndX);

            double end = Math.Max(_selectionStartX, _selectionEndX);

            _selection.StartSeconds = start / width * _playbackDuration;

            _selection.EndSeconds = end / width * _playbackDuration;

            SelectionChanged?.Invoke(_selection);

            UpdateSelection();
        };
    }

    public void SetWaveform(WaveformData? waveformData)
    {
        _waveformData = waveformData;
        DrawWaveform();
    }

    private void DrawWaveform()
    {
        WaveformCanvas.Children.Clear();
        _playheadLine = null;

        if (_waveformData == null ||
            _waveformData.PointCount == 0)
            return;

        double width = WaveformCanvas.Bounds.Width;
        double height = WaveformCanvas.Bounds.Height;

        if (width <= 0 || height <= 0)
            return;

        double centerY = height / 2;
        double amplitudeScale = height * 0.45;

        // Центральная линия
        var centerLine = new Avalonia.Controls.Shapes.Line
        {
            StartPoint = new Point(0, centerY),
            EndPoint = new Point(width, centerY),
            Stroke = new SolidColorBrush(Color.Parse("#454B59")),
            StrokeThickness = 1
        };

        WaveformCanvas.Children.Add(centerLine);

        int count = _waveformData.PointCount;

        for (int i = 0; i < count; i++)
        {
            double x = i * width / count;

            double minY = centerY - _waveformData.MaxValues[i] * amplitudeScale;

            double maxY = centerY - _waveformData.MinValues[i] * amplitudeScale;

            var line = new Avalonia.Controls.Shapes.Line
            {
                StartPoint = new Point(x, minY),
                EndPoint = new Point(x, maxY),
                Stroke = new SolidColorBrush(Color.Parse("#35B8A5")),
                StrokeThickness = 1
            };

            WaveformCanvas.Children.Add(line);
        }

        _playheadLine = new Avalonia.Controls.Shapes.Line
        {
            Stroke = new SolidColorBrush(Color.Parse("#FF6B6B")),
            StrokeThickness = 2,
            IsVisible = _playbackDuration > 0
        };

        _selectionRectangle = new Avalonia.Controls.Shapes.Rectangle
        {
            Fill = new SolidColorBrush(Color.Parse("#5545A9FF")),
            IsVisible = false
        };

        WaveformCanvas.Children.Add(_selectionRectangle);
        WaveformCanvas.Children.Add(_playheadLine);
        UpdatePlayhead();
    }

    public void SetPlaybackPosition(double positionSeconds, double durationSeconds)
    {
        _playbackPosition = positionSeconds;
        _playbackDuration = durationSeconds;

        UpdatePlayhead();
    }

    private void UpdatePlayhead()
    {
        if (_playheadLine == null)
            return;

        double width = WaveformCanvas.Bounds.Width;
        double height = WaveformCanvas.Bounds.Height;

        if (width <= 0 || height <= 0 || _playbackDuration <= 0)
        {
            _playheadLine.IsVisible = false;
            return;
        }

        double ratio = Math.Clamp(_playbackPosition / _playbackDuration, 0, 1);

        double x = ratio * width;

        _playheadLine.StartPoint = new Point(x, 0);
        _playheadLine.EndPoint = new Point(x, height);
        _playheadLine.IsVisible = true;
    }

    private void UpdateSelection()
    {
        if (_selectionRectangle == null)
            return;

        double width = WaveformCanvas.Bounds.Width;
        double height = WaveformCanvas.Bounds.Height;

        double left = Math.Min(_selectionStartX, _selectionEndX);
        double right = Math.Max(_selectionStartX, _selectionEndX);

        _selectionRectangle.Width = right - left;
        _selectionRectangle.Height = height;

        Canvas.SetLeft(_selectionRectangle, left);
        Canvas.SetTop(_selectionRectangle, 0);

        _selectionRectangle.IsVisible = right - left > 1;
    }

    public void ClearSelection()
    {
        _selection = new AudioSelection();

        _selectionStartX = 0;
        _selectionEndX = 0;

        if (_selectionRectangle != null)
            _selectionRectangle.IsVisible = false;

        SelectionChanged?.Invoke(_selection);
    }
}
