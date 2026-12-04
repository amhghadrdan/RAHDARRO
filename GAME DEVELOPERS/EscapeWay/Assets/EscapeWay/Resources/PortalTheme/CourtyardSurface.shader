Shader "EscapeWay/Courtyard Surface"
{
    Properties
    {
        [PerRendererData] _MainTex ("Courtyard", 2D) = "white" {}
        _Opening ("Portal center and radii", Vector) = (.5,.548,.123,.114)
        _Wide ("Wide composition", Float) = 0
        _Seconds ("Unscaled time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="False" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _Opening;
            float4 _ClipRect;
            float _Seconds, _Wide;

            struct AppData { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Varyings { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; float2 local : TEXCOORD1; };

            Varyings vert(AppData input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.local = input.vertex.xy;
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            float oval(float2 uv, float2 center, float2 extent)
            {
                return 1 - smoothstep(.16, 1, length((uv - center) / extent));
            }

            float2 rotate(float2 p, float angle)
            {
                float s, c;
                sincos(angle, s, c);
                return float2(c * p.x - s * p.y, s * p.x + c * p.y);
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float2 uv = input.uv;
                float time = _Seconds;
                float pulse = .5 + .5 * sin(time * 1.65);
                float2 portal = (uv - _Opening.xy) / _Opening.zw;
                float radius = length(portal);
                float aperture = (1 - smoothstep(.91, 1.01, radius)) * smoothstep(-.86, -.72, portal.y);

                // Local parallax keeps the masonry and its projected light registered to the same UVs.
                float sky = oval(uv, float2(.51,.91), float2(.52,.28));
                float islands = oval(uv, lerp(float2(.17,.79),float2(.21,.695),_Wide), float2(.13,.21))
                              + oval(uv, lerp(float2(.87,.75),float2(.84,.68),_Wide), float2(.16,.20));
                float foreground = oval(uv, float2(.01,.08), float2(.19,.28))
                                  + oval(uv, float2(.99,.1), float2(.18,.28));
                float2 drift = float2(sin(time * .31), cos(time * .33));
                float2 artUv = uv + drift * sky * float2(.004,.002);
                artUv -= float2(drift.y, drift.x) * islands * float2(.008,.003);
                artUv += drift * foreground * float2(.018,.008);
                fixed4 art = tex2D(_MainTex, saturate(artUv));

                float angle = atan2(portal.y, portal.x + .00001);
                float eddies = angle * 3.0 - radius * 13.0 + time * 1.6;
                float filaments = pow(saturate(.5 + .5 * sin(eddies + sin(radius * 15 - time) * .54)), 10);
                float ripples = pow(saturate(.5 + .5 * sin(radius * 49 + angle * 5 + time * 2.2)), 13);
                float2 swept = rotate(portal, .24 * sin(time * .79) * (1 - saturate(radius)));
                float3 liquid = tex2D(_MainTex, _Opening.xy + swept * _Opening.zw).rgb;
                float3 energy = lerp(float3(.14,.46,.88), float3(.28,1,.89), saturate(radius + .16 * sin(eddies)));
                liquid = liquid * (.91 + .14 * pulse) + energy * (.25 * filaments + .08 * ripples);
                art.rgb = lerp(art.rgb, liquid, aperture);

                float rim = oval(portal, float2(0,0), float2(1.42,1.23)) * smoothstep(.76, 1.07, radius);
                float floorY = _Opening.y - _Opening.w * 1.10;
                float spill = oval(uv, float2(_Opening.x, floorY), lerp(float2(.19,.065),float2(.155,.070),_Wide));
                float paving = .70 + .30 * sin((uv.x - _Opening.x) * 114 + uv.y * 97 + time * 2.4);
                float glow = (rim * .57 + spill * paving) * (.10 + .079 * pulse);
                art.rgb += float3(.14,.76,.93) * glow;
                art *= input.color;
                #ifdef UNITY_UI_CLIP_RECT
                art.a *= UnityGet2DClipping(input.local, _ClipRect);
                #endif
                return art;
            }
            ENDCG
        }
    }
}
