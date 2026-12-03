Shader "EscapeWay/Reference Character"
{
    Properties
    {
        _MainTex ("Paint grain", 2D) = "white" {}
        _Cloth ("Cloth", Color) = (.35,.60,.66,1)
        _Plate ("Headgear", Color) = (.8,.63,.24,1)
        _HeadStart ("Head height", Range(0,1)) = .55
        _HatStart ("Hat height", Range(0,1)) = .72
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct BodyVertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 texcoord : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct BodyFragment
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half3 body : TEXCOORD2;
            };
            sampler2D _MainTex;
            fixed4 _Cloth, _Plate;
            half _HeadStart, _HatStart;

            BodyFragment vert(BodyVertex input)
            {
                BodyFragment fragment;
                fragment.vertex = UnityObjectToClipPos(input.vertex);
                fragment.normal = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(input.normal));
                fragment.uv = input.texcoord;
                fragment.body = input.color.rgb;
                return fragment;
            }

            fixed4 frag(BodyFragment pixel) : SV_Target
            {
                half h = pixel.body.r;
                half arms = smoothstep(.18, .41, abs(pixel.body.g - .5));
                half face = smoothstep(_HeadStart, _HeadStart + .033, h) * (1 - smoothstep(_HatStart - .024, _HatStart, h));
                half hat = smoothstep(_HatStart - .024, _HatStart + .010, h);
                half3 source = tex2Dbias(_MainTex, float4(pixel.uv, 0, 2.8)).rgb;
                half grain = dot(source, half3(.28,.50,.22));
                half3 skin = half3(.89,.73,.60);
                half3 boots = half3(.123,.159,.217);
                half3 cloth = _Cloth.rgb * (.80 + .32 * grain);
                half3 paint = lerp(boots, cloth, smoothstep(.11,.18,h));
                paint = lerp(paint, cloth * .76, .28 * arms);
                paint = lerp(paint, skin * (.87 + .17 * grain), face);
                paint = lerp(paint, _Plate.rgb * (.80 + .37 * grain), hat);
                paint += .08 * smoothstep(.49, .85, grain) * hat;
                half3 normal = normalize(pixel.normal);
                half lambert = saturate(dot(normal, normalize(half3(-.44, .68, .69))));
                half edge = pow(1 - abs(normal.z), 3);
                half gloss = pow(saturate(dot(normal, normalize(half3(-.20,.46,.86)))), 16);
                paint = paint * (.56 + .48 * lambert) +
                    half3(.37,.70,.90) * edge * .13 + gloss * (.058 + .11 * hat);
                return fixed4(paint, 1);
            }
            ENDCG
        }
    }
    Fallback "VertexLit"
}
