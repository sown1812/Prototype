#ifndef GAME_SHARP_PIXEL_INCLUDED
#define GAME_SHARP_PIXEL_INCLUDED

// Lấy mẫu "sharp pixel" cho pixel art vẽ ở tỉ lệ KHÔNG nguyên (camera TFT zoom tự do 60–130 px/đơn vị).
//
// Lọc Point ở tỉ lệ lẻ làm mỗi pixel art rộng lúc 1 lúc 2 px màn hình, có hàng bị bỏ hẳn (sao "rách", mắt
// tướng lúc có lúc mất, viền dày mỏng không đều) – nhìn ra nhoè/bẩn. Lọc Bilinear thì mờ thật. Cách này lấy
// mẫu như Point ở giữa texel và chỉ nội suy trong dải rộng đúng 1 px màn hình ở mép texel: pixel art đều
// cạnh, sắc, không nhấp nháy khi quân di chuyển hay camera zoom. Texture vẫn để Point (ArtAutoImporter),
// shader tự dùng sampler tuyến tính inline.

SamplerState sampler_linear_clamp;

float2 SharpPixelUV(float2 uv, float4 texelSize)
{
    float2 pix = uv * texelSize.zw;
    // Số texel trên một pixel màn hình; > 1 (thu nhỏ) thì quay về bilinear thường – không bỏ hàng.
    float2 box = clamp(fwidth(pix), 1e-5, 1.0);
    float2 tx = pix - 0.5 * box;
    float2 offset = smoothstep(1.0 - box, 1.0, frac(tx));
    return (floor(tx) + 0.5 + offset) * texelSize.xy;
}

#endif
