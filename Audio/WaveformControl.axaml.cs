using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace AudioEditor.Audio;

public partial class WaveformControl : UserControl
{
    private WaveformData? _waveformData;

    public WaveformControl()
    {
        InitializeComponent();

        WaveformCanvas.SizeChanged += (_, _) => DrawWaveform();
    }

    public void SetWaveform(WaveformData? waveformData)
    {
        _waveformData = waveformData;
        DrawWaveform();
    }

    private void DrawWaveform()
    {
        WaveformCanvas.Children.Clear();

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

            double minY = centerY -
                _waveformData.MaxValues[i] * amplitudeScale;

            double maxY = centerY -
                _waveformData.MinValues[i] * amplitudeScale;

            var line = new Avalonia.Controls.Shapes.Line
            {
                StartPoint = new Point(x, minY),
                EndPoint = new Point(x, maxY),
                Stroke = new SolidColorBrush(Color.Parse("#35B8A5")),
                StrokeThickness = 1
            };

            WaveformCanvas.Children.Add(line);
        }
    }
}
