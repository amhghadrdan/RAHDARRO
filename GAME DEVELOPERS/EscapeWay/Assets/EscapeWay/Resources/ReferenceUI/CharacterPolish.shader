Shader "EscapeWay/Reference Character"
{
    Properties
    {
        _MainTex ("Selected character texture", 2D) = "white" {}
        _SkinCutoff ("Skin height in bind pose", Range(0,1)) = .8
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard vertex:vert
        #pragma target 3.0
        sampler2D _MainTex;
        half _SkinCutoff;
        struct Input { float2 uv_MainTex; float bindHeight; };
        void vert(inout appdata_full vertex, out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input,output);
            output.bindHeight=vertex.color.r;
        }
        void surf(Input input,inout SurfaceOutputStandard output)
        {
            fixed3 source=tex2D(_MainTex,input.uv_MainTex).rgb;
            half saturation=max(source.r,max(source.g,source.b))-min(source.r,min(source.g,source.b));
            half skin=(1-smoothstep(_SkinCutoff-.015,_SkinCutoff+.015,input.bindHeight))*(1-smoothstep(.13,.25,saturation));
            skin=max(skin,1-smoothstep(_SkinCutoff-.18,_SkinCutoff-.15,input.bindHeight));
            output.Albedo=lerp(source,fixed3(.9,.94,1),skin);
            output.Metallic=lerp(.2,0,skin);output.Smoothness=lerp(.3,.4,skin);output.Occlusion=1;output.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}
