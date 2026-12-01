Shader "Wheat Harvest/Farm Lane"
{
    Properties
    {
        _GroundDetail ("Grass, soil and gravel detail", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Offset -1, -1
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"

            sampler2D _GroundDetail;

            struct Output
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 track : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };
            float Hash(float2 p)
            {
                float3 v = frac(float3(p.xyx) * .1031);
                v += dot(v, v.yzx + 33.33);
                return frac((v.x + v.y) * v.z);
            }
            float Soil(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                float value = lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                    lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
                return lerp(value,.5,saturate(max(length(ddx(p)),length(ddy(p))) - .35));
            }
            Output vert(appdata_full v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.track = float4(v.texcoord.xy, v.texcoord1.xy);
                TRANSFER_SHADOW(o)
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float2 p = i.world.xz;
                float side = abs(i.track.x + (Soil(float2(i.track.y * .28, 4.9)) - .5) * .075);
                float edge = Soil(p * 3.7);
                float track = abs(side - lerp(.41,.37,i.track.w) + (edge - .5) * .054);
                float trackAA = max(.011, fwidth(track) * .49);
                float rut = 1 - smoothstep(.082-trackAA,.176+trackAA,track);
                float shoulder = smoothstep(.089-trackAA,.129+trackAA,track)
                    * (1 - smoothstep(.164-trackAA,.249+trackAA,track));
                float center = 1 - smoothstep(.13,.31,side);
                float age = Soil(p * .201 + 8.2);
                float3 dust = lerp(float3(.598,.452,.314), float3(.803,.674,.492), rut * lerp(.20,.74,i.track.w) + age * .18);
                float gravel = tex2D(_GroundDetail,p * .262 + float2(age,edge) * .15).b - .5;
                dust *= .968 + (edge - .5) * .083 + gravel * lerp(.82,.51,rut) - shoulder * .073;
                float edgeAA = max(.020,fwidth(side) * .48);
                float alpha = (1 - smoothstep(.70-edgeAA,.97+edgeAA,side + (edge - .5) * .171))
                    * (1 - center * lerp(.16,.62 + .29 * age,i.track.w)) * i.track.z;
                float light = .80 + .20 * smoothstep(.18,.84,dot(normalize(i.normal), normalize(float3(-.46,.72,-.52))));
                fixed4 color = fixed4(dust * lerp(float3(.74,.82,.82),1.0,SHADOW_ATTENUATION(i)) * light, alpha);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
