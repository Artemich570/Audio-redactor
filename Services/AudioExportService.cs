using System;
using System.IO;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Providers;
using SoundFlow.Structs;

namespace AudioEditor.Services;

public class AudioExportService
{
    private const int BufferSize = 8192;

    public void Export(string sourcePath, string destinationPath, string format)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Исходный аудиофайл не найден.", sourcePath);

        format = format.ToLowerInvariant();

        if (format != "wav" && format != "mp3")
            throw new NotSupportedException("Поддерживаются только WAV и MP3.");

        using var engine = new MiniAudioEngine();
        engine.RegisterCodecFactory(new FFmpegCodecFactory());

        using var inputStream = File.OpenRead(sourcePath);

        using var provider = new StreamDataProvider(engine, AudioFormat.DvdHq, inputStream);

        var formatInfo = provider.FormatInfo
            ?? throw new InvalidOperationException("Не удалось определить формат аудио.");

        var audioFormat = new AudioFormat
        {
            Format = provider.SampleFormat,
            SampleRate = provider.SampleRate,
            Channels = formatInfo.ChannelCount
        };

        using var outputStream = File.Create(destinationPath);

        using var encoder = engine.CreateEncoder(outputStream, format, audioFormat);

        var buffer = new float[BufferSize];

        while (true)
        {
            int samplesRead = provider.ReadBytes(buffer.AsSpan());

            if (samplesRead <= 0)
                break;

            encoder.Encode(buffer.AsSpan(0, samplesRead));
        }
    }
}
