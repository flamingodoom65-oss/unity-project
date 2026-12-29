using System;

public sealed class FalseRoom
{
    public readonly int Changes, Exit;
    public int Marked { get; private set; }
    public bool Ready => Marked==Changes;
    public FalseRoom(int seed)
    {
        var r=new RunRandom((uint)seed);
        for (int i=0;i<3;i++)
        {
            int bit;
            do bit=1<<(r.Next()%6); while ((Changes&bit)!=0);
            Changes|=bit;
        }
        Exit=r.Next()%2;
    }
    public bool Find(int index)
    {
        if ((uint)index>=6 || (Changes&(1<<index))==0) return false;
        Marked|=1<<index;
        return true;
    }
    public bool Leave(int door) => Ready && door==Exit;
}

public sealed class DreamSequence
{
    public readonly int[] Sequence=new int[3];
    public int Matched { get; private set; }
    public int Mistakes { get; private set; }
    public bool Complete=>Matched==3;
    public DreamSequence(int seed)
    {
        var r=new RunRandom((uint)seed);
        for(int i=0;i<3;i++)
            Sequence[i]=i==0?r.Next()%3:(Sequence[i-1]+1+r.Next()%2)%3;
    }
    public void Press(int symbol)
    {
        if (Complete) return;
        if (Sequence[Matched]==symbol) Matched++;
        else { Matched=0; Mistakes++; }
    }
}

// The landing inside the apartment has an unobstructed strip along z=6.2.
// Keep the apparition on that strip, including during investigations.
public sealed class ApartmentPatrol
{
    public const double Lane=6.2, RefugeX=-6.5, RefugeZ=8.4;
    public double X { get; private set; }
    public int Direction { get; private set; }
    public int Hits { get; private set; }
    public bool Seen { get; private set; }
    public bool Listening => listen>0;
    public double Grace { get; private set; }=3;
    double target, listen, stride, wait;
    public ApartmentPatrol(double playerX)
    {
        X=playerX<-3 ? 1.4 : -6.5;
        Direction=X>0 ? -1 : 1;
    }

    public enum Result { Moving, Creak, Hit, Escape, Caught }
    public Result Step(double dt,double x,double z,double distance,bool crouch,double sanity,RunRandom random)
    {
        if (Math.Abs(x-RefugeX)<1.02 && Math.Abs(z-RefugeZ)<.94 || x>2.65) return Result.Escape;
        Grace=Math.Max(0,Grace-dt);
        wait=Math.Max(0,wait-dt);
        listen=Math.Max(0,listen-dt);
        bool noisy=false;
        if (sanity<30 && !crouch)
        {
            stride+=distance;
            if (stride>=1.55)
            {
                stride%=1.55;
                noisy=random.Next()%100<20;
                if (noisy) { listen=2.4; target=Math.Max(-6.5,Math.Min(1.4,x)); }
            }
        }
        double ahead=(x-X)*Direction, side=Math.Abs(z-Lane);
        Seen=sanity<20 && !crouch && ahead>0 && ahead<4.2 && side<Math.Min(2,.35+ahead*.52);
        if (listen>0 && Math.Abs(target-X)>.15) Direction=target>X?1:-1;
        if (wait<=0)
        {
            X+=Direction*dt*(Listening||Seen?2.8:1.4);
            if (X>=1.4 || X<=-6.5)
            {
                X=Math.Max(-6.5,Math.Min(1.4,X));
                Direction=X>0?-1:1;
                wait=.9;
            }
        }
        if (Grace<=0 && (x-X)*(x-X)+side*side<.91)
        {
            Hits++;
            Grace=5;
            Direction=x<X?1:-1;
            listen=0;
            return Hits==1 ? Result.Hit : Result.Caught;
        }
        return noisy?Result.Creak:Result.Moving;
    }
}
