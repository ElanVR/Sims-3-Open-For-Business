    ps_2_0
    def c14, 1, 100, 0.0599999987, 0.400000006
    def c15, 20, 0.800000012, 0.200000003, 0
    dcl_pp t1.xy
    dcl_pp t2.xyz
    dcl_pp t3.xyz
    dcl_cube s0
    dcl_2d s1
    nrm_pp r2.xyz, t3
    dp3_pp r0.x, r2, c9
    dp3_pp r0.y, r2, c1
    dp3_pp r0.z, r2, c2
    dp3_pp r0.w, r2, c3
    mul_sat_pp r1, r0, c14.y
    dp3_pp r0.x, t2, t2
    rsq_pp r0.w, r0.x
    mul_pp r0.xyz, r0.w, t2
    dp3_pp r4.x, r2, r0
    mul_pp r0.xyz, r2, r4.x
    add_pp r0.xyz, r0, r0
    mad_pp r3.xyz, t2, -r0.w, r0
    dp3_sat_pp r0.x, r3, c9
    dp3_sat_pp r0.y, r3, c1
    dp3_sat_pp r0.z, r3, c2
    dp3_sat_pp r0.w, r3, c3
    mul_pp r0, r0, r0
    mul_pp r0, r0, r0
    mul_pp r2, r0, r0
    mul_pp r2, r2, r2
    mul_pp r0, r0, r2
    mul_pp r0, r1, r0
    mul_pp r1.xyz, r0.y, c5
    mad_pp r1.xyz, r0.x, c8, r1
    mad_pp r0.xyz, r0.z, c6, r1
    mad_pp r2.xyz, r0.w, c7, r0
    mul_pp r0.xy, r3, c13.x
    add_pp r2.w, -r4.x, c14.x
    mad_pp r0.xy, r0, c14.z, t1
    texld r1, r3, s0
    texld_pp r0, r0, s1
    mul_pp r1.xyz, r1, c14.w
    mad_pp r1.xyz, r2, c15.x, r1
    mul_pp r0.w, r2.w, r2.w
    mul_pp r1.xyz, r1, c11
    mad_sat_pp r0.w, r2.w, r0.w, c12.x
    mul_pp r1.xyz, r1, r0.w
    mul_pp r0.xyz, r0, c10
    mad_pp r0.xyz, r0, c15.y, r1
    mov_pp r1.y, c15.z
    mad_pp r0.xyz, c10, r1.y, r0
    mov r0.w, c14.w
    mov_pp oC0, r0

// approximately 46 instruction slots used (2 texture, 44 arithmetic)
