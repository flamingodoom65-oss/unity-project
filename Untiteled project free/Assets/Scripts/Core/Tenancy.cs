public sealed partial class Household
{
    public Errands Jobs=new Errands();
    public const int Rent=300;
    public int EvictionDay, PaidRentDay, GraceDay, NoticeRead;
    public bool Evicted;

    public bool PayRent(int day)
    {
        if(Evicted || Arrears==0 || !Post(day,-Arrears,"Rent")) return false;
        Arrears=0;
        EvictionDay=0;
        PaidRentDay=day;
        return true;
    }

    void RentDay(int day)
    {
        if(Evicted) return;
        if(day>=NextRent)
        {
            Arrears+=Rent;
            NextRent+=30;
        }
        if(Arrears==0 || PayRent(day)) return;
        if(EvictionDay==0)
        {
            // One final warning day for everyone. Friendly tenants get two extra days once.
            EvictionDay=day+1;
            if(FriendlyManager && GraceDay==0)
            {
                GraceDay=day;
                EvictionDay+=2;
            }
        }
        else if(day>=EvictionDay) Evicted=true;
    }

    public bool NeedsNotice(int day) => day!=NoticeRead && (Arrears>0 ||
        NextRent-day==7 || NextRent-day==1 || PaidRentDay==day);

    public string RentNotice(int day)
    {
        if(Evicted) return "Tenancy ended";
        if(Arrears>0)
        {
            if(EvictionDay==0) return $"Rent overdue   ${Arrears}";
            string stage=EvictionDay-day==1 ? "Final warning" : "Grace";
            return $"{stage}   /   ${Arrears} by Day {EvictionDay}";
        }
        if(PaidRentDay==day) return $"Rent paid   /   Next bill Day {NextRent}";
        return $"Rent   ${Rent}   /   Day {NextRent}" + (NextRent-day<=7 ? $"   /   {NextRent-day}d left" : "");
    }
}
