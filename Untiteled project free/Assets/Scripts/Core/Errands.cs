using System;

public enum Job { None, Cleaning, Delivery, Phone }
public enum TaskSite { Mop, SpillA, SpillB, SpillC, Post, ParcelShelf, Phone }

[Serializable]
public sealed class Errands
{
    public Job Active;
    public int Steps, PaidToday;
    public double Started, LastDuration;
    public int[] Trust = new int[7];
    public int ManagerTrust;
    public bool Friendly => ManagerTrust>=25;

    public static string Name(Job job) => job switch
    {
        Job.Cleaning=>"Sweep the hall", Job.Delivery=>"Parcel for Darius", Job.Phone=>"Fix the call box", _=>"No job"
    };
    public static int Pay(Job job) => job switch { Job.Cleaning=>16, Job.Delivery=>20, Job.Phone=>12, _=>0 };
    public static string Brief(Job job) => job switch
    {
        Job.Cleaning=>"Take the mop by the board. Clean 3 spills on Floor 1.",
        Job.Delivery=>"Collect at the mailboxes. Leave by the dice room on 2.",
        Job.Phone=>"Reset the public phone beside the Tarot room on 4.",
        _=>"Find jobs on the ground floor."
    };
    public string Objective => Active switch
    {
        Job.Cleaning when Steps==0 => "F1   /   Take the mop next to the board",
        Job.Cleaning => "F1   /   Mop spills   " + ((Steps>>1&1)+(Steps>>2&1)+(Steps>>3&1))+"/3",
        Job.Delivery when Steps==0 => "F1   /   Pick up the parcel at the mailboxes",
        Job.Delivery => "F2   /   Leave parcel on the shelf opposite Dice",
        Job.Phone => "F4   /   Reset the phone opposite Tarot",
        _ => "Jobs available on Floor 1"
    };

    public bool Done(Job job) => (PaidToday & (1<<(int)job))!=0;
    public bool Accept(Job job,double activeSeconds)
    {
        if(Active!=Job.None || Pay(job)==0 || Done(job)) return false;
        Active=job; Steps=0; Started=activeSeconds;
        return true;
    }

    public void Cancel() { Active=Job.None; Steps=0; }

    public bool Needed(TaskSite site) => Active switch
    {
        Job.Cleaning => site==TaskSite.Mop ? Steps==0 :
            (uint)((int)site-1)<3 && Steps!=0 && (Steps&(1<<(int)site))==0,
        Job.Delivery => site==(Steps==0?TaskSite.Post:TaskSite.ParcelShelf),
        Job.Phone => site==TaskSite.Phone,
        _ => false
    };

    public string Complete(TaskSite site,RunState run)
    {
        if(!Needed(site) || run.Home.Jobs!=this || run.Home.Evicted) return "No work due here.";
        if(Active==Job.Cleaning)
        {
            int progress=Steps | (1<<(int)site);
            if(progress!=15) { Steps=progress; return Objective; }
        }
        if(site==TaskSite.Post) { Steps=1; return Objective; }
        var job=Active;
        if(!run.Home.Post(run.Clock.Day,Pay(job),Name(job))) return "Cash limit reached.";
        PaidToday|=1<<(int)job;
        LastDuration=Math.Max(0,run.Clock.ActiveSeconds-Started);
        var person=job==Job.Cleaning?Resident.Nadia:job==Job.Delivery?Resident.Darius:Resident.Iris;
        Trust[(int)person]=Math.Min(100,Trust[(int)person]+8);
        ManagerTrust=Math.Min(100,ManagerTrust+8);
        run.Home.Contact(run.Stats,person.ToString(),Trust[(int)person]>=25);
        Cancel();
        return $"Paid ${Pay(job)}   /   {person} +8   /   {Math.Ceiling(LastDuration)}s active";
    }

    public bool Valid()
    {
        if((uint)Active>3 || (PaidToday&~14)!=0 || Done(Active) ||
            !(Started>=0 && Started<double.PositiveInfinity && LastDuration>=0 && LastDuration<double.PositiveInfinity) ||
            Trust==null || Trust.Length!=7 || ManagerTrust<0 || ManagerTrust>100) return false;
        foreach(int n in Trust) if(n< -100 || n>100) return false;
        return Active switch
        {
            Job.Cleaning=>Steps==0 || (Steps>0 && Steps<15 && (Steps&1)==1),
            Job.Delivery=>Steps==0 || Steps==1,
            _=>Steps==0
        };
    }
}
