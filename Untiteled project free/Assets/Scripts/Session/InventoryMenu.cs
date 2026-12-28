using UnityEngine;

public sealed partial class SessionMenu
{
    bool fridgeOpen;

    void SetFridgeOpen(bool open)
    {
        if (fridgeOpen == open) return;
        fridgeOpen = open;
        if (sounds && isActiveAndEnabled) sounds.FridgeDoor(open);
    }

    public void Inventory(bool fridge, Supply selected = Supply.Healthy, string notice = "")
    {
        SetFridgeOpen(fridge);
        var home = Run.Home;
        var stock = home.Stock;
        var root = Page(fridge ? "KITCHEN   /   FRIDGE" : "POCKETS   /   SUPPLIES", 556, 602);
        Line($"Cash  ${home.Cash}      /      Cheap meals in a row   {stock.CheapStreak}", 161, true);
        for (int i = 0; i < 3; i++)
        {
            var item = (Supply)i;
            string label = Food.For(item).Name + $"      x{stock.Bag[i]} carried";
            if (fridge) label += $"      x{stock.Fridge[i]} stored";
            ButtonAt(root, (item == selected ? ">   " : "") + label, 0, 111 - 50*i, 526,
                () => Inventory(fridge, item));
        }

        Food food = Food.For(selected);
        Serving effect = stock.Preview(selected, Run.Stats);
        string restore = selected == Supply.Water ? $"+{effect.Thirst:0.##} thirst"
            : $"+{effect.Hunger:0.##} hunger   /   +{effect.Comfort:0.##} comfort";
        if (effect.Penalty > 0 && effect.Useful) restore += $"   /   -{effect.Penalty:0.##} sanity";
        Line(restore, -41, true);
        Line(notice != "" ? notice : selected == Supply.Cheap ? "The fifth cheap meal costs 2 sanity, then 1 per meal."
            : selected == Supply.Healthy ? "The apple resets the cheap meal streak. Comfort fades."
            : "Water leaves your meal streak unchanged.", -75).fontSize = 15;

        if (fridge)
        {
            ButtonAt(root, "STORE  1", -178, -137, 166, () => Move(true));
            ButtonAt(root, "TAKE  1", 0, -137, 166, () => Move(false));
            ButtonAt(root, $"BUY  1   ${food.Price}", 178, -137, 166, () =>
                Inventory(true, selected, home.Buy(selected, Run.Clock.Day)
                    ? "One added to fridge." : "Not enough cash."));
        }
        else Line("Use E at the fridge to store, take or buy supplies.", -137);
        ButtonAt(root, "CLOSE   /   ESC", -134,-216,256,Resume);
        ButtonAt(root, selected == Supply.Water ? "DRINK  1" : "EAT  1", 134,-216,256,()=>
        {
            if (!stock.Consume(selected, Run.Stats))
            {
                Inventory(fridge, selected, stock.Bag[(int)selected] == 0
                    ? "None in your pockets." : "Already full. You kept the item.");
                return;
            }
            if (fridge) Inventory(true, selected);
            else Resume();
            if (sounds) sounds.Consume(selected);
        });

        void Move(bool store)
        {
            bool moved = stock.Transfer(selected, store);
            if (moved && !store && sounds) sounds.Pickup(selected);
            Inventory(true, selected, moved ? (store ? "Stored one." : "Took one.")
                : (store ? "None in your pockets." : "None in the fridge."));
        }
    }
}
