using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using Debug=UnityEngine.Debug;
using Object=UnityEngine.Object;

namespace BackroomsPvP.Editor
{
    // Explicit batch-only fixture. SessionState survives real domain reloads; no microphone calls.
    [InitializeOnLoad]
    public static class EditorPlayLifecycleChecks
    {
        private const string Key="BackroomsPvP.EditorLifecycle.";
        private static string Get(string name,string fallback="")=>SessionState.GetString(Key+name,fallback);
        private static void Set(string name,string value)=>SessionState.SetString(Key+name,value);
        private static int Number(string name)=>SessionState.GetInt(Key+name,0);
        private static void Number(string name,int value)=>SessionState.SetInt(Key+name,value);
        private static double Now=>DateTime.UtcNow.Ticks/(double)TimeSpan.TicksPerSecond;
        private static double Entered=>double.Parse(Get("at","0"),CultureInfo.InvariantCulture);
        private static double Elapsed=>Now-Entered;
        private static string Folder=>Get("folder");
        private static float BaselineVolume=>float.Parse(Get("originalVolume"),CultureInfo.InvariantCulture);
        private static RoomTestRun Run=>RoomTestRun.Active;
        private static NetworkManager Manager=>NetworkManager.Singleton;
        private static LanPlayer Local=>Manager!=null && Manager.IsConnectedClient && Manager.LocalClient?.PlayerObject!=null?
            Manager.LocalClient.PlayerObject.GetComponent<LanPlayer>():null;
        static EditorPlayLifecycleChecks()
        {
            EditorApplication.update-=Tick;EditorApplication.update+=Tick;
            Application.logMessageReceived-=ObserveLog;Application.logMessageReceived+=ObserveLog;
        }
        public static void Start()
        {
            if(!Application.isBatchMode || !Environment.GetCommandLineArgs().Contains("-editorLifecycleChecks") ||
                EditorApplication.isPlayingOrWillChangePlaymode || Get("active")=="yes")
                throw new InvalidOperationException("Use a fresh isolated batch Editor with -editorLifecycleChecks; do not run on an interactive checkout.");
            string problem=LocalPvpClients.BuildProblem(LocalPvpClients.PlayerPath);
            if(problem!=null)throw new InvalidOperationException(problem);
            RoomPrototypeBuilder.OpenScene();
            var args=Environment.GetCommandLineArgs();int folderArg=Array.IndexOf(args,"-editorLifecycleFolder");
            if(folderArg<0 || folderArg+1>=args.Length)throw new InvalidOperationException("Supply a unique fixture folder.");
            string folder=Path.GetFullPath(args[folderArg+1]);
            string allowed=Path.GetFullPath(Path.Combine(LocalPvpClients.Root,"TestResults/EditorPlayLifecycle"))+Path.DirectorySeparatorChar;
            if(!folder.StartsWith(allowed,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Fixture output must stay under this copy's TestResults/EditorPlayLifecycle.");
            Directory.CreateDirectory(folder);
            Set("folder",folder);Set("originalSettings",Convert.ToBase64String(File.ReadAllBytes(SettingsPath)));
            Number("originalOptions",(int)EditorSettings.enterPlayModeOptions);
            Number("originalOptionsEnabled",EditorSettings.enterPlayModeOptionsEnabled?1:0);
            Set("originalVolume",AudioListener.volume.ToString("R",CultureInfo.InvariantCulture));
            Set("deadline",(Now+300).ToString("R",CultureInfo.InvariantCulture));Number("cycle",0);Number("checks",0);
            Set("failure","");Set("active","yes");Set("children","");
            Set("loggedFailure","");Number("engineErrors",0);
            try
            {
                using var sentinel=LocalPvpClients.StartProcess(LocalPvpClients.PlayerPath,"EditorLifecycle-Sentinel",true,"-batchmode");
                Set("sentinel",Record(sentinel));SaveChildren();Phase("prepare");
                Debug.Log("[BPVP-EDITOR-LIFECYCLE] BEGIN evidence="+folder);
            }
            catch(Exception e){Fail(e.ToString());}
        }
        private static string SettingsPath=>Path.Combine(LocalPvpClients.Root,"ProjectSettings/EditorSettings.asset");
        private static void Phase(string phase){Set("phase",phase);Set("at",Now.ToString("R",CultureInfo.InvariantCulture));}
        private static void Check(bool value,string label)
        {
            if(!value)throw new InvalidOperationException(label);
            Number("checks",Number("checks")+1);
            File.AppendAllText(Path.Combine(Folder,"checks.txt"),"PASS cycle="+Number("cycle")+" "+label+Environment.NewLine);
        }
        private static void Invoke(object target,string method,params object[] args)
        {
            var info=target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            if(info==null)throw new InvalidOperationException("Missing lifecycle setup method "+method);
            info.Invoke(target,args);
        }
        private static void ObserveLog(string message,string stack,LogType type)
        {
            if(Get("active")!="yes" || Get("phase")=="abort" || (type!=LogType.Error && type!=LogType.Exception && type!=LogType.Assert))return;
            if(message.StartsWith("ArgumentOutOfRangeException:",StringComparison.Ordinal) && stack.Contains("UnityEditor.Search.SearchDatabase"))
            {
                Number("engineErrors",Number("engineErrors")+1);
                File.AppendAllText(Path.Combine(Folder,"engine-search-errors.txt"),message+"\n"+stack+"\n");
            }
            else Set("loggedFailure",type+": "+message+"\n"+stack);
        }
        private static void Tick()
        {
            if(Get("active")!="yes")return;
            try
            {
                if(Get("phase")!="abort" && Now>double.Parse(Get("deadline"),CultureInfo.InvariantCulture))throw new TimeoutException("Editor lifecycle fixture timeout");
                if(Get("phase")!="abort" && Get("loggedFailure").Length>0)throw new InvalidOperationException("Unexpected logged error: "+Get("loggedFailure"));
                switch(Get("phase"))
                {
                    case "prepare":
                        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
                        Check(RoomTestRun.Active==null && NetworkManager.Singleton==null,"edit mode has no active run/manager");
                        Check(LocalPvpClients.TrackedClientCount==0 && Alive(Get("sentinel")),"launcher empty; untracked sentinel alive");
                        Check(!LanNetworkConditions.Enabled && UnityTransport.s_DriverConstructor==null,"normal transport before Play");
                        EditorSettings.enterPlayModeOptionsEnabled=true;
                        EditorSettings.enterPlayModeOptions=Number("cycle")<2?EnterPlayModeOptions.None:EnterPlayModeOptions.DisableDomainReload;
                        AudioListener.volume=BaselineVolume;Phase("host");EditorApplication.EnterPlaymode();break;
                    case "host":
                        if(!EditorApplication.isPlaying || Elapsed<1)return;
                        var session=Object.FindAnyObjectByType<LanSession>();if(session==null)return;
                        Check(Run==null && (Manager==null || Manager==session.GetComponent<NetworkManager>() && !Manager.IsListening),"fresh Play has no stale active network context");
                        AudioListener.volume=BaselineVolume;
                        if((Number("cycle")&1)!=0)NetworkConditionsMenu.Toggle();
                        Check(LanNetworkConditions.Enabled==((Number("cycle")&1)!=0),"requested network preset applied");
                        Check(session.StartTestSession(true),"host starts through ordinary session path");Phase("launch");break;
                    case "launch":
                        if(Run==null || !Run.IsSpawned || !Manager.IsHost || Run.Lobby.Count!=1)return;
                        Check(EditorApplication.ExecuteMenuItem("BackroomsPvP/Local PvP/Launch 3 Local Clients") &&
                            LocalPvpClients.TrackedClientCount == 3, "launch menu starts three local clients");
                        Set("children",string.Join("\n",LocalPvpClients.TrackedClients.Select(Record)));SaveChildren();
                        Check(!LocalPvpClients.TryLaunch(true,out _) && LocalPvpClients.TrackedClientCount==3,"duplicate launch denied without creating extra clients");
                        Phase("round");break;
                    case "round":
                        if(Run==null || Run.Lobby.Count!=4 || Local==null || Elapsed<1)return;
                        Check(LocalPvpClients.TrackedClientCount==3 && LocalPvpClients.TrackedClients.All(p=>!p.HasExited),"three owned clients connected");
                        Check(Object.FindObjectsByType<RoomTestRun>().Length==1 &&
                            Object.FindObjectsByType<DefensePresentation>().Length==1,"single run/defense instance");
                        Check(Manager.GetComponent<LanVoice>().Profiles.Count==4,"one four-member voice context");
                        Check(Object.FindObjectsByType<LanPlayer>().Count(p=>p.IsOwner)==1,"one local owner");
                        int monster=-1;for(int i=0;i<4;i++)if(Run.Lobby.PlayerAt(i)!=Manager.LocalClientId){monster=i;break;}
                        Check(monster>=0 && Run.StartTestPvpRound(monster),"start with survivor host for view cleanup");
                        if((Number("cycle")&1)==0)
                        {
                            Invoke(Local,"ResetForRunOnServer",Run.CctvStationUsePosition);Phase("station-input");
                        }
                        else
                        {
                            // Server-side state setup only; owner combat/held rescue is covered by the standalone suites.
                            Invoke(Local,"ReceiveHitOnServer",false);Check(Local.Life.Condition==SurvivorCondition.Imprisoned,"capture setup");
                            Invoke(Local,"RescueOnServer");Check(Local.Life.IsFree && Local.Life.Captures==1,"rescue setup retains capture count");Phase("protection");
                        }
                        break;
                    case "station-input":
                        if(Elapsed<0.6)return;
                        Local.SubmitTestInput(Vector2.zero,Run.CctvStationFacingYaw);
                        Check(Local.SendTestInteraction(Run.NetworkObject,Run.CctvStationFacingYaw),"owner station interaction sent");Phase("station");break;
                    case "station":
                        if(!Local.CctvAllowed || Elapsed<0.7)return;
                        Check(Local.SelectCctvCamera(9),"CCTV camera selected before Play exit");Phase("view");break;
                    case "protection":
                        if(Elapsed<3.4 || Local.IsProtected)return;
                        Invoke(Local,"ReceiveHitOnServer",false);Check(Local.Life.Condition==SurvivorCondition.Eliminated,"elimination setup");Phase("spectate");break;
                    case "spectate":
                        if(!Local.SpectatingAllowed || Elapsed<0.7)return;
                        Check(Local.CycleSpectatorTarget(1),"first-person spectator target selected before Play exit");Phase("view");break;
                    case "view":
                        if(Elapsed<0.8)return;
                        Check(Object.FindObjectsByType<Camera>().Count(c=>c.enabled)==1,"single enabled gameplay camera");
                        Check(Object.FindObjectsByType<AudioListener>().Count(a=>a.enabled)==1,"single enabled listener");
                        Check(Manager.GetComponent<LanVoice>().CctvUiRestricted,"remote view privacy active");
                        Check(Mathf.Abs(AudioListener.volume-((Number("cycle")&1)==0?BaselineVolume:0))<0.001f,"view volume matches station/spectator policy");
                        Check(typeof(LanVoice).GetField("microphone",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(Manager.GetComponent<LanVoice>())==null,"microphone never opened");
                        Phase("stopped");EditorApplication.ExitPlaymode();break;
                    case "stopped":
                        if(EditorApplication.isPlayingOrWillChangePlaymode || Elapsed<1)return;
                        Check(RoomTestRun.Active==null && NetworkManager.Singleton==null,"active run and network singleton released");
                        Check(Object.FindObjectsByType<LanPlayer>().Length==0 &&
                            Object.FindObjectsByType<DefensePresentation>().Length==0,"runtime players/view instances destroyed");
                        Check(LocalPvpClients.TrackedClientCount==0 && Get("children").Split('\n').Where(x=>x.Length>0).All(x=>!Alive(x)),"launched processes stopped and registry cleared");
                        Check(Alive(Get("sentinel")),"cleanup preserves untracked sentinel");
                        Check(!LanNetworkConditions.Enabled && UnityTransport.s_DriverConstructor==null,"simulated driver constructor cleared");
                        Check(Mathf.Abs(AudioListener.volume-BaselineVolume)<0.001f && Cursor.lockState==CursorLockMode.None,
                            "pre-Play audio volume and pointer restored: volume="+AudioListener.volume+" expected="+BaselineVolume+" cursor="+Cursor.lockState);
                        File.AppendAllText(Path.Combine(Folder,"cycles.txt"),"PASS cycle="+Number("cycle")+" domainReload="+(Number("cycle")<2?"on":"off")+
                            " outgoingView="+((Number("cycle")&1)==0?"station":"spectator")+Environment.NewLine);
                        Number("cycle",Number("cycle")+1);if(Number("cycle")==4)Finish(true);else Phase("prepare");break;
                    case "abort":
                        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
                        Finish(false);break;
                }
            }
            catch(Exception e){Fail(e.ToString());}
        }
        private static string Record(Process process)=>process.Id+"|"+process.StartTime.ToUniversalTime().Ticks;
        private static bool Alive(string record)
        {
            if(string.IsNullOrEmpty(record))return false;var parts=record.Split('|');
            try{using var process=Process.GetProcessById(int.Parse(parts[0]));return !process.HasExited && process.StartTime.ToUniversalTime().Ticks==long.Parse(parts[1]);}
            catch(ArgumentException){return false;}
        }
        private static void StopOwned(string record)
        {
            if(!Alive(record))return;using var process=Process.GetProcessById(int.Parse(record.Split('|')[0]));process.Kill();process.WaitForExit(3000);
        }
        private static void SaveChildren()=>File.WriteAllText(Path.Combine(Folder,"owned-processes.txt"),Get("sentinel")+"\n"+Get("children"));
        private static void Fail(string message)
        {
            if(Get("phase")=="abort")return;
            Set("failure",message);Debug.LogError("[BPVP-EDITOR-LIFECYCLE] FAIL "+message);Phase("abort");
            if(EditorApplication.isPlayingOrWillChangePlaymode)EditorApplication.ExitPlaymode();
        }
        private static void Finish(bool passed)
        {
            LocalPvpClients.StopClients();foreach(string child in Get("children").Split('\n'))if(child.Length>0)StopOwned(child);StopOwned(Get("sentinel"));
            EditorSettings.enterPlayModeOptionsEnabled=Number("originalOptionsEnabled")==1;
            EditorSettings.enterPlayModeOptions=(EnterPlayModeOptions)Number("originalOptions");
            AudioListener.volume=float.Parse(Get("originalVolume"),CultureInfo.InvariantCulture);
            File.WriteAllBytes(SettingsPath,Convert.FromBase64String(Get("originalSettings")));
            Set("active","no");
            string report=(passed?"PASS":"FAIL")+" cycles="+Number("cycle")+" checks="+Number("checks")+" engineSearchErrors="+Number("engineErrors")+"\n"+Get("failure");
            File.WriteAllText(Path.Combine(Folder,"result.txt"),report);Debug.Log("[BPVP-EDITOR-LIFECYCLE] "+report+" evidence="+Folder);
            EditorApplication.Exit(passed?0:2);
        }
    }
}
