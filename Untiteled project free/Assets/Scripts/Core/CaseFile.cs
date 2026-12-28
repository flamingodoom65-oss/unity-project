using System;

// Slot numbers describe the public pass register, never a Resident cast from a child ID.
// The permit identifies one row. The independent postal witness identifies one column.
[Serializable]
public sealed class CaseFile
{
    public const int Outside = -1;
    static readonly int[] Register =
    {
        (int)Resident.Mara, Outside, (int)Resident.Alex, (int)Resident.Iris,
        (int)Resident.Elena, (int)Resident.Darius, (int)Resident.Nadia, (int)Resident.Victor
    };
    static readonly string[] Pads = { "Fern", "Bell", "Lantern", "Wren" };
    public int Assignment = Outside, Hostile = Outside;
    public Resident Manager;
    public int NoticeDay, StatementDay, DispatchDay, ResolvedDay, LastError, Mistakes;
    public bool Archived;
    public int Objects, Impressions, Explained;
    public int[] Seen = new int[7], SeenDay = new int[7];
    public int ReviewDay, ReviewLevel, ReadLevel;
    public static CaseFile Draw(RunRandom roles, bool testHostile = false)
    {
        // Always consume the same role draws, regardless of optional features or outcome.
        int manager=roles.Next()%BuildingLife.Adults;
        bool local=roles.Next()%100<85;
        int candidate=roles.Next()%BuildingLife.Adults;
        var file=Fixed(local ? candidate : Outside,(Resident)manager);
        bool rare=roles.Next()%100<5;
        int other=roles.Next()%(BuildingLife.Adults-(local?1:0));
        if (testHostile && rare) file.Hostile=local && other>=candidate ? other+1 : other;
        return file;
    }


    public static CaseFile Fixed(int assignment, Resident manager)
    {
        if (assignment<Outside || assignment>=BuildingLife.Adults || !BuildingLife.Adult(manager))
            throw new ArgumentOutOfRangeException();
        return new CaseFile { Assignment=assignment, Manager=manager };
    }

    int Slot => Array.IndexOf(Register,Assignment);
    public Resident Witness => Slot/2 == 3 ? Resident.Mara : Resident.Victor;
    public bool Both => NoticeDay>0 && StatementDay>0;
    public bool Solved => ResolvedDay>0;
    public static string Entry(int candidate) => candidate==Outside ? "Outside desk" : ((Resident)candidate).ToString();
    public string Pair => NoticeDay==0 ? "" : Entry(Register[Slot & ~1])+"  /  "+Entry(Register[Slot | 1]);
    public string Pad => NoticeDay==0 ? "" : Pads[Slot/2];
    public string Ink => StatementDay==0 ? "" : Slot%2==0 ? "Blue" : "Red";
    public string Signers => StatementDay==0 ? "" : Slot%2==0 ?
        "Mara, Alex, Elena, Nadia" : "Outside desk, Iris, Darius, Victor";
    public bool OnPermit(int suspect) => NoticeDay>0 && Array.IndexOf(Register,suspect)>=0 &&
        Array.IndexOf(Register,suspect)/2==Slot/2;
    public bool OnStatement(int suspect) => StatementDay>0 && Array.IndexOf(Register,suspect)>=0 &&
        Array.IndexOf(Register,suspect)%2==Slot%2;

    public void ReadNotice(int day)
    {
        if (NoticeDay==0) NoticeDay=day;
    }

    public bool Interview(Resident person, int day, int watch)
    {
        if (person!=Witness || !BuildingLife.At(person,watch).Visible) return false;
        return TakeStatement(day,false);
    }

    public bool Archive(int day) => TakeStatement(day,true);

    bool TakeStatement(int day,bool copy)
    {
        if (StatementDay!=0 || day<(copy?3:2)) return false;
        StatementDay=day;
        Archived=copy;
        return true;
    }

    public bool Listen(int day)
    {
        if (!Both || day<3 || DispatchDay!=0) return false;
        DispatchDay=day;
        return true;
    }

    public string Next(int day)
    {
        if (Solved) return "Case closed on Day "+ResolvedDay+".";
        if (NoticeDay==0) return "Read the pass notice on Floor 1.";
        if (StatementDay==0)
            return day>=3 ? "Ask "+Witness+" or collect a copy at the mailboxes." :
                "Ask "+Witness+" about the seal from Day 2.";
        if (DispatchDay==0) return "Use the call box on Floor 4 from Day 3.";
        if (LastError==day) return "Review the records. Try again tomorrow.";
        return "Compare both lists. One entry matches.";
    }

    public bool CanFile(int day) => Both && DispatchDay>0 && !Solved && day>LastError;

