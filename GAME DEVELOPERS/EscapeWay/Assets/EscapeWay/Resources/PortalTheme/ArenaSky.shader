Shader "EscapeWay/Arena Horizon"
{
    Properties { _MainTex ("World", 2D) = "white" {} }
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
                half3 sky = tex2Dbias(_MainTex, float4(horizon.uv, 0, 4.3)).rgb;
                half light = (.45 + .40 * horizon.frame.y) * (1 - .30 * abs(2 * horizon.frame.x - 1));
                return fixed4(half3(.053,.102,.136) + sky * light * .56, 1);
            }
            ENDCG
        }
    }
}
