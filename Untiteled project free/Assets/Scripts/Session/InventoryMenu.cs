using UnityEngine;

public sealed partial class SessionMenu
{
    enum InventoryView { Closed, Pockets, Fridge }
    InventoryView inventoryView;

    void SetInventoryView(InventoryView next)
    {
        // Selecting or using an item rebuilds the page without reopening it.
        if (inventoryView == next) return;
        bool opening = next != InventoryView.Closed;
        var view = opening ? next : inventoryView;
        inventoryView = next;
        if (!sounds || !isActiveAndEnabled) return;
        if (view == InventoryView.Fridge) sounds.FridgeDoor(opening);
        else sounds.Pockets(opening);
    }

    string ServingPreview(Supply item)
    {
        var effect=Run.Home.Stock.Preview(item,Run.Stats);
        string restore=item==Supply.Water ? $"+{effect.Thirst:0.##} thirst" :
            $"+{effect.Hunger:0.##} hunger   /   +{effect.Comfort:0.##} comfort";
        if(effect.Penalty>0 && effect.Useful) restore+=$"   /   -{effect.Penalty:0.##} sanity";
        return Run.Home.MealLoss>0 ? restore+"   /   TheCook" : restore;
    }

    public void Inventory(bool fridge, Supply selected = Supply.Healthy, string notice = "")
    {
        SetInventoryView(fridge ? InventoryView.Fridge : InventoryView.Pockets);
        var home = Run.Home;
        var stock = home.Stock;
        var root = Page(fridge ? "KITCHEN   /   FRIDGE" : "POCKETS   /   SUPPLIES", 556, 602);
        bool uncertain=home.Horror.Cook && home.Horror.Uncertain && !session.Profile.Reduced;
        Line(uncertain ? $"Cash  ${home.Cash}   /   Thirst  ??   /   Check the journal" :
            $"Cash  ${home.Cash}      /      Cheap meals in a row   {stock.CheapStreak}", 161, true);
        for (int i = 0; i < 3; i++)
        {
            var item = (Supply)i;
            string label = Food.For(item).Name + $"      x{stock.Bag[i]} carried";
            if (fridge) label += $"      x{stock.Fridge[i]} stored";
            ButtonAt(root, (item == selected ? ">   " : "") + label, 0, 111 - 50*i, 526,
                () => Inventory(fridge, item));
        }

        if (fridge && notice=="") notice=TradeWarning((Product)selected);
        Line(ServingPreview(selected), -41, true).fontSize=home.MealLoss>0 ? 15 : 18;
        Line(notice != "" ? notice : selected == Supply.Cheap ? "The fifth cheap meal costs 2 sanity, then 1 per meal."
            : selected == Supply.Healthy ? "The apple resets the cheap meal streak. Comfort fades."
            : "Water leaves your meal streak unchanged.", -75).fontSize = 15;

        if (fridge)
        {
            ButtonAt(root, "STORE  1", -178, -137, 166, () => Move(true));
            ButtonAt(root, "TAKE  1", 0, -137, 166, () => Move(false));
            ButtonAt(root, $"BUY  1   ${home.Quote((Product)selected)}", 178, -137, 166, () =>
            {
                var error=home.Purchase((Product)selected,1,Destination.Fridge,Run.Clock.Day,
                    Run.Clock.WorldSeconds,out var receipt,Run.Events);
                if (receipt!=null && receipt.Faulty)
                {
                    ReceiptPage(receipt,false,"Held at the mailboxes. Replace or refund.");
                    return;
                }
                Inventory(true,selected,error ?? $"One added to fridge. Receipt #{receipt?.Number}.");
            });
        }
        else
        {
            Line(home.Jobs.Objective,-112,true).fontSize=15;
            if(Rules.Modifiers)
            {
                ButtonAt(root,"OTHER GOODS",-180,-158,168,()=>OtherItems());
                ButtonAt(root,Bag.Protected?"WARD   /   1":"GEAR & PET",0,-158,172,()=>Gear());
                ButtonAt(root,"STATUS & CARDS",180,-158,168,()=>Truth(false));
            }
            else
            {
                hud.Label(root,$"Gifts   {stock.InBag(Product.Gift)}     /     {home.Mode}",-134,-158,250,TMPro.TextAlignmentOptions.Center);
                ButtonAt(root,"STATUS",134,-158,256,()=>Truth(false));
            }
        }
        ButtonAt(root, fridge ? "CLOSE   /   E OR ESC" : "CLOSE   /   I OR ESC", -134, -216, 256, Resume);
        ButtonAt(root, selected == Supply.Water ? "DRINK  1" : "EAT  1", 134,-216,256,()=>
        {
            if (!stock.Consume(selected, Run.Stats))
            {
                Inventory(fridge, selected, stock.Bag[(int)selected] == 0
                    ? "None in your pockets." : "Already full. You kept the item.");
                return;
            }
            Inventory(fridge, selected);
            if (sounds) sounds.Consume(selected);
        });

        void Move(bool store)
        {
            bool moved = stock.Transfer(selected, store);
            if (moved && !store && sounds) sounds.Pickup(selected);
            bool empty=(store ? stock.Bag : stock.Fridge)[(int)selected]==0;
            Inventory(true, selected, moved ? (store ? "Stored one." : "Took one.")
                : empty ? (store ? "None in your pockets." : "None in the fridge.")
                : store ? "Fridge full." : "Pockets full.");
        }
    }
}
