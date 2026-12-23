    vs_2_0
    def c11, 2, -1, 0.159154937, 0.5
    def c12, 6.28318548, -3.14159274, 0.5, -0.5
    def c13, 3.05185094e-005, 0, 0, 0
    def c14, -1.55009923e-006, -2.17013894e-005, 0.00260416674, 0.00026041668
    def c15, -0.020833334, -0.125, 1, 0.5
    dcl_position v0
    dcl_normal v1
    dcl_texcoord v2
    mov r0.w, c8.x
    mul r0.w, r0.w, c9.x
    mad r0.w, r0.w, c11.z, c11.w
    frc r0.w, r0.w
    mad r1.w, r0.w, c12.x, c12.y
    sincos r0.xy, r1.w, c14, c15
    mad r2.xy, c11.x, v1.xzzw, c11.y
    mul r1.xyz, r0.yxyw, r2.xyyw
    mad r1.z, r2.x, -r0.x, r1.z
    add r1.x, r1.y, r1.x
    mad r1.y, v1.y, c11.x, c11.y
    rcp r0.w, v0.w
    dp3 oT3.x, r1, c4
    mul r3.xyz, r0.w, v0
    dp3 oT3.y, r1, c5
    mul r2.xyz, r0.yxyw, r3.xzzw
    mad r0.z, r3.x, -r0.x, r2.z
    mad r0.y, r0.x, c10.x, r3.y
    add r0.x, r2.y, r2.x
    mov r0.w, -c11.y
    dp3 oT3.z, r1, c6
    dp4 r2.w, r0, c3
    dp4 oPos.z, r0, c2
    rcp r1.w, r2.w
    dp4 r2.x, r0, c0
    dp4 r2.y, r0, c1
    mul r3.xy, r1.w, r2
    dp4 r1.x, r0, c4
    dp4 r1.y, r0, c5
    dp4 r1.z, r0, c6
    mov oPos.xyw, r2
    add r1.xyz, r1, -c7
    mad oT1.xy, r3, c12.zwzw, c12.z
    nrm r0.xyz, r1
    mul oT0.xy, v2, c13.x
    mov oT2.xyz, -r0

// approximately 45 instruction slots used
