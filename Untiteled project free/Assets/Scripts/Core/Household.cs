using System;
using System.Collections.Generic;

[Flags]
public enum HomeChange
{
    None = 0, BedroomDoor = 1, BathroomDoor = 2,
    BedroomLightOff = 4, EntryLightOff = 8, KitchenLightOff = 16,
    MealTaken = 32, WaterTaken = 64, FrontDoor = 128
}

[Serializable]
public class Transaction
{
    public int Day, Amount;
    public string Reason;
}

[Serializable]
public sealed partial class Household
{
    public Desk Desk = new Desk();
    public Supplies Stock = new Supplies();
    public int IsolatedDays, SocialGain;
    public bool Isolation, HadContact;
    public List<string> FriendsToday = new List<string>();
    public HomeChange Changes;
    public int LastRestDay, Cash = 150, NextRent = 30, Arrears;
    public List<Transaction> Ledger = new List<Transaction>();

    public bool Changed(HomeChange item) => (Changes & item) != 0;
    public void Set(HomeChange item, bool changed) =>
        Changes = changed ? Changes | item : Changes & ~item;

    public bool Post(int day, int amount, string reason)
    {
        if ((long)Cash + amount < 0 || (long)Cash + amount > int.MaxValue) return false;
        Cash += amount;
        Ledger.Add(new Transaction { Day = day, Amount = amount, Reason = reason });
        return true;
    }

    public bool CollectStarter(Supply item)
    {
        var change = item == Supply.Water ? HomeChange.WaterTaken : HomeChange.MealTaken;
        if (Stock.Count>=Supplies.BagLimit || item == Supply.Cheap || Changed(change)) return false;
        Set(change, true);
        Stock.Bag[(int)item]++;
        return true;
    }

    public bool Buy(Supply item, int day) =>
        Purchase((Product)item,1,Destination.Fridge,day,0,out _)==null;

    // Dialogue and ordinary work share the same daily limits.
    public void Contact(Vitals stats, string person, bool friendly)
    {
        HadContact = true;
        if (Cards.Active(Card.Hermit) && person!=Cards.Friend.ToString()) return;
        int gain = Math.Min(6 - SocialGain, friendly ? 3 : 1);
        stats.Social = Vitals.Clamp(stats.Social + gain);
        Record.Observe(stats);
        SocialGain += gain;
        if (!friendly || FriendsToday.Count >= 4 || FriendsToday.Contains(person)) return;
        FriendsToday.Add(person);
        stats.Sanity = Vitals.Clamp(stats.Sanity + .5);
    }

    public void StartDay(int day, Vitals stats)
    {
        NewSocialDay(day);
        Desk.EndDay(day - 1);
        Case?.Review(Desk.Suspicion,day);
        if (stats != null && !Cards.Active(Card.Hermit))
        {
            if (!HadContact) stats.Social = Vitals.Clamp(stats.Social - 3);
            IsolatedDays = stats.Social < 30 ? IsolatedDays + 1 : 0;
            if (IsolatedDays >= 10) Isolation = true;
            if (stats.Social > 50) Isolation = false;
            if (Isolation) stats.Sanity = Vitals.Clamp(stats.Sanity - 3 * stats.SleepModifier);
        }
        Cards.NextDay();
        Horror.MajorToday=0;
        HadContact = false;
        SocialGain = 0;
        FriendsToday.Clear();
        Jobs.PaidToday=0;
        if((day-1)%7==0) Stock.SmokedThisWeek=0;
        RentDay(day);
        Record.Dawn(day,this,stats);
    }

    public bool Valid(int day)
    {
        if (Record==null || !Record.Valid(day) || Cards==null || !Cards.Valid(day)) return false;
        if (Jobs==null || !Jobs.Valid() || EvictionDay<0 || PaidRentDay<0 || PaidRentDay>day ||
            GraceDay<0 || GraceDay>day || NoticeRead<0 || NoticeRead>day ||
            (Arrears==0 && EvictionDay!=0) || (Evicted && (Arrears==0 || EvictionDay>day))) return false;
        if (Desk == null || !Desk.Valid() || People==null || !People.Valid(day,Jobs.Trust,Rules.Guided)) return false;
        if (Stock == null || !Stock.Valid() || !Stock.ValidOrders(day) || FriendsToday == null || SocialGain < 0 || SocialGain > 6)
            return false;
        if (Cash < 0 || LastRestDay < 0 || LastRestDay > day || NextRent <= day ||
            NextRent % 30 != 0 || Arrears < 0 || Ledger == null) return false;
        long balance = 150;
        foreach (var t in Ledger)
        {
            if (t == null || t.Day < 1 || t.Day > day || string.IsNullOrEmpty(t.Reason)) return false;
            balance += t.Amount;
            if (balance < 0) return false;
        }
        return balance == Cash;
    }
}
