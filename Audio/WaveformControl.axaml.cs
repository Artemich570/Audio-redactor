using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Input;

namespace AudioEditor.Audio;

public partial class WaveformControl : UserControl
{
    private WaveformData? _waveformData;
    private Avalonia.Controls.Shapes.Line? _playheadLine;
    private double _playbackPosition;
    private double _playbackDuration;

    public event Action<double>? SeekRequested;

    public WaveformControl()
    {
        InitializeComponent();

        WaveformCanvas.SizeChanged += (_, _) => DrawWaveform();

        WaveformCanvas.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(WaveformCanvas).Properties.IsLeftButtonPressed)
            {
                return;
            }

            double width = WaveformCanvas.Bounds.Width;

            if (width <= 0 || _playbackDuration <= 0)
            {
                return;
            }

            double x = e.GetPosition(WaveformCanvas).X;
            double ratio = Math.Clamp(x / width, 0, 1);

            double position = ratio * _playbackDuration;

            SeekRequested?.Invoke(position);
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
}
