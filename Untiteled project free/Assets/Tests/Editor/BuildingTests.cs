using System;
using NUnit.Framework;

public class BuildingTests
{
    [TestCase(720)]
    [TestCase(120)]
    public void VisitorsKeepHoursAcrossMidnightAndShortDays(int seconds)
    {
        var clock=new RunClock(seconds);
        for(int i=0;i<24;i++)
        {
            int watch=BuildingLife.Watch(clock);
            Assert.AreEqual(i%12,watch);
            int neighbours=0;
            foreach(Resident person in Enum.GetValues(typeof(Resident)))
            {
                Assert.IsNotEmpty(BuildingLife.Name(person));
                Assert.IsNotEmpty(BuildingLife.Hours(person));
                Assert.IsNotEmpty(BuildingLife.Greeting(person,watch));
                if(BuildingLife.Here(person,watch)) neighbours++;
            }
            Assert.Greater(neighbours,0);
            Assert.AreEqual(watch<9,BuildingLife.Here(Resident.Nadia,watch));
            Assert.AreEqual(watch>=4,BuildingLife.Here(Resident.Iris,watch));
            clock.SkipWorldTime(seconds/12d);
        }
    }
}