    public string Outcome => !Solved ? "" : Assignment==Outside
        ? "The observer works off site. No resident was assigned."
        : $"{Entry(Assignment)} signed the observer register.";

    public string ClosingNote => !Solved ? "" : Assignment switch
    {
        (int)Resident.Mara => "The page under the fern sketch bears the office stamp. The sketches themselves were real.",
        (int)Resident.Victor => "An appointment slip is tucked behind the forecast card. His sister really does take the ferry.",
        (int)Resident.Alex => "A district time sheet covers the gap between two buses. The kitchen timer is just a timer.",
        (int)Resident.Elena => "Her second rota bears the district seal. It covers the hours between her shifts.",
        (int)Resident.Nadia => "The office paid for the extra hours after closing. The duplicate receipts were for the shop.",
        (int)Resident.Iris => "A dispatch slip was folded into the deck box. The symbols were only repair marks.",
        (int)Resident.Darius => "The office rented a seat with a view of the landing. The ledger really was for darts.",
        _ => "The pass came back from the district van. The outside desk signed in and out. No key went to a resident."
    };

    public void Observe(Resident who, int day, int watch)
    {
        if (!BuildingLife.Adult(who) || !BuildingLife.At(who,watch).Visible) return;
        Seen[(int)who]=watch;
        SeenDay[(int)who]=day;
    }

    public void Inspect(Resident who)
    {
        if (!BuildingLife.Adult(who)) return;
        Objects |= 1<<(int)who;
    }

    public void Ask(Resident who,bool explained)
    {
        if (!BuildingLife.Adult(who)) return;
        Impressions |= 1<<(int)who;
        if (explained) Explained |= 1<<(int)who;
    }

    // The district office follows the player's desk activity even with no local agent.
    public static int Level(double risk) => risk>=90?4:risk>=75?3:risk>=50?2:risk>=25?1:0;
    public void Review(double risk,int day)
    {
        int level=Level(risk);
        if (level==ReviewLevel) return;
        ReviewLevel=level;
        ReviewDay=day;
        ReadLevel=0;
    }
    public string Office => ReviewLevel switch
    {
        1=>"The district office flagged unusual desk activity.",
        2=>"An outside investigator requested the transaction log.",
        3=>"A formal warning arrived. The office is building a case.",
        4=>"A summons is pending. Stop risky work and take days off.",
        _=>"No open district inquiry."
    };

    public bool Valid(int day)
    {
        if (!BuildingLife.Adult(Manager) || Assignment<Outside || Assignment>=7 ||
            Hostile<Outside || Hostile>=7 || (Hostile>=0 && Hostile==Assignment) ||
            Seen==null || Seen.Length!=7 || SeenDay==null || SeenDay.Length!=7 ||
            ((Objects|Impressions|Explained)&~127)!=0 || (Explained&~Impressions)!=0 ||
            ReviewLevel<0 || ReviewLevel>4 || (ReadLevel!=0 && ReadLevel!=ReviewLevel) ||
            ReviewDay<0 || ReviewDay>day) return false;
        for(int i=0;i<7;i++)
            if ((uint)Seen[i]>=12 || SeenDay[i]<0 || SeenDay[i]>day ||
                (SeenDay[i]>0 && !BuildingLife.At((Resident)i,Seen[i]).Visible)) return false;
        return NoticeDay>=0 && NoticeDay<=day && StatementDay>=0 && StatementDay<=day &&
            (!Archived || StatementDay>=3) && (StatementDay==0 || StatementDay>=2) &&
            DispatchDay>=0 && DispatchDay<=day &&
            (DispatchDay==0 || (Both && DispatchDay>=3 && DispatchDay>=StatementDay && DispatchDay>=NoticeDay)) &&
            LastError>=0 && LastError<=day && Mistakes>=0 && Mistakes<=LastError &&
            (LastError==0 ? Mistakes==0 : Mistakes>0 && DispatchDay>0 && LastError>=DispatchDay) &&
            ResolvedDay>=0 && ResolvedDay<=day &&
            (!Solved || (DispatchDay>0 && ResolvedDay>=DispatchDay && ResolvedDay>LastError));
    }
}

public sealed partial class Household
{
    public CaseFile Case;
    public bool FriendlyManager => Jobs.Friendly || (Case!=null &&
        People.Standing[(int)Case.Manager]==Disposition.Friendly);

    public bool FileConclusion(int choice,int day)
    {
        if (choice<CaseFile.Outside || choice>=BuildingLife.Adults || !Case.CanFile(day)) return false;
        if (choice==Case.Assignment)
        {
            Case.ResolvedDay=day;
            return true;
        }
        Case.LastError=day;
        Case.Mistakes++;
        ChangeTrust(choice==CaseFile.Outside ? Case.Manager : (Resident)choice,-15);
        return false;
    }
}
