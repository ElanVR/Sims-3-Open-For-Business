# Native material evidence for the 0.21.3 repair

The read-only audit uses the locally installed TS3 `FullBuild0.package` and
`DeltaBuild0.package`, the source TS2 TXMT properties and the private port.
`native_sources.json` records the exact source package and resource keys;
`materials.jsonl` contains complete parsed MATD parameters and mesh draw flags.
These are resource-contract checks, not a claim that TS3 was launched or rendered.

## Verified defects

1. The Decra-Chill source alpha-test reference is **127**. The 0.21.1/0.21.2
   repair instead assigned `127/255 = 0.498039216` to `AlphaMaskThreshold`.
   Shipped TS3 PhongAlpha materials use byte-valued references: key
   `01661233:00000001:0000000000A3F766` has **120**, key
   `01661233:00000001:0000000000118A8D` has **150**, and model/LOD keys ending
   `000000000081812E` have **15**. Thus the normalized value accepted almost
   transparent texels instead of applying the original binary cutoff.
2. Shipped TS3 object PhongAlpha materials bind `AlphaMap` and `DiffuseMap` to
   the same image when both use a single RGBA texture. The port changed an opaque
   donor's shader without binding `AlphaMap`. No `UseDiffuseForAlphaTest` field
   was found in any of the 5,056 FullBuild0 MODL/MLOD resources. The repair binds
   the actual alpha sampler and removes that unverified object-shader knob.
3. The new packed UV scale was written to `UVScales`, but the material still had
   the donor's old unpacking coefficients in `DiffuseUVSelector` and
   `SpecularUVSelector`. Native examples use the selected channel's scale in the
   selector. The Decra-Chill coefficient mismatch was about 0.28%; some older
   imported models had factors of two or three. Previous previews decoded UVs
   using `UVScales` alone and therefore could not detect this renderer mismatch.
   `legacy_model_materials.json` reports the 32 examined older model files.
4. Original Food Shrine/Food Temple textured glass uses
   `stdMatAlphaMultiplier=0.5`; the old conversion did not apply it. Applying this
   multiplier once to the source alpha before atlas DDS encoding is necessary.
   It must not also be multiplied into MATD transparency.

## Contracts to preserve

* Native `Transparency=1` is normal for opaque Phong, PhongAlpha and
  GlassForObjects. It is not an inverted opacity value.
* The EndTable native GlassForObjects donor has nine scalar/vector parameters
  and **no external texture references**. Copying that specific glass parameter
  list cannot create a dangling donor reflection/normal texture reference.
* Native per-subset shaders and all source geometry/skin/bounds should remain
  unchanged except where correcting the alpha contract is necessary.
* A swatch compositor that replaces `DiffuseMap` should also update `AlphaMap`
  for the private PhongAlpha atlas, so both samplers retain the selected variant.
* A shared material-name hash across different shader types was not found in
  the sampled 60 native models. This is not proof that sharing is unsupported;
  changing existing hashes would affect stored material bindings. The release
  repair may therefore omit the optional label argument to preserve them.

## Repair utility

`tools/material_audit_0213_repair.cs` supports:

```
repair input output sourceGroups.json [label]
repair input output -
dump input
verify original repaired
batch commands.json
```

The generic `-` mode only corrects existing UV selectors and leaves material
identity, shaders, texture references and alpha settings untouched. Full source
mode corrects source cutoff/AlphaMap while leaving native uniform glass opacity
unchanged. Supplying a label is optional and enables distinct part names; omit it
to preserve stored binding compatibility. Every repair checks that all non-MATD
chunks and the external resource table remain identical.

`tools/material_audit_0213_tests.py` passed **72 independent assertions** against
real parsed native resources, including the old normalized-cutoff regression,
exact diffuse/alpha image references, geometry preservation, a synthetic fixture
with distinct UV0/UV1/UV2 selections, rejection of a missing selected channel,
and actual future asset conversion using both permanent converter entry points.
