    ps_3_0
    def c18, 2.00787401, -1.03937006, 1, 2
    def c19, 100, 0.209999993, 0.670000017, 0.119999997
    dcl_color_pp v0.xyz
    dcl_color1 v1.x
    dcl_texcoord1_pp v2.xyz
    dcl_texcoord2_pp v3.xy
    dcl_texcoord3_pp v4.xyz
    dcl_texcoord4_pp v5.xy
    dcl_texcoord5_pp v6
    dcl_texcoord6_pp v7.xy
    dcl_cube s0
    dcl_cube s1
    dcl_2d s2
    dcl_2d s3
    dcl_2d s4
    mov_pp r0.xyz, v6
    mul_pp r1.xyz, r0.yzxw, v2.zxyw
    mad_pp r0.xyz, v2.yzxw, r0.zxyw, -r1
    mul_pp r1.xyz, r0, v6.w
    texld_pp r0, v7, s4
    mad_pp r0.xy, r0.wzzw, c18.x, c18.y
    mul_pp r2.xy, r0, c17.x
    dp2add_sat_pp r0.w, r0, -r0, c18.z
    mul_pp r0.xyz, -r1, r2.y
    rsq_pp r0.w, r0.w
    mad_pp r0.xyz, r2.x, v6, r0
    rcp_pp r0.w, r0.w
    mad_pp r0.xyz, r0.w, v2, r0
    nrm_pp r4.xyz, r0
    dp3_pp r0.w, r4, v4
    mul_pp r0.xyz, r4, r0.w
    mad_pp r1.xyz, c18.w, r0, -v4
    add_pp r5.w, -r0.w, c18.z
    dp3_sat_pp r0.w, r1, c9
    log_pp r0.x, r0.w
    dp3_sat_pp r0.w, r1, c1
    log_pp r0.y, r0.w
    dp3_sat_pp r0.w, r1, c2
    log_pp r0.z, r0.w
    dp3_sat_pp r0.w, r1, c3
    texld_pp r1, r1, s0
    log_pp r0.w, r0.w
    mul r0, r0, c12.x
    exp_pp r3.x, r0.x
    exp_pp r3.y, r0.y
    exp_pp r3.z, r0.z
    exp_pp r3.w, r0.w
    dp3_pp r2.x, r4, c9
    dp3_pp r2.y, r4, c1
    dp3_pp r2.z, r4, c2
    dp3_pp r2.w, r4, c3
    texld_pp r0, r4, s1
    mul_sat_pp r4, r2, c19.x
    mul_pp r3, r3, r4
    mul_pp r4.xyz, r3.y, c5
    mad_pp r4.xyz, r3.x, c8, r4
    mad_pp r3.xyz, r3.z, c6, r4
    mul_pp r0.w, r5.w, r5.w
    mad_pp r3.xyz, r3.w, c7, r3
    mad_sat_pp r0.w, r5.w, r0.w, c15.x
    mov_sat_pp r2, r2
    mad_pp r3.xyz, r1, r0.w, r3
    texld_pp r1, v5, s3
    mul_pp r4.xyz, r2.y, c5
    mad_pp r4.xyz, r2.x, c8, r4
    mad_pp r2.xyz, r2.z, c6, r4
    mad_pp r4.xyz, r2.w, c7, r2
    mul_pp r2.xyz, r1, c11
    mad_pp r0.xyz, r0, c14.x, r4
    mul_pp r1.xyz, r3, r2
    add_pp r4.xyz, r0, v0
    texld_pp r0, v3, s2
    mul_pp r0.xyz, r0, c10
    mad_pp r1.xyz, r0, r4, r1
    mad_pp r2.xyz, r3, r2, r4
    add r0.xyz, -r1, c16
    dp3_pp r0.w, r2, c19.yzww
    mad_pp oC0.xyz, v1.x, r0, r1
    add_sat_pp oC0.w, r0.w, -c13.x

// approximately 67 instruction slots used (5 texture, 62 arithmetic)
