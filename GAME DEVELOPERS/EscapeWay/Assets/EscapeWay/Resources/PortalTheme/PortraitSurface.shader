Shader "EscapeWay/Portrait Surface"
{
    Properties { [PerRendererData] _MainTex ("Portrait", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest [unity_GUIZTestMode]
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct PortraitVertex
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;

            PortraitVertex vert(appdata_full input)
            {
                PortraitVertex pixel;
                pixel.vertex = UnityObjectToClipPos(input.vertex);
                pixel.uv = input.texcoord;
                pixel.color = input.color;
                return pixel;
            }

            fixed4 frag(PortraitVertex pixel) : SV_Target
            {
                fixed4 face = tex2D(_MainTex, pixel.uv);
                if (face.a < .97)
                {
                    float2 x = float2(_MainTex_TexelSize.x, 0);
                    float2 y = float2(0, _MainTex_TexelSize.y);
                    fixed4 left = tex2D(_MainTex, pixel.uv - x);
                    fixed4 right = tex2D(_MainTex, pixel.uv + x);
                    fixed4 up = tex2D(_MainTex, pixel.uv + y);
                    fixed4 down = tex2D(_MainTex, pixel.uv - y);
                    half sum = left.a + right.a + up.a + down.a;
                    half opposite = max(min(left.a, right.a), min(up.a, down.a));
                    if (sum > 2.48 && opposite > .72)
                    {
                        face.rgb = (left.rgb * left.a + right.rgb * right.a + up.rgb * up.a + down.rgb * down.a) / sum;
                        face.a = max(face.a, saturate((sum - 1.8) * .68));
                    }
                }
                return face * pixel.color;
            }
            ENDCG
        }
    }
}
