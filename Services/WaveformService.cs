using System;
using System.IO;
using SoundFlow.Abstracts;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Providers;
using SoundFlow.Structs;
using AudioEditor.Audio;

namespace AudioEditor.Services;

public class WaveformService
{
    private const int TargetPointCount = 2000;
    private const int BufferSize = 8192;

    public WaveformData Generate(string filePath)
    {
        using var engine = new MiniAudioEngine();

        engine.RegisterCodecFactory(new FFmpegCodecFactory());

        using var stream = File.OpenRead(filePath);

        using var provider = new StreamDataProvider(engine, AudioFormat.DvdHq, stream);

        int sampleCount = provider.Length;

        if (sampleCount <= 0){
            throw new InvalidOperationException("Аудиофайл не содержит данных.");
        }

        int pointCount = Math.Min(TargetPointCount, sampleCount);

        float[] minValues = new float[pointCount];
        float[] maxValues = new float[pointCount];

        Array.Fill(minValues, float.MaxValue);
        Array.Fill(maxValues, float.MinValue);

        float[] buffer = new float[BufferSize];

        int samplesReadTotal = 0;

        while (true)
        {
            int samplesRead = provider.ReadBytes(buffer.AsSpan());

            if (samplesRead <= 0)
                break;

            for (int i = 0; i < samplesRead; i++)
            {
                int sampleIndex = samplesReadTotal + i;

                int pointIndex = (int)(
                    (long)sampleIndex * pointCount / sampleCount);

                if (pointIndex >= pointCount)
                    pointIndex = pointCount - 1;

                float sample = buffer[i];

                if (sample < minValues[pointIndex])
                    minValues[pointIndex] = sample;

                if (sample > maxValues[pointIndex])
                    maxValues[pointIndex] = sample;
            }

            samplesReadTotal += samplesRead;
        }

        for (int i = 0; i < pointCount; i++)
        {
            if (minValues[i] == float.MaxValue)
                minValues[i] = 0;

            if (maxValues[i] == float.MinValue)
                maxValues[i] = 0;
        }

        return new WaveformData
        {
            MinValues = minValues,
            MaxValues = maxValues,
            SampleCount = samplesReadTotal
        };
    }
}