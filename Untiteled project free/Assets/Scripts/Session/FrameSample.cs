using UnityEngine;

// A bounded sample of gameplay frames for local diagnostics. No network or player data.
public sealed class FrameSample
{
    readonly int[] histogram=new int[251];
    float warmup=2f;
    double seconds;
    int count;
    public string Summary { get; private set; }="Play for 12 seconds to measure frame pacing.";

    public void Add(float dt)
    {
        if(seconds>=10 || !(dt>0)) return;
        if(warmup>0) { warmup-=dt;return; }
        histogram[Mathf.Clamp(Mathf.RoundToInt(dt*1000),0,250)]++;
        count++;
        seconds+=dt;
        if(seconds<10) return;
        int target=(95*count+99)/100,ms=0;
        while(ms<250 && (target-=histogram[ms])>0) ms++;
        Summary=$"First 10s    /    {count/seconds:0.0} FPS    /    p95 {ms}"+(ms==250?"+":"")+" ms";
        Debug.Log("[Playtest] Frames "+Summary);
    }
}
