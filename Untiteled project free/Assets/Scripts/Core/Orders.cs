using System;
using System.Collections.Generic;

// The first three IDs match the original food stacks in existing checkpoints.
public enum Product { Healthy, Cheap, Water, Cigarettes, Tablets, PetFood, Gift, Ward, Snake, Ember, Coin }
public enum Destination { Carry, Mailbox, Fridge }
public enum OrderState { InPost, Received, Returned }

public readonly struct Goods
{
    public readonly string Name, Detail;
    public readonly int Price, Pack;
    public Goods(string name, int price, string detail, int pack=1)
    {
        Name=name; Price=price; Detail=detail; Pack=pack;
    }
    public static Goods For(Product item)
    {
        if ((uint)item<3)
        {
            var f=Food.For((Supply)item);
            return new Goods(f.Name,f.Price,item==Product.Water ? "+100 thirst" :
                item==Product.Cheap ? "+50 hunger. Meal five costs 2 sanity." :
                "+35 hunger, +5 comfort. Clears cheap meal streak.");
        }
        if (Specialty.IsSpecial(item))
        {
            var spec=Specialty.For(item);
            return new Goods(spec.Name,spec.Price,spec.Detail);
        }
        return item switch
        {
            Product.Cigarettes => new Goods("Cigarettes",6,"Pause passive drain for 60s. After 10/week lose 3 sanity."),
            Product.Tablets => new Goods("Fictional pills",45,"6 doses. +25 comfort, 10 active minutes between uses.",6),
            Product.PetFood => new Goods("Pet food",8,"Sealed tin. One feeding for the ribbon snake."),
            Product.Gift => new Goods("Wrapped gift",10,"Biscuits. Offer one gift per person per day."),
            _ => throw new ArgumentOutOfRangeException(nameof(item))
        };
    }
}

[Serializable]
public class Receipt
{
    public int Number, Day, Quantity, Price, Remaining;
    public int CollectedDay, RefundDay, Credited;
    public Product Product;
    public Destination Destination;
    public OrderState State;
    public double Due;
    public bool Notified, Gift, Faulty;
    public int Markup;
    public int Refund => Remaining / Goods.For(Product).Pack * Price;
    public bool Arrived(double world) => State==OrderState.InPost && world>=Due;
    public string Status(double world) => Faulty ? "Damaged / replace or refund" : State switch
    {
        OrderState.InPost => Arrived(world) ? "Ready at mailboxes" : $"In transit   /   {Math.Ceiling(Due-world)}s",
        OrderState.Returned => $"Refunded ${Credited} on Day {RefundDay}",
        _ => Remaining==0 ? "Used" : $"Received on Day {CollectedDay}"
    };
}

public sealed partial class Supplies
{
    public const int BagLimit=24, FridgeLimit=36;
    public List<Receipt> Orders=new List<Receipt>();
    public int[] Extras = new int[4];
    public int SmokedThisWeek;
    public int Stored => Fridge[0]+Fridge[1]+Fridge[2];
    public int InBag(Product item) => (int)item<3 ? Bag[(int)item] :
        Specialty.IsSpecial(item) ? Special[(int)item-7] : Extras[(int)item-3];

    public int Available(Product item,int day)
    {
        if ((int)item<3) return int.MaxValue;
        int left=3;
        for(int i=Orders.Count-1;i>=0 && Orders[i].Day==day;i--)
            if(Orders[i].Product==item && Orders[i].State!=OrderState.Returned) left-=Orders[i].Quantity;
        return left;
    }

    internal void Add(Product product,int units,bool store)
    {
        if((int)product<3) (store ? Fridge : Bag)[(int)product]+=units;
        else if(Specialty.IsSpecial(product)) Special[(int)product-7]+=units;
        else Extras[(int)product-3]+=units;
    }

    // Consume the oldest paid units first. Moving a stack never renews return eligibility.
    void OpenUnit(Product product)
    {
        foreach(var receipt in Orders)
            if(receipt.Product==product && receipt.State==OrderState.Received && receipt.Remaining>0)
            {
                receipt.Remaining--;
                break;
            }
    }

