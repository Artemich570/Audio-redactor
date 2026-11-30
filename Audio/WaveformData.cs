namespace AudioEditor.Audio;

public class WaveformData
{
    public float[] MinValues {get; set;} = [];
    public float[] MaxValues {get; set;} = [];

    public int SampleCount {get; set;}

    public int PointCount{
        get
        {
            return MinValues.Length;
        }
    }
}