#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// This path deliberately builds just the campaign. Leave SampleScene available for prototyping.
public static class ReleaseChecks
{
    const string Game="Assets/Scenes/Gameplay.unity";
    const string FontNotice="Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt";
    const string EmojiNotice="Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt";

    [MenuItem("Tools/Untitled/Check campaign")]
    public static void Validate()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new BuildFailedException("Run the campaign check in Edit Mode after compilation.");
        if(EditorBuildSettings.scenes.FirstOrDefault(s=>s.enabled)?.path!=Game)
            throw new BuildFailedException("Gameplay must be the first enabled scene.");
        if(!File.Exists(FontNotice) || !File.Exists(EmojiNotice))
            throw new BuildFailedException("TextMesh Pro notices are missing.");
        var scene=SceneManager.GetSceneByPath(Game);
        bool opened=!scene.isLoaded;
        if(opened) scene=EditorSceneManager.OpenPreviewScene(Game);
        try
        {
            if(!scene.isLoaded || scene.isDirty)
                throw new BuildFailedException("Save Gameplay before checking it.");
            Inspect(scene);
        }
        finally
        {
            if(opened && scene.IsValid()) EditorSceneManager.ClosePreviewScene(scene);
        }
        Debug.Log("Campaign check passed. Run the standalone player on target hardware before shipping.");
    }

    static void Inspect(Scene scene)
    {
        var problems=new List<string>();
        var objects=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true))
            .Select(t=>t.gameObject).ToArray();
        foreach(var obj in objects)
        {
            if(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(obj)>0)
                problems.Add("Missing script on "+obj.name);
            if(PrefabUtility.GetPrefabInstanceStatus(obj)==PrefabInstanceStatus.MissingAsset)
                problems.Add("Missing prefab on "+obj.name);
            foreach(var component in obj.GetComponents<Component>())
            {
                if(!component) continue;
                using var serialized=new SerializedObject(component);
                var property=serialized.GetIterator();
                while(property.NextVisible(true))
                {
                    if(property.propertyType!=SerializedPropertyType.ObjectReference || property.objectReferenceValue) continue;
                    bool required=component is PlayerSounds || component is Tenement || component is Room13Interior ||
                        component is PlayerInteractor || component is SurvivalHud || component is RetroDisplay;
                    if(property.objectReferenceInstanceIDValue!=0 || required)
                        problems.Add($"{obj.name} / {component.GetType().Name} / {property.propertyPath} is missing.");
                }
            }
        }

        T[] All<T>() where T:Component => objects.Where(o=>o.activeInHierarchy)
            .SelectMany(o=>o.GetComponents<T>()).Where(c=>c is not Behaviour b || b.enabled).ToArray();
        T One<T>() where T:Component
        {
            var items=All<T>();
            if(items.Length!=1) problems.Add($"Expected one active {typeof(T).Name}, found {items.Length}.");
            return items.FirstOrDefault();
        }
        var game=One<GameSession>();
        if(game)
        {
            using var serialized=new SerializedObject(game);
            if(!game.Campaign || serialized.FindProperty("secondsPerDay").floatValue!=ModeRules.DaySeconds ||
                serialized.FindProperty("fixedSeed").intValue!=0 || serialized.FindProperty("testHostile").boolValue)
                problems.Add("Use the campaign session, 720 seconds per day, random seed and no test hostility.");
        }
        One<EventSystem>();
        One<SessionMenu>();
        One<PlayerController>();
        One<PlayerInteractor>();
        One<Tenement>();
        One<Room13Interior>();
        One<PlayerSounds>();
        One<RetroDisplay>();
        var hud=One<SurvivalHud>();
        var player=One<SurvivalStats>();
        if(hud && hud.Stats!=player) problems.Add("Connect the HUD to the campaign player.");
        if(All<HingedDoor>().Length<3 || All<LightSwitch>().Length<3 || All<HomeInteraction>().Length<4)
            problems.Add("Check the apartment doors, switches and interaction points.");
        if(player)
        {
            var capsule=player.GetComponent<CapsuleCollider>();
            if(!capsule || !capsule.enabled || capsule.isTrigger) problems.Add("Missing player capsule.");
            else foreach(var other in All<Collider>())
            {
                if(!other.enabled || other.isTrigger || other.transform.IsChildOf(player.transform)) continue;
                if(Physics.ComputePenetration(capsule,player.transform.position,player.transform.rotation,
                    other,other.transform.position,other.transform.rotation,out _,out float depth) && depth>.025f)
                    problems.Add($"Player starts inside {other.name} by {depth:0.000} units.");
            }
        }
        if(problems.Count>0) throw new BuildFailedException(string.Join("\n",problems.Distinct()));
    }

    [MenuItem("Tools/Untitled/Build Windows playtest")]
    public static void Windows() => BuildWindows();

    [MenuItem("Tools/Untitled/Build and run Windows playtest")]
    public static void Playtest()
    {
        if(Application.platform!=RuntimePlatform.WindowsEditor)
            throw new BuildFailedException("Use the Windows editor to launch the standalone player.");
        string folder=BuildWindows();
        string log=Path.Combine(folder,"playtest.log");
        var player=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo {
            FileName=Path.Combine(folder,"Untitled.exe"), WorkingDirectory=folder,
            Arguments="-logFile \""+log+"\"",UseShellExecute=false
        });
        if(player==null) throw new BuildFailedException("The standalone player could not start.");
        Debug.Log("Play for at least 12 active seconds, then quit normally to inspect the log.");
        EditorApplication.update+=CheckPlayer;
        void CheckPlayer()
        {
            if(!player.HasExited) return;
            EditorApplication.update-=CheckPlayer;
            using(player)
            {
                string text=File.Exists(log)?File.ReadAllText(log):"";
                bool ready=text.Contains("[Playtest] Ready "+Application.version+" development=False");
                string frames=text.Split('\n').FirstOrDefault(line=>line.Contains("[Playtest] Frames "));
                string[] errors={"Exception:","MissingReference","The referenced script","Shader error","Failed to load","Crash!!!"};
                if(player.ExitCode!=0 || !ready || frames==null || errors.Any(s=>text.Contains(s)))
                    Debug.LogError("Standalone check failed or incomplete. Inspect "+log);
                else Debug.Log("Standalone startup and exit passed. "+frames+"  Log at "+log);
            }
        }
    }

    static string BuildWindows()
    {
        Validate();
        const BuildTarget target=BuildTarget.StandaloneWindows64;
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,target) ||
            EditorUserBuildSettings.activeBuildTarget!=target)
            throw new BuildFailedException("Install Windows Build Support and switch the active platform to Windows x86-64.");
        for(int i=0;i<SceneManager.sceneCount;i++)
            if(SceneManager.GetSceneAt(i).isDirty) throw new BuildFailedException("Save any open scenes before building.");
        string folder=Path.GetFullPath("Builds/Windows-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        if(Directory.Exists(folder)) throw new BuildFailedException("Output directory already exists.");
        Directory.CreateDirectory(folder);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes=new[]{Game}, target=target, options=BuildOptions.None,
            locationPathName=Path.Combine(folder,"Untitled.exe")
        });
        if(report.summary.result!=BuildResult.Succeeded || (report.summary.options&BuildOptions.Development)!=0)
            throw new BuildFailedException("Expected a successful non-development player build.");
        File.Copy(FontNotice,Path.Combine(folder,"LiberationSans-OFL.txt"));
        File.Copy(EmojiNotice,Path.Combine(folder,"EmojiOne-Attribution.txt"));
        // Include implicit Resources dependencies in the review list. Some packages and
        // engine resources can be included separately by the build pipeline.
        var roots=AssetDatabase.GetAllAssetPaths().Where(path=>path.StartsWith("Assets/") &&
            path.Contains("/Resources/") && !AssetDatabase.IsValidFolder(path)).Append(Game).ToArray();
        File.WriteAllLines(Path.Combine(folder,"review-dependencies.txt"),
            AssetDatabase.GetDependencies(roots,true).OrderBy(n=>n,StringComparer.Ordinal));
        Debug.Log("Playtest ready at "+folder+". Check the dependency list and playtest log before distribution.");
        return folder;
    }
}
#endif
