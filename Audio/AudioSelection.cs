namespace AudioEditor.Audio;

public class AudioSelection
{
    public double StartSeconds {get; set;}
    public double EndSeconds {get; set;}

    public double Duration => EndSeconds - StartSeconds;
    public bool IsEmpty => Duration <= 0;
}