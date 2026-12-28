using NUnit.Framework;

public class CaseTests
{
    static Household Open(int answer)
    {
        var home=new Household { Case=CaseFile.Fixed(answer,Resident.Nadia) };
        var file=home.Case;
        Assert.False(file.Listen(3));
        Assert.False(home.FileConclusion(answer,1));
        file.ReadNotice(1);
        file.ReadNotice(2);
        Assert.AreEqual(1,file.NoticeDay);
        Assert.False(file.Interview(file.Witness,1,3));
        Assert.False(file.Interview(Resident.Luca,2,3));
        Assert.False(file.Archive(2));
        Assert.False(file.Listen(3));
        Assert.True(file.Interview(file.Witness,2,3));
        Assert.False(file.Archive(3));
        Assert.False(file.Listen(2));
        Assert.False(home.FileConclusion(answer,2));
        Assert.True(file.Listen(3));
        Assert.False(file.Listen(3));
        return home;
    }

    [TestCase((int)Resident.Mara)]
    [TestCase(CaseFile.Outside)]
    public void TwoIndependentRecordsAndDispatchRequired(int answer)
    {
        var home=Open(answer);
        int matches=0;
        for(int i=-1;i<7;i++)
        {
            if(!home.Case.OnPermit(i) || !home.Case.OnStatement(i)) continue;
            matches++;
            Assert.AreEqual(answer,i);
        }
        Assert.AreEqual(1,matches);
        Assert.False(home.FileConclusion((int)Resident.Luca,3));
        Assert.Zero(home.Case.Mistakes);
        Assert.True(home.FileConclusion(answer,3));
        Assert.IsNotEmpty(home.Case.Outcome);
        Assert.True(home.Case.Valid(3));
        Assert.False(home.FileConclusion(answer,4));
    }

    [Test]
    public void MissingWitnessIsRecoverableAndWrongReportCostsTrust()
    {
        var home=new Household { Case=CaseFile.Fixed(-1,Resident.Darius) };
        home.Case.ReadNotice(4);
        Assert.True(home.Case.Archive(5));
        Assert.True(home.Case.Listen(5));
        Assert.False(home.FileConclusion((int)Resident.Mara,5));
        Assert.AreEqual(-15,home.Reputation(Resident.Mara));
        Assert.False(home.FileConclusion(-1,5));
        Assert.False(home.Evicted);
        home.Case.Review(90,5);
        Assert.AreEqual(4,home.Case.ReviewLevel);
        Assert.True(home.FileConclusion(-1,6));
        Assert.AreEqual(4,home.Case.ReviewLevel);
        Assert.True(home.Case.Valid(6));
    }
}
