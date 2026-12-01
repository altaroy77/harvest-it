Shader "Wheat Harvest/Farm Building"
{
    Properties
    {
        _Tint ("Surface color", Color) = (.67,.58,.46,1)
        _Finish ("Material", Float) = 0
        _VertexTint ("Use mesh board colors", Float) = 0
        [HideInInspector] _QuietWoodGrain ("Quiet wood grain", Float) = 0
        [HideInInspector] _PerBoardGrain ("Board grain offset", Float) = 0
        [HideInInspector] _Cull ("Cull mode", Float) = 2
        _WoodGrain ("Weathered timber", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Cull [_Cull]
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
            #include "FarmDaylight.cginc"

            struct Output
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                fixed3 boardTint : COLOR;
                SHADOW_COORDS(2)
                UNITY_FOG_COORDS(3)
                float4 timber : TEXCOORD4;
            };
            float _Finish;
            float _VertexTint;
            float _QuietWoodGrain;
            float _PerBoardGrain;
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
                o.boardTint = lerp(fixed3(1,1,1),v.color.rgb,_VertexTint);
                o.timber = 0;
                if (_Finish > 3.5 && _Finish < 5.5)
                {
                    float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20),
                        length(unity_ObjectToWorld._m01_m11_m21),length(unity_ObjectToWorld._m02_m12_m22));
                    float3 p = v.vertex.xyz * scale;
                    float3 face = abs(v.normal);
                    float3 along = scale * (1 - face);
                    if (along.y >= max(along.x,along.z))
                        o.timber.xy = float2(face.x > .7 ? p.z : p.x,p.y);
                    else if (along.x >= along.z)
                        o.timber.xy = float2(face.y > .7 ? p.z : p.y,p.x);
                    else
                        o.timber.xy = float2(face.y > .7 ? p.x : p.y,p.z);
                    o.timber.z = v.vertex.y + .5;
                    o.timber.w = v.color.a*_PerBoardGrain;
                }
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(Output i, fixed facing : VFACE) : SV_Target
            {
                float3 n = normalize(i.normal) * (facing >= 0 ? 1 : -1);
                float2 w = float2(lerp(i.world.x, i.world.z, abs(n.x)), i.world.y);
                float3 baseTone = _Tint.rgb * i.boardTint;
                float value;
                if (_Finish < .5)
                {
                    float2 wallGrain = w * float2(1.24,.39);
                    float2 endGrain = i.world.xz * float2(1.02,.51);
                    float grain = lerp(dot(tex2D(_WoodGrain, wallGrain).rgb,float3(.27,.57,.16)),
                        dot(tex2D(_WoodGrain, endGrain).rgb,float3(.27,.57,.16)),abs(n.y));
                    float wear = Noise(w * float2(2.15,.62) + 2.0);
                    float fading = smoothstep(.36,.79,wear*.54 + grain*.46);
                    baseTone = lerp(baseTone,lerp(baseTone,float3(.61,.545,.462),.32),fading*.32);
                    value = .79 + grain * .43 + wear * .115;
                }
                else if (_Finish < 1.5)
                {
                    float wash = Noise(w * .77 + 2.0);
                    float lime = Noise(w * 7.5);
                    float risingDamp = smoothstep(.60,.94,Noise(w * float2(2.4,.28) + float2(2.0,12.0)));
                    value = .81 + .20 * wash + .11 * lime - .086 * risingDamp;
                }
                else if (_Finish < 2.5)
                {
                    float3 weights = abs(n) * abs(n);
                    value = Stone(i.world.zy) * weights.x + Stone(i.world.xz) * weights.y
                        + Stone(i.world.xy) * weights.z;
                }
                else if (_Finish < 3.5)
                {
                    float2 courses = i.world.xz * float2(2.8, 3.1);
                    courses.y += floor(courses.x) * .5;
                    float joint = max(abs(frac(courses.x) * 2 - 1) * .89, abs(frac(courses.y) * 2 - 1));
                    float visibility = 1 - saturate(max(length(ddx(courses)), length(ddy(courses))) * 2);
                    value = 1 + ((Hash(floor(courses)) - .5) * .16 - .17 * smoothstep(.81,.985,joint)) * visibility;
                }
                else if (_Finish < 5.5)
                {
                    float3 woodTone = baseTone;
                    float offset = frac(dot(unity_ObjectToWorld._m03_m13_m23,float3(.147,.219,.386)) + i.timber.w);
                    float2 grainUV = i.timber.xy * float2(2.16,.52) + float2(offset,offset * 2.71);
                    float fibers = dot(tex2D(_WoodGrain,grainUV).rgb,float3(.27,.57,.16));
                    float pores = Noise(grainUV * float2(48,9));
                    float stain = Noise(w * float2(1.47,.84) + 2.6);
                    value = .68 + fibers*.65 + pores*.093 + stain*.125;
                    if (_Finish < 4.5)
                    {
                        float rain = Noise(w * float2(7.7,.98) + 16.4);
                        float erosion = 1 - smoothstep(.015,.39,i.timber.z);
                        float flakes = smoothstep(.56,.82,(1-fibers)*.48 + pores*.25 + rain*.27 + erosion*.13);
                        baseTone = lerp(baseTone,float3(.55,.475,.393),flakes*.74);
                        value *= 1 - .13*rain*erosion;
                    }
                    else
                        baseTone *= lerp(float3(.82,.83,.80),float3(1.06,1.05,1.0),stain);
                    baseTone = lerp(baseTone, woodTone * (.95 + stain * .10), _QuietWoodGrain);
                    value = lerp(value, .88 + fibers * .24, _QuietWoodGrain);
                }
                else if (_Finish < 6.5)
                {
                    float patina = Noise(w * 21 + i.world.xz*4.8);
                    float rust = smoothstep(.47,.80,patina*.58 + Noise(w*3.1 + 8.3)*.42);
                    baseTone = lerp(baseTone,float3(.36,.223,.153),rust*.66);
                    value = .79 + patina*.26;
                }
                else if (_Finish < 7.5)
                {
                    float2 cloth = i.world.xz*float2(.73,.58) + w;
                    float warp = Noise(cloth*float2(121,33));
                    float weft = Noise(cloth*float2(34,116) + 2.4);
                    value = .75 + (warp+weft)*.24 + Noise(cloth*9.1)*.12;
                }
                else if (_Finish < 8.5)
                {
                    float tarnish = Noise(w*13.8 + i.world.xz*6.6);
                    baseTone = lerp(baseTone*float3(.76,.72,.62),baseTone,tarnish);
                    half rim = 1 - saturate(abs(dot(n,normalize(_WorldSpaceCameraPos-i.world))));
                    value = .93 + .25*rim*rim;
                }
                else if (_Finish < 10.5)
                {
                    float2 surface = i.world.xz;
                    value = .94 + .12 * Noise(surface * 3.2);
                    if (_Finish < 9.5)
                    {
                        float2 fibers = float2(w.x*11.0 + i.world.z*7.0,w.y*67.0 + i.world.x*2.7);
                        value += (Noise(fibers)-.5) * .073;
                    }
                }
                else if (_Finish < 11.5)
                {
                    float cloud = Noise(w * 29.0);
                    float fibers = Noise(w * float2(945.0,720.0));
                    value = .962 + cloud * .055 + (fibers-.5) * .041;
                }
                else if (_Finish < 12.5)
                {
                    float oxide = Noise(w * float2(38.0,13.0) + i.world.xz*4.8);
                    baseTone = lerp(baseTone,float3(.41,.32,.25),smoothstep(.48,.85,oxide)*.21);
                    value = .91 + oxide*.16;
                }
                else if (_Finish < 13.5)
                {
                    float3 weights = abs(n) * abs(n);
                    float layers = Noise(i.world.zy * float2(5.1,26.0))*weights.x
                        + Noise(i.world.xz * 16.0)*weights.y + Noise(i.world.xy * float2(5.1,26.0))*weights.z;
                    float mottling = Noise(i.world.zy * 8.7)*weights.x
                        + Noise(i.world.xz * 8.7)*weights.y + Noise(i.world.xy * 8.7)*weights.z;
                    float pores = Noise(i.world.xz*60.0 + i.world.y*float2(35.0,-52.0));
                    value = .84 + (mottling-.5)*.24 + layers*.17 + pores*.15;
                }
                else
                {
                    float sand = Noise(i.world.xz*97.0 + i.world.y*float2(61.0,-73.0));
                    float lime = Noise(w*19.0);
                    value = .85 + sand*.18 + lime*.13;
                }
                half3 light = FarmDiffuse(n,SHADOW_ATTENUATION(i));
                fixed4 color = fixed4(baseTone * value * light, 1);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}
