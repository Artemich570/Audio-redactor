using System;
using System.IO;
using AudioEditor.Models;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Providers;
using SoundFlow.Structs;

using System.Diagnostics;

namespace AudioEditor.Services;

public class AudioLoaderService
{
    public AudioFile Load(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Аудиофайл не найден.", filePath);

        }

        var fileInfo = new FileInfo(filePath);
        var extension = Path.GetExtension(filePath).ToLowerInvariant();

        if (extension != ".wav" && extension != ".mp3")
        {
            throw new NotSupportedException("Поддерживаются только WAV и MP3.");
        }

        using var engine = new MiniAudioEngine();
        engine.RegisterCodecFactory(new FFmpegCodecFactory());
        using var stream = File.OpenRead(filePath);

        using var provider = new StreamDataProvider(engine, AudioFormat.DvdHq, stream);

        var formatInfo = provider.FormatInfo ?? throw new InvalidOperationException("Не удалось определить формат аудиофайла.");

        int sampleRate = provider.SampleRate;
        int channels = formatInfo.ChannelCount;
        double duration = formatInfo.Duration.TotalSeconds;

        return new AudioFile
        {
            FilePath = filePath,
            FileName = fileInfo.Name,
            FileSize = fileInfo.Length,
            Format = extension.TrimStart('.').ToUpperInvariant(),
            SampleRate = sampleRate,
            Channels = channels,
            Duration = duration
        };
    }
}