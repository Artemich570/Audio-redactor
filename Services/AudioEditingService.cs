using System;
using System.IO;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Providers;
using SoundFlow.Structs;

namespace AudioEditor.Services;

public class AudioEditingService
{
    private const int BufferSize = 8192;

    public string DeleteSelection(string sourcePath, double startSeconds, double endSeconds)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Исходный аудиофайл не найден.", sourcePath);

        if (startSeconds < 0 || endSeconds <= startSeconds)
            throw new ArgumentException("Некорректные границы выделения.");

        using var engine = new MiniAudioEngine();
        engine.RegisterCodecFactory(new FFmpegCodecFactory());

        using var stream = File.OpenRead(sourcePath);
        using var provider = new StreamDataProvider(engine, AudioFormat.DvdHq, stream);

        var formatInfo = provider.FormatInfo ?? throw new InvalidOperationException("Не удалось определить формат аудио.");

        int sampleRate = provider.SampleRate;
        int channels = formatInfo.ChannelCount;

        if (sampleRate <= 0 || channels <= 0)
            throw new InvalidOperationException("Некорректные параметры аудио.");
        long startFrame = (long)(startSeconds * sampleRate);
        long endFrame = (long)(endSeconds * sampleRate);

        long startSample = startFrame * channels;
        long endSample = endFrame * channels;

        string outputPath = Path.Combine(Path.GetTempPath(), $"AudioEditor_{Guid.NewGuid():N}.wav");

        using var output = File.Create(outputPath);
        using var writer = new BinaryWriter(output);

        writer.Write(new byte[44]);

        var buffer = new float[BufferSize];

        long totalSamples = 0;
        long writtenSamples = 0;

        while (true)
        {
            int samplesRead = provider.ReadBytes(buffer.AsSpan());

            if (samplesRead <= 0)
                break;

            for (int i = 0; i < samplesRead; i++)
            {
                long sampleIndex = totalSamples + i;

                if (sampleIndex < startSample ||
                    sampleIndex >= endSample)
                {
                    writer.Write(buffer[i]);
                    writtenSamples++;
                }
            }

            totalSamples += samplesRead;
        }

        if (writtenSamples == 0)
        {
            output.Dispose();
            File.Delete(outputPath);

            throw new InvalidOperationException("После удаления не осталось аудиоданных.");
        }

        long dataSize = writtenSamples * sizeof(float);

        if (dataSize > uint.MaxValue - 36)
        {
            output.Dispose();
            File.Delete(outputPath);

            throw new InvalidOperationException("Размер результата превышает ограничение WAV.");
        }

        output.Position = 0;

        using (var header = new BinaryWriter(output, System.Text.Encoding.ASCII, leaveOpen: true))
        {
            header.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            header.Write((uint)(36 + dataSize));
            header.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            header.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            header.Write((uint)16);
            header.Write((ushort)3);
            header.Write((ushort)channels);
            header.Write((uint)sampleRate);
            header.Write((uint)(sampleRate * channels * sizeof(float)));
            header.Write((ushort)(channels * sizeof(float)));
            header.Write((ushort)32);

            header.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            header.Write((uint)dataSize);
        }

        return outputPath;
    }

    public string FadeInSelection(
        string sourcePath,
        double startSeconds,
        double endSeconds)
    {
        return ApplyFadeSelection(
            sourcePath,
            startSeconds,
            endSeconds,
            fadeIn: true);
    }

    public string FadeOutSelection(
        string sourcePath,
        double startSeconds,
        double endSeconds)
    {
        return ApplyFadeSelection(
            sourcePath,
            startSeconds,
            endSeconds,
            fadeIn: false);
    }

    private string ApplyFadeSelection(
        string sourcePath,
        double startSeconds,
        double endSeconds,
        bool fadeIn)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException(
                "Исходный аудиофайл не найден.", sourcePath);

        if (startSeconds < 0 || endSeconds <= startSeconds)
            throw new ArgumentException(
                "Некорректные границы выделения.");

        using var engine = new MiniAudioEngine();
        engine.RegisterCodecFactory(new FFmpegCodecFactory());

        using var stream = File.OpenRead(sourcePath);
        using var provider = new StreamDataProvider(
            engine, AudioFormat.DvdHq, stream);

        var formatInfo = provider.FormatInfo
            ?? throw new InvalidOperationException(
                "Не удалось определить формат аудиофайла.");

        int sampleRate = provider.SampleRate;
        int channels = formatInfo.ChannelCount;

        if (sampleRate <= 0 || channels <= 0)
            throw new InvalidOperationException(
                "Некорректные параметры аудио.");

        long startFrame = (long)(startSeconds * sampleRate);
        long endFrame = (long)(endSeconds * sampleRate);

        long startSample = startFrame * channels;
        long endSample = endFrame * channels;

        string outputPath = Path.Combine(
            Path.GetTempPath(),
            $"AudioEditor_{Guid.NewGuid():N}.wav");

        try
        {
            using var output = File.Create(outputPath);
            using var writer = new BinaryWriter(output);

            writer.Write(new byte[44]);

            var buffer = new float[BufferSize];

            long totalSamples = 0;

            while (true)
            {
                int samplesRead = provider.ReadBytes(buffer.AsSpan());

                if (samplesRead <= 0)
                    break;

                for (int i = 0; i < samplesRead; i++)
                {
                    long sampleIndex = totalSamples + i;
                    float sample = buffer[i];

                    if (sampleIndex >= startSample &&
                        sampleIndex < endSample)
                    {
                        long frameIndex = sampleIndex / channels;

                        double progress =
                            (double)(frameIndex - startFrame) /
                            (endFrame - startFrame);

                        double gain = fadeIn
                            ? progress
                            : 1.0 - progress;

                        sample *= (float)gain;
                    }

                    writer.Write(sample);
                }

                totalSamples += samplesRead;
            }

            long totalFrames = totalSamples / channels;

            if (startFrame >= totalFrames ||
                endFrame > totalFrames)
            {
                throw new ArgumentException(
                    "Выделение выходит за границы аудиофайла.");
            }

            long dataSize = totalSamples * sizeof(float);

            if (dataSize > uint.MaxValue - 36)
                throw new InvalidOperationException(
                    "Размер результата превышает ограничение WAV.");

            writer.Flush();
            output.Position = 0;

            using var header = new BinaryWriter(
                output,
                System.Text.Encoding.ASCII,
                leaveOpen: true);

            header.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            header.Write((uint)(36 + dataSize));
            header.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            header.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            header.Write((uint)16);
            header.Write((ushort)3);
            header.Write((ushort)channels);
            header.Write((uint)sampleRate);
            header.Write((uint)(sampleRate * channels * sizeof(float)));
            header.Write((ushort)(channels * sizeof(float)));
            header.Write((ushort)32);

            header.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            header.Write((uint)dataSize);

            return outputPath;
        }
        catch
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);

            throw;
        }
    }

public string ChangeVolume(string sourcePath, double startSeconds, double endSeconds, float volumeMultiplier)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException(
                "Исходный аудиофайл не найден.", sourcePath);

        if (startSeconds < 0 || endSeconds <= startSeconds)
            throw new ArgumentException(
                "Некорректные границы выделения.");

        if (volumeMultiplier < 0 || volumeMultiplier > 2)
            throw new ArgumentOutOfRangeException(
                nameof(volumeMultiplier),
                "Громкость должна быть от 0 до 200%.");

        using var engine = new MiniAudioEngine();
        engine.RegisterCodecFactory(new FFmpegCodecFactory());

        using var stream = File.OpenRead(sourcePath);
        using var provider = new StreamDataProvider(
            engine, AudioFormat.DvdHq, stream);

        var formatInfo = provider.FormatInfo
            ?? throw new InvalidOperationException(
                "Не удалось определить формат аудио.");

        int sampleRate = provider.SampleRate;
        int channels = formatInfo.ChannelCount;

        if (sampleRate <= 0 || channels <= 0)
            throw new InvalidOperationException(
                "Некорректные параметры аудио.");

        long startFrame = (long)(startSeconds * sampleRate);
        long endFrame = (long)(endSeconds * sampleRate);

        long startSample = startFrame * channels;
        long endSample = endFrame * channels;

        string outputPath = Path.Combine(
            Path.GetTempPath(),
            $"AudioEditor_{Guid.NewGuid():N}.wav");

        try
        {
            using var output = File.Create(outputPath);
            using var writer = new BinaryWriter(output);

            writer.Write(new byte[44]);

            var buffer = new float[BufferSize];
            long totalSamples = 0;

            while (true)
            {
                int samplesRead = provider.ReadBytes(buffer.AsSpan());

                if (samplesRead <= 0)
                    break;

                for (int i = 0; i < samplesRead; i++)
                {
                    long sampleIndex = totalSamples + i;

                    if (sampleIndex >= startSample &&
                        sampleIndex < endSample)
                    {
                        buffer[i] *= volumeMultiplier;
                    }

                    writer.Write(buffer[i]);
                }

                totalSamples += samplesRead;
            }

            long totalFrames = totalSamples / channels;

            if (startFrame >= totalFrames || endFrame > totalFrames)
                throw new ArgumentException(
                    "Выделение выходит за границы аудиофайла.");

            long dataSize = totalSamples * sizeof(float);

            if (dataSize > uint.MaxValue - 36)
                throw new InvalidOperationException(
                    "Размер результата превышает ограничение WAV.");

            writer.Flush();
            output.Position = 0;

            using var header = new BinaryWriter(
                output,
                System.Text.Encoding.ASCII,
                leaveOpen: true);

            header.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            header.Write((uint)(36 + dataSize));
            header.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            header.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            header.Write((uint)16);
            header.Write((ushort)3);
            header.Write((ushort)channels);
            header.Write((uint)sampleRate);
            header.Write((uint)(sampleRate * channels * sizeof(float)));
            header.Write((ushort)(channels * sizeof(float)));
            header.Write((ushort)32);
            header.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            header.Write((uint)dataSize);

            return outputPath;
        }
        catch
        {
            if (File.Exists(outputPath))
                File.Delete(outputPath);

            throw;
        }
    }

}
