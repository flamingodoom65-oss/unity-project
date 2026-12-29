using System;
using UnityEngine;

public sealed partial class SessionMenu
{
    // At night the same catalogue is available on the counter terminal.
    void Groceries(bool other=false)
    {
        var root=VisitPage(other?"OTHER GOODS":"GROCERIES",562);
        bool staffed=BuildingLife.Here(Resident.Nadia,BuildingLife.Watch(Run.Clock));
        Line((staffed?"Nadia":"Self-service")+"     /     "+Balance(),156,true);
        for(int i=0;i<(other?4:3);i++)
        {
            Product product=(Product)(i+(other?3:0));
            if(!Run.Home.Rules.CanBuy(product))
            {
                if(i==0) Line("This course allows essentials and gifts only.",64);
                continue;
            }
            var goods=Goods.For(product);
            int left=Run.Home.Stock.Available(product,Run.Clock.Day);
            string count=left==int.MaxValue ? "" : left==0 ? "   /   SOLD OUT" : $"   /   {left} left";
            ButtonAt(root,$"{goods.Name}    ${Run.Home.Quote(product)}{count}",0,97-52*i,500,()=>OrderForm(product));
        }
        if(!other)Line("Essentials always in stock. Mail takes one world minute.",-64);
        ButtonAt(root,other?"GROCERIES":"OTHER GOODS",-127,-126,242,()=>Groceries(!other));
        ButtonAt(root,"RECEIPTS",127,-126,242,()=>Receipts(false));
        ButtonAt(root,"CLOSE   /   E OR ESC",0,-211,342,Resume);
    }

    string TradeWarning(Product item)
    {
        var h=Run.Home.Horror;
        if (Run.Home.Markup>0) return $"Gamma / +{Run.Home.Markup}%, rounded up. Confirmed price is binding.";
        if (!h.Cook && Run.Home.MealLoss>0 && (uint)item<3) return "Judgment / TheCook reduces restoration by 10%.";
        return h.Cook && (uint)item<3 ? $"TheCook / {HorrorRules.Fault(h.Level)}% fault. Free replacement or refund." : "";
    }

    string Balance() => $"Cash  ${Run.Home.Cash}     /     Pockets  {Run.Home.Stock.Count} of {Supplies.BagLimit}";

    void OrderForm(Product product,int quantity=1,bool delivery=false,string error="")
    {
        var goods=Goods.For(product);
        var root=VisitPage(goods.Name.ToUpperInvariant(),562,660);
        Line(Balance(),154,true);
        Line(Run.Home.MealLoss>0 && (uint)product<3 ?
            "If used now   /   "+ServingPreview((Supply)product) : goods.Detail,111).fontSize=15;
        StepAt(root,"-",-164,52,48,()=>OrderForm(product,Math.Max(1,quantity-1),delivery));
        Line($"{quantity} x ${Run.Home.Quote(product)}   /   ${Run.Home.Quote(product)*quantity}",52,true);
        StepAt(root,"+",164,52,48,()=>OrderForm(product,Math.Min(5,quantity+1),delivery));
        ButtonAt(root,(delivery?"":">   ")+"CARRY NOW",-132,-9,248,()=>OrderForm(product,quantity));
        ButtonAt(root,(delivery?">   ":"")+"MAILBOX",132,-9,248,()=>OrderForm(product,quantity,true));
        Line(delivery?"Delivery in 60 world seconds. Held until collected.":"Return unopened items with the receipt.",-68);
        Line(error!="" ? error : TradeWarning(product),-110,true).fontSize=15;
        ButtonAt(root,"CANCEL",-141,-193,264,()=>Groceries((int)product>=3));
        ButtonAt(root,$"CONFIRM   /   ${Run.Home.Quote(product)*quantity}",141,-193,264,()=>
        {
            string reason=Run.Home.Purchase(product,quantity,delivery?Destination.Mailbox:Destination.Carry,
                Run.Clock.Day,Run.Clock.WorldSeconds,out var receipt,Run.Events);
            if(reason!=null) { OrderForm(product,quantity,delivery,reason); return; }
            Cue(Station.Counter);
            ReceiptPage(receipt,false,receipt.Markup>0 && !session.Profile.Reduced ?
                $"Faint duplicate reads ${receipt.Price*quantity+17}. Only the line above was paid." : "Paid. Receipt saved.");
        });
    }

