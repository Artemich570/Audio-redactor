using Avalonia.Controls;
using Avalonia.Interactivity;
using AudioEditor.Services;
using System.IO;
using System;
using System.Threading.Tasks;
using AudioEditor.Models;

using Avalonia.Threading;
using System.Diagnostics;

namespace AudioEditor.Views;

public partial class MainWindow : Window
{
    private readonly FileService _fileService = new();
    private readonly AudioLoaderService _audioLoaderService = new();
    private readonly WaveformService _waveformService = new();
    private readonly PlaybackService _playbackService = new();
    private string? _currentFilePath;
    private double _currentAudioDuration;

    private readonly DispatcherTimer _playbackTimer = new() { Interval = TimeSpan.FromMilliseconds(30) };
    public MainWindow()
    {
        InitializeComponent();

        WaveformView.SeekRequested += position =>
        {
            bool success = _playbackService.Seek(position);

            if (success)
            {
                WaveformView.SetPlaybackPosition(position, _currentAudioDuration);
            }
        };

        _playbackTimer.Tick += (_, _) =>
        {
            WaveformView.SetPlaybackPosition(_playbackService.CurrentPosition, _playbackService.Duration);
        };

        WaveformView.SelectionChanged += selection =>
        {
            SelectionStartText.Text = TimeSpan.FromSeconds(selection.StartSeconds).ToString(@"mm\:ss\.fff");

            SelectionEndText.Text = TimeSpan.FromSeconds(selection.EndSeconds).ToString(@"mm\:ss\.fff");

            SelectionDurationText.Text = TimeSpan.FromSeconds(selection.Duration).ToString(@"mm\:ss\.fff");
        };
    }

    private async void OpenFile_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var file = await _fileService.OpenAudioFileAsync(this);

            if (file is null)
            {
                StatusText.Text = "Открытие файла отменено";
                return;
            }
            
            WaveformView.SetWaveform(null);

            string filePath = file.Path.LocalPath;
            _currentFilePath = filePath;

            _playbackTimer.Stop();
            _playbackService.Stop();

            WaveformView.SetPlaybackPosition(0, 0);

            StatusText.Text = "Загрузка аудиофайла...";

            var result = await Task.Run(() =>
            {
                var loadedFile = _audioLoaderService.Load(filePath);
                var waveform = _waveformService.Generate(filePath);

                return (AudioFile: loadedFile, Waveform: waveform);
            });

            var audioFile = result.AudioFile;
            var waveformData = result.Waveform;

            WaveformView.SetWaveform(waveformData);
            WaveformView.SetPlaybackPosition(0, audioFile.Duration);

            AudioFileName.Text = audioFile.FileName;
            FileSizeText.Text = audioFile.FormattedFileSize;
            FormatText.Text = audioFile.Format;
            SampleRateText.Text = audioFile.FormattedSampleRate;
            ChannelsText.Text = audioFile.FormattedChannels;
            DurationText.Text = audioFile.FormattedDuration;

            _currentAudioDuration = audioFile.Duration;

            StatusText.Text = $"Открыт файл {audioFile.FileName}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Ошибка: {ex.Message}";
        }
    }

    private void ExportFile_Click(object? sender, RoutedEventArgs e)
    {
        StatusText.Text = "Экспорт пока не реализован";
    }

    private void Play_Click(object? sender, RoutedEventArgs e)
    {
         if (string.IsNullOrEmpty(_currentFilePath))
        {
            StatusText.Text = "Сначала откройте аудиофайл";
            return;
        }

        try
        {
            _playbackService.Play(_currentFilePath);
            _playbackTimer.Start();
            StatusText.Text = "Воспроизведение...";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка воспроизведения";
            _playbackService.Stop();

            Debug.WriteLine(ex);
        }
    }

    private void Pause_Click(object? sender, RoutedEventArgs e)
    {
        _playbackService.Pause();
        _playbackTimer.Stop();
        StatusText.Text = "Воспроизведение приостановлено";
    }

    private void Stop_Click(object? sender, RoutedEventArgs e)
    {
        _playbackService.Stop();
        _playbackTimer.Stop();
        WaveformView.SetPlaybackPosition(0, _currentAudioDuration);
        StatusText.Text = "Воспроизведение остановлено";
    }

    private void Cut_Click(object? sender, RoutedEventArgs e)
    {
        StatusText.Text = "Обрезка пока не реализована";
    }

    private void FadeIn_Click(object? sender, RoutedEventArgs e)
    {
        StatusText.Text = "Fade In пока не реализован";
    }

    private void FadeOut_Click(object? sender, RoutedEventArgs e)
    {
        StatusText.Text = "Fade Out пока не реализован";
    }
}