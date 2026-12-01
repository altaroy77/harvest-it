Shader "Wheat Harvest/Farm Ground"
{
    Properties
    {
        _GroundDetail ("Grass, soil and gravel detail", 2D) = "gray" {}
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
            sampler2D _GroundDetail;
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
                float broad = Grain(p * .069 + 13.1);
                float mottles = Grain(p * .42) * .76 + Grain(p * 2.2) * .24;
                float cover = Grain((p + float2(broad, mottles) * 3.2) * float2(.239,.171) + 52.3);
                float sward = smoothstep(.32,.68,cover);
                float field = smoothstep(.15,.83,i.field.x);
                float rowsInsideField = smoothstep(.70,.98,i.field.x);
                float bare = max(field,i.color.a);
                float2 detail = tex2D(_GroundDetail, p * .213 + float2(broad,mottles) * .24).rg - .5;
                float grassDetail = detail.x * lerp(.37,.69,sward);
                float bareDetail = detail.y * .64;
                float angle = (i.field.y - .5) * 3.14159265;
                float2 across = float2(cos(angle), sin(angle));
                float2 along = float2(-across.y, across.x);
                float2 farmSpace = float2(dot(across,p),dot(along,p));
                float bend = Grain(farmSpace * float2(.020,.052) + 9.2);
                float rows = TrackBand(farmSpace.x * 1.51 + bend * .42,.138) - .276;
                float swathPhase = farmSpace.x * .122 + bend * .23;
                float swath = TrackBand(swathPhase,.128) - .256;
                float rhythm = sin(swathPhase * 6.2831853) * .023
                    * (1 - smoothstep(.16,.64,fwidth(swathPhase)));
                float fieldRelief = rhythm - rows * .072 - swath * .091;

                float pattern = .877 + .174 * broad + .100 * mottles + lerp(grassDetail,bareDetail,bare);
                float3 grassTone = lerp(float3(.944,.965,.923),float3(1.055,1.044,1.022),sward);
                float groundRows = rowsInsideField * lerp(.58, .92, smoothstep(13, 61, range));
                float3 land = i.color.rgb * pattern * lerp(grassTone, 1, bare) * (1 + fieldRelief * groundRows);
                float3 normal = normalize(i.normal);
                float sunlight = dot(normal, normalize(float3(-.46,.72,-.52)));
                float light = .80 + .20 * smoothstep(.18,.84,sunlight);
                float grade = clamp(dot(normal.xz,float2(-.664,-.747)) * 5.4,-1,1);
                float3 slopeTone = 1 + grade * float3(.115,.086,.036);
                float3 shade = lerp(float3(.74,.82,.82), 1.0, SHADOW_ATTENUATION(i));
                float2 uv = (p - _StandingRect.xy) / _StandingRect.zw;
                float2 planted = tex2D(_StandingCrop, uv).rg;
                float stand = smoothstep(22.0, 65.0, range) * i.field.x * smoothstep(.057,.48,planted.x);
                float ripe = lerp(1, _UpperRipe, saturate(planted.y / max(.30, planted.x)));
                float3 stalks = lerp(float3(.705,.666,.354),float3(.835,.692,.379),ripe);
                float variation = Grain(p * .032 + 29.0) * .58 + Grain(p * .069 + 11.0) * .42;
                stalks *= .92 + .16 * variation + fieldRelief * rowsInsideField * .83;
                fixed4 color = fixed4(lerp(land, stalks, stand) * slopeTone * light * shade, 1);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
}
