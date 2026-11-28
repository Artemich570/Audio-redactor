using Avalonia.Controls;
using Avalonia.Interactivity;
using AudioEditor.Services;
using System.IO;
using System;
using System.Threading.Tasks;
using AudioEditor.Models;

namespace AudioEditor.Views;

public partial class MainWindow : Window
{
    private FileService _fileService = new();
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

            string filePath = file.Path.LocalPath;
            var fileInfo = new FileInfo(filePath);

            var audioFile = new AudioFile
            {
                FilePath = filePath,
                FileName = file.Name,
                FileSize = fileInfo.Length,
                Format = Path.GetExtension(file.Name).TrimStart('.').ToUpperInvariant()
            };

            AudioFileName.Text = audioFile.FileName;
            FileSizeText.Text = audioFile.FormattedFileSize;
            FormatText.Text = audioFile.Format;
            StatusText.Text = $"Открыт файл {audioFile.FileName}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Ошибка при открытии файла";
            await ShowErrorAsync(ex.Message);
        }
    }

    private async Task ShowErrorAsync(string message)
    {
        var dialog = new Window
        {
            Title = "Ошибка",
            Width = 400,
            Height = 200,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };
        dialog.Content = new StackPanel
        {
            Margin = new Avalonia.Thickness(20),
            Spacing = 15,
            Children =
            {
                new TextBlock
                {
                    Text = message,
                    TextWrapping = Avalonia.Media.TextWrapping.Wrap
                },

                new Button
                {
                    Content = "ОК",
                    HorizontalAlignment =
                        Avalonia.Layout.HorizontalAlignment.Right
                }
            }
        };
        await dialog.ShowDialog(this);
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