namespace Titan.Awakening
{
    // One intro, then two alternating windows of the same original stereo recording.
    public static class ScoreLoop
    {
        public const double In=12.75, Out=35.75, Fade=2, Period=Out-In;
        public static double Start(int index) => index==0 ? 0 : Out+(index-1)*Period;
        public static double End(int index) => Start(index+1)+Fade;
        public static float Gain(int index,double seconds)
        {
            double into=seconds-Start(index);
            if(into<0 || seconds>=End(index)) return 0;
            double blend=System.Math.Min(index==0 ? 1:into/Fade,(End(index)-seconds)/Fade);
            return (float)System.Math.Sin(System.Math.Min(1,blend)*System.Math.PI*.5);
        }
    }
}
