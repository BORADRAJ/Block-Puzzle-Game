Shader "Custom/SpriteBorderURP_ReferenceStyle"
{
 Properties
    {
        _MainTex ("Sprite", 2D) = "white" {}
        _BorderColor ("Border Color", Color) = (1,1,1,1)

        _BorderWidth ("Border Width (Pixels)", Float) = 3
        _BorderOffset ("Border Offset (Pixels)", Float) = 2

        _Top ("Top Border", Float) = 1
        _Bottom ("Bottom Border", Float) = 1
        _Left ("Left Border", Float) = 1
        _Right ("Right Border", Float) = 1

        _SpriteRect ("Sprite Rect (xy=min zw=max)", Vector) = (0,0,1,1)
        _WhiteBoost ("White Boost", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "RenderType"="Transparent"
            "UniversalMaterialType"="Sprite"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            float4 _BorderColor;
            float _BorderWidth;
            float _BorderOffset;
            float _Top, _Bottom, _Left, _Right;
            float4 _SpriteRect;
            float _WhiteBoost;  
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                float2 uv = IN.uv;

                float2 spriteUV;
                spriteUV.x = (uv.x - _SpriteRect.x) / (_SpriteRect.z - _SpriteRect.x);
                spriteUV.y = (uv.y - _SpriteRect.y) / (_SpriteRect.w - _SpriteRect.y);

                if (spriteUV.x < 0 || spriteUV.x > 1 ||
                    spriteUV.y < 0 || spriteUV.y > 1)
                    discard;

                half4 col = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * IN.color;
                if (col.a <= 0)
                    discard;

                // Convert pixel size to UV size using derivatives
                float2 pixelSize = fwidth(spriteUV);
                float borderUV_X = _BorderWidth * pixelSize.x;
                float borderUV_Y = _BorderWidth * pixelSize.y;

                float offsetUV_X = _BorderOffset * pixelSize.x;
                float offsetUV_Y = _BorderOffset * pixelSize.y;

                float leftEdge   = spriteUV.x;
                float rightEdge  = 1 - spriteUV.x;
                float bottomEdge = spriteUV.y;
                float topEdge    = 1 - spriteUV.y;

                // GAP
                if ((_Left > 0.5 && leftEdge < offsetUV_X) ||
                    (_Right > 0.5 && rightEdge < offsetUV_X) ||
                    (_Bottom > 0.5 && bottomEdge < offsetUV_Y) ||
                    (_Top > 0.5 && topEdge < offsetUV_Y))
                    return float4(0,0,0,0);

                // BORDER
                bool inLeft = (_Left > 0.5) &&
                    leftEdge > offsetUV_X &&
                    leftEdge < (offsetUV_X + borderUV_X);

                bool inRight = (_Right > 0.5) &&
                    rightEdge > offsetUV_X &&
                    rightEdge < (offsetUV_X + borderUV_X);

                bool inBottom = (_Bottom > 0.5) &&
                    bottomEdge > offsetUV_Y &&
                    bottomEdge < (offsetUV_Y + borderUV_Y);

                bool inTop = (_Top > 0.5) &&
                    topEdge > offsetUV_Y &&
                    topEdge < (offsetUV_Y + borderUV_Y);

                if (inLeft || inRight || inTop || inBottom)
                    return _BorderColor;
                
                // Whiteness boost (smooth lerp to white)
                col.rgb = lerp(col.rgb, float3(1,1,1), _WhiteBoost);    
                return col;
            }

            ENDHLSL
        }
    }
}