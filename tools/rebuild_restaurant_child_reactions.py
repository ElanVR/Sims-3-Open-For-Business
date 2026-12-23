"""Regenerate just two child reactions using the main restaurant exporter."""
import json
import build_restaurant_completion_assets as builder
motion=builder.motion;O=builder.O
motion.OUT=O;motion.A=builder.S;motion.CACHE={};motion.CLIPS=[];motion.RESOURCES=[];motion.source=builder.animation;motion.source_pose=builder.pose
builder.configure_bodies()
for suffix in ['','-bar']:motion.body_clip('a2a-soc-dropTray-droppee'+suffix,'y',age='c')
manifest=json.loads((O/'manifest.json').read_text());keys={r['instance']:r for r in motion.RESOURCES};clips={r['instance']:r for r in motion.CLIPS}
manifest['resources']=[keys.get(r['instance'],r)if r['type']==0x6b20c4f3 else r for r in manifest['resources']]
manifest['clips']=[clips.get(r['instance'],r)for r in manifest['clips']]
(O/'manifest.json').write_text(json.dumps(manifest,indent=2))
print(json.dumps([{k:r[k]for k in ['file','max_hand_error_m','hand_goal_reference']}for r in motion.CLIPS]))
