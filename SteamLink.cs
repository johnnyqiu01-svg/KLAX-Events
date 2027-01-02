using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;

namespace KLAX {
 internal sealed class SteamLink : IDisposable {
    const int Channel=0x4b4c4158;
    internal sealed class Peer {
        internal SteamNetworkingIdentity Address;
        internal float Seen=-100,NextOrder;
        internal int Last,LastPreview,SideStamp,EditStamp;
        internal float EditAfter,ShareAfter,NextDetails;
        internal byte[] LastReceipt;internal int ReceiptSeq,ReceiptTask,ReceiptEnd;
        internal float NextPreview;
        internal int ReportId;internal bool Released;
        internal bool Active {get{return Time.realtimeSinceStartup-Seen<4;}}
    }
    readonly Dictionary<ulong,Peer> peers=new Dictionary<ulong,Peer>();
    readonly IntPtr[] buffer=new IntPtr[24];
    Callback<SteamNetworkingMessagesSessionRequest_t> callback;
    float nextPing;
    internal int Count {get{int count=0;foreach(var p in peers.Values)if(p.Active)count++;return count;}}
    internal SteamLink(string ids,bool guest){
        if(!SteamManager.Initialized||!SteamUser.BLoggedOn())throw new InvalidOperationException("Steam is offline.");
        Reconcile(ids,guest);
        callback=Callback<SteamNetworkingMessagesSessionRequest_t>.Create(Accept);
    }
    internal int Failed,LastError;
    internal void Reconcile(string ids,bool guest){
        var keep=new HashSet<ulong>();
        if(!string.IsNullOrEmpty(ids))foreach(string item in ids.Split(',')){
            ulong id;
            if(!ulong.TryParse(item.Trim(),out id)||id==0||id==SteamUser.GetSteamID().m_SteamID ||
                SteamFriends.GetFriendRelationship(new CSteamID(id))!=EFriendRelationship.k_EFriendRelationshipFriend)
                throw new ArgumentException("Use a SteamID64 from your Steam friends list.");
            keep.Add(id);
        }
        if(keep.Count>(guest?1:3))throw new ArgumentException("Specify one host or up to three guests.");
        Retain(keep);
        nextPing=0;
    }
    void Retain(HashSet<ulong> keep){
        foreach(var id in peers.Keys.ToArray())if(!keep.Contains(id)){
            var old=peers[id];old.Seen=-100;peers.Remove(id);
            if(SteamManager.Initialized)SteamNetworkingMessages.CloseChannelWithUser(ref old.Address,Channel);
        }
        foreach(var id in keep)if(!peers.ContainsKey(id)){
            var p=new Peer();p.Address.SetSteamID64(id);peers.Add(id,p);
        }
    }
    void Accept(SteamNetworkingMessagesSessionRequest_t req){
        if(peers.ContainsKey(req.m_identityRemote.GetSteamID64()))SteamNetworkingMessages.AcceptSessionWithUser(ref req.m_identityRemote);
    }
    internal void Send(byte[] packet,bool reliable=false,bool all=false,Peer only=null,Peer except=null){
        int flags=(reliable?Steamworks.Constants.k_nSteamNetworkingSend_ReliableNoNagle:Steamworks.Constants.k_nSteamNetworkingSend_UnreliableNoNagle)
                    |Steamworks.Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession;
        var pin=GCHandle.Alloc(packet,GCHandleType.Pinned);
        try{
            foreach(var p in peers.Values)if(p!=except&&(all||p.Active)&&(only==null||p==only))
            {
                var result=SteamNetworkingMessages.SendMessageToUser(ref p.Address,pin.AddrOfPinnedObject(),(uint)packet.Length,flags,Channel);
                if(result!=EResult.k_EResultOK){LastError=(int)result;Failed++;}
            }
        }finally{pin.Free();}
    }
    internal void Poll(bool guest,Action<Peer,byte[]> receive){
        if(Time.realtimeSinceStartup>=nextPing){
            nextPing=Time.realtimeSinceStartup+1;
            // Opening both ends also handles a guest who entered KLAX first.
            if(guest || Count<peers.Count)Send(Wire.Hello,false,true);
        }
        int n=SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel,buffer,buffer.Length);
        try{
            for(int i=0;i<n;i++){
                SteamNetworkingMessage_t msg=SteamNetworkingMessage_t.FromIntPtr(buffer[i]);
                Peer p;
                if(msg.m_cbSize<4||msg.m_cbSize>Wire.Max||!peers.TryGetValue(msg.m_identityPeer.GetSteamID64(),out p))continue;
                var bytes=new byte[msg.m_cbSize];
                Marshal.Copy(msg.m_pData,bytes,0,bytes.Length);
                if(!guest && Wire.Greeting(bytes)){p.Seen=Time.realtimeSinceStartup;continue;}
                receive(p,bytes);
            }
        }finally{for(int i=0;i<n;i++)SteamNetworkingMessage_t.Release(buffer[i]);}
    }
    public void Dispose(){
        if(callback!=null){callback.Dispose();callback=null;}
        if(SteamManager.Initialized)foreach(var p in peers.Values)SteamNetworkingMessages.CloseChannelWithUser(ref p.Address,Channel);
        peers.Clear();
    }
 }
}