    void Receipts(bool mail,int offset=0)
    {
        var root=VisitPage(mail?"MAILBOXES":"RECEIPTS",596,668);
        var list=Run.Home.Stock.Orders;
        if(mail) list=list.FindAll(r=>r.State==OrderState.InPost);
        Line(Balance(),174,true);
        if(list.Count==0)Line(mail?"No parcels waiting.":"No purchases yet.",65);
        for(int i=0;i<5 && i+offset<list.Count;i++)
        {
            var r=list[list.Count-1-offset-i];
            string text=$"#{r.Number}   {Goods.For(r.Product).Name} x{r.Quantity}    /    {r.Status(Run.Clock.WorldSeconds)}";
            ButtonAt(root,text,0,124-i*50,582,()=>ReceiptPage(r,mail));
        }
        if(offset>0)ButtonAt(root,"NEWER",-209,-142,162,()=>Receipts(mail,offset-5));
        if(offset+5<list.Count)ButtonAt(root,"OLDER",209,-142,162,()=>Receipts(mail,offset+5));
        ButtonAt(root,mail?"RENT":"SHOP",0,-142,192,()=> { if(mail) Bill(); else Groceries(); });
        if(mail)
        {
            ButtonAt(root,"SIGNED COPY",-207,-219,172,Archive);
            ButtonAt(root,File.ReviewLevel!=File.ReadLevel?"NEW DISTRICT MAIL":"DISTRICT MAIL",0,-219,210,Office);
            ButtonAt(root,"CLOSE",207,-219,172,Resume);
        }
        else ButtonAt(root,"CLOSE   /   E OR ESC",0,-224,352,Resume);
    }

    void ReceiptPage(Receipt receipt,bool mail,string notice="",bool returning=false)
    {
        var root=VisitPage("RECEIPT",564);
        var goods=Goods.For(receipt.Product);
        Line($"No. {receipt.Number}    /    Day {receipt.Day}    /    {receipt.Destination}",151,true);
        Line($"{goods.Name}    x{receipt.Quantity}    at ${receipt.Price}    /    ${receipt.Quantity*receipt.Price}",105);
        Line(receipt.Status(Run.Clock.WorldSeconds),59,true);
        Line(Balance(),16);
        string detail=receipt.State==OrderState.InPost ? "Cancel delivery and return the full order?" :
            "Return unopened goods from pockets and fridge?";
        Line(returning?detail:notice,-36,true).fontSize=16;
        if(!returning && receipt.Faulty)
            ButtonAt(root,"REPLACE   /   FREE",-135,-107,252,()=>
            {
                if (Run.Home.Replace(receipt,Run.Clock.WorldSeconds))
                    ReceiptPage(receipt,mail,"Replacement sent to mailboxes.");
            });
        else if(mail && !returning && receipt.Arrived(Run.Clock.WorldSeconds))
            ButtonAt(root,"COLLECT",-135,-107,252,()=>
            {
                string error=Run.Home.Collect(receipt,Run.Clock.Day,Run.Clock.WorldSeconds);
                if(error==null) Cue(Station.Parcel);
                ReceiptPage(receipt,true,error??(receipt.Product==Product.Snake?"Tank installed in the bedroom.":
                    Specialty.IsSpecial(receipt.Product)?$"Collected. {GameInput.BagName} / Gear & Pet.":"Collected. Added to pockets."));
            });
        if(receipt.Refund>0)
            ButtonAt(root,(returning?"CONFIRM":"REFUND")+$"   ${receipt.Refund}",135,-107,252,()=>
            {
                if(!returning) { ReceiptPage(receipt,mail,"",true); return; }
                string error=Run.Home.Return(receipt,Run.Clock.Day);
                if(error==null) Cue(Station.Counter);
                ReceiptPage(receipt,mail,error??"Refund credited.");
            });
        ButtonAt(root,returning?"CANCEL":mail?"MAIL":"RECEIPTS",-132,-203,246,()=>
        {
            if(returning) ReceiptPage(receipt,mail);
            else Receipts(mail);
        });
        ButtonAt(root,mail?"CLOSE":"SHOP",132,-203,246,()=> { if(mail) Resume(); else Groceries(); });
    }

    void OtherItems(string notice="")
    {
        var root=Page("POCKETS   /   GOODS",572,658);
        var stock=Run.Home.Stock;
        Line(Balance(),163,true);
        for(int i=0;i<4;i++)
        {
            Product item=(Product)(i+3);
            int y=106-i*52;
            var goods=Goods.For(item);
            string label=goods.Name+"   x"+stock.InBag(item);
            if(i<2)
                ButtonAt(root,"USE   /   "+label,0,y,486,()=>OtherItems(stock.UseExtra(item,Run.Stats)));
            else Line(label+(item==Product.Gift?"   /   offer in conversation":"   /   feed in Gear & Pet"),y);
        }
        var stats=Run.Stats;
        Line($"This week   {stock.SmokedThisWeek}/10    /    Drain pause   {Math.Ceiling(stats.PauseDrain)}s    /    Pill wait   {Math.Ceiling(stats.DoseCooldown)}s",-99);
        Line(notice!=""?notice:"After ten cigarettes this week, each costs 3 sanity.",-142,true).fontSize=16;
        ButtonAt(root,"FOOD AND WATER",-190,-212,184,()=>Inventory(false));
        ButtonAt(root,"GEAR & PET",0,-212,184,()=>Gear());
        ButtonAt(root,"CLOSE   /   I OR ESC",190,-212,184,Resume);
    }
}
