// multiplytexture_cs: a standalone module, the whole shader for Borealis.Vulkan (docs/reference/borealis-standalone-modules.md).
//=========================================================================================================================
// Optional
//=========================================================================================================================
// HEADER: DevShader = true;
// HEADER: Description = "Multiplies an input texture by another and writes it to an output texture.";

//=========================================================================================================================
// Optional
//=========================================================================================================================

//=========================================================================================================================

#include "sbox/pass.slangh"

Mode( Default );

//=========================================================================================================================
    #include "common/shared.hlsl"

//=========================================================================================================================
#if ( PROGRAM == VFX_PROGRAM_CS )
    // Input texture
    Texture2D<float4> g_tInput < Attribute("InputTexture"); > ;
    Texture2D<float4> g_tMult < Attribute("MultiplicandTexture"); > ;
    // Output texture
    RWTexture2D<float4> g_tOutput < Attribute("OutputTexture"); > ;

    [numthreads(8, 8, 1)]
    [shader( "compute" )] void MainCs(uint3 vThreadId : SV_DispatchThreadID)
    {
        g_tOutput[vThreadId.xy] = g_tInput[vThreadId.xy] * g_tMult[vThreadId.xy];
    }

#endif // CS
