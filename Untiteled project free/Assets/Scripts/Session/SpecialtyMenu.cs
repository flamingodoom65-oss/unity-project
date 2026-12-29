using UnityEngine;
using static SurvivalHud;

public sealed partial class SessionMenu
{
    Supplies Bag => Run.Home.Stock;
    RunRecord Record => Run.Home.Record;
    CollectionBook Book => session.Collection;

    void Shop()
    {
        if(!Work.Specialist) { Desktop("The specialty shop opens at mastery 80."); return; }
        var root=Page("SPECIALTY SHOP",638,656);
        Line($"Cash  ${Run.Home.Cash}     /     Suspicion {Work.Suspicion:0.#}     /     Mastery {Work.Mastery}",196,true);
        string sub=Work.Private(Day)?$"ACTIVE UNTIL DAY {Work.PrivacyUntil}":"$120";
        ButtonAt(root,"PRIVACY SERVICE     /     "+sub,0,131,498,()=>Offer(null));
        for(int i=0;i<Specialty.Count;i++)
        {
            Product product=Product.Ward+i;
            var spec=Specialty.For(product);
            ButtonAt(root,$"{spec.Name.ToUpperInvariant()}     /     ${spec.Price}",0,74-56*i,498,()=>Offer(product));
        }
        Paragraph("Service starts immediately. Collect parcels on Floor 1.\nReview the terms before you order.",-168);
        ButtonAt(root,"BACK",0,-247,336,Computer);
    }

    void Offer(Product? item,string error="")
    {
        bool sub=!item.HasValue;
        var spec=sub?default:Specialty.For(item.Value);
        int price=sub?120:spec.Price, risk=sub?5:spec.Suspicion;
        var root=Page(sub?"PRIVACY":spec.Name.ToUpperInvariant(),626,664);
        Line($"Cost  ${price}    /    Cash  ${Run.Home.Cash}    /    Suspicion +{risk}",190,true);
        Paragraph(sub?"Seven days. Halves new attempt risk and doubles recovery on days off.":spec.Detail,122,false,78);
        Paragraph(sub?"Starts immediately. Purchases cannot be cancelled.":
            "Delivery in 60 world seconds. Refunds return the price only.\nAny suspicion stays on your record.",43);
        string note=Work.Private(Day) && sub?$"Already active until Day {Work.PrivacyUntil}.":
            risk>0 && Record.Suspended(Day)?$"Desk agreement in force until Day {Record.StandDownUntil}.":
            risk>0 && Record.LastChance?"FINAL WARNING / Buying this will lead to arrest.":
            risk>0 && Work.Suspicion+risk>=90?"Buying this will trigger a district summons.":
            "Check the cost before you confirm.";
        Paragraph(error==""?note:error,-41,true,76);
        if((!Work.Private(Day) || !sub) && !(risk>0 && Record.Suspended(Day)))
            ButtonAt(root,$"CONFIRM   /   ${price}",0,-142,412,()=>RiskCheck(risk,()=>
            {
                if(sub)
                {
                    if(!Work.BuyPrivacy(Run.Home,Day)) { Offer(item,"Purchase unavailable. Check your balance.");return; }
                    Desktop("Privacy active for seven days.");
                }
                else
                {
                    string reason=Run.Home.Purchase(item.Value,1,Destination.Mailbox,Day,Run.Clock.WorldSeconds,out var receipt);
                    if(reason!=null) { Offer(item,reason);return; }
                    Cue(Station.Parcel);
                    Desktop($"Parcel #{receipt.Number} ordered. Collect on Floor 1 in 60s.");
                }
            },()=>Offer(item)));
        ButtonAt(root,"BACK",0,-230,336,Shop);
    }

    // The final confirmation is shared by the board and every purchase that raises risk.
    void RiskCheck(double risk,System.Action action,System.Action cancel)
    {
        if(risk<=0) { action();return; }
        if(Record.Suspended(Day)) { Desktop($"Desk agreement until Day {Record.StandDownUntil}. Paid shifts are available.");return; }
        if(!Record.Pending) { action();return; }
        if(!Record.Warned) { District();return; }
        var root=Page("FINAL NOTICE",488,650);
        Paragraph("The office has your earlier record.\nThis action will close the investigation and end the run in arrest.",89,true,80);
        Paragraph("Day "+Record.SummonsDay+"   /   "+Record.Evidence,12);
        ButtonAt(root,"CANCEL AND KEEP PLAYING",0,-66,448,cancel.Invoke);
        ButtonAt(root,"PROCEED   /   ACCEPT ARREST",0,-154,448,action.Invoke);
    }

