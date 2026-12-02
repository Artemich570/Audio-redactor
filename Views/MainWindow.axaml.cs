using Avalonia.Controls;
using Avalonia.Interactivity;
using AudioEditor.Services;
using System.IO;
using System;
using System.Threading.Tasks;

using Avalonia.Threading;
using System.Diagnostics;

namespace AudioEditor.Views;

public partial class MainWindow : Window
{
    private readonly FileService _fileService = new();
    private readonly AudioLoaderService _audioLoaderService = new();
    private readonly WaveformService _waveformService = new();
    private readonly PlaybackService _playbackService = new();
    private readonly AudioEditingService _audioEditingService = new();
    private readonly AudioExportService _audioExportService = new();

    private string? _currentFilePath;
    private double _currentAudioDuration;

    private readonly DispatcherTimer _playbackTimer = new() { Interval = TimeSpan.FromMilliseconds(30) };
    public MainWindow()
    {
        InitializeComponent();

        WaveformView.DeleteSelectionRequested += async () =>
        {
            await DeleteSelectionAsync();
        };

        WaveformView.FadeInRequested += async () =>
        {
            await FadeInSelectionAsync();
        };

        WaveformView.FadeOutRequested += async () =>
        {
            await FadeOutSelectionAsync();
        };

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
            CurrentTime.Text = TimeSpan.FromSeconds(_playbackService.CurrentPosition).ToString(@"hh\:mm\:ss");
            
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
            CurrentTime.Text = TimeSpan.FromSeconds(_playbackService.CurrentPosition).ToString(@"hh\:mm\:ss");

            StatusText.Text = $"Открыт файл {audioFile.FileName}";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Ошибка: {ex.Message}";
        }
    }

    private async void ExportFile_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_currentFilePath) ||
            !File.Exists(_currentFilePath))
        {
            StatusText.Text = "Сначала откройте аудиофайл.";
            return;
        }

        try
        {
            string suggestedName = Path.GetFileNameWithoutExtension(_currentFilePath);

            var destination = await _fileService.SaveAudioFileAsync(this, suggestedName);

            if (destination is null)
            {
                StatusText.Text = "Экспорт отменён.";
                return;
            }

            string destinationPath = destination.Path.LocalPath;

            string format = Path.GetExtension(destinationPath).TrimStart('.').ToLowerInvariant();

            if (format != "wav" && format != "mp3")
            {
                StatusText.Text = "Выберите формат WAV или MP3.";
                return;
            }

            StatusText.Text = $"Экспорт в {format.ToUpperInvariant()}...";

            await Task.Run(() =>
                _audioExportService.Export(_currentFilePath, destinationPath, format));

            StatusText.Text = $"Файл успешно экспортирован: {Path.GetFileName(destinationPath)}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка экспорта аудиофайла.";
            Debug.WriteLine(ex);
        }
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
        CurrentTime.Text = TimeSpan.FromSeconds(_playbackService.CurrentPosition).ToString(@"hh\:mm\:ss");
        StatusText.Text = "Воспроизведение остановлено";
    }

    private async void Cut_Click(object? sender, RoutedEventArgs e)
    {
        await DeleteSelectionAsync();
    }

    private async void FadeIn_Click(object? sender, RoutedEventArgs e)
    {
        await FadeInSelectionAsync();
    }

    private async void FadeOut_Click(object? sender, RoutedEventArgs e)
    {
        await FadeOutSelectionAsync();
    }

    private async Task DeleteSelectionAsync()
    {
        var selection = WaveformView.Selection;

        if (string.IsNullOrEmpty(_currentFilePath) || selection.IsEmpty)
        {
            StatusText.Text = "Сначала выделите фрагмент аудио.";
            return;
        }

        try
        {
            StatusText.Text = "Удаление фрагмента...";

            _playbackTimer.Stop();
            _playbackService.Stop();

            string oldFilePath = _currentFilePath;

            string newFilePath = await Task.Run(() =>
                _audioEditingService.DeleteSelection(oldFilePath, selection.StartSeconds, selection.EndSeconds));

            var result = await Task.Run(() =>
            {
                var audioFile = _audioLoaderService.Load(newFilePath);
                var waveform = _waveformService.Generate(newFilePath);

                return (AudioFile: audioFile, Waveform: waveform);
            });

            _currentFilePath = newFilePath;
            _currentAudioDuration = result.AudioFile.Duration;

            AudioFileName.Text = result.AudioFile.FileName;
            FileSizeText.Text = result.AudioFile.FormattedFileSize;
            FormatText.Text = result.AudioFile.Format;
            SampleRateText.Text = result.AudioFile.FormattedSampleRate;
            ChannelsText.Text = result.AudioFile.FormattedChannels;
            DurationText.Text = result.AudioFile.FormattedDuration;

            WaveformView.SetWaveform(result.Waveform);
            WaveformView.SetPlaybackPosition(0, _currentAudioDuration);
            WaveformView.ClearSelection();

            StatusText.Text = "Фрагмент успешно удалён.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка удаления фрагмента.";
            Debug.WriteLine(ex);
        }
    }

    private async Task FadeInSelectionAsync()
    {
        await ApplyFadeAsync(fadeIn: true);
    }

    private async Task FadeOutSelectionAsync()
    {
        await ApplyFadeAsync(fadeIn: false);
    }

    private async Task ApplyFadeAsync(bool fadeIn)
    {
        var selection = WaveformView.Selection;

        if (string.IsNullOrEmpty(_currentFilePath) || selection.IsEmpty)
        {
            StatusText.Text = "Сначала выделите фрагмент аудио.";
            return;
        }

        try
        {
            StatusText.Text = fadeIn ? "Применение Fade In..." : "Применение Fade Out...";

            _playbackTimer.Stop();
            _playbackService.Stop();

            string oldFilePath = _currentFilePath;

            string newFilePath = await Task.Run(() =>
                fadeIn ? _audioEditingService.FadeInSelection(oldFilePath, selection.StartSeconds, selection.EndSeconds)
                    : _audioEditingService.FadeOutSelection(oldFilePath, selection.StartSeconds, selection.EndSeconds));

            var result = await Task.Run(() =>
            {
                var audioFile = _audioLoaderService.Load(newFilePath);
                var waveform = _waveformService.Generate(newFilePath);

                return (AudioFile: audioFile, Waveform: waveform);
            });

            _currentFilePath = newFilePath;
            _currentAudioDuration = result.AudioFile.Duration;

            AudioFileName.Text = result.AudioFile.FileName;
            FileSizeText.Text = result.AudioFile.FormattedFileSize;
            FormatText.Text = result.AudioFile.Format;
            SampleRateText.Text = result.AudioFile.FormattedSampleRate;
            ChannelsText.Text = result.AudioFile.FormattedChannels;
            DurationText.Text = result.AudioFile.FormattedDuration;

            WaveformView.SetWaveform(result.Waveform);
            WaveformView.SetPlaybackPosition(0, _currentAudioDuration);
            WaveformView.ClearSelection();

            StatusText.Text = fadeIn ? "Fade In успешно применён." : "Fade Out успешно применён.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка применения эффекта.";
            Debug.WriteLine(ex);
        }
    }

    private void VolumeSlider_ValueChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        _playbackService.SetVolume((float)e.NewValue);
    }
}