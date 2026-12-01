Shader "Wheat Harvest/Farm Sky"
{
    Properties
    {
        _Panorama ("Summer sky panorama", 2D) = "gray" {}
        _AzimuthOffset ("Panorama orientation", Float) = 0
        _Horizon ("Horizon haze", Color) = (.73,.81,.865,1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; };
            struct Varying { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };

            sampler2D _Panorama;
            float _AzimuthOffset;
            fixed4 _Horizon;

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
                float2 uv = float2(atan2(ray.x, ray.z) * .15915494 + _AzimuthOffset,
                    asin(ray.y) * .31830989 + .5);
                float2 dx = ddx(uv);
                float2 dy = ddy(uv);
                dx.x -= round(dx.x);
                dy.x -= round(dy.x);
                fixed3 sky = tex2Dgrad(_Panorama,uv,dx,dy).rgb;
                return fixed4(lerp(_Horizon.rgb,sky,smoothstep(-.012,.108,ray.y)),1);
            }
            ENDCG
        }
    }
}
