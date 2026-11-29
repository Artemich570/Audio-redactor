using System;
using System.IO;
using AudioEditor.Models;

namespace AudioEditor.Services;

public class AudioLoaderService
{
    public AudioFile Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException( "Аудиофайл не найден.", filePath);

        }

        var fileInfo = new FileInfo(filePath);
        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        if (extension != ".wav" && extension != ".mp3")
        {
            throw new NotSupportedException("Поддерживаются только WAV и MP3.");
        }
        return new AudioFile
        {
            FilePath = filePath,
            FileName = fileInfo.Name,
            FileSize = fileInfo.Length,
            Format = extension.TrimStart('.').ToUpperInvariant()
        };
    }
}