using UnityEngine;

public sealed partial class SessionMenu
{
    void Permit()
    {
        File.ReadNotice(Day);
        var root=VisitPage("MISSING PASS",562,666);
        Line("Building registry     /     Carbon copy 04",154,true);
        Paragraph("One field pass was issued from the "+File.Pad+" pad.\nOnly these two holders can sign for that pad.",87);
        Line(File.Pair,27,true).fontSize=22;
        Paragraph(File.Witness+" saw the sealed return envelope. Ask about it\nfrom Day 2. A signed copy goes to the mailboxes on Day 3.",-45);
        Line("Filed in your notebook   /   Pass register",-122,true);
        ButtonAt(root,"NOTICES",-132,-211,248,Notices);
        ButtonAt(root,"CLOSE",132,-211,248,Resume);
    }

    void AskPass(Resident who)
    {
        if(who!=File.Witness || Day<2)
        {
            string hint=who==File.Witness ? "I'm picking up the return envelope tomorrow." :
                "Ask "+File.Witness+" about the post. I didn't see the seal.";
            Conversation(who,hint,"Check the pass notice opposite the shop.");
            return;
        }
        File.Interview(who,Day,Watch);
        TalkTo(who,"POSTAL SEAL",WitnessAccount.Replace("\n"," "),
            "Compare the signers with the pass notice. The call box on Floor 4 stores dispatch messages.",
            new Choices { ("CLOSE   /   E OR ESC",Resume) }, File.Ink+" wax   /   Registered signers   /   "+File.Signers);
    }

    void Archive()
    {
        if(Day<3)
        {
            Note("POST OFFICE","The signed statement arrives on Day 3.",
                "Ask "+File.Witness+" in person from Day 2.","Both give the same account.");
            return;
        }
        File.Archive(Day);
        Statement();
    }

    string WitnessAccount => File.Witness==Resident.Victor ?
            "The field pass came back in the morning mail.\nI'd know that seal anywhere. I sorted post for years." :
            "I was sketching the boxes when the pass came back.\nI drew the seal before the clerk broke it.";

    void Statement()
    {
        var root=VisitPage("POSTAL SEAL",552,676);
        Line(File.Witness+"   /   "+(File.Archived?"Signed statement":"Eyewitness account"),149,true);
        Paragraph(WitnessAccount,79);
        Line(File.Ink+" wax   /   Registered signers",12,true);
        Line(File.Signers,-30);
        Paragraph("Compare the signers with the pass notice.\nThe call box on Floor 4 stores dispatch messages.",-102,true);
        ButtonAt(root,"CLOSE   /   E OR ESC",0,-205,334,Resume);
    }

    void Dispatch()
    {
        var root=VisitPage("CALL BOX",530,668);
        File.Listen(Day);
        if(File.DispatchDay==0)
        {
            Line("Recorded messages   /   Sealed until Day 3",132,true);
            Paragraph("To locate the right recording I need both the pass pad\nand the colour of the return seal.",58);
            Paragraph(File.Next(Day),-17,true);
        }
        else
        {
            Line("Dispatch 04   /   "+File.Pad+" pad   /   "+File.Ink+" wax",139,true);
            Paragraph("The line clicks. Behind the hiss I hear my flat number.",76);
            Paragraph("One observer assigned. The sole signer held the field pass.\nIf the outside desk signed, nobody here was recruited.",3,true);
            Line("Recording transcribed. Compare the lists in your notebook.",-69);
        }
        ButtonAt(root,"HANG UP   /   E OR ESC",0,-191,374,Resume);
    }

    void Office()
    {
        File.ReadLevel=File.ReviewLevel;
        var root=VisitPage("DISTRICT MAIL",534,668);
        Line($"Desk activity   /   Suspicion {Run.Home.Desk.Suspicion:0.#} of 100",137,true);
        Paragraph(File.ReviewDay>0 ? $"Day {File.ReviewDay}   /   District file\n"+File.Office : File.Office,75);
        Paragraph("The district office works independently of any resident.\nSafe shifts and favours don't add suspicion.",0);
        Line("A full day off Night Windows lowers suspicion by "+Work.RestDecay(Day)+".",-74,true);
        ButtonAt(root,"MAILBOXES",0,-187,360,()=>Receipts(true));
    }
}
