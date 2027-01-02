using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using Steamworks;
using MM=Steamworks.SteamMatchmaking;
namespace KLAX {
 internal static class Code {
    internal const string Letters="ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    internal static string Clean(string input){
        if(String.IsNullOrWhiteSpace(input))return "";
        string s=input.Trim().ToUpperInvariant().Replace("-","").Replace(" ","");
        if(s.Length>13 || s.Any(c=>Letters.IndexOf(c)<0))return "";
        return s;
    }
    const ulong Common=0x0186000000000000UL;
    internal static string Print(ulong v){
        int count=(v>>32)==(Common>>32)?7:13;
        if(count==7)v&=0xffffffff;
        string s="";
        for(int i=0;i<count;i++){s=Letters[(int)(v&31)]+s;v>>=5;}
        return count==7?s.Insert(3,"-"):s.Insert(4,"-").Insert(9,"-");
    }
    internal static ulong Read(string s){
        s=Clean(s);
        if(s.Length!=7 && s.Length!=13)return 0;
        ulong v=0;
        foreach(char c in s){
            int n=Letters.IndexOf(c);if(n<0||v>(ulong.MaxValue>>5))return 0;
            v=(v<<5)|(uint)n;
        }
        return s.Length==13?v:v>uint.MaxValue?0:Common|v;
    }
 }
 public sealed partial class Room : MonoBehaviour {
    const string Map="8C88FE3329F198A916D555E2726760E4486CB37907A0D4E7079502E84987B2F8";
    const string Release="1.6.2-beta.8";
    const string Protocol=Release+"-r24";
    static int Build {get{return SteamApps.GetAppBuildId();}}
    static string Version {get{return Protocol+"/"+Build+"/"+Map;}}
    // The host runs the simulation. Game build IDs are advisory, while the
    // KLAX release (including its wire format) and CM1 must agree exactly.
    sealed class Compatibility {
        internal string plugin,hash;
        internal int build;
        internal bool Match {get{return plugin==Protocol && hash==Map && build>0 && Build>0;}}
        internal bool Mixed {get{return Match && build!=Build;}}
        internal static Compatibility Read(string raw){
            if(String.IsNullOrEmpty(raw)||raw.Length>116)return null;
            string[] parts=raw.Split('/');
            int id;
            if(parts.Length!=3 || parts[0].Length<1 || parts[0].Length>32 ||
               parts[0].Any(c=>"0123456789abcdefghijklmnopqrstuvwxyz.-".IndexOf(c)<0) ||
               !Int32.TryParse(parts[1],System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out id) ||
               id<=0 || parts[2].Length!=64 || !parts[2].All(Uri.IsHexDigit))return null;
            return new Compatibility{plugin=parts[0],build=id,hash=parts[2].ToUpperInvariant()};
        }
    }
    static bool Compatible(string raw){
        var info=Compatibility.Read(raw);return info!=null&&info.Match;
    }
    Compatibility comparison;
    string localHash;
    bool missingInfo;
    void ResetDetails(){comparison=null;missingInfo=false;localHash=null;}
    static Room instance;
    internal static string SessionCode {get{return instance?instance.sessionCode:"local";}}
    string sessionCode="local";
    internal static bool Visible {get{return instance && instance.open;}}
    internal static string Mode {get{return !instance||!instance.playing?"solo":instance.host?"host":"guest";}}
    internal static string Peers {get{return instance?instance.roster:"";}}
    static string FileName {get{return Path.Combine(BepInEx.Paths.GameRootPath,"KLAX.cm1");}}
    Creator.CreatorManager editor;
    bool host,playing,open,ready,starting,keypad;
    string typed="",roster="",ticket="",status="";
    CSteamID lobby,owner,lookup;
    float refresh,deadline;
    int pending;
    CallResult<LobbyCreated_t> created;
    CallResult<LobbyEnter_t> joined;
    Callback<LobbyDataUpdate_t> data;
    class Seat {internal CSteamID id;internal string ticket,name;internal Compatibility info;internal bool ok,ready,match;}
    readonly List<Seat> seats=new List<Seat>();
    static bool Friend(CSteamID id){return SteamFriends.GetFriendRelationship(id)==EFriendRelationship.k_EFriendRelationshipFriend;}
    static string Id(CSteamID id){return id.m_SteamID.ToString();}
    static string Name(CSteamID id){
        string name=SteamFriends.GetFriendPersonaName(id).Replace("<","").Replace(">","").Replace("\n"," ").Replace("\r"," ");
        return name.Substring(0,Math.Min(24,name.Length));
    }
    static bool FileOK(){return MapHash()==Map;}
    static string MapHash(){
        try{
            using(var h=System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(FileName))).Replace("-","");
        }catch(Exception){return null;}
    }
    // Only advertise the current host shift. Retries never reload the map.
    const int MaxLiveAttempts=6;
    int liveAttempts;
    float liveDue;
    bool liveActive;
    internal static bool StartNoticeFailed {
        get{return instance&&instance.liveActive&&instance.liveAttempts>=MaxLiveAttempts;}
    }
    void CancelLive(){
        liveActive=false;liveAttempts=0;liveDue=0;
    }
    void BeginLive(){
        liveActive=true;liveAttempts=0;
        AnnounceLive();
    }
    void AnnounceLive(){
        if(!liveActive||!host||!playing||!lobby.IsValid()||liveAttempts>=MaxLiveAttempts)return;
        if(SteamManager.Initialized&&SteamUser.BLoggedOn()){
            if(owner!=SteamUser.GetSteamID()||!Valid()){
                Leave();status="Room closed";open=true;return;
            }
            if(MM.SetLobbyData(lobby,"live","1")){
                liveAttempts=0;return;
            }
        }
        liveAttempts++;
        liveDue=Time.realtimeSinceStartup+Math.Min(4f,.5f*(1<<(liveAttempts-1)));
    }
    internal static void OnScene(string name){
        if(name=="CreatorPlayer" && instance && (instance.starting||instance.playing)){
            var r=instance;r.starting=false;r.open=false;
            if(r.host && r.lobby.IsValid()){
                if(!r.liveActive)r.BeginLive();
                else if(r.liveAttempts>0)r.AnnounceLive();
            }
            return;
        }
        CloseRoom();
        var e=FindObjectOfType<Creator.CreatorManager>();
        if(e){
            var go=new GameObject("KLAX dispatch");DontDestroyOnLoad(go);
            instance=go.AddComponent<Room>();instance.editor=e;
        }
    }
    internal static void EndShift(){
        var r=instance;
        if(!r||!r.playing||!r.host)return;
        r.CancelLive();
        if(r.lobby.IsValid()&&SteamManager.Initialized)MM.SetLobbyData(r.lobby,"live","retry");
    }
    internal static void CloseRoom(){
        if(instance){var o=instance;instance=null;o.Leave();Destroy(o.gameObject);}
    }
    void OnApplicationQuit(){Leave();}
    void Awake(){useGUILayout=false;}
    void OnDestroy(){Leave();if(instance==this)instance=null;}
    void Leave(){
        CancelLive();
        if(created!=null){created.Dispose();created=null;}
        if(joined!=null){joined.Dispose();joined=null;}
        if(data!=null){data.Dispose();data=null;}
        if(lobby.IsValid() && SteamManager.Initialized){
            if(host&&MM.GetLobbyOwner(lobby)==SteamUser.GetSteamID()){MM.SetLobbyJoinable(lobby,false);MM.SetLobbyData(lobby,"live","end");}
            MM.LeaveLobby(lobby);
        }
        sessionCode="local";ResetDetails();lobby=lookup=owner=CSteamID.Nil;roster="";pending=0;seats.Clear();ready=false;status="";
    }
    bool Blank(){return editor && String.IsNullOrEmpty(editor.MapName.text)&&!FindObjectOfType<Creator.BaseCreator>();}
    bool CanSolo(){return !open&&!starting&&!playing&&pending==0&&!lobby.IsValid()&&Blank();}
    void Solo(bool play){
        if(!CanSolo())return;
        if(!Sector.Decided){consentAction=play?1:2;open=true;return;}
        if(!File.Exists(FileName)){status="KLAX.cm1 missing. Extract the ZIP in the game folder.";open=true;return;}
        editor._Load(FileName);
        if(String.IsNullOrEmpty(editor.MapName.text)){status="Map load failed";open=true;return;}
        if(Sector.Tracing)Sector.TraceInfo("Editor loaded "+editor.MapName.text);
        if(play)editor.PlayMap();
    }
    internal static void Toggle(){
        if(!instance||instance.starting)return;
        var r=instance;
        if(r.consentAction!=0){r.open=false;r.consentAction=0;return;}
        if(!r.open&&!r.playing&&!Sector.Decided&&r.Blank()){r.consentAction=3;r.open=true;return;}
        r.keypad=false;r.open=!r.open;
        if(r.open&&!r.playing&&!r.lobby.IsValid()&&r.pending==0){
            r.status="";
            r.Check();
        }
    }
    internal static void RefreshRates(){
        var r=instance;
        if(r&&r.host&&r.lobby.IsValid()&&SteamManager.Initialized){
            if(!MM.SetLobbyData(r.lobby,"rates",Sector.Profile()))r.status="Steam timeout";
        }
    }
    static string modVersions="";
    string hostMods;
    static string DependencyCheck(){
        bool pairs=false,traffic=false;
        foreach(var a in AppDomain.CurrentDomain.GetAssemblies()){
            string n=a.GetName().Name;
            if(n=="MiniAirwaysBaseMod")pairs=a.GetType("MiniAirwaysBaseMod.ParallelApproachManager")!=null;
            if(n=="MiniRealisticAirways")traffic=a.GetType("MiniRealisticAirways.AircraftAltitude")!=null;
        }
        if(!pairs||!traffic)return !pairs?"MiniAirwaysBaseMod":"MiniRealisticAirways";
        return LoadedMods(out modVersions);
    }
    bool Check(){
        ResetDetails();
        if(!Blank()){status="Open a blank Level Editor first.";return false;}
        localHash=MapHash();
        if(localHash!=Map){status="KLAX.cm1   /   Install the matching map beside the EXE.";return false;}
        string missing=DependencyCheck();
        if(missing!=""){status=Ui.T("Check version")+" / "+missing;return false;}
        if(!SteamManager.Initialized || !SteamUser.BLoggedOn()){status="Steam offline";return false;}
        if(Build<=0){status="Build unavailable";return false;}
        return true;
    }
    void Create(){
        if(!Check())return;
        Leave();pending=1;deadline=Time.realtimeSinceStartup+20;
        created=CallResult<LobbyCreated_t>.Create(Created);
        created.Set(MM.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly,4));
    }
    void Created(LobbyCreated_t result,bool error){
        pending=0;
        if(error||result.m_eResult!=EResult.k_EResultOK){status="Steam   /   "+result.m_eResult;return;}
        lobby=new CSteamID(result.m_ulSteamIDLobby);owner=SteamUser.GetSteamID();host=true;
        if(!MM.SetLobbyData(lobby,"mods",modVersions)||!MM.SetLobbyData(lobby,"rates",Sector.Profile())||!MM.SetLobbyData(lobby,"klax",Version)||!MM.SetLobbyData(lobby,"controller",Id(owner))||!MM.SetLobbyData(lobby,"live","0")){
            Leave();status="Lobby unavailable";return;
        }
        if(Sector.Tracing)Sector.TraceInfo("KLAX friends lobby created. Code round trip "+(Code.Read(Code.Print(lobby.m_SteamID))==lobby.m_SteamID));
    }
    void Find(){
        if(!Check())return;
        Leave();lookup=new CSteamID(Code.Read(typed));
        if(!lookup.IsValid()||!lookup.IsLobby()){status="Check room code";return;}
        data=Callback<LobbyDataUpdate_t>.Create(Found);
        pending=2;deadline=Time.realtimeSinceStartup+12;
        if(!MM.RequestLobbyData(lookup)){pending=0;status="Lobby unavailable";}
    }
    void Found(LobbyDataUpdate_t result){
        if(pending!=2||result.m_ulSteamIDLobby!=lookup.m_SteamID)return;
        pending=0;
        ulong id;
        if(result.m_bSuccess==0||!ulong.TryParse(MM.GetLobbyData(lookup,"controller"),out id)){status="Lobby unavailable";return;}
        owner=new CSteamID(id);
        if(!Friend(owner)){status="Steam friends only";return;}
        comparison=Compatibility.Read(MM.GetLobbyData(lookup,"klax"));
        if(comparison==null){missingInfo=true;status="Room version unavailable";return;}
        if(!comparison.Match){status="Check version";return;}
        hostMods=MM.GetLobbyData(lookup,"mods")??"";
        if(hostMods.Length>50||hostMods.Any(c=>!(char.IsDigit(c)||" ./".Contains(c))))hostMods="";
        pending=3;status=Name(owner);
    }
    void Join(){
        ResetDetails();pending=4;deadline=Time.realtimeSinceStartup+20;
        joined=CallResult<LobbyEnter_t>.Create(Joined);joined.Set(MM.JoinLobby(lookup));
    }
    void Joined(LobbyEnter_t result,bool error){
        pending=0;
        if(error||result.m_EChatRoomEnterResponse!=1){status="Join failed   /   "+result.m_EChatRoomEnterResponse;return;}
        lobby=new CSteamID(result.m_ulSteamIDLobby);host=false;
        if(lobby!=lookup||!Valid()){Leave();status="Host or version changed";return;}
        ticket=Guid.NewGuid().ToString("N");
        MM.SetLobbyMemberData(lobby,"klax",Version);
        MM.SetLobbyMemberData(lobby,"ticket",ticket);
        MM.SetLobbyMemberData(lobby,"ready","0");status="";
    }
    bool Valid(){
        return MM.GetLobbyOwner(lobby)==owner && (host||Friend(owner)) &&
            MM.GetLobbyData(lobby,"controller")==Id(owner) && Compatible(MM.GetLobbyData(lobby,"klax")) &&
            MM.GetLobbyData(lobby,"live")!="end";
    }
    bool Approved(){return MM.GetLobbyData(lobby,"ok"+Id(SteamUser.GetSteamID()))==ticket;}
    void Poll(){
        if(liveActive&&liveAttempts>0&&liveAttempts<MaxLiveAttempts&&Time.realtimeSinceStartup>=liveDue){
            AnnounceLive();
            if(!lobby.IsValid())return;
        }
        if(!SteamManager.Initialized||!SteamUser.BLoggedOn()){roster="";return;}
        if(!Valid()){Leave();status="Room closed";open=true;return;}
        if(!host){
            if(sessionCode=="local")ReadSession();
            bool ok=Approved();
            roster=ok&&ready?Id(owner):"";
            if(!playing && ok && ready && MM.GetLobbyData(lobby,"live")=="1")Launch();
            return;
        }
        seats.Clear();
        for(int i=0;i<MM.GetNumLobbyMembers(lobby);i++){
            var id=MM.GetLobbyMemberByIndex(lobby,i);if(id==owner)continue;
            var s=new Seat{id=id,name=Name(id),ticket=MM.GetLobbyMemberData(lobby,id,"ticket")};
            s.info=Compatibility.Read(MM.GetLobbyMemberData(lobby,id,"klax"));
            s.match=Friend(id)&&s.info!=null&&s.info.Match&&s.ticket.Length==32;
            s.ok=s.match&&MM.GetLobbyData(lobby,"ok"+Id(id))==s.ticket;
            s.ready=s.ok&&MM.GetLobbyMemberData(lobby,id,"ready")=="1";
            seats.Add(s);
        }
        roster=string.Join(",",seats.Where(x=>x.ready).Select(x=>Id(x.id)).OrderBy(v=>v).ToArray());
    }
    void ReadSession(){
        string code=MM.GetLobbyData(lobby,"diag");
        if(code!=null&&code.Length==12&&code.All(Uri.IsHexDigit))sessionCode=code;
    }
    void Launch(){
        if(playing||!Check()||!Valid())return;
        // Set the report tag before the editor loads and before announcing live.
        if(host){
            sessionCode=Guid.NewGuid().ToString("N").Substring(0,12);
            if(!MM.SetLobbyData(lobby,"diag",sessionCode)){sessionCode="local";status="Steam timeout";return;}
        }else ReadSession();
        editor._Load(FileName);
        if(string.IsNullOrEmpty(editor.MapName.text)){status="Map load failed";return;}
        starting=playing=true;open=false;
        if(host){BeginLive();if(!lobby.IsValid()){starting=playing=false;return;}}
        if(Sector.Tracing)Sector.TraceInfo("Launching shared KLAX radar as "+Mode);
        editor.PlayMap();
    }

    void Update(){
        if(instance!=this||starting)return;
        try{
            if(Sector.WritingReport){
                if(lobby.IsValid()&&Time.realtimeSinceStartup>=refresh){refresh=Time.realtimeSinceStartup+.45f;Poll();}
                return;
            }
            if(consentAction!=0){
                if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.JoystickButton1))ChooseLogs(false);
                return;
            }
            if(open&&keypad&&Input.GetKeyDown(KeyCode.JoystickButton1)){keypad=false;return;}
            if(open&&!playing&&!lobby.IsValid()&&pending==0&&Input.GetKeyDown(KeyCode.JoystickButton3)){typed=Code.Clean(typed);keypad=!keypad;return;}
            if(Input.GetKeyDown(KeyCode.F9))Toggle();
            else if(Input.GetKeyDown(KeyCode.F7))Solo(false);
            float now=Time.realtimeSinceStartup;
            if(pending!=0&&pending!=3&&now>deadline){Leave();status="Steam timeout";}
            if(lobby.IsValid()&&now>=refresh){refresh=now+.45f;Poll();}
        }catch(Exception ex){Sector.Logger.LogWarning(ex);Leave();status="Lobby unavailable";}
    }
    // Check the registered plugins, not just assemblies found on the search path.
    static string LoadedMods(out string versions){
        versions="";
        var registry=BepInEx.Bootstrap.Chainloader.PluginInfos;
        BepInEx.PluginInfo baseMod,realism;
        if(!registry.TryGetValue("com.mini.airways.basemod",out baseMod)||ReferenceEquals(baseMod.Instance,null))return "MiniAirwaysBaseMod";
        if(!registry.TryGetValue("MiniRealisticAirways",out realism)||ReferenceEquals(realism.Instance,null))return "MiniRealisticAirways";
        versions=baseMod.Metadata.Version+" / "+realism.Metadata.Version;
        return "";
    }
    GUIStyle heading,line,field,button;
    static string ShortHash(string hash,string other){
        if(String.IsNullOrEmpty(hash))return "-";
        int index=0;
        if(other!=null && hash!=other)
            while(index<hash.Length-8 && hash[index]==other[index])index++;
        return (index==0?"":"...")+hash.Substring(index,8);
    }
    void Details(){
        if(comparison==null){
            if(!string.IsNullOrEmpty(modVersions))Label(new Rect(10,278,311,32),"Base / MRA     "+modVersions,line,true);
            if(localHash!=null && localHash!=Map)
                Label(new Rect(6,242,528,28),"KLAX.cm1    "+ShortHash(localHash,Map)+"  /  "+ShortHash(Map,localHash),line,true);
            else if(!missingInfo)Label(new Rect(6,245,528,24),"KLAX "+Protocol+"    /    Steam "+Build,line,true);
            return;
        }
        var c=comparison;
        string[] rows={Ui.T("Plugin"),Ui.T("Map"),"Steam"};
        string[] mine={Protocol,ShortHash(Map,c.hash),Build.ToString()};
        string[] theirs={c.plugin,ShortHash(c.hash,Map),c.build.ToString()};
        Label(new Rect(100,200,200,19),Ui.T("You"),line,true);
        Label(new Rect(302,200,228,19),Ui.T("Host"),line,true);
        for(int i=0;i<3;i++){
            float y=218+19*i;
            GUI.color=mine[i]==theirs[i]?Color.white:i==2?new Color(1,.79f,.38f):new Color(1,.47f,.44f);
            Label(new Rect(8,y,94,22),rows[i],line,true);
            Label(new Rect(100,y,200,22),mine[i],line,true);
            Label(new Rect(302,y,228,22),theirs[i],line,true);
        }
        GUI.color=Color.white;
        if(pending==3&&!string.IsNullOrEmpty(hostMods)){
            if(hostMods!=modVersions)GUI.color=new Color(1,.79f,.38f);
            Label(new Rect(10,278,311,32),"Base / MRA     "+modVersions+"     |     "+hostMods,line,true);
            GUI.color=Color.white;
        }
    }
    string panelLanguage;
    static int FitSize(Rect box,string text,GUIStyle style){
        float width=style.CalcSize(new GUIContent(text)).x;
        return width<=box.width-12?style.fontSize:Mathf.Max(8,Mathf.FloorToInt(style.fontSize*(box.width-12)/width));
    }
    static void Label(Rect box,string key,GUIStyle style,bool literal=false){
        string value=literal?key:Ui.T(key);
        int saved=style.fontSize;
        style.fontSize=FitSize(box,value,style);
        GUI.Label(box,value,style);style.fontSize=saved;
    }
    static bool Button(Rect box,string key,GUIStyle style){
        string value=Ui.T(key);
        if(key=="Close")value+="    F9";
        var old=GUI.backgroundColor;
        GUI.backgroundColor=box.Contains(Event.current.mousePosition)?new Color(.35f,.35f,.35f):new Color(.22f,.22f,.22f);
        int saved=style.fontSize;
        style.fontSize=FitSize(box,value,style);
        bool pressed=GUI.Button(box,value,style);
        style.fontSize=saved;GUI.backgroundColor=old;
        return pressed;
    }

    void DrawKeys(){
        Label(new Rect(16,46,508,32),typed.Length==0?"Room code":typed,field,typed.Length!=0);
        for(int i=0;i<Code.Letters.Length;i++){
            char c=Code.Letters[i];
            if(Button(new Rect(18+(i%8)*64,84+(i/8)*46,56,41),c.ToString(),button)){
                if(typed.Length<13)typed+=c;
            }
        }
        if(Button(new Rect(18,277,116,42),"Clear",button))typed="";
        if(Button(new Rect(142,277,116,42),"Backspace",button)&&typed.Length>0)typed=typed.Substring(0,typed.Length-1);
        if(Button(new Rect(266,277,116,42),"Done",button))keypad=false;
        if(Button(new Rect(390,277,132,42),"Find code",button)){keypad=false;Find();}
    }
    void OnGUI(){
        if(instance!=this || !open)return;
        var old=GUI.matrix;var color=GUI.color;var background=GUI.backgroundColor;
        int depth=GUI.depth;
        try{
            GUI.depth=-2000;
            float s=Mathf.Min(Screen.height/720f,Screen.width/880f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width*.5f-270*s,Screen.height*.5f-168*s,0),Quaternion.identity,Vector3.one*s);
            string lang=Ui.Language;
            if(heading==null || panelLanguage!=lang || heading.font!=Ui.Face){
                panelLanguage=lang;
                heading=new GUIStyle(GUI.skin.label){font=Ui.Face,alignment=TextAnchor.MiddleCenter,fontSize=21,fontStyle=FontStyle.Bold,richText=false};
                line=new GUIStyle(heading){fontSize=15,fontStyle=FontStyle.Normal};
                field=new GUIStyle(GUI.skin.textField){font=Ui.Face,alignment=TextAnchor.MiddleCenter,fontSize=21};
                button=new GUIStyle(line){fontStyle=FontStyle.Bold};
                button.normal.textColor=Color.white;
                button.normal.background=Texture2D.whiteTexture;
                button.hover.background=button.active.background=Texture2D.whiteTexture;
                button.hover.textColor=button.active.textColor=Color.white;
                heading.wordWrap=line.wordWrap=button.wordWrap=false;
            }
            GUI.color=new Color(.044f,.065f,.085f,.99f);GUI.DrawTexture(new Rect(0,0,540,336),Texture2D.whiteTexture);
            GUI.color=new Color(.47f,.90f,1);GUI.DrawTexture(new Rect(0,0,540,3),Texture2D.whiteTexture);
            if(consentAction!=0){ConsentCard();return;}
            Label(new Rect(0,9,540,35),"KLAX    /    "+Ui.T("Shared radar"),heading,true);
            GUI.color=Color.white;
            if(keypad && !lobby.IsValid() && pending==0){DrawKeys();return;}
            if(!lobby.IsValid()){
                if(comparison!=null){
                    Label(new Rect(10,51,520,34),pending==3?status:"Check version",line,pending==3);
                    if(comparison.Mixed)Label(new Rect(10,84,520,32),"Different builds allowed",line);
                }else if(!playing&&pending==0){if(Button(new Rect(40,51,460,36),Sector.Profile()+"    ›",button))Sector.CyclePreset();}
                if(!playing && (pending==0||pending==3)){
                    if(pending==0){
                        if(Button(new Rect(40,96,460,40),"Create room",button))Create();
                        Handheld.Field(new Rect(40,156,240,42),"klax-code",false);
                        GUI.SetNextControlName("klax-code");
                        typed=GUI.TextField(new Rect(40,156,240,42),typed,19,field);
                        if(Button(new Rect(288,156,76,42),"Keys",button)){
                            typed=Code.Clean(typed);GUI.FocusControl(null);keypad=true;
                        }
                        if(Button(new Rect(372,156,128,42),"Find code",button))Find();
                    }else{
                        if(Button(new Rect(40,136,220,42),"Back",button))Leave();
                        if(Button(new Rect(280,136,220,42),"Join",button))Join();
                    }
                }
                if(comparison==null)Label(new Rect(0,211,540,34),pending==0?status:"Steam ...",line);
                if(pending==0||pending==3)Details();
            }else{
                Label(new Rect(0,48,540,38),Code.Print(lobby.m_SteamID),heading,true);
                if(Button(new Rect(432,50,84,32),"Copy",button))GUIUtility.systemCopyBuffer=Code.Print(lobby.m_SteamID);
                if(host){
                    int y=90;
                    foreach(var seat in seats){
                        Label(new Rect(10,y,324,32),seat.name+(seat.info!=null&&seat.info.build!=Build?"  /  "+seat.info.build:""),line,true);
                        if(seat.match&&!seat.ok){
                            if(Button(new Rect(336,y,168,32),"Approve",button))
                                MM.SetLobbyData(lobby,"ok"+Id(seat.id),seat.ticket);
                        }else Label(new Rect(336,y,168,32),seat.ready?"Ready":seat.ok?"Waiting":"Check version",line);
                        y+=36;
                    }
                    if(seats.Count==0)Label(new Rect(0,119,540,32),"Share this code with your Steam friends",line);
                    if(StartNoticeFailed && Button(new Rect(40,205,460,40),"Retry start notification",button))BeginLive();
                    if(!playing && seats.All(x=>x.ready) && Button(new Rect(40,205,460,40),seats.Count==0?"Start now   /   Allow late joins":"Start shift",button))Launch();
                }else{
                    Label(new Rect(10,102,520,34),Name(owner),line,true);
                    if(!playing && Approved()&&!ready){
                        if(Button(new Rect(40,163,460,44),"Ready",button)){ready=true;MM.SetLobbyMemberData(lobby,"ready","1");}
                    }else Label(new Rect(0,166,540,32),playing?"Shared radar":ready?"Ready   /   Waiting for host":"Waiting for approval",line);
                }
                if(!playing && Button(new Rect(40,279,160,36),"Leave",button))Leave();
                string rates=MM.GetLobbyData(lobby,"rates")??"";
                if(StartNoticeFailed)Label(new Rect(0,245,540,30),"Steam timeout",line);
                else if(String.IsNullOrEmpty(status)&&rates.Length<=52&&rates.All(v=>char.IsLetterOrDigit(v)||"– %/".Contains(v)))Label(new Rect(0,245,540,30),rates,line,true);
                else Label(new Rect(0,245,540,30),status,line);
            }
            if(Button(new Rect(336,279,168,36),"Close",button))Toggle();
        }finally{GUI.matrix=old;GUI.depth=depth;GUI.color=color;}
    }
 }
}
