Shader "Wheat Harvest/Farm Sky"
{
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; };
            struct Varying { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };

            float Ellipse(float2 p, float2 center, float2 extent)
            {
                float2 q = (p - center) / extent;
                return dot(q,q);
            }

            float2 Cloud(float2 angles, float2 center, float2 extent, float shape)
            {
                const float circle = 6.2831853;
                float bearing = frac((angles.x - center.x) / circle + .5) * circle - circle * .5;
                float2 p = float2(bearing, angles.y - center.y) / extent;
                p.y += .085 * sin(p.x * 6.0 + shape * 13.0) + .053 * sin(p.x * 13.5 - p.y * 8.0);
                float body = Ellipse(p, float2(-shape * .5,-.17), float2(.92,.44));
                float shoulder = Ellipse(p, float2(-.46,.06 - shape * .29), float2(.43,.48));
                float crown = Ellipse(p, float2(shape,.28), float2(.42,.66));
                float end = Ellipse(p, float2(.52,.015 + shape * .38), float2(.41,.44));
                float distance = min(min(body,shoulder), min(crown,end));
                float edge = 1 - smoothstep(.79, 1.073, distance);
                float light = smoothstep(-.35,.67, p.y - p.x * .14);
                return float2(edge, light * edge);
            }

            Varying vert(Input input)
            {
                Varying o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.ray = input.vertex.xyz;
                return o;
            }

            fixed4 frag(Varying i) : SV_Target
            {
                float3 ray = normalize(i.ray);
                float3 sunDirection = normalize(float3(-.46, .72, -.52));
                float sun = saturate(dot(ray, sunDirection));
                float height = saturate(ray.y);
                float3 horizon = float3(.79, .88, .925);
                float3 blue = float3(.28, .58, .82);
                float3 sky = lerp(horizon, blue, pow(height, .49));
                sky += float3(.085,.074,.044) * pow(sun, 8);
                sky = lerp(sky, float3(1, .97, .83), smoothstep(.99956, .99968, sun));

                float2 angles = float2(atan2(ray.x, ray.z) + sin(_Time.y * .022) * .037, asin(ray.y));
                float2 puffs = Cloud(angles, float2(-.42,.325), float2(.23,.100), -.26);
                puffs = max(puffs, Cloud(angles,float2(.53,.225),float2(.19,.080),.28));
                puffs = max(puffs, Cloud(angles,float2(.10,.091),float2(.098,.021),-.12));
                puffs = max(puffs, Cloud(angles,float2(1.09,.46),float2(.30,.135),-.17));
                puffs = max(puffs, Cloud(angles,float2(1.87,.18),float2(.25,.06),-.19));
                puffs = max(puffs, Cloud(angles,float2(2.81,.30),float2(.32,.096),.13));
                puffs = max(puffs, Cloud(angles,float2(-2.48,.21),float2(.24,.079),-.11));
                puffs = max(puffs, Cloud(angles,float2(-1.48,.33),float2(.35,.102),.16));
                float thickness = puffs.y / max(.001,puffs.x);
                float3 cream = lerp(float3(.86,.902,.941), float3(1,.987,.933), thickness);
                sky = lerp(sky, cream, puffs.x * lerp(.74,.96,smoothstep(.04,.31,height)));
                return fixed4(saturate(sky), 1);
            }
            ENDCG
        }
    }
}
