using System;
using System.Collections.Generic;

[Flags]
public enum HomeChange
{
    None = 0, BedroomDoor = 1, BathroomDoor = 2,
    BedroomLightOff = 4, EntryLightOff = 8, KitchenLightOff = 16,
    MealTaken = 32, WaterTaken = 64
}

[Serializable]
public class Transaction
{
    public int Day, Amount;
    public string Reason;
}

[Serializable]
public sealed class Household
{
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

    public void StartDay(int day, Vitals stats)
    {
        if (day >= NextRent)
        {
            Arrears += 300;
            NextRent += 30;
        }
        if (Arrears > 0 && Post(day, -Arrears, "Rent")) Arrears = 0;
    }

    public string RentNotice(int day) => Arrears > 0
        ? $"Rent overdue   ${Arrears}"
        : $"Rent   $300   /   Day {NextRent}" + (NextRent - day <= 7 ? $"   /   {NextRent-day}d left" : "");

    public bool Valid(int day)
    {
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
