Shader "EscapeWay/Portrait Surface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Portrait", 2D) = "white" {}
        [HideInInspector] _StencilComp ("Stencil Comparison", Float) = 8
        [HideInInspector] _Stencil ("Stencil ID", Float) = 0
        [HideInInspector] _StencilOp ("Stencil Operation", Float) = 0
        [HideInInspector] _StencilWriteMask ("Stencil Write Mask", Float) = 255
        [HideInInspector] _StencilReadMask ("Stencil Read Mask", Float) = 255
        [HideInInspector] _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct PortraitVertex
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 uiPosition : TEXCOORD1;
                fixed4 color : COLOR;
            };

            sampler2D _MainTex;
            float4 _ClipRect;

            PortraitVertex vert(appdata_full input)
            {
                PortraitVertex pixel;
                pixel.vertex = UnityObjectToClipPos(input.vertex);
                pixel.uv = input.texcoord;
                pixel.uiPosition = input.vertex.xy;
                pixel.color = input.color;
                return pixel;
            }

            half4 frag(PortraitVertex pixel) : SV_Target
            {
                half4 face = tex2D(_MainTex, pixel.uv);
                // MSAA resolve and texture filtering mix opaque coverage with a
                // transparent black clear. Preserve that premultiplied edge.
                half coverage = max(face.a, .0001h);
                half peak = max(face.r, max(face.g, face.b)) / coverage;
                half highlight = max(0, peak - .86h);
                half shoulder = .86h + highlight / (1 + highlight / .14h);
                face.rgb *= min(1, shoulder / max(peak, .0001h));
                face.rgb *= pixel.color.rgb;
                half opacity = pixel.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                    opacity *= UnityGet2DClipping(pixel.uiPosition, _ClipRect);
                #endif
                return face * opacity;
            }
            ENDCG
        }
    }
}
