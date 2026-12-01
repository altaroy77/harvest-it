Shader "Wheat Harvest/Farm Building"
{
    Properties
    {
        _Tint ("Surface color", Color) = (.67,.58,.46,1)
        _Finish ("Material", Float) = 0
        _WoodGrain ("Weathered timber", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            struct Output
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
            };
            float _Finish;
            fixed4 _Tint;
            sampler2D _WoodGrain;
            float Hash(float2 p)
            {
                float3 v = frac(float3(p.xyx) * .1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float value = lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                    lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
                return lerp(value, .5, saturate(max(length(ddx(p)), length(ddy(p))) - .35));
            }
            float Stone(float2 wall)
            {
                float2 courses = wall * float2(1.34,2.01);
                courses.x += floor(courses.y) * .5;
                courses += (Noise(wall * 1.8) - .5) * .080;
                float2 joint = abs(frac(courses) * 2 - 1);
                float seam = smoothstep(.83, .98, max(joint.x, joint.y));
                float antiAlias = 1 - saturate(max(length(ddx(courses)), length(ddy(courses))) * 2.4);
                return 1 + ((Hash(floor(courses)) - .5) * .09 - seam * .17) * antiAlias;
            }

            Output vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float3 n = normalize(i.normal);
                float2 w = float2(lerp(i.world.x, i.world.z, abs(n.x)), i.world.y);
                float value;
                if (_Finish < .5)
                {
                    float2 wallGrain = w * float2(1.02,.54);
                    float2 endGrain = i.world.xz * float2(1.26,.59);
                    float grain = lerp(dot(tex2D(_WoodGrain, wallGrain).rgb,float3(.27,.57,.16)),
                        dot(tex2D(_WoodGrain, endGrain).rgb,float3(.27,.57,.16)),abs(n.y));
                    float wear = Noise(w * float2(1.44,.52) + 2.0);
                    value = .85 + grain * .30 + wear * .10;
                }
                else if (_Finish < 1.5)
                {
                    float wash = Noise(w * .77 + 2.0);
                    float lime = Noise(w * 7.5);
                    float risingDamp = smoothstep(.60,.94,Noise(w * float2(2.4,.28) + float2(2.0,12.0)));
                    value = .88 + .14 * wash + .055 * lime - .065 * risingDamp;
                }
                else if (_Finish < 2.5)
                {
                    float3 weights = abs(n) * abs(n);
                    value = Stone(i.world.zy) * weights.x + Stone(i.world.xz) * weights.y
                        + Stone(i.world.xy) * weights.z;
                }
                else
                {
                    float2 courses = i.world.xz * float2(2.8, 3.1);
                    courses.y += floor(courses.x) * .5;
                    float joint = max(abs(frac(courses.x) * 2 - 1) * .89, abs(frac(courses.y) * 2 - 1));
                    float visibility = 1 - saturate(max(length(ddx(courses)), length(ddy(courses))) * 2);
                    value = 1 + ((Hash(floor(courses)) - .5) * .16 - .17 * smoothstep(.81,.985,joint)) * visibility;
                }
                float sunlight = dot(n, normalize(float3(-.46,.72,-.52)));
                float3 daylight = lerp(float3(.71,.76,.80), float3(1,.983,.945), smoothstep(-.23,.67,sunlight));
                float3 shade = lerp(float3(.73,.80,.83), 1, SHADOW_ATTENUATION(i));
                fixed4 color = fixed4(_Tint.rgb * value * daylight * shade, 1);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
