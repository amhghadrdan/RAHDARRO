Shader "EscapeWay/Wall Blueprint"
{
    Properties
    {
        _MainTex ("Wall surface", 2D) = "white" {}
        _SurfaceColor ("Stone", Color) = (.7,.7,.7,1)
        _Color ("Placement", Color) = (.26,1,.84,.72)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent+12" "RenderType" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Blueprint
            {
                float4 vertex : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };
            fixed4 _SurfaceColor, _Color;
            float4 _MainTex_ST;
            sampler2D _MainTex;

            Blueprint vert(appdata_base input)
            {
                Blueprint output;
                output.vertex=UnityObjectToClipPos(input.vertex);
                output.world=mul(unity_ObjectToWorld,input.vertex).xyz;
                output.normal=UnityObjectToWorldNormal(input.normal);
                output.uv=TRANSFORM_TEX(input.texcoord,_MainTex);
                return output;
            }

            fixed4 frag(Blueprint input) : SV_Target
            {
                half3 view=normalize(_WorldSpaceCameraPos-input.world);
                half edge=pow(1-saturate(dot(normalize(input.normal),view)),2);
                half scan=smoothstep(.90,1,frac(input.world.y*10+.08));
                half grain=dot(tex2D(_MainTex,input.uv).rgb,half3(.33,.56,.11));
                half3 stone=tex2D(_MainTex,input.uv).rgb*_SurfaceColor.rgb;
                half3 tone=lerp(stone + .12,_Color.rgb,.28+.36*edge+.23*scan);
                return fixed4(tone,_Color.a*(.46+.18*grain+.23*edge+.13*scan));
            }
            ENDCG
        }
    }
}
