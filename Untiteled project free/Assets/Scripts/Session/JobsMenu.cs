using UnityEngine;

public sealed partial class SessionMenu
{
    Tenement building;
    void Cue(Station kind)
    {
        if(building) building.Play(kind,Resident.Nadia);
    }

    void Notices()
    {
        var root=VisitPage("NOTICES",580,654);
        var jobs=Run.Home.Jobs;
        Line(Run.Home.RentNotice(Run.Clock.Day),166,true);
        Line(jobs.Objective,118);
        for(int i=1;i<=3;i++)
        {
            var job=(Job)i;
            string label=Errands.Name(job)+"   /   "+(jobs.Done(job)?"PAID TODAY":jobs.Active==job?"IN PROGRESS":$"+${Run.Home.Earn(Errands.Pay(job))}");
            ButtonAt(root,label,0,55-55*(i-1),518,()=>Brief(job));
        }
        Line($"Manager  {Run.Home.Case.Manager}    /    Trust  {jobs.ManagerTrust}    /    "+
            (Run.Home.FriendlyManager?"Friendly":"Friendly at 25")+"    /    +8 per job",-104);
        ButtonAt(root,"PASS NOTICE",-133,-152,242,Permit);
        ButtonAt(root,"FLOOR GUIDE",133,-152,242,()=>Guide(1));
        ButtonAt(root,"RENT",-133,-202,242,()=>Bill());
        ButtonAt(root,"CLOSE   /   E OR ESC",133,-202,242,Resume);
    }

    void Brief(Job job)
    {
        var root=VisitPage("JOB SLIP",484,640);
        var jobs=Run.Home.Jobs;
        Line(Errands.Name(job)+$"   /   ${Run.Home.Earn(Errands.Pay(job))}",117,true);
        Line(Errands.Brief(job),68);
        Line("No suspicion. Paid on completion, once per day.",20);
        bool assigned=jobs.Active==job;
        bool free=jobs.Active==Job.None && !jobs.Done(job);
        Line(jobs.Done(job)?"Paid today. Check back tomorrow.":jobs.Active!=Job.None ? jobs.Objective:"One active job at a time.",-40,true);
        ButtonAt(root,"BACK",-130,-156,240,Notices);
        if(assigned || free)
            ButtonAt(root,assigned?"DROP JOB":"ACCEPT",130,-156,240,()=>
            {
                if(assigned) { jobs.Cancel(); Notices(); }
                else if(jobs.Accept(job,Run.Clock.ActiveSeconds)) Resume();
            });
    }

    void WorkAt(TaskSite site)
    {
        var jobs=Run.Home.Jobs;
        if(!jobs.Needed(site))
        {
            Note("JOB SLIP","No work due here.",jobs.Objective,"Check the notices opposite the grocery counter.");
            return;
        }
        if(site==TaskSite.Phone) { CallBox(0); return; }
        CompleteSite(site);
    }

    void CompleteSite(TaskSite site)
    {
        string result=Run.Home.Jobs.Complete(site,Run);
        bool finished=Run.Home.Jobs.Active==Job.None;
        Cue(finished?Station.Counter:Station.Parcel);
        Note(finished?"JOB COMPLETE":"JOB SLIP",result,Balance(),finished?"Check the ledger for your payment.":$"Press {GameInput.BagName} to review your next step.");
    }

    void CallBox(int progress,bool error=false)
    {
        var root=VisitPage("CALL BOX",472);
        Line("Restore the three lamps from left to right.",113);
        string[] lamps={"AMBER","BLUE","RED"};
        int first=Run.Clock.Day%3;
        Line(lamps[first]+"    /    "+lamps[(first+2)%3]+"    /    "+lamps[(first+1)%3],65,true);
        for(int i=0;i<3;i++)
        {
            int lamp=i;
            ButtonAt(root,lamps[i],(i-1)*164,0,148,()=>
            {
                Cue(Station.Phone);
                if(lamp!=(first+3-progress)%3) CallBox(0,true);
                else if(progress==2) CompleteSite(TaskSite.Phone);
                else CallBox(progress+1);
            });
        }
        Line(error?"Wrong lamp. Start again.":$"Lights restored   {progress} / 3",-67,true);
        ButtonAt(root,"LEAVE   /   E OR ESC",0,-159,312,Resume);
    }
}
