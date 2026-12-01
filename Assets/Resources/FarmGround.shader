Shader "Wheat Harvest/Farm Ground"
{
    Properties
    {
        _StandingCrop ("Standing crop", 2D) = "black" {}
        _StandingRect ("Standing crop coordinates", Vector) = (-384,-48,832,800)
        _UpperRipe ("Upper field ripeness", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull Off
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
                fixed4 color : COLOR0;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 field : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };

            sampler2D _StandingCrop;
            float4 _StandingRect;
            float _UpperRipe;
            float Hash(float2 p)
            {
                float3 v = frac(float3(p.xyx) * .1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }
            float Grain(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float value = lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                    lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
                return lerp(value, .5, saturate(max(length(ddx(p)), length(ddy(p))) - .35));
            }
            Output vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.field = v.texcoord.xy;
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float2 p = i.world.xz;
                float broad = Grain(p * .069 + 13.1);
                float mottles = Grain(p * .42) * .76 + Grain(p * 2.2) * .24;
                float angle = (i.field.y - .5) * 3.14159265;
                float2 across = float2(cos(angle), sin(angle));
                float2 along = float2(-across.y, across.x);
                float bend = Grain(p * .022 + 9.2) * 2.5;
                float rows = Grain(float2(dot(across,p) * 3.7 + bend, dot(along,p) * .118));
                float grassCurl = Grain(p * 4.1 + 41.0);
                float pattern = .827 + .185 * broad + .115 * mottles + .037 * grassCurl + .036 * rows * i.field.x;
                float sunlight = dot(normalize(i.normal), normalize(float3(-.46,.72,-.52)));
                float light = .80 + .20 * smoothstep(.18,.84,sunlight);
                float3 shade = lerp(float3(.74,.82,.82), 1.0, SHADOW_ATTENUATION(i));
                float2 uv = (p - _StandingRect.xy) / _StandingRect.zw;
                float2 planted = tex2D(_StandingCrop, uv).rg;
                float range = distance(_WorldSpaceCameraPos, i.world);
                float stand = smoothstep(22.0, 65.0, range) * i.field.x * smoothstep(.057,.48,planted.x);
                float ripe = lerp(1, _UpperRipe, saturate(planted.y / max(.30, planted.x)));
                float3 stalks = lerp(float3(.705,.666,.354),float3(.835,.692,.379),ripe);
                float passes = sin(dot(across,p) * .85 + bend * .62);
                float variation = Grain(p * .032 + 29.0) * .58 + Grain(p * .069 + 11.0) * .42;
                stalks *= .93 + .14 * variation + .053 * rows + .024 * passes;
                fixed4 color = fixed4(lerp(i.color.rgb * pattern, stalks, stand) * light * shade, 1);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
