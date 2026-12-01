Shader "Wheat Harvest/Farm Lane"
{
    Properties
    {
        _GroundDetail ("Grass, soil, gravel and dry litter", 2D) = "gray" {}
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
            #include "FarmTerrainDetail.cginc"

            struct Output
            {
                float4 pos : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float4 track : TEXCOORD2;
                SHADOW_COORDS(3)
                UNITY_FOG_COORDS(4)
            };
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
                float drift = TerrainNoise(float2(i.track.y*.24,4.9));
                float edge = TerrainNoise(p*2.7 + 7.9);
                float age = TerrainNoise(p*.165 + 8.2);
                float4 detail = GroundSurface(p,age);
                float side = abs(i.track.x + (drift-.5)*.075);
                float track = abs(side - lerp(.41,.37,i.track.w) + (edge-.5)*.10);
                float width = .108 + (age-.5)*.058;
                float trackAA = max(.011, fwidth(track) * .49);
                float rut = 1 - smoothstep(width-.030-trackAA,width+.055+trackAA,track);
                float shoulder = smoothstep(width-.012-trackAA,width+.035+trackAA,track)
                    * (1 - smoothstep(width+.053-trackAA,width+.144+trackAA,track));
                float center = 1 - smoothstep(.13,.31,side);
                float3 dust = lerp(float3(.525,.434,.359),float3(.731,.632,.519),
                    .14 + rut*lerp(.39,.57,i.track.w) + age*.17);
                dust *= .980 + (edge-.5)*.096 + (detail.g-.5)*lerp(.75,.49,rut)
                    + (detail.b-.5)*lerp(.40,.16,rut) - shoulder*.09;
                float edgeAA = max(.020,fwidth(side) * .48);
                float verge = side + (edge-.5)*.169 + (detail.b-.5)*.10;
                float alpha = (1 - smoothstep(.70-edgeAA,.96+edgeAA,verge))
                    * (1 - center*lerp(.42,.75 + .23*age,i.track.w))*i.track.z;
                float light = .80 + .20 * smoothstep(.18,.84,dot(normalize(i.normal), normalize(float3(-.46,.72,-.52))));
                fixed4 color = fixed4(dust * lerp(float3(.74,.82,.82),1.0,SHADOW_ATTENUATION(i)) * light, alpha);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
