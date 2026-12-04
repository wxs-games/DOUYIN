Shader "Douyin/Horde Motion"
{
    Properties
    {
        [NoScaleOffset] _PoseTex ("Creature art", 2D) = "white" {}
        _PoseUv ("Texture region", Vector) = (1,1,0,0)
        [PerRendererData] _GateChargeTex ("Gate charge armor", 2D) = "black" {}
        [PerRendererData] _GateChargeFit ("Gate charge rig and pulse", Vector) = (0,0,0,0)
        [PerRendererData] _ColossusSlamTex ("Colossus animation atlas", 2D) = "black" {}
        [PerRendererData] _ColossusSlamUv ("Colossus animation region", Vector) = (1,1,0,0)
        [PerRendererData] _ColossusSlamPose ("Colossus scale, offset, enabled", Vector) = (1,1,0,0)
        [PerRendererData] _ColossusPreviousTex ("Colossus transition atlas", 2D) = "black" {}
        [PerRendererData] _ColossusPreviousUv ("Colossus transition region", Vector) = (1,1,0,0)
        [PerRendererData] _ColossusBlend ("Colossus transition blend", Float) = 1
        [PerRendererData] _ColossusWalkOffset ("Colossus walk offset, attack state and transition Y", Vector) = (0,0,0,0)
        _LeftJoint ("Left root and tip", Vector) = (0.32,0.46,0.20,0.15)
        _RightJoint ("Right root and tip", Vector) = (0.68,0.46,0.80,0.15)
        _ThirdJoint ("Third root and tip", Vector) = (0,0,0,0)
        _ActionJoint ("Action root and tip", Vector) = (0,0,0,0)
        _Rig ("Limb radius, gait, reach, lift", Vector) = (0.12,0,0.11,0.14)
        _Mouth ("Mouth center and opening radii", Vector) = (0,0,0,0)
        _MouthInk ("Mouth interior", Color) = (0.11,0.086,0.176,1)
        _Upright ("Upright stride", Float) = 0
        _AttackKind ("Attack style", Float) = 0
        _BoneOgreRig ("Bone ogre rig", Float) = 0
        _PaletteSource ("Source Colors", Vector) = (0,0,0,0)
        _PaletteSourceExtra ("Teal, Plum, Cream", Vector) = (0,0,0,0)
        _PaletteBands ("Shadow, Highlight and Strength", Vector) = (0,0,0,0)
        _PaletteDark ("Dark", Vector) = (0,0,0,1)
        _PaletteMiddle ("Middle", Vector) = (0,0,0,1)
        _PaletteLight ("Light", Vector) = (0,0,0,1)
        [PerRendererData] _HordeTint ("Hit tint", Color) = (1,1,1,1)
        [PerRendererData] _Motion ("Stride, step weight, action, airborne", Vector) = (0,0,0,0)
        [PerRendererData] _WallSlam ("Wall slam phase", Float) = 0
        [PerRendererData] _OgreStrikePose ("Ogre strike frame", Float) = 0
        [PerRendererData] _OgreWalkPose ("Ogre walk frame", Float) = 0
        [PerRendererData] _StonekinClawStrike ("Stonekin wall reach", Float) = 0
        [PerRendererData] _EmberFuseProgress ("Runner fuse progress", Float) = 0
        [PerRendererData] _Feedback ("Recoil, flash, death", Vector) = (0,0,0,0)
        [PerRendererData] _Reaction ("Impact direction and frost", Vector) = (0,0,0,0)
        [PerRendererData] _StepTravel ("Ground travel per stride", Float) = 0.1
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" "DisableBatching"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex PoseMonster
            #pragma fragment AnimateMonster
            #include "UnityCG.cginc"
            #include "../DefenseArena/BattlePalette.cginc"

            sampler2D _PoseTex;
            sampler2D _GateChargeTex;
            float4 _GateChargeFit;
            sampler2D _ColossusSlamTex;
            sampler2D _ColossusPreviousTex;
            float4 _PoseUv;
            float4 _ColossusSlamUv;
            float4 _ColossusSlamPose;
            float4 _ColossusPreviousUv;
            float _ColossusBlend;
            float4 _ColossusWalkOffset;
            float4 _Motion;
            float _WallSlam;
            float _OgreStrikePose;
            float _OgreWalkPose;
            float _StonekinClawStrike;
            float _EmberFuseProgress;
            float4 _Feedback;
            float4 _Reaction;
            float _Upright;
            float _AttackKind;
            float _BoneOgreRig;
            float _StepTravel;
            float4 _LeftJoint;
            float4 _RightJoint;
            float4 _ThirdJoint;
            float4 _ActionJoint;
            float4 _Rig;
            fixed4 _HordeTint;
            float4 _Mouth;
            fixed4 _MouthInk;

            struct HordeVertex
            {
                float4 position : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct HordePixel
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            float JointWeight(float2 uv, float4 joint, float radius)
            {
                float2 bone = joint.zw - joint.xy;
                float lengthSquared = dot(bone, bone);
                float reach = dot(uv - joint.xy, bone) / max(lengthSquared, 0.0001);
                float2 center = joint.xy + bone * saturate(reach);
                float mask = 1 - smoothstep(radius * 0.48, radius, distance(uv, center));
                return mask * smoothstep(-0.10, 0.36, reach) * step(0.001, lengthSquared);
            }

            float2 JointOffset(float2 uv, float4 joint, float turn, float2 travel)
            {
                float sine, cosine;
                sincos(turn, sine, cosine);
                float2 relative = uv - joint.xy;
                float2 rotate = float2(relative.x * cosine - relative.y * sine,
                    relative.x * sine + relative.y * cosine);
                return rotate - relative + travel;
            }

            float2 PoseBoneOgre(float2 uv)
            {
                float stride = sin(_Motion.x) * _Motion.y;
                float stepLift = cos(_Motion.x) * _Motion.y;
                float phase = _WallSlam;
                float fall = smoothstep(1, 2, phase);
                float chamber = smoothstep(0.15, 1, phase) * (1 - fall);
                float follow = fall * (1 - smoothstep(2.12, 3, phase));
                float brace = smoothstep(0, 0.38, phase) * (1 - smoothstep(0.43, 0.85, phase));
                float shoulderMix = smoothstep(0.38, 0.59, uv.y);
                float movement = 1 - smoothstep(0, 0.5, _Feedback.z);

                // The chest, head and shoulder armor travel together over the hips.
                float2 body = float2(stride * 0.012 + 0.025 * chamber, abs(stepLift) * 0.012);
                body += JointOffset(uv, float4(0.5, 0.47, 0, 0),
                    -0.045 * chamber + 0.072 * follow, float2(0, 0.027 * chamber - 0.09 * follow - 0.023 * brace))
                    * shoulderMix;
                body.y -= follow * 0.074;

                // Keep the arm displacements outside the chest and taper at the armored shoulders.
                float armHeight = (1 - smoothstep(0.71, 0.81, uv.y)) * smoothstep(0.23, 0.33, uv.y);
                float leftArm = (1 - smoothstep(0.22, 0.33, uv.x)) * armHeight;
                float rightArm = smoothstep(0.67, 0.78, uv.x) * armHeight;
                float2 left = JointOffset(uv, float4(0.28, 0.76, 0, 0),
                    0.11 * stride - 0.31 * chamber + 0.28 * follow,
                    float2(0, 0.029 * stride + 0.061 * chamber - 0.068 * follow));
                float2 right = JointOffset(uv, float4(0.72, 0.76, 0, 0),
                    0.11 * stride + 0.19 * chamber - 0.14 * follow,
                    float2(0, -0.029 * stride + 0.025 * chamber - 0.021 * follow));

                float foot = 1 - smoothstep(0.22, 0.46, uv.y);
                float side = smoothstep(0.44, 0.57, uv.x) * 2 - 1;
                float footStep = stride * side * 0.053 + max(0, stepLift * side) * 0.038;
                float2 feet = float2(side * foot * stride * 0.009, foot * footStep);

                // A heavy reaction leans the rig. Keep its proportions during the fall.
                float recoil = _Feedback.x * _Feedback.x;
                float collapse = smoothstep(0, 0.92, _Feedback.z);
                float fallSide = _Reaction.x < 0 ? -1 : 1;
                float2 settle = JointOffset(uv, float4(0.5, 0.32, 0, 0),
                    _Reaction.x * recoil * 0.07 + fallSide * collapse * 0.55,
                    _Reaction.xy * recoil * 0.023 + float2(0.075 * fallSide, -0.16) * collapse);
                if (_OgreStrikePose > 0.5)
                {
                    // The impact poses place the fists between the feet. Leave the outer soles planted.
                    float fistLane = smoothstep(0.32, 0.40, uv.x) * (1 - smoothstep(0.67, 0.74, uv.x));
                    float fistReach = fistLane * (1 - smoothstep(0.29, 0.63, uv.y));
                    float contact = smoothstep(1.65, 2, phase) * (1 - smoothstep(2.06, 2.89, phase));
                    float lean = 0.024 * shoulderMix * follow + 0.17 * fistReach * contact;
                    return float2(0, -lean * movement) + settle;
                }
                if (_OgreWalkPose > 0.5)
                    return settle;
                return (body + left * leftArm + right * rightArm + feet) * movement + settle;
            }

            HordePixel PoseMonster(HordeVertex vertex)
            {
                float2 uv = vertex.uv;
                if (_ColossusSlamPose.w > 0)
                {
                    HordePixel colossus;
                    vertex.position.xy = vertex.position.xy * _ColossusSlamPose.xy + float2(0, _ColossusSlamPose.z);
                    vertex.position.xy += _Reaction.xy * _Feedback.x * 0.025;
                    colossus.position = UnityObjectToClipPos(vertex.position);
                    colossus.uv = uv;
                    return colossus;
                }
                if (_BoneOgreRig > 0.5)
                {
                    HordePixel ogre;
                    vertex.position.xy += PoseBoneOgre(uv);
                    ogre.position = UnityObjectToClipPos(vertex.position);
                    ogre.uv = uv;
                    return ogre;
                }
                float beat = _Motion.x;
                float moving = _Motion.y;
                float action = _WallSlam > 0 || _EmberFuseProgress > 0 ? 0 : _Motion.z;
                float airborne = _Motion.w;
                float stepWave = sin(beat);
                float swing = stepWave * moving;
                float lifting = cos(beat) * moving;
                float third = sin(beat + 2.1) * moving;
                float windup = smoothstep(0, 1, action) * (1 - smoothstep(1, 2, action));
                float impact = smoothstep(1, 2, action) * (1 - smoothstep(2, 3, action));
                float brawler = step(0.75, _Rig.y) * (1 - airborne);
                float flap = lifting * 0.26 * airborne;
                float punch = (windup * _Rig.w - impact * _Rig.z) * brawler;
                float stepTravel = asin(clamp(stepWave, -0.99, 0.99)) * _StepTravel * moving * (1 - airborne);
                float2 grounded = float2(swing * lerp(0.018, 0.031, _Upright),
                    (abs(lifting) - moving * 0.5) * lerp(0.020, 0.057, _Upright));
                float2 torso = lerp(grounded, float2(0, lifting * 0.042), airborne);
                torso.y += windup * 0.037 - impact * 0.063;

                float4 weights = float4(JointWeight(uv, _LeftJoint, _Rig.x), JointWeight(uv, _RightJoint, _Rig.x),
                    JointWeight(uv, _ThirdJoint, _Rig.x * 0.63), JointWeight(uv, _ActionJoint, _Rig.x * 0.83));
                float2 left = JointOffset(uv, _LeftJoint, 0.19 * swing - flap - windup * brawler * 0.24,
                    float2(0.022 * swing, max(0, lifting) * 0.085 - stepTravel + punch));
                float2 right = JointOffset(uv, _RightJoint, 0.19 * swing + flap + windup * brawler * 0.24,
                    float2(0.022 * swing, max(0, -lifting) * 0.085 + stepTravel + punch - impact * _Rig.z * brawler * 0.55));
                float2 thirdLeg = JointOffset(uv, _ThirdJoint, 0.17 * third,
                    float2(0.021 * third, max(0, third) * 0.076));
                float2 special = JointOffset(uv, _ActionJoint, -0.23 * windup + 0.28 * impact,
                    float2(0.027 * swing + sign(_ActionJoint.z - 0.5) * _Rig.z * impact * 0.45,
                        max(0, -lifting) * 0.071 + _Rig.w * windup - _Rig.z * impact));
                if (_Upright > 0.5)
                {
                    thirdLeg = JointOffset(uv, _ThirdJoint, -0.36 * swing, float2(0, stepTravel * 0.58));
                    special = JointOffset(uv, _ActionJoint, 0.36 * swing, float2(0, -stepTravel * 0.58));
                }
                if (_EmberFuseProgress > 0)
                {
                    float gather = smoothstep(0, 0.68, _EmberFuseProgress);
                    float aboveHips = smoothstep(0.29, 0.78, uv.y);
                    torso.y -= 0.025 * gather * aboveHips;
                    thirdLeg += JointOffset(uv, _ThirdJoint, 0.20 * gather, float2(0.035, 0.042) * gather);
                    special += JointOffset(uv, _ActionJoint, -0.20 * gather, float2(-0.035, 0.042) * gather);
                }

                if (action > 0 && _WallSlam <= 0)
                {
                    float upper = smoothstep(0.25, 0.68, uv.y);
                    if (_AttackKind < 1.5)
                    {
                        float lunge = lerp(0.085, 0.16, _AttackKind);
                        torso.y += 0.025 * windup - lunge * impact * upper;
                        special.y -= impact * lunge * 0.48;
                    }
                    else if (_AttackKind < 2.5)
                    {
                        // The armor stays broad while the neck dips into the push.
                        torso.x += (uv.x - 0.5) * 0.12 * impact;
                        torso.y += 0.035 * windup - impact * upper * 0.11;
                        special.y -= 0.09 * impact;
                    }
                    else if (_AttackKind < 3.5)
                    {
                        torso.x += upper * (0.046 * windup - 0.04 * impact);
                        special += JointOffset(uv, _ActionJoint, 0.56 * windup - 0.44 * impact,
                            float2(0.04 * windup, 0.13 * windup - 0.14 * impact));
                        float claw = smoothstep(0.60, 0.69, uv.x) * (1 - smoothstep(0.41, 0.65, uv.y));
                        torso.y -= _StonekinClawStrike * impact * (0.13 + 0.085 * claw);
                    }
                    else if (_AttackKind < 4.5)
                    {
                        left.y += 0.12 * windup - 0.12 * impact;
                        right.y += 0.12 * windup - 0.12 * impact;
                        torso.y += 0.07 * windup - 0.12 * impact;
                    }
                    else if (_AttackKind < 5.5)
                    {
                        torso.y += upper * (-0.034 * windup + 0.064 * impact);
                        special.y -= 0.12 * impact;
                    }
                    else
                    {
                        // The runner tucks its arms to brace as the charge builds.
                        torso.y -= upper * (0.07 * windup + 0.12 * impact);
                        thirdLeg += JointOffset(uv, _ThirdJoint, 0.37 * windup, float2(0.06, 0.11) * windup);
                        special += JointOffset(uv, _ActionJoint, -0.37 * windup, float2(-0.06, 0.11) * windup);
                    }
                }
                if (_WallSlam > 0)
                {
                    float phase = _WallSlam;
                    float rise = smoothstep(0.12, 1, phase);
                    float swingDown = smoothstep(1, 2, phase);
                    float recovery = smoothstep(2.15, 3, phase);
                    float chamber = rise * (1 - swingDown);
                    float frontHand = swingDown * (1 - recovery);
                    float rearHand = smoothstep(1.12, 2.13, phase) * (1 - smoothstep(2.13, 2.95, phase));
                    float compression = smoothstep(1.44, 2.16, phase) * (1 - smoothstep(2.16, 2.87, phase));
                    float brace = smoothstep(0, 0.31, phase) * (1 - smoothstep(0.26, 0.68, phase));
                    float arc = 4 * swingDown * (1 - swingDown);
                    float upperBody = smoothstep(0.23, 0.61, uv.y);
                    // The shoulders lead the strike, both arms follow their own arcs, and the feet stay planted.
                    float2 weightShift = float2(0.045 * chamber - 0.031 * compression,
                        0.053 * chamber - 0.10 * compression - 0.04 * brace);
                    torso += weightShift * upperBody;
                    float frontTurn = -0.54 * chamber + 0.09 * arc * (1 - recovery);
                    float rearTurn = 0.34 * chamber - 0.19 * rearHand;
                    left += JointOffset(uv, _LeftJoint, frontTurn,
                        float2(0.025 * chamber - 0.025 * arc,
                            _Rig.w * 0.82 * chamber - (_Rig.z + 0.055) * frontHand
                                - weightShift.y * frontHand * upperBody));
                    right += JointOffset(uv, _RightJoint, rearTurn,
                        float2(-0.021 * chamber + 0.020 * rearHand, _Rig.w * 0.62 * chamber - _Rig.z * 0.93 * rearHand));
                }

                float2 limbs = (left * weights.x + right * weights.y + thirdLeg * weights.z + special * weights.w) /
                    max(1, dot(weights, float4(1, 1, 1, 1)));
                float hit = _Feedback.x * _Feedback.x;
                float shoulder = smoothstep(0.18, 0.75, uv.y);
                float mass = lerp(1, 0.56, max(brawler, step(1.5, _AttackKind) * (1 - step(2.5, _AttackKind))));
                float2 hitAxis = abs(_Reaction.xy);
                float recoil = hit * mass;
                vertex.position.xy += (torso + limbs) * (1 - smoothstep(0, 0.54, _Feedback.z));
                vertex.position.xy += _Reaction.xy * (recoil * 0.065 * (0.4 + 0.6 * shoulder));
                vertex.position.xy *= 1 + recoil * (0.07 - 0.18 * hitAxis);
                vertex.position.x += airborne * (uv.y - 0.5) * _Reaction.x * recoil * 0.17;
                float collapse = smoothstep(0, 0.8, _Feedback.z);
                vertex.position.x = vertex.position.x * (1 + 0.17 * collapse) + uv.y * collapse * _Reaction.x * 0.11;
                vertex.position.y = (vertex.position.y + 0.40) * (1 - collapse * 0.62) - 0.40 - airborne * collapse * 0.19;
                HordePixel output;
                output.position = UnityObjectToClipPos(vertex.position);
                output.uv = uv;
                return output;
            }

            fixed3 FitGateCharge(fixed3 creature, float2 uv)
            {
                bool quadruped = _GateChargeFit.x > 1.5;
                float side = uv.x < 0.5 ? -1.0 : 1.0;
                float2 anchor = quadruped ? float2(0.5 + side * 0.104, 0.595) : float2(0.66, 0.655);
                float2 seam = uv - anchor;
                float2 contactSize = quadruped ? float2(0.23, 0.16) : float2(0.38, 0.25);
                float twist = quadruped ? side * 0.22 : -0.28;
                float2 fitted = float2(seam.x + seam.y * twist, seam.y - seam.x * twist) / contactSize;
                float2 gearUv = fitted + 0.5;
                fixed4 gear = tex2D(_GateChargeTex, saturate(gearUv));
                gear.a *= all(gearUv >= 0) && all(gearUv <= 1) ? 1 : 0;

                // The light tan horns and bone ridges sit in front of the harness.
                half bone = smoothstep(0.025, 0.10, creature.g - creature.b) *
                    smoothstep(0.25, 0.52, creature.g);
                float strapY = quadruped ? 0.594 + abs(uv.x - 0.5) * 0.23 : 0.60 + (uv.x - 0.54) * 0.48;
                float strapCenter = quadruped ? 0.5 : 0.57;
                half strap = (1 - smoothstep(0.012, 0.022, abs(uv.y - strapY))) *
                    (1 - smoothstep(0.15, 0.22, abs(uv.x - strapCenter)));
                half contact = 1 - smoothstep(0.36, 0.63, length(fitted - float2(0, -0.09)));
                creature *= 1 - (strap * 0.53 + contact * 0.23) * (1 - bone);

                half pulse = 0.5 + 0.5 * sin(_GateChargeFit.y);
                half warning = smoothstep(0.32, 0.60, gear.g - gear.b) * smoothstep(0.65, 0.92, gear.r);
                fixed3 casing = gear.rgb * (0.71 + 0.11 * pulse + warning * 0.16 * pulse);
                return lerp(creature, casing, gear.a * (1 - bone * 0.95));
            }

            fixed4 AnimateMonster(HordePixel input) : SV_Target
            {
                fixed4 color;
                float2 surfaceUv = input.uv;
                if (_ColossusSlamPose.w > 0)
                {
                    float2 walkUv = input.uv - _ColossusWalkOffset.xy;
                    float2 poseUv = lerp(walkUv, input.uv, _ColossusWalkOffset.z);
                    surfaceUv = poseUv;
                    color = tex2D(_ColossusSlamTex, saturate(poseUv) * _ColossusSlamUv.xy + _ColossusSlamUv.zw);
                    color.a *= all(poseUv >= 0) && all(poseUv <= 1) ? 1 : 0;
                    if (_ColossusBlend < 1)
                    {
                        float2 previousUv = walkUv + float2(0, _ColossusWalkOffset.w);
                        fixed4 previous = tex2D(_ColossusPreviousTex, saturate(previousUv) * _ColossusPreviousUv.xy + _ColossusPreviousUv.zw);
                        previous.a *= all(previousUv >= 0) && all(previousUv <= 1) ? 1 : 0;
                        fixed3 blended = lerp(previous.rgb * previous.a, color.rgb * color.a, _ColossusBlend);
                        color.a = lerp(previous.a, color.a, _ColossusBlend);
                        color.rgb = blended / max(color.a, 0.001);
                    }
                }
                else
                    color = tex2D(_PoseTex, input.uv * _PoseUv.xy + _PoseUv.zw);
                color.rgb = ApplyBattlePalette(color.rgb);
                if (_GateChargeFit.x > 0)
                    color.rgb = FitGateCharge(color.rgb, surfaceUv);
                if (_Mouth.z > 0)
                {
                    float open = smoothstep(1.15, 1.92, _Motion.z) * (1 - smoothstep(2.2, 2.74, _Motion.z));
                    float2 shape = float2(_Mouth.z, max(0.002, _Mouth.w * open));
                    float2 distanceToMouth = (input.uv - _Mouth.xy) / shape;
                    float mouth = (1 - smoothstep(0.77, 1, dot(distanceToMouth, distanceToMouth))) * open;
                    color.rgb = lerp(color.rgb, _MouthInk.rgb, mouth);
                }
                color *= _HordeTint;
                half flash = _Feedback.y * _Feedback.y;
                half3 hitLight = lerp(half3(1, 0.85, 0.62), half3(0.70, 0.95, 1), _Reaction.z);
                color.rgb = lerp(color.rgb, hitLight, flash * 0.65);
                if (_AttackKind > 5.5 && _AttackKind < 6.5 && _Motion.z > 0)
                {
                    float chest = 1 - smoothstep(0.06, 0.20, distance(input.uv, float2(0.5, 0.62)));
                    color.rgb = lerp(color.rgb, half3(1, 0.69, 0.18), chest * saturate(_Motion.z * 0.5) * 0.75);
                }
                if (_EmberFuseProgress > 0)
                {
                    float fuse = _EmberFuseProgress;
                    float pulse = 0.5 + 0.5 * sin(6.283185 * fuse * (1.5 + fuse * 2.5));
                    float core = 1 - smoothstep(0.04, 0.23, distance(input.uv, float2(0.5, 0.60)));
                    color.rgb = lerp(color.rgb, half3(1, 0.90, 0.50),
                        saturate((core * 0.78 + 0.16) * fuse * (0.72 + 0.28 * pulse)));
                }
                if (_AttackKind > 6.5)
                {
                    half cargo = saturate((color.g - color.b) * 2) * saturate((color.r - color.b) * 2);
                    cargo *= (1 - smoothstep(0.12, 0.21, abs(input.uv.x - 0.5))) *
                        smoothstep(0.45, 0.65, input.uv.y);
                    color.rgb += half3(0.12, 0.066, 0.012) * cargo * (0.6 + 0.4 * sin(_Motion.x));
                }
                float fade = smoothstep(0.10, 0.99, _Feedback.z);
                float2 cells = floor(input.uv * 27);
                float grain = frac(dot(cells, float2(0.7548777, 0.5698403)));
                float threshold = (1 - input.uv.y) * 0.42 + grain * 0.54;
                color.a *= (1 - smoothstep(threshold, threshold + 0.085, fade)) * (1 - fade * fade);
                color.rgb *= color.a;
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
