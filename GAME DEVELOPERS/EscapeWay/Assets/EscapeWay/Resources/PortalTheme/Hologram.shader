Shader "EscapeWay/Portal Hologram"
{
    Properties { _Color ("Tint", Color) = (.26, 1, .84, .43) }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct SurfacePoint
            {
                float4 vertex : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };
            fixed4 _Color;

            SurfacePoint vert(appdata_base input)
            {
                SurfacePoint surface;
                surface.vertex = UnityObjectToClipPos(input.vertex);
                surface.world = mul(unity_ObjectToWorld, input.vertex).xyz;
                surface.normal = UnityObjectToWorldNormal(input.normal);
                return surface;
            }

            fixed4 frag(SurfacePoint surface) : SV_Target
            {
                float3 view = normalize(UnityWorldSpaceViewDir(surface.world));
                half rim = 1 - abs(dot(normalize(surface.normal), view));
                half band = smoothstep(.7, .94, frac(surface.world.y * 12));
                return fixed4(lerp(_Color.rgb, 1, .4 * rim), saturate(_Color.a * (.43 + rim * .77 + band * .42)));
            }
            ENDCG
        }
    }
}
