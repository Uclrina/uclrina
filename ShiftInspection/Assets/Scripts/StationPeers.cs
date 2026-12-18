using System.Collections.Generic;
using UnityEngine;

namespace ShiftInspection {
internal sealed partial class Station3D {
    int localReach;
    sealed class PeerActor {
        internal readonly GameObject Object;
        internal readonly List<Material> Materials=new List<Material>();
        internal InspectorFieldRig Rig;
        internal StationPlayer State;
        internal Renderer[] Renderers;
        internal Transform Footprint;
        internal Vector3 Offset;
        internal int Layer;
        internal bool Hidden;
        internal int StairFrom=-1;
        internal int Bay=-1;
        internal int Aid;

        internal PeerActor(GameObject instance,StationPlayer state) {
            Object=instance;
            State=state;
            Layer=-1;
        }
    }

    readonly Dictionary<string,PeerActor> peers=new Dictionary<string,PeerActor>();
    readonly List<string> departedPeers=new List<string>();

    void AttachPack(PeerActor peer) {
        var asset=Resources.Load<GameObject>("Folklore/FieldPack");
        var surface=Resources.Load<Shader>("FolkloreSkin");
        if(!asset || !surface || peer.Rig==null) return;
        var chest=System.Array.Find(peer.Rig.Model.GetComponentsInChildren<Transform>(),t=>t.name=="Chest");
        if(!chest) return;
        var pack=Object.Instantiate(asset,peer.Object.transform,false);
        pack.transform.localPosition=new Vector3(0,1.304f,-.183f);
        pack.transform.SetParent(chest,true);
        var material=new Material(surface);
        material.SetColor("_CrewBand",StationCrew.Ink(peer.State));
        material.SetFloat("_CrewIndex",peer.State.badge);
        peer.Materials.Add(material);
        foreach(var renderer in pack.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial=material;
    }

    internal void SetPeers(StationPlayer[] players,string localId) {
        HearSignal(players,localId);
        UpdateBayReadings(players);
        departedPeers.Clear();
        departedPeers.AddRange(peers.Keys);
        localReach=0;
        foreach(var player in players) {
            if(player.id==localId) {
                localReach=StationCrew.FacingAid(player,players,layout);
                continue;
            }
            departedPeers.Remove(player.id);
            if(!peers.TryGetValue(player.id,out var peer)) {
                var actor=new GameObject("巡检员 "+player.name);
                actor.transform.SetParent(root.transform,false);
                actor.transform.position=Tile(player.tile,0f);
                peer=new PeerActor(actor,player);
                peer.Rig=InspectorFieldRig.Load(actor.transform,InspectorSurface(),0,peer.Materials);
                if(peer.Rig==null) StationModels.Build(actor.transform,false,olive,uniform,skin,reflective,meshes);
                AttachPack(peer);
                actor.transform.rotation=Quaternion.Euler(0,player.heading*90f,0);
                peer.Footprint=Ground(actor.transform,.64f,.45f);
                peer.Renderers=actor.GetComponentsInChildren<Renderer>(true);
                peers.Add(player.id,peer);
            }
            if(peer.State.tile!=player.tile) {
                peer.StairFrom=StairOrigin(peer.State.tile,player.tile);
                if(!layout.CanStep(peer.State.tile,player.tile))
                    peer.Object.transform.position=Tile(player.tile,0f);
            }
            if(player.analog)peer.StairFrom=-1;
            peer.State=player;
            peer.Aid=StationCrew.FacingAid(player,players,layout);
            int bay=player.panel-1;
            peer.Bay=bay>=0 && bay<3 && operators[bay]==player.id && layout.Relays[bay]==player.tile &&
                player.condition?.lost!=true ? bay : -1;
            peer.Offset=peer.Bay>=0?Vector3.zero:player.analog?
                BodyOffset(player.tile,player.ox*.01f,player.oz*.01f):
                CrewOffset(player,players,out _);
        }
        foreach(string id in departedPeers) {
            ReleasePeer(peers[id]);
            peers.Remove(id);
        }
    }

    internal void AnimatePeers(float dt) {
        MoveSwitches(dt);
        var camera=eye.enabled?eye:cctv;
        var lighting=eye.enabled?beam:deskBeam;
        float best=14f*14f;
        InspectorFieldRig nearby=null;
        PeerActor walker=null;
        float loudest=0,pan=0;
        foreach(var peer in peers.Values) {
            var model=peer.Object.transform;
            var previousPosition=model.position;
            int bay=peer.Bay;
            var facing=bay>=0?Quaternion.LookRotation(-cabinets[bay].forward):Quaternion.Euler(0,peer.State.analog?peer.State.yaw:peer.State.heading*90f,0);
            var rotation=Quaternion.RotateTowards(model.rotation,facing,dt*430f);
            bool running=peer.State.condition?.running??false;
            float speed=peer.StairFrom>=0?StationLayout.StairSpeed:running?StationLayout.RunSpeed:StationLayout.WalkSpeed;
            Vector3 centre=Tile(peer.State.tile,0f);
            Vector3 next;
            if(peer.StairFrom>=0) {
                next=FollowTile(previousPosition,peer.StairFrom,peer.State.tile,0f,dt*speed);
                if((next-centre).sqrMagnitude<.00001f) peer.StairFrom=-1;
            } else {
                if(peer.State.analog) {
                    var gap=centre+peer.Offset-previousPosition;
                    next=previousPosition+Vector3.ClampMagnitude(gap*(1-Mathf.Exp(-17*dt)),dt*9f);
                } else next=Vector3.MoveTowards(previousPosition,centre+peer.Offset,dt*speed);
            }
            model.SetPositionAndRotation(next,rotation);
            if(peer.Footprint) {
                bool flat=(peer.StairFrom<0 && Mathf.Abs(peer.Offset.y)<.001f) || (model.position-Tile(peer.State.tile,0f)).sqrMagnitude<.001f;
                if(peer.Footprint.gameObject.activeSelf!=flat) peer.Footprint.gameObject.SetActive(flat);
            }
            var velocity=dt>0f?Quaternion.Inverse(rotation)*((model.position-previousPosition)/dt):Vector3.zero;
            bool ready=bay>=0 && (next-centre).sqrMagnitude<.0001f && Quaternion.Angle(rotation,facing)<5;
            peer.Rig?.AdvancePeer(dt,velocity,peer.State,ready,ready?keyDepth[bay]:0,peer.Aid);
            var horizontal=model.position-inspector.position;
            if(peer.Rig!=null && peer.Rig.BootContact!=0 && eye.enabled && peer.State.condition?.lost!=true &&
               StationLayout.Floor(peer.State.tile)==visibleFloor && Mathf.Abs(horizontal.y)<1.1f) {
                float volume=StepDistance(horizontal,next);
                if(volume>loudest) {
                    loudest=volume;
                    walker=peer;
                    pan=.78f*Vector3.Dot(eye.transform.right,horizontal.normalized);
                }
            }
            int layer=horizontal.sqrMagnitude<.52f?SecurityOnlyLayer:0;
            // Bound the extra shadow work to one visible-storey teammate.
            // A small preference for the current light avoids flapping on ties.
            if(lighting && peer.Rig!=null && peer.Rig.BeamVisible && peer.State.lamp &&
               peer.State.condition?.lost!=true && (layer==0 || !eye.enabled) &&
               StationLayout.Floor(peer.State.tile)==visibleFloor){
                var to=peer.Rig.BeamPosition-camera.transform.position;
                float distance=to.sqrMagnitude;
                float score=distance*(lighting.Partner==peer.Rig ? .8f : 1f);
                if(Vector3.Dot(to,camera.transform.forward)<0)score*=1.6f;
                if(score<best && distance<196f){best=score;nearby=peer.Rig;}
            }
            // Keep interpolating the pose and equipment. A stair crossing
            // belongs to both ends until the whole actor reaches the landing.
            bool hidden=visibleFloor>=0 && (eye.enabled || floorFeed) &&
                (camera.cullingMask&(1<<(StoryLayer+StationLayout.Floor(peer.State.tile))))==0 &&
                (peer.StairFrom<0 || (camera.cullingMask&(1<<(StoryLayer+StationLayout.Floor(peer.StairFrom))))==0);
            if(layer==peer.Layer && hidden==peer.Hidden) continue;
            peer.Layer=layer;
            peer.Hidden=hidden;
            foreach(var renderer in peer.Renderers) {
                renderer.gameObject.layer=layer;
                renderer.forceRenderingOff=hidden;
            }
        }
        if(lighting)lighting.Follow(nearby,dt);
        if(walker!=null) PlayBoot(walker.Rig.BootContact,walker.State.tile,walker.StairFrom>=0,
            walker.State.condition?.running==true,true,pan,loudest);
    }

    void ReleasePeer(PeerActor peer) {
        if(peer.Object) peer.Object.SetActive(false);
        DestroyOwned(peer.Object);
        foreach(var material in peer.Materials) DestroyOwned(material);
    }
}
}
