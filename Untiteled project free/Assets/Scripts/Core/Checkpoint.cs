using System;
using System.IO;
using System.Xml.Serialization;

// Only durable run data belongs here. The player always wakes at the scene's bed spawn.
[Serializable]
public sealed class Checkpoint
{
    public int Version, Seed;
    public double World, Active, DayLength;
    public uint Roles, Events, Cosmetics, Work, Chance;
    public Vitals Stats;
    public Household Home;

    public Checkpoint() { }

    public Checkpoint(RunState run)
    {
        Version = 3;
        Seed = run.Seed;
        World = run.Clock.WorldSeconds;
        Active = run.Clock.ActiveSeconds;
        DayLength = run.Clock.DayLength;
        Roles = run.Roles.State;
        Events = run.Events.State;
        Cosmetics = run.Cosmetics.State;
        Stats = run.Stats;
        Work = run.Work.State;
        Chance = run.Chance.State;
        Home = run.Home;
    }

    public bool Valid() => (Version>=1 && Version<=3) && DayLength >= 1 && DayLength <= 86400
        && World >= 0 && World / DayLength < 1000000 && Active >= 0 && Active <= World
        && Roles != 0 && Events != 0 && Cosmetics != 0
        && Stats != null && Stats.Valid() && Home != null && Home.Valid((int)(World / DayLength) + 1)
        && Home.Horror!=null && Home.Horror.Valid((int)(World/DayLength)+1,Active)
        && (Version==1 || Home.Case!=null && Home.Case.Valid((int)(World/DayLength)+1))
        && Home.ValidMode(this);
}

public sealed class CheckpointFile
{
    readonly string path;
    static readonly XmlSerializer Format = new XmlSerializer(typeof(Checkpoint));

    public CheckpointFile(string folder) => path = Path.Combine(folder, "room13.xml");
    public bool Exists => File.Exists(path) || File.Exists(path + ".bak");

    static Checkpoint Read(string file)
    {
        try
        {
            if (!File.Exists(file)) return null;
            using var stream = File.OpenRead(file);
            var data = (Checkpoint)Format.Deserialize(stream);
            if (data.Version==1 && data.Home?.Jobs?.Trust?.Length==7)
            {
                var home=data.Home;
                Array.Resize(ref home.Jobs.Trust,8);
                home.People=new Relationships();
                for(int i=0;i<7;i++) home.ChangeTrust((Resident)i,0);
            }
            return data.Valid() ? data : null;
        }
        catch (Exception ex) when (ex is IOException || ex is InvalidOperationException ||
                                   ex is UnauthorizedAccessException) { return null; }
    }

    public RunState Load(out bool backup)
    {
        var data = Read(path);
        backup = data == null;
        if (backup) data = Read(path + ".bak");
        return data == null ? null : new RunState(data);
    }

    public void Save(RunState run)
    {
        string temp = path + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var stream = File.Create(temp))
        {
            Format.Serialize(stream, new Checkpoint(run));
            stream.Flush(true);
        }
        if (Read(temp) == null) throw new InvalidDataException("Invalid checkpoint");
        // Never rotate a broken primary over a usable backup.
        if (File.Exists(path)) File.Replace(temp, path, Read(path) == null ? null : path + ".bak");
        else File.Move(temp, path);
        if (!File.Exists(path + ".bak")) File.Copy(path, path + ".bak");
    }
}
