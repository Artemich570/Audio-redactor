using System;
using System.IO;
using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Codecs.FFMpeg;
using SoundFlow.Components;
using SoundFlow.Providers;
using SoundFlow.Structs;

using System.Diagnostics;

namespace AudioEditor.Services;

public class PlaybackService : IDisposable
{
    private MiniAudioEngine? _engine;
    private AudioPlaybackDevice? _device;
    private SoundPlayer? _player;
    private StreamDataProvider? _provider;
    private FileStream? _stream;

    public bool IsPlaying {get; private set;}
    public bool IsPaused {get; private set;}

    private double _requestedPositionSeconds;

    private float _volume = 1f;

    public double CurrentPosition
    {
        get
        {
            return _player?.Time ?? 0;
        }
    }

    public double Duration
    {
        get
        {
            return _player?.Duration ?? 0;

        }
    }
    
    public void Play(string filePath)
    {
        if (_player != null && IsPaused)
        {
            _player.Play();

            IsPlaying = true;
            IsPaused = false;
            return;
        }

        CleanupPlayer();

        _engine = new MiniAudioEngine();
        _engine.RegisterCodecFactory(new FFmpegCodecFactory());

        _stream = File.OpenRead(filePath);

        _provider = new StreamDataProvider(_engine, AudioFormat.DvdHq, _stream);

        var playbackFormat = new AudioFormat
        {
            Format = _provider.SampleFormat,
            SampleRate = _provider.SampleRate,
            Channels = _provider.FormatInfo!.ChannelCount
        };

        _device = _engine.InitializePlaybackDevice(null, playbackFormat);

        _player = new SoundPlayer(_engine, playbackFormat, _provider);

        _player.Volume = _volume;

        _device.MasterMixer.AddComponent(_player);

        _device.Start();

        if (_requestedPositionSeconds > 0)
        {
            _player.Seek((float)_requestedPositionSeconds);
        }
        _player.Play();

        IsPlaying = true;
    }
    
    private void CleanupPlayer()
    {
        _player?.Stop();
        _player?.Dispose();
        _provider?.Dispose();
        _stream?.Dispose();
        _device?.Dispose();
        _engine?.Dispose();

        _player = null;
        _provider = null;
        _stream = null;
        _device = null;
        _engine = null;

        IsPlaying = false;
        IsPaused = false;
    }

    public void Stop()
    {
        _requestedPositionSeconds = 0;
        CleanupPlayer();
    }

    public void Dispose()
    {
        Stop();
    }

    public void Pause()
    {
        if (_player == null || !IsPlaying)
        {
            return;
        }

        _player.Pause();

        IsPlaying = false;
        IsPaused = true;
    }

    public bool Seek(double positionSeconds)
    {
        double position = Math.Clamp(positionSeconds, 0, Duration > 0 ? Duration : double.MaxValue);

        _requestedPositionSeconds = position;

        if (_player == null)
            return true;

        return _player.Seek((float)position);
    }
    public void SetVolume(float volume)
    {
        _volume = Math.Clamp(volume/50f, 0f, 2f);

        _player?.Volume = _volume;
    }
}
