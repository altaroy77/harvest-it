Shader "Wheat Harvest/Wheat Canopy"
{
    Properties
    {
        _Ears ("Wheat ears", 2D) = "white" {}
        _CropTint ("Ripeness", Color) = (1,1,1,1)
        _Prop ("Handheld or stored wheat", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off
        ZWrite On
        AlphaToMask On
        Pass
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct Vertex
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR0;
                float2 uv : TEXCOORD0;
                float2 motion : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Interpolator
            {
                float4 pos : SV_POSITION;
                fixed3 tint : COLOR0;
                float4 sample : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                float fade : TEXCOORD2;
            };

            sampler2D _Ears;
            fixed4 _CropTint;
            float _Prop;
            float4 _FieldBody;
            float4 _FieldTrail;

            Interpolator vert(Vertex v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Interpolator o;
                float3 position = mul(unity_ObjectToWorld, v.vertex).xyz;
                float range = distance(_WorldSpaceCameraPos, position);
                float swell = sin(position.x * .31 + position.z * .16 - _Time.y * 1.6);
                float shimmer = sin(position.z * .73 + _Time.y * 2.2);
                float dissolve = smoothstep(46.0, 75.0, range) * (1.0 - _Prop);
                float sway = (swell * .068 + shimmer * .029) * v.motion.x * (1.0 - dissolve * .75);
                position.xz += float2(sway, sway * .58);
                float2 separation = position.xz - _FieldBody.xz;
                float2 trail = position.xz - _FieldTrail.xz;
                float dist = length(separation);
                float wake = (1.0 - smoothstep(.16, .69, length(trail))) * _FieldTrail.w * .38;
                float hit = (1.0 - smoothstep(.12, .76, dist)) * _FieldBody.w;
                hit *= 1.0 - smoothstep(.26, .72, _FieldBody.y - position.y);
                float bend = saturate(hit + wake) * v.motion.x * v.motion.x;
                float2 away = separation / max(.09, dist);
                position.xz += away * (bend * .38);
                position.y -= bend * .28;
                position.y -= v.vertex.y * dissolve * .79;
                float light = .982 + .033 * swell + .011 * shimmer;
                float stems = lerp(.82,1,smoothstep(0,.82,v.motion.x));
                stems = lerp(stems,.94,_Prop*.78);
                o.pos = UnityWorldToClipPos(position);
                o.tint = v.color.rgb * _CropTint.rgb * light * stems;
                float distanceBlend = smoothstep(25.0, 68.0, range);
                o.sample = float4(v.uv, v.motion.y, distanceBlend);
                o.fade = 1.0 - dissolve;
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(Interpolator i) : SV_Target
            {
                fixed4 sampled = lerp(fixed4(1, 1, 1, 1), tex2D(_Ears, i.sample.xy), i.sample.z);
                float threshold = lerp(.165, .081, i.sample.w);
                clip(sampled.a - threshold);
                clip(i.fade - .014);
                float coverage = saturate((sampled.a - threshold * .59) * lerp(1.55, 3.1, i.sample.w)) * i.fade;
                fixed4 color = fixed4(sampled.rgb * i.tint, coverage);
                UNITY_APPLY_FOG(i.fogCoord, color);
                return color;
            }
            ENDCG
        }
    }
    Fallback Off
}
