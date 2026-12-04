Shader "EscapeWay/Arena Horizon"
{
    Properties
    {
        _MainTex ("World", 2D) = "white" {}
        _Atmosphere ("Far mist", Color) = (.065, .18, .21, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Horizon
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 frame : TEXCOORD1;
            };
            sampler2D _MainTex;
            float4 _MainTex_ST;
            half4 _Atmosphere;

            Horizon vert(appdata_base input)
            {
                Horizon horizon;
                horizon.vertex = UnityObjectToClipPos(input.vertex);
                horizon.uv = TRANSFORM_TEX(input.texcoord, _MainTex);
                horizon.frame = input.texcoord;
                return horizon;
            }

            fixed4 frag(Horizon horizon) : SV_Target
            {
                half3 landscape = tex2Dbias(_MainTex, float4(horizon.uv, 0, 1.65)).rgb;
                half height = smoothstep(.05, .91, horizon.frame.y);
                half center = 1 - abs(horizon.frame.x * 2 - 1);
                half luminance = dot(landscape, half3(.2126, .7152, .0722));
                landscape = lerp(luminance.xxx, landscape, .82);
                half exposure = (.25 + .22 * height) * (.77 + .23 * center);
                half3 haze = _Atmosphere.rgb * (.62 + .64 * height);
                return fixed4(haze + landscape * exposure, 1);
            }
            ENDCG
        }
    }
}
