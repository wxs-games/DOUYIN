Shader "Douyin/Mortar Arc Impact"
{
    Properties
    {
        [PerRendererData] _ArcAge ("Normalized age and landing point", Vector) = (0,0,0,0)
        [PerRendererData] _ArcTargetCount ("Hit target count", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" "DisableBatching"="True" }
        Cull Off
        ZWrite Off
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4 _ArcAge;
            float _ArcTargetCount;
            float4 _ArcTargets[16];
            struct Output
            {
                float4 position : SV_POSITION;
                float2 radial : TEXCOORD0;
            };
            Output vert(appdata_base input)
            {
                Output o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.radial = input.vertex.xy * 2;
                return o;
            }
            float hash(float x) { return frac(sin(x * 17.37 + 3.71) * 43758.5453); }
            float zigzag(float x) { return abs(frac(x) * 2 - 1) * 2 - 1; }
            float angleDistance(float a, float b)
            {
                return abs(frac(a - b + 0.5) - 0.5);
            }

            half4 frag(Output input) : SV_Target
            {
                float age = _ArcAge.x;
                float r = length(input.radial);
                float heading = atan2(input.radial.y, input.radial.x + 0.00001) / 6.2831853 + 0.5;
                float seed = dot(_ArcAge.yz, float2(3.7, 5.9));
                float reach = 1 - pow(1 - saturate(age / 0.25), 3);
                float bolt = 0;
                float glow = 0;
                [unroll]
                for (int i = 0; i < 6; i++)
                {
                    float key = seed + i * 9.31;
                    float life = saturate((age - hash(key + 1.7) * 0.21) / (0.52 + hash(key + 8.1) * 0.38));
                    float energy = smoothstep(0, 0.08, life) * (1 - smoothstep(0.14, 1, life));
                    float maxReach = min(1, 0.60 + 0.50 * hash(key + 2.1));
                    float tip = maxReach * (1 - pow(1 - saturate(life * 3.5), 3));
                    float direction = hash(key) + r * (hash(key + 6.1) - 0.5) * 0.24;
                    direction += (0.052 * zigzag(r * (2.9 + hash(key + 3.2) * 2.2) + key + life * 0.16)
                        + 0.019 * zigzag(r * 13 + key - life * 0.56)) * smoothstep(0.06, 0.33, r);
                    float distance = angleDistance(heading, direction) * r * 6.2831853;
                    float taper = 1 - smoothstep(tip - 0.13, tip, r);
                    float width = lerp(0.024, 0.009, saturate(r)) * (0.70 + hash(key + 4.9) * 0.66);
                    bolt = max(bolt, (1 - smoothstep(width * 0.33, width, distance)) * taper * energy);
                    glow = max(glow, (1 - smoothstep(width, width * 3.8, distance)) * taper * energy);

                    float split = 0.25 + hash(key + 9.2) * 0.33;
                    float t = max(0, r - split);
                    float side = hash(key + 13.1) > 0.5 ? 1 : -1;
                    float forkAngle = direction + side * t * 0.79 + 0.017 * zigzag(t * 17) * smoothstep(0, 0.09, t);
                    float fork = angleDistance(heading, forkAngle) * r * 6.2831853;
                    float forkEnergy = smoothstep(0, 0.055, t) *
                        (1 - smoothstep(split + 0.16, min(split + 0.34, 1), r)) * taper * energy;
                    bolt = max(bolt, (1 - smoothstep(0.004, 0.012, fork)) * forkEnergy * 0.47);
                }
                float rimDistance = abs(r - (reach - 0.015));
                float rim = (1 - smoothstep(0.007, 0.022, rimDistance)) * smoothstep(0.48, 0.95, reach);
                rim *= (1 - smoothstep(0.31, 0.77, age)) * (0.24 + 0.57 * smoothstep(0.04, 0.66,
                    zigzag(heading * 7 + seed + age * 1.9) + 0.32 * zigzag(heading * 19 - age * 2)));
                float coreSize = lerp(0.13, 0.041, saturate(age * 4));
                float core = (1 - smoothstep(coreSize * 0.26, coreSize, r)) * (1 - smoothstep(0.045, 0.53, age));
                float shock = (1 - smoothstep(0.02, 0.14, abs(r - reach * 0.90))) * (1 - smoothstep(0.035, 0.23, age));
                float edge = 1 - smoothstep(0.984, 1, r);
                half3 light = half3(0.07, 0.35, 1) * (glow * 0.90 + rim * 0.52 + shock * 0.18)
                    + half3(0.70, 0.94, 1) * (bolt * 1.22 + core * 1.45 + rim * 0.18);
                float hitCore = 0;
                float hitGlow = 0;
                [loop]
                for (int j = 0; j < (int)_ArcTargetCount; j++)
                {
                    float2 target = _ArcTargets[j].xy;
                    float targetRadius = max(0.002, length(target));
                    float2 axis = target / targetRadius;
                    float along = dot(input.radial, axis);
                    float across = dot(input.radial, float2(-axis.y, axis.x));
                    float key = seed + target.x * 19.6 + target.y * 27.1;
                    float progress = along / targetRadius;
                    // The jagged arc converges on the actual hit point before it carries on past it.
                    float bend = smoothstep(0, 0.23, progress) * smoothstep(0, 0.25, abs(progress - 1));
                    float zig = (0.071 * zigzag(along * 9.5 + key + age * 2) +
                        0.037 * zigzag(along * 19 - key - age * 3)) * bend;
                    float end = min(1.03, targetRadius + 0.12);
                    float arrival = 0.13 * targetRadius;
                    float front = end * (0.6 + 0.4 * smoothstep(0, max(arrival, 0.02), age));
                    float tail = (1 - smoothstep(0.16, 0.64, age)) * smoothstep(-0.025, 0.04, along) *
                        (1 - smoothstep(front - 0.02, front + 0.01, along));
                    float crossDistance = abs(across - zig);
                    hitCore = max(hitCore, (1 - smoothstep(0.006, 0.018, crossDistance)) * tail);
                    hitGlow = max(hitGlow, (1 - smoothstep(0.016, 0.051, crossDistance)) * tail);
                    float contact = (1 - smoothstep(0.018, 0.080, length(input.radial - target))) *
                        (1 - smoothstep(0.16, 0.33, age));
                    hitCore = max(hitCore, contact);
                }
                half3 hits = half3(0.55, 0.83, 1) * hitCore * 1.15 + half3(0.04, 0.32, 1) * hitGlow * 0.75;
                return half4(light * edge * _ArcAge.w + hits * (1 - smoothstep(1.0, 1.05, r)), 0);
            }
            ENDCG
        }
    }
}
