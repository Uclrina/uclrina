using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShiftInspection {
    internal sealed class InspectorFieldRig {
        const string ModelResource = "B2Preview/Inspector-FieldRig";
        const string MotionResource = "B2Preview/Inspector-FieldMotion";
        const float ButtonTravel = .0024f;
        const float BeamReveal = .31f;
        const float RadioPressAt = .84f;

        [Serializable]
        sealed class MotionData {
            public int fps, radioLast, radioReveal, flashFirst, flashLast, walkFrames;
            public int[] walkStarts;
            public int[] runStarts;
            public int[] walkContacts, runContacts;
            public int runFrames, distressStart, distressHold, distressEnd;
            public float[] headDrop;
            public int serviceStart, serviceContact, servicePress;
            public int aidStart, aidEnd;
            public string[] morphNames;
            public float[] morphWeights;
        }

        sealed class PoseLayer {
            readonly Transform[] bones;
            readonly Vector3[] idlePosition, position;
            readonly Quaternion[] idleRotation, rotation;

            public PoseLayer(Transform[] bones) {
                this.bones = bones;
                idlePosition = new Vector3[bones.Length];
                idleRotation = new Quaternion[bones.Length];
                position = new Vector3[bones.Length];
                rotation = new Quaternion[bones.Length];
                for (int i = 0; i < bones.Length; i++) {
                    idlePosition[i] = bones[i].localPosition;
                    idleRotation[i] = bones[i].localRotation;
                }
            }

            public void Capture() {
                for (int i = 0; i < bones.Length; i++) {
                    position[i] = bones[i].localPosition;
                    rotation[i] = bones[i].localRotation;
                }
            }

            public void Apply(float amount) {
                for (int i = 0; i < bones.Length; i++) {
                    bones[i].SetLocalPositionAndRotation(
                        Vector3.LerpUnclamped(idlePosition[i], position[i], amount),
                        Quaternion.SlerpUnclamped(idleRotation[i], rotation[i], amount));
                }
            }

            public void BlendInto(float amount) {
                for (int i = 0; i < bones.Length; i++) {
                    bones[i].SetLocalPositionAndRotation(
                        Vector3.LerpUnclamped(bones[i].localPosition, position[i], amount),
                        Quaternion.SlerpUnclamped(bones[i].localRotation, rotation[i], amount));
                }
            }
        }

        readonly GameObject model;
        readonly AnimationClip action;
        readonly MotionData motion;
        readonly PoseLayer legs, torchArm, runLegs, runLampArm, runRadioArm;
        PoseLayer service;
        PoseLayer aidArm;
        PoseLayer risingGait;
        float aidWeight,aidFrame;
        float reach, release;
        internal bool AtSwitch => reach>=1f && release>=1f;
        readonly bool hasRun;
        readonly SkinnedMeshRenderer arms;
        SkinnedMeshRenderer localTorso;
        readonly MaterialPropertyBlock bodyView = new MaterialPropertyBlock();
        static readonly int CutHeight = Shader.PropertyToID("_InspectorCutHeight");
        readonly int[] morphIndices;
        readonly Transform radio, radioFace, button, torch, emitter, aim;
        readonly Transform lampArmRoot, radioArmRoot;
        readonly Vector3 buttonAtRest;
        float radioTime, torchTime, gaitPhase, gaitWeight, runMix;
        int gaitIndex;
        float bootWait;
        internal int BootContact { get; private set; }

        // Contact frames are measured on the Blender foot bones for each direction.
        // Check the phase interval so long frames still produce a single event.
        void Contact(float advance) {
            int first=gaitIndex*2;
            if(bootWait>0 || motion.walkContacts==null || motion.walkContacts.Length<first+2) return;
            for(int leg=0;leg<2;leg++) {
                int index=first+leg;
                float strike=motion.walkContacts[index]/(float)motion.walkFrames;
                if(hasRun && motion.runContacts!=null && motion.runContacts.Length>index)
                    strike=Mathf.Lerp(strike,motion.runContacts[index]/(float)motion.runFrames,runMix);
                if(Mathf.Repeat(strike-gaitPhase,1f)>=advance) continue;
                BootContact=leg==0?1:-1;
                bootWait=.14f;
                break;
            }
        }
        // The lamp arm is sampled independently from the gait and radio tracks.
        float lampSample = -1f;
        bool restingPose, aimed;
        Quaternion levelLamp, levelRadio;

        public GameObject Model => model;
        public bool BeamVisible { get; private set; }
        internal bool LampHeld => torch.gameObject.activeSelf;
        internal bool RadioHeld => radio.gameObject.activeSelf;
        internal bool RadioPressed { get; private set; }
        public Vector3 BeamPosition => emitter.position;
        public Vector3 BeamDirection => (aim.position - emitter.position).normalized;
        internal float EyeBob => Mathf.Sin(gaitPhase * Mathf.PI * 4f) * Mathf.Lerp(.008f,.022f,runMix) * gaitWeight;

        InspectorFieldRig(GameObject model, AnimationClip action, MotionData motion,
            SkinnedMeshRenderer arms, Transform[] legBones, Transform[] leftBones, Transform[] rightBones,
            Transform radio, Transform radioFace, Transform button, Transform torch,
            Transform emitter, Transform aim, int[] morphIndices) {
            this.model = model;
            this.action = action;
            this.motion = motion;
            this.arms = arms;
            this.radio = radio;
            this.radioFace = radioFace;
            this.button = button;
            this.torch = torch;
            this.emitter = emitter;
            this.aim = aim;
            lampArmRoot = leftBones[0];
            radioArmRoot = rightBones[0];
            this.morphIndices = morphIndices;
            action.SampleAnimation(model, 0);
            legs = new PoseLayer(legBones);
            torchArm = new PoseLayer(leftBones);
            hasRun = motion.runFrames > 0 && motion.runStarts?.Length == 4 &&
                action.length + .02f >= (motion.runStarts[3] + motion.runFrames - 1f) / motion.fps;
            if (hasRun) {
                runLegs = new PoseLayer(legBones);
                runLampArm = new PoseLayer(leftBones);
                runRadioArm = new PoseLayer(rightBones);
            }
            buttonAtRest = button.localPosition;
            torchTime = TorchDuration;
            Advance(0, Vector3.zero, false, true);
        }

        static Transform[] FindBones(Dictionary<string,Transform> nodes, params string[] names) {
            var result = new Transform[names.Length];
            for (int i = 0; i < names.Length; i++)
                if (!nodes.TryGetValue(names[i], out result[i])) return null;
            return result;
        }

        public static InspectorFieldRig Load(Transform parent, Material uniform, int bodyLayer,
            List<Material> ownedMaterials) {
            var source = Resources.Load<GameObject>(ModelResource);
            var data = Resources.Load<TextAsset>(MotionResource);
            if (!source || !data) return null;
            MotionData meta = JsonUtility.FromJson<MotionData>(data.text);
            var clip = Array.Find(Resources.LoadAll<AnimationClip>(ModelResource),
                value => !value.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (meta == null || meta.fps <= 0 || meta.walkStarts?.Length != 4 ||
                meta.morphNames == null || meta.morphWeights?.Length != meta.morphNames.Length * meta.radioLast ||
                !clip || clip.length + .02f < (meta.walkStarts[3] + meta.walkFrames - 1f) / meta.fps) {
                Debug.LogWarning("Inspector field motion asset has an incomplete timeline.");
                return null;
            }

            var model = UnityEngine.Object.Instantiate(source, parent, false);
            var nodes = new Dictionary<string,Transform>();
            foreach (var node in model.GetComponentsInChildren<Transform>(true))
                nodes[node.name] = node;
            var body = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var torso = Array.Find(body, renderer => renderer.name == "Inspector_Torso");
            var arms = Array.Find(body, renderer => renderer.name == "Inspector_Arms");
            var legBones = FindBones(nodes, "Pelvis", "Thigh.R", "Shin.R", "Foot.R", "Thigh.L", "Shin.L", "Foot.L");
            var leftBones = FindBones(nodes, "UpperArm.L", "Forearm.L", "Hand.L");
            var rightBones = FindBones(nodes, "UpperArm.R", "Forearm.R", "Hand.R");
            var equipment = FindBones(nodes, "Inspector Radio", "RadioFace", "PushToTalk",
                "InspectorFlashlight", "FlashlightBeamOrigin", "FlashlightBeamTarget");

            int[] indices = null;
            if (arms && arms.sharedMesh) {
                var mesh = arms.sharedMesh;
                indices = Array.ConvertAll(meta.morphNames, key => {
                    for (int i = 0; i < mesh.blendShapeCount; i++) {
                        string name = mesh.GetBlendShapeName(i);
                        if (name == key || name.EndsWith("." + key, StringComparison.Ordinal)) return i;
                    }
                    return -1;
                });
            }
            if (!torso || !arms || body.Length != 3 || legBones == null || leftBones == null || rightBones == null ||
                equipment == null || indices == null || Array.Exists(indices, index => index < 0)) {
                Debug.LogWarning("Inspector field rig lacks a skinned mesh, marker, limb or blend shape.");
                model.SetActive(false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(model);
                else UnityEngine.Object.DestroyImmediate(model);
                return null;
            }

            var animation = model.GetComponent<Animation>();
            if (animation) {
                animation.playAutomatically = false;
                animation.Stop();
                animation.enabled = false;
            }
            var animator = model.GetComponent<Animator>();
            if (animator) animator.enabled = false;
            torso.gameObject.layer = bodyLayer;
            foreach (var renderer in body) {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = uniform;
                renderer.sharedMaterials = materials;
                renderer.updateWhenOffscreen = true;
            }
            ApplyEquipmentSurfaces(equipment[0], equipment[3], ownedMaterials);
            var rig = new InspectorFieldRig(model, clip, meta, arms, legBones, leftBones, rightBones,
                equipment[0], equipment[1], equipment[2], equipment[3], equipment[4], equipment[5], indices);
            if (meta.serviceStart>meta.distressEnd && meta.servicePress>meta.serviceContact &&
                meta.serviceContact>meta.serviceStart && clip.length+.02f>=rig.AtFrame(meta.servicePress)) {
                var upper=FindBones(nodes,"Spine","Chest","Neck","Head","UpperArm.R","Forearm.R");
                if (upper!=null) rig.service=new PoseLayer(upper);
            }
            rig.risingGait=new PoseLayer(legBones);
            if(meta.aidStart>meta.servicePress && meta.aidEnd>meta.aidStart && clip.length+.02f>=rig.AtFrame(meta.aidEnd)) {
                var right=FindBones(nodes,"UpperArm.R","Forearm.R","Index02.R","Index03.R",
                    "Middle02.R","Middle03.R","Ring02.R","Ring03.R","Pinky02.R","Pinky03.R");
                if(right!=null)rig.aidArm=new PoseLayer(right);
            }
            if (bodyLayer != 0 && uniform.HasProperty(CutHeight)) {
                rig.localTorso = torso;
                torso.gameObject.layer = 0;
            }
            return rig;
        }

        internal void SetBodyView(bool firstPerson, float feetY) {
            if (!localTorso) return;
            // Only the owner's torso is clipped. CCTV and other players retain the head.
            if (!firstPerson) { localTorso.SetPropertyBlock(null); return; }
            bodyView.SetFloat(CutHeight, feetY + 1.42f - HeadDrop);
            localTorso.SetPropertyBlock(bodyView);
        }

        static void ApplyEquipmentSurfaces(Transform radio, Transform torch, List<Material> ownedMaterials) {
            var shader = Resources.Load<Shader>("InspectionEquipment");
            if (!shader || !shader.isSupported) return;
            var finishes = new Dictionary<Material,Material>();
            foreach (Transform item in new[] { radio, torch }) {
                foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>(true)) {
                    var materials = renderer.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) {
                        Material imported = materials[i];
                        if (!imported) continue;
                        if (!finishes.TryGetValue(imported, out var finish)) {
                            string surface = imported.name;
                            bool glow = surface.IndexOf("warm lens", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                surface.IndexOf("status", StringComparison.OrdinalIgnoreCase) >= 0;
                            finish = new Material(shader) { name = surface, color = imported.color };
                            string label = surface.ToLowerInvariant();
                            bool alloy = label.Contains("brass") || label.Contains("bezel") ||
                                label.Contains("fasteners") || label.Contains("reflector");
                            bool rubber = label.Contains("rubber") || label.Contains("switch");
                            finish.SetFloat("_Gloss", alloy ? .86f : rubber ? .09f : .36f);
                            finish.SetFloat("_Wear", alloy ? .62f : rubber ? .18f : .39f);
                            finish.SetFloat("_Glow", glow ? .52f : 0f);
                            finishes.Add(imported, finish);
                            ownedMaterials.Add(finish);
                        }
                        materials[i] = finish;
                    }
                    renderer.sharedMaterials = materials;
                }
            }
        }

        float AtFrame(float frame) => (frame - 1f) / motion.fps;
        float RadioDuration => (motion.radioLast - 1f) / motion.fps;
        float TorchDuration => (motion.flashLast - motion.flashFirst) / (float)motion.fps;

        public void Advance(float dt, Vector3 localVelocity, bool transmit, bool flashlight, bool running=false,int aid=0) {
            BootContact=0;
            bootWait=Mathf.Max(0,bootWait-dt);
            float previousRadio = radioTime;
            radioTime = Mathf.MoveTowards(radioTime, transmit ? RadioDuration : 0f, dt * (transmit ? 1.85f : 2.45f));
            torchTime = Mathf.MoveTowards(torchTime, flashlight ? TorchDuration : 0f, dt * 1.65f);

            float speed = new Vector2(localVelocity.x, localVelocity.z).magnitude;
            bool moving = speed > .04f;
            runMix = Mathf.MoveTowards(runMix, hasRun && moving && running ? 1f : 0f, dt * 7f);
            if (moving) {
                gaitIndex = Mathf.Abs(localVelocity.z) >= Mathf.Abs(localVelocity.x)
                    ? (localVelocity.z > 0 ? 0 : 1)
                    : (localVelocity.x < 0 ? 2 : 3);
                float cadence = Mathf.Lerp(Mathf.Min(1.82f,speed*.54f),Mathf.Min(2.15f,speed*.37f),runMix);
                Contact(dt*cadence);
                gaitPhase = Mathf.Repeat(gaitPhase + dt * cadence, 1f);
            }
            gaitWeight = Mathf.MoveTowards(gaitWeight, moving ? 1f : 0f, dt * 7f);
            // Interpolate only within the last acknowledged part of the
            // authored gesture. No extrapolation of rescue completion.
            bool offer=aidArm!=null && aid>0 && !moving && !transmit && radioTime<=0;
            if(offer) {
                float target=Mathf.Lerp(motion.aidStart,motion.aidEnd,aid*.01f);
                aidFrame=aidWeight==0?target:Mathf.MoveTowards(aidFrame,target,dt*motion.fps*1.5f);
            }
            aidWeight=Mathf.MoveTowards(aidWeight,offer?1f:0f,dt*(transmit?9f:4.8f));
            if(aidWeight>0) {
                action.SampleAnimation(model,AtFrame(aidFrame));
                aidArm.Capture();
                restingPose=false;
            }
            // A standing rig can keep its sampled skeleton. Undo the camera's
            // pitch first, so successive looks never compound the wrist angle.
            if (restingPose && gaitWeight == 0f && torchTime == lampSample && radioTime == previousRadio) {
                if (aimed) {
                    lampArmRoot.localRotation = levelLamp;
                    radioArmRoot.localRotation = levelRadio;
                    aimed = false;
                }
                return;
            }
            restingPose = gaitWeight == 0f;
            aimed = false;
            if (gaitWeight > 0f && runMix < 1f) {
                action.SampleAnimation(model, AtFrame(motion.walkStarts[gaitIndex] + gaitPhase * motion.walkFrames));
                legs.Capture();
            }
            if (gaitWeight > 0f && runMix > 0f) {
                action.SampleAnimation(model, AtFrame(motion.runStarts[gaitIndex] + gaitPhase * motion.runFrames));
                runLegs.Capture();
                runLampArm.Capture();
                runRadioArm.Capture();
            }

            if (torchTime != lampSample) {
                action.SampleAnimation(model, AtFrame(motion.flashFirst) + torchTime);
                torchArm.Capture();
                lampSample = torchTime;
            }
            action.SampleAnimation(model, radioTime);
            torchArm.Apply(1f);
            if (gaitWeight > 0f && runMix < 1f) legs.Apply(gaitWeight);
            if (gaitWeight > 0f && runMix > 0f) {
                float weight = gaitWeight * runMix;
                runLegs.BlendInto(weight);
                runLampArm.BlendInto(weight * (1f - Mathf.Clamp01(torchTime / (4f / motion.fps))));
                runRadioArm.BlendInto(weight * (1f - Mathf.Clamp01(radioTime / AtFrame(motion.radioReveal))));
            }
            ApplyRadioShapes();

            if(aidWeight>0) {
                aidArm.BlendInto(Mathf.SmoothStep(0,1,aidWeight));
                restingPose=false;
            }

            bool radioShown = radioTime >= AtFrame(motion.radioReveal);
            bool torchShown = torchTime >= (4f / motion.fps);
            if (radio.gameObject.activeSelf != radioShown) radio.gameObject.SetActive(radioShown);
            if (torch.gameObject.activeSelf != torchShown) torch.gameObject.SetActive(torchShown);
            BeamVisible = torchShown && torchTime > TorchDuration * BeamReveal;

            float press = Mathf.InverseLerp(RadioDuration * RadioPressAt, RadioDuration, radioTime);
            RadioPressed = press > .08f;
            Vector3 depression = (radio.position - radioFace.position).normalized * ButtonTravel;
            button.localPosition = buttonAtRest + button.parent.InverseTransformVector(depression) * press;
        }

        float distressFrame;
        // Keep the view level with the baked head joint, independent of camera bob.
        internal float HeadDrop {
            get {
                var track=motion.headDrop;
                if(distressFrame<=0 || track==null || track.Length<2)return 0;
                int frame=Mathf.Min(track.Length-2,(int)distressFrame);
                return Mathf.Lerp(track[frame],track[frame+1],distressFrame-frame);
            }
        }
        internal void AdvanceField(float dt,Vector3 velocity,bool transmit,bool lamp,bool running,int aid,bool lost) {
            bool stow=lost || distressFrame>0;
            Advance(dt,velocity,!stow && transmit,!stow && lamp,running,stow?0:aid);
            if(stow) Brace(dt,lost);
        }

        internal void AdvancePeer(float dt,Vector3 velocity,StationPlayer peer,bool operate=false,float keyDepth=0f,int aid=0) {
            bool lost=peer.condition?.lost==true;
            if(motion.distressHold<=motion.distressStart || motion.distressEnd<=motion.distressHold ||
               action.length+.02f<AtFrame(motion.distressEnd)) {
                Advance(dt,velocity,peer.radio,peer.lamp,peer.condition?.running??false);
                return;
            }
            bool stow=lost || distressFrame>0;
            // Sample the authored reach before the regular gait. Only the torso
            // and right arm blend in. The lamp, fingers and feet keep their tracks.
            bool work=service!=null && operate && !stow && !peer.radio && radioTime<=0;
            if(work) {
                reach=Mathf.MoveTowards(reach,1f,dt*motion.fps/(motion.serviceContact-motion.serviceStart));
                release=Mathf.MoveTowards(release,1f,dt*7f);
                float frame=Mathf.Lerp(motion.serviceStart,motion.serviceContact,reach);
                if(reach>=1) frame=Mathf.Lerp(frame,motion.servicePress,keyDepth);
                action.SampleAnimation(model,AtFrame(frame));
                service.Capture();
                restingPose=false;
            } else if(release>0) {
                release=Mathf.MoveTowards(release,0,dt*5f);
                if(release==0) reach=0;
                restingPose=false;
            }
            Advance(dt,velocity,!stow && peer.radio,!stow && peer.lamp,peer.condition?.running==true,
                stow || operate?0:aid);
            if(release>0) service.BlendInto(release);
            if(stow) Brace(dt,lost);
        }

        void Brace(float dt,bool lost) {
            if(torchTime>0 || radioTime>0 || (lost && gaitWeight>.01f) ||
                motion.distressHold<=motion.distressStart || motion.distressEnd<=motion.distressHold ||
                action.length+.02f<AtFrame(motion.distressEnd))return;
            float hold=motion.distressHold-motion.distressStart;
            if(lost) {
                distressFrame+=dt*motion.fps;
                if(distressFrame>hold)
                    distressFrame=hold+Mathf.Repeat(distressFrame-hold,motion.distressEnd-motion.distressHold);
            } else {
                // A player can leave immediately. Waiting for an idle gait here
                // used to keep both tools holstered throughout the escape.
                distressFrame=Mathf.Max(0,Mathf.Min(distressFrame,hold)-dt*motion.fps*1.5f);
                if(distressFrame==0)return;
                if(gaitWeight>0)risingGait.Capture();
            }
            action.SampleAnimation(model,AtFrame(motion.distressStart+distressFrame));
            if(!lost && gaitWeight>0)risingGait.BlendInto(Mathf.SmoothStep(0,1,1-distressFrame/hold));
            restingPose=false;
            ApplyRadioShapes();
        }

        internal void AimHeldEquipment(float pitch, Vector3 worldRight) {
            if (pitch == 0f) return;
            if (restingPose) {
                levelLamp = lampArmRoot.localRotation;
                levelRadio = radioArmRoot.localRotation;
                aimed = true;
            }
            float lampWeight = Mathf.Clamp01(torchTime / (TorchDuration * BeamReveal));
            float radioWeight = Mathf.Clamp01(radioTime / AtFrame(motion.radioReveal + 6));
            lampArmRoot.rotation = Quaternion.AngleAxis(pitch * lampWeight, worldRight) * lampArmRoot.rotation;
            radioArmRoot.rotation = Quaternion.AngleAxis(pitch * radioWeight, worldRight) * radioArmRoot.rotation;
        }

        void ApplyRadioShapes() {
            float frame = Mathf.Clamp(radioTime * motion.fps, 0, motion.radioLast - 1);
            int before = Mathf.FloorToInt(frame), after = Mathf.Min(before + 1, motion.radioLast - 1);
            int count = morphIndices.Length;
            for (int i = 0; i < count; i++) {
                float value = Mathf.Lerp(motion.morphWeights[before * count + i],
                    motion.morphWeights[after * count + i], frame - before);
                arms.SetBlendShapeWeight(morphIndices[i], value * 100f);
            }
        }
    }
}
