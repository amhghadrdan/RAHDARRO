Shader "EscapeWay/Reference Character"
{
    Properties
    {
        _MainTex ("Costume color and finish", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _PackedSurface ("Use costume finish map", Range(0,1)) = 0
        _Surface ("Finish", Range(0,1)) = .25
        _Glow ("Crystal glow", Range(0,2)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull mode", Float) = 2
    }

    SubShader
    {
        Tags { "Queue" = "Geometry" "RenderType" = "Opaque" }
        Cull [_Cull]
        LOD 250

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _PackedSurface;
        half _Surface;
        half _Glow;

        struct Input
        {
            float2 uv_MainTex;
            float3 viewDir;
        };

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            fixed4 paint = tex2D(_MainTex, input.uv_MainTex);
            half finish = lerp(_Surface, paint.a, _PackedSurface);
            output.Albedo = paint.rgb * _Color.rgb;
            // Imported shell details contain a mix of very thin single-sided facets.
            // Keep their authored normals on the visible side of the surface.
            output.Normal = half3(0, 0, input.viewDir.z < 0 ? -1 : 1);
            output.Metallic = .52 * smoothstep(.60, .98, finish);
            output.Smoothness = lerp(.24, .69, finish);
            output.Emission = output.Albedo * (.16 + _Glow);
            output.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