    void Gear(string message="")
    {
        var root=Page("SPECIAL GOODS",638,668);
        Line($"Ward charges   {Bag.InBag(Product.Ward)}    /    Used   {Bag.WardsUsed}    /    Feed   {Bag.InBag(Product.PetFood)}",198,true);
        if(Bag.InBag(Product.Ward)>0 && !Horror.AtHome)
            Line(Bag.Protected?"Ward ready. Return home to unequip.":"Return home to equip your ward.",131);
        else if(Bag.InBag(Product.Ward)>0)
            ButtonAt(root,Bag.Protected?"SILVER CROSS   /   UNEQUIP":"SILVER CROSS   /   EQUIP",0,135,460,()=>
            {
                Bag.ToggleWard();
                Cue(Station.Phone);
                Gear(Bag.Protected?"Equipped. One charge against a fatal encounter.":"The cross is in your pockets.");
            });
        else Line("No ward. The specialty shop opens at mastery 80.",131);
        ButtonAt(root,Bag.Snake?"RIBBON SNAKE   /   CARE":"RIBBON SNAKE   /   TANK EMPTY",0,74,460,()=>Pet(true));
        for(int n=0;n<2;n++)
        {
            Product p=Product.Ember+n;
            ButtonAt(root,$"{Specialty.For(p).Name.ToUpperInvariant()}   x{Bag.InBag(p)}",0,13-n*61,460,()=>Token(p));
        }
        Paragraph(message==""?"Display pieces are in Esc / Run & Collection.":message,-137,true,86);
        ButtonAt(root,"BACK",-136,-240,252,()=>OtherItems());
        ButtonAt(root,"CLOSE",136,-240,252,Resume);
    }

    void Token(Product item)
    {
        var spec=Specialty.For(item);
        var root=Page(spec.Name.ToUpperInvariant(),494,604);
        Line($"Single use    /    Carried   {Bag.InBag(item)}",118,true);
        Paragraph(spec.Detail,61);
        Line($"Hunger {Run.Stats.Hunger:0.#}    /    Thirst {Run.Stats.Thirst:0.#}    /    Comfort {Run.Stats.Comfort:0.#}",0);
        if(Bag.InBag(item)>0) ButtonAt(root,"BREAK ONE",0,-75,356,()=>
        {
            bool used=Bag.BreakToken(item,Run.Stats);
            if(used) Cue(Station.Phone);
            Gear(used?"The token crumbles. "+spec.Detail:"Kept the token. Check its cost and your meters.");
        });
        ButtonAt(root,"BACK",0,-160,334,()=>Gear());
    }

    void Pet(bool fromBag,string message="")
    {
        var root=VisitPage("RIBBON SNAKE",590,658);
        bool fed=Bag.FedDay==Day;
        Line($"Day {Day}     /     Feed tins {Bag.InBag(Product.PetFood)}     /     Days cared for {Bag.CareDays}",161,true);
        SnakePrint(root,fed);
        Paragraph(!Bag.Snake?"Order a snake on the laptop at mastery 80.\nCollect it at the mailboxes to install its tank in the bedroom.":
            fed?"Fed today. It watches you from beneath the cork.":"One tin per day. Up to +2 base sanity and +3 comfort.\nFind pet food at the shop on Floor 1.",-32,true,72);
        if(Bag.Snake && !fed && !Horror.AtHome && fromBag)
            Line("Return to the bedroom tank to feed.",-113);
        else if(Bag.Snake && !fed)
            ButtonAt(root,"FEED   /   ONE TIN",0,-113,372,()=>
            {
                bool ok=Bag.Feed(Run);
                if(ok) Cue(Station.Tank);
                Pet(fromBag,ok?"The lid clicks shut.":"You need a tin of pet food.");
            });
        Line(message,-162);
        ButtonAt(root,fromBag?"BACK":"CLOSE   /   E",0,-226,344,()=>{ if(fromBag) Gear(); else Resume(); });
    }

    void SnakePrint(Transform parent,bool fed)
    {
        Box(parent,"Tank",0,74,272,81,new Color(.12f,.18f,.16f));
        if(!Bag.Snake) return;
        for(int i=0;i<21;i++)
        {
            float y=72+Mathf.Sin(i*.53f)*(fed?9:16);
            Box(parent,"Scale",i*11-110,y,13,i==20?20:13,i%3==0?FocusColor:new Color(.37f,.55f,.39f));
            if(i==20) Box(parent,"Eye",111,y+3,4,4,Ink);
        }
    }
}