    public string UseExtra(Product product,Vitals v)
    {
        if(v.House!=null && !v.House.Rules.CanBuy(product)) return "Disabled in this mode.";
        if(product!=Product.Cigarettes && product!=Product.Tablets) return "Keep this item for later.";
        if(InBag(product)==0) return "None in your pockets.";
        string result;
        if(product==Product.Cigarettes)
        {
            if(v.PauseDrain>0) return "The effect is already active.";
            v.PauseDrain=60;
            if(++SmokedThisWeek>10) v.Sanity=Vitals.Clamp(v.Sanity-3);
            result=SmokedThisWeek>10 ? "Over weekly limit. Lost 3 sanity." : "Passive drain paused for 60 seconds.";
        }
        else
        {
            if(v.DoseCooldown>0) return "Wait for the cooldown.";
            if(v.Comfort>=25) return "Comfort full. Dose kept.";
            v.DoseCooldown=600;
            v.Comfort=25;
            result="Comfort replenished.";
        }
        v.House?.Record.Observe(v);
        Add(product,-1,false);
        OpenUnit(product);
        return result;
    }

    internal void SendGift(Product product,RunClock clock)
    {
        Orders.Add(new Receipt { Number=Orders.Count+1, Day=clock.Day, Product=product, Quantity=1,
            Remaining=1, Gift=true, Destination=Destination.Mailbox, Due=clock.WorldSeconds+60 });
    }

    internal bool ValidOrders(int day)
    {
        if(Orders==null || Extras==null || Extras.Length!=4 || SmokedThisWeek<0) return false;
        foreach(int n in Extras) if(n<0 || n>BagLimit) return false;
        if(!ValidGear(day)) return false;
        int[] owed=new int[7+Specialty.Count];
        int previous=1;
        for(int i=0;i<Orders.Count;i++)
        {
            var r=Orders[i];
            if(r==null || r.Number!=i+1 || r.Day<previous || r.Day>day || (uint)r.Product>=owed.Length ||
                (Specialty.IsSpecial(r.Product) && (r.Quantity!=1 || r.Destination!=Destination.Mailbox || r.Markup!=0)) ||
                (uint)r.State>2 || (uint)r.Destination>2 || r.Quantity<1 || r.Quantity>5 ||
                !(r.Due>=0 && r.Due<double.PositiveInfinity) ||
                (uint)r.Markup>15 || r.Markup%5!=0 ||
                (r.Gift ? r.Price!=0 || r.Quantity!=1 || (uint)r.Product>=3 || r.Destination!=Destination.Mailbox :
                 r.Price!=Household.Price(r.Product,r.Markup)) ||
                (r.Faulty && (r.State!=OrderState.InPost || r.Gift || (uint)r.Product>=3)) ||
                r.Remaining<0 || r.Remaining>r.Quantity*Goods.For(r.Product).Pack) return false;
            if(r.State==OrderState.InPost && (r.Destination!=Destination.Mailbox ||
                r.Remaining!=r.Quantity*Goods.For(r.Product).Pack)) return false;
            if(r.CollectedDay<0 || r.CollectedDay>day || r.RefundDay<0 || r.RefundDay>day ||
                r.Credited<0 || r.Credited>r.Price*r.Quantity) return false;
            if(r.State==OrderState.Returned && (r.Remaining!=0 || r.Credited==0 || r.RefundDay<r.Day)) return false;
            if(r.State==OrderState.Received && r.CollectedDay<r.Day) return false;
            if(r.State==OrderState.Received) owed[(int)r.Product]+=r.Remaining;
            previous=r.Day;
        }
        for(int i=0;i<owed.Length;i++)
            if(owed[i]>InBag((Product)i)+(i<3?Fridge[i]:0)) return false;
        return true;
    }
}

