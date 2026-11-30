using Avalonia.Controls;
using Avalonia.Interactivity;
using AudioEditor.Services;
using System.IO;
using System;
using System.Threading.Tasks;
using AudioEditor.Models;

using System.Diagnostics;

namespace AudioEditor.Views;

public partial class MainWindow : Window
{
    private readonly FileService _fileService = new();
    private readonly AudioLoaderService _audioLoaderService = new();
    private readonly WaveformService _waveformService = new();
    public MainWindow()
    {
        InitializeComponent();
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

            // Debug.WriteLine("=== Waveform ===");
            // Debug.WriteLine($"Прочитано сэмплов: {waveformData.SampleCount}");
            // Debug.WriteLine($"Количество точек: {waveformData.PointCount}");

            // if (waveformData.PointCount > 0)
            // {
            //     Debug.WriteLine($"Первая точка: Min = {waveformData.MinValues[0]:F3}, Max = {waveformData.MaxValues[0]:F3}");
            //     Debug.WriteLine($"Последняя точка: Min = {waveformData.MinValues[^1]:F3}, Max = {waveformData.MaxValues[^1]:F3}");
            // }

            AudioFileName.Text = audioFile.FileName;
            FileSizeText.Text = audioFile.FormattedFileSize;
            FormatText.Text = audioFile.Format;
            SampleRateText.Text = audioFile.FormattedSampleRate;
            ChannelsText.Text = audioFile.FormattedChannels;
            DurationText.Text = audioFile.FormattedDuration;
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
        StatusText.Text = "Воспроизведение пока не реализовано";
    }

    private void Pause_Click(object? sender, RoutedEventArgs e)
    {
        StatusText.Text = "Пауза пока не реализована";
    }

    private void Stop_Click(object? sender, RoutedEventArgs e)
    {
        StatusText.Text = "Остановка пока не реализована";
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