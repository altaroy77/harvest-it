Shader "Wheat Harvest/Farm Ground"
{
    Properties
    {
        _GroundDetail ("Grass, soil, gravel and dry litter", 2D) = "gray" {}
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
            #include "FarmTerrainDetail.cginc"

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
            float TrackBand(float phase, float halfWidth)
            {
                float footprint = fwidth(phase);
                float edge = max(.025, footprint * .52);
                float center = abs(frac(phase + .5) - .5);
                float band = 1 - smoothstep(halfWidth - edge, halfWidth + edge, center);
                return lerp(band, 2 * halfWidth, smoothstep(.16, .64, footprint));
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
                float range = distance(_WorldSpaceCameraPos, i.world);
                float broad = TerrainNoise(p * .044 + 13.1);
                float mottles = TerrainNoise((p + float2(broad,-broad)*4.7) * float2(.182,.128) + 52.3);
                float verge = TerrainNoise(p * .69 + 11.6);
                float4 detail = GroundSurface(p,mottles);
                float dry = smoothstep(.23,.76,detail.a*.48 + mottles*.38 + broad*.14);
                float field = smoothstep(.15,.83,i.field.x);
                float rowsInsideField = smoothstep(.70,.98,i.field.x);
                float yard = i.color.a + (verge-.5)*.51 * i.color.a * (1-i.color.a);
                float bare = max(field,yard);
                float grassDetail = (detail.r-.5) * lerp(.63,.91,dry);
                float soilDetail = (detail.g-.5)*.68 + (detail.b-.5)*.16;
                float angle = (i.field.y - .5) * 3.14159265;
                float2 across = float2(cos(angle), sin(angle));
                float2 along = float2(-across.y, across.x);
                float2 farmSpace = float2(dot(across,p),dot(along,p));
                float bend = TerrainNoise(farmSpace * float2(.019,.046) + 9.2);
                float rows = TrackBand(farmSpace.x * 1.51 + bend * .49,.13) - .26;
                float swathPhase = farmSpace.x * .122 + bend * .29;
                float swath = TrackBand(swathPhase,.103 + .034*broad) - .24;
                float fieldRelief = (mottles-.5)*.053 - rows*.070 - swath*lerp(.044,.094,broad);

                float pattern = .869 + .181*broad + .102*mottles + .022*(verge-.5)
                    + lerp(grassDetail,soilDetail,bare);
                float3 grassTone = lerp(float3(.915,.997,1.021),float3(1.091,1.033,.955),dry);
                float groundRows = rowsInsideField * lerp(.64,.86,smoothstep(13,61,range));
                float3 land = i.color.rgb * pattern * lerp(grassTone, 1, bare) * (1 + fieldRelief * groundRows);
                float3 normal = normalize(i.normal);
                float sunlight = dot(normal, normalize(float3(-.46,.72,-.52)));
                float light = .80 + .20 * smoothstep(.18,.84,sunlight);
                float grade = clamp(dot(normal.xz,float2(-.664,-.747)) * 5.4,-1,1);
                float3 slopeTone = 1 + grade * float3(.094,.083,.061);
                float3 shade = lerp(float3(.74,.82,.82), 1.0, SHADOW_ATTENUATION(i));
                float2 uv = (p - _StandingRect.xy) / _StandingRect.zw;
                float2 planted = tex2D(_StandingCrop, uv).rg;
                float stand = smoothstep(22.0, 65.0, range) * i.field.x * smoothstep(.057,.48,planted.x);
                float ripe = lerp(1, _UpperRipe, saturate(planted.y / max(.30, planted.x)));
                float3 stalks = lerp(float3(.668,.635,.387),float3(.820,.693,.419),ripe);
                float variation = TerrainNoise(p * .031 + 29.0)*.64 + mottles*.36;
                stalks *= .91 + .18*variation + fieldRelief*rowsInsideField*.72;
                fixed4 color = fixed4(lerp(land, stalks, stand) * slopeTone * light * shade, 1);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