public sealed partial class Household
{
    public string Purchase(Product product,int quantity,Destination to,int day,double world,out Receipt receipt, RunRandom random=null)
    {
        receipt=null;
        if(Evicted || quantity<1 || quantity>5 || (uint)product>=7+Specialty.Count || (uint)to>2 ||
            (to==Destination.Fridge && (int)product>=3)) return "Order unavailable.";
        if(!Rules.CanBuy(product)) return "Disabled in this mode.";
        bool special=Specialty.IsSpecial(product);
        if(special)
        {
            if(Record.Arrested || (Record.Suspended(day) && Specialty.For(product).Suspicion>0))
                return "Restricted by the district agreement.";
            if(!Desk.Specialist || quantity!=1 || to!=Destination.Mailbox)
                return "Specialty items require mastery 80 and mail delivery.";
            if((product==Product.Snake || product==Product.Ward) &&
                (product==Product.Snake && Stock.Snake || Stock.InBag(product)>0 ||
                Stock.Orders.Exists(r=>r.Product==product && r.State==OrderState.InPost)))
                return "You already have one or a parcel is on the way.";
        }
        var goods=Goods.For(product);
        int units=goods.Pack*quantity;
        if(Stock.Available(product,day)<quantity) return "Not enough stock. Restock tomorrow.";
        if(to==Destination.Carry && Stock.Count+units>Supplies.BagLimit) return "Pockets full. Try delivery.";
        if(to==Destination.Fridge && Stock.Stored+units>Supplies.FridgeLimit) return "Fridge full.";
        if(to==Destination.Mailbox && Stock.Orders.FindAll(r=>r.State==OrderState.InPost).Count>=8)
            return "Mailbox full. Collect or return a parcel.";
        int id=Stock.Orders.Count+1;
        int price=Quote(product);
        if(!Post(day,-price*quantity,$"#{id} {goods.Name} x{quantity}")) return "Not enough cash.";
        bool damaged=Horror.Cook && (uint)product<3 && random!=null &&
            random.Next()%100<HorrorRules.Fault(Horror.Level);
        if(damaged) to=Destination.Mailbox;
        receipt=new Receipt { Number=id, Day=day, Product=product, Quantity=quantity, Price=price,
            Faulty=damaged, Markup=special ? 0 : this.Markup,
            Destination=to, Remaining=units, State=to==Destination.Mailbox?OrderState.InPost:OrderState.Received,
            CollectedDay=to==Destination.Mailbox ? 0 : day, Due=to==Destination.Mailbox && !damaged ? world+60 : world };
        Stock.Orders.Add(receipt);
        if(special && Specialty.For(product).Suspicion>0)
            Desk.RaiseRisk(this,day,Specialty.For(product).Suspicion,goods.Name);
        if(to!=Destination.Mailbox) Stock.Add(product,units,to==Destination.Fridge);
        return null;
    }

    public bool Replace(Receipt receipt,double world)
    {
        if (Evicted || receipt==null || !receipt.Faulty || !Stock.Orders.Contains(receipt)) return false;
        receipt.Faulty=false;
        receipt.Notified=false;
        receipt.Due=world+60;
        return true;
    }

    public string Collect(Receipt receipt,int day,double world)
    {
        if(Evicted || receipt==null || !Stock.Orders.Contains(receipt) || receipt.Faulty || !receipt.Arrived(world)) return "No delivery ready.";
        if(receipt.Product==Product.Snake && Stock.Snake) return "Tank already installed.";
        if(receipt.Product!=Product.Snake && Stock.Count+receipt.Remaining>Supplies.BagLimit) return "Pockets full. Parcel held here.";
        Stock.Add(receipt.Product,receipt.Remaining,false);
        receipt.CollectedDay=day;
        receipt.State=OrderState.Received;
        if(receipt.Product==Product.Snake) Stock.SettleSnake();
        Post(day,0,$"#{receipt.Number} collected");
        return null;
    }

    public string Return(Receipt receipt,int day)
    {
        if(Evicted || receipt==null || !Stock.Orders.Contains(receipt) ||
            receipt.State==OrderState.Returned || receipt.Refund<=0) return "No unopened goods to refund.";
        if(receipt.Product==Product.Ward && Stock.Protected) return "Unequip the cross first.";
        int refund=receipt.Refund;
        int units=refund/receipt.Price*Goods.For(receipt.Product).Pack;
        var item=receipt.Product;
        int bag=0, fridge=0;
        if(receipt.State==OrderState.Received)
        {
            bag=Math.Min(Stock.InBag(item),units);
            fridge=units-bag;
            if(fridge>0 && ((int)item>=3 || fridge>Stock.Fridge[(int)item])) return "Goods missing.";
        }
        if(!Post(day,refund,$"#{receipt.Number} refund")) return "Cash limit reached.";
        if(bag>0) Stock.Add(item,-bag,false);
        if(fridge>0) Stock.Add(item,-fridge,true);
        // Any opened box has no remaining refund value.
        receipt.Faulty=false;
        receipt.Remaining=0;
        receipt.RefundDay=day;
        receipt.Credited=refund;
        receipt.State=OrderState.Returned;
        return null;
    }
}
