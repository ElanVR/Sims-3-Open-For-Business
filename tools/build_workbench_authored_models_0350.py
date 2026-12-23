"""Build the independently designed workshop models in an isolated stage."""

from pathlib import Path
from hashlib import sha256
import io
import json
import math
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path[:0] = [str(ROOT), str(ROOT / "tools")]
from PIL import Image
from compress_clothing_dds import encode
from package_mod import fnv
from animation_retarget import FNV32, SkeletonRig
from s3py.animation.rig import Bone
from build_pet_display_assets_0320 import shadows
import build_pet_display_assets_0320 as shadow_tool

STAGE = Path("D:/TS3_Modding_Build/OFB/workbenches_0_35_0/authored")
MODELS = STAGE / "models"
TOOLS = ROOT / "build/object_tools"
NATIVE = ROOT / "research/clothing/native"
DONORS = ROOT / "research/retail_0_6/native"
COLORS = [
    (46, 63, 75), (59, 105, 107), (116, 177, 164), (228, 136, 79),
    (177, 115, 132), (142, 154, 190), (222, 211, 180), (102, 132, 85),
    (101, 111, 128), (170, 99, 75), (235, 196, 104), (197, 217, 223),
    (64, 81, 67), (120, 87, 145), (165, 194, 102), (245, 237, 214),
]
STATIONS = {"ToyWorkbench": (3, 600), "FlowerWorkbench": (7, 720), "RobotWorkbench": (2, 950)}
TOYS = ("CraftBrick", "CraftJackBox", "CraftFireTruck", "CraftTwirl", "CraftKite", "CraftSprinkler", "CraftToyRobot")
BOUQUETS = ("CraftDaisies", "CraftWildflowers", "CraftTulips", "CraftMixed", "CraftRoses", "CraftSnapdragon")
DOCKS = ("CraftHydroBot", "CraftCleanBot", "CraftSentryBot", "CraftMunchieBot")
BODIES = ("WorkbenchHydroBody", "WorkbenchCleanBody", "WorkbenchSentryBody", "WorkbenchMunchieBody")
VARIANTS = ("CraftJackBoxEvil", "CraftKiteEvil", "CraftSprinklerEvil")
PROPS = {
    "WorkbenchFlyingKite": "CraftKite",
    "WorkbenchFlyingDarkKite": "CraftKiteEvil",
    "WorkbenchSpinningToy": "CraftTwirl",
    "WorkbenchMovingTruck": "CraftFireTruck",
    "WorkbenchMovingRobot": "CraftToyRobot",
}
PRODUCTS = (*TOYS, *BOUQUETS, *DOCKS, "CraftServo", *VARIANTS, *BODIES, *PROPS)


def run(tool, *args):
    subprocess.run([str(TOOLS / (tool + ".exe")), *map(str, args)],
                   check=True, stdout=subprocess.DEVNULL)


def write_json(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


class Model:
    def __init__(self):
        self.vertices, self.normals, self.uv, self.faces = [], [], [], []

    def quad(self, points, color):
        self.polygon(points, color)

    def polygon(self, points, color):
        first = len(self.vertices)
        x, y, z = [points[1][i] - points[0][i] for i in range(3)]
        a, b, c = [points[2][i] - points[0][i] for i in range(3)]
        normal = (y*c-z*b, z*a-x*c, x*b-y*a)
        length = math.sqrt(sum(v*v for v in normal))
        assert length > 0
        # The mesh codec's animated mode maps (-x,z,y) into native coordinates.
        self.vertices += [(-x, z, y) for x, y, z in points]
        x, y, z = (n/length for n in normal)
        self.normals += [(-x, z, y)] * len(points)
        center = (color % 4 * 16 + 8, color // 4 * 16 + 8)
        self.uv += [((center[0] + (i % 2) * 4 - 2)/64,
                     (center[1] + (i // 2 % 2) * 4 - 2)/64) for i in range(len(points))]
        self.faces += [(first, first+i, first+i+1) for i in range(1, len(points)-1)]

    def box(self, x, y, z, w, h, d, color):
        corners = [(x-w/2,y,z-d/2),(x+w/2,y,z-d/2),(x+w/2,y,z+d/2),(x-w/2,y,z+d/2),
                   (x-w/2,y+h,z-d/2),(x+w/2,y+h,z-d/2),(x+w/2,y+h,z+d/2),(x-w/2,y+h,z+d/2)]
        for face in [(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)]:
            self.quad([corners[i] for i in face], color)

    def ring(self, x, y, z, radius, upper_radius, height, color, sides=12):
        angles = [math.tau*i/sides for i in range(sides)]
        low = [(x+radius*math.cos(a),y,z+radius*math.sin(a)) for a in angles]
        top = [(x+upper_radius*math.cos(a),y+height,z+upper_radius*math.sin(a)) for a in angles]
        self.polygon(low, color)
        self.polygon(top[::-1], color)
        for i in range(sides):
            j = (i+1) % sides
            self.quad([low[i], top[i], top[j], low[j]], color)

    def data(self):
        return [dict(name="workshop_surface", vertices=self.vertices, normals=self.normals,
                     uv=self.uv, faces=self.faces, joints=[[0]] * len(self.vertices),
                     weights=[[1.0]] * len(self.vertices),
                     properties={"stdMatAlphaBlendMode": "none", "stdMatSpecCoef": ".12,.12,.12",
                                 "stdMatSpecPower": "22"})]


def bench(model, accent):
    for x in (-.76,.76):
        for z in (-.31,.31):
            model.box(x,0,z,.12,.86,.12,0)
            model.box(x,0,z,.16,.058,.16,8)
    model.box(0,.18,-.04,1.55,.06,.51,0)
    model.box(0,.74,0,1.82,.132,.68,accent)
    model.box(0,.872,0,1.88,.06,.83,6)
    model.box(0,.932,-.36,1.85,.07,.074,accent)
    model.box(-.65,.96,-.24,.43,.075,.22,0)
    model.box(.66,.932,-.24,.28,.13,.19,accent)
    model.box(-.65,1.035,-.24,.18,.028,.14,accent)
    for x in (-.5,-.15,.2,.55):
        model.box(x,.78,.345,.16,.029,.018,11)


def toy(model, label):
    accent = 13 if label.endswith("Evil") else 3
    if label == "CraftBrick":
        model.box(0,0,0,.25,.094,.15,9)
        for x in (-.075,0,.075):
            for z in (-.042,.042):
                model.ring(x,.094,z,.027,.023,.014,3,8)
    elif label.startswith("CraftJackBox"):
        model.box(0,0,0,.27,.19,.27,accent)
        model.box(0,.19,0,.29,.033,.29,6)
        model.box(.15,.1,0,.047,.029,.035,0)
        model.ring(.183,.08,0,.029,.028,.056,10)
    elif label == "CraftFireTruck":
        model.box(0,.039,0,.17,.096,.34,9)
        model.box(0,.13,.1,.16,.089,.115,3)
        model.box(0,.167,.16,.127,.042,.015,11)
        model.box(0,.135,-.07,.08,.037,.18,10)
        for x in (-.083,.083):
            for z in (-.106,.106):
                model.box(x,.004,z,.042,.085,.084,0)
    elif label == "CraftTwirl":
        model.ring(0,0,0,.47,.52,.073,1,20)
        model.ring(0,.073,0,.48,.45,.074,2,20)
        model.ring(0,.147,0,.073,.07,.37,0)
        model.ring(0,.517,0,.18,.14,.055,3)
    elif label.startswith("CraftKite"):
        outer = [(0,.105,-.27),(-.19,.045,-.035),(0,.067,.22),(.19,.045,-.035)]
        mid = (0,.075,-.035)
        for i in range(4):
            triangle = [outer[i], mid, outer[(i+1) % 4]]
            model.polygon(triangle, accent if i % 2 else 5)
            model.polygon(triangle[::-1], accent if i % 2 else 5)
        model.box(0,.018,.26,.033,.008,.11,10)
    elif label.startswith("CraftSprinkler"):
        model.ring(0,0,0,.27,.22,.09,1)
        model.ring(0,.09,0,.10,.073,.17,accent)
        model.box(0,.26,0,.29,.06,.07,2)
        for x in (-.105,0,.105):
            model.ring(x,.32,0,.021,.019,.025,11,8)
    else:
        model.box(0,0,0,.22,.068,.13,0)
        model.box(0,.068,0,.17,.18,.13,2)
        model.box(0,.248,0,.197,.082,.16,5)
        model.box(0,.27,.082,.126,.024,.008,11)
        for x in (-.11,.11):
            model.box(x,.09,0,.045,.117,.052,8)


def bouquet(model, index):
    model.ring(0,0,0,.102,.129,.16,1+index%3)
    model.ring(0,.16,0,.129,.082,.057,2+index%3)
    for j in range(7):
        angle = j*2.399963
        size = .042 + (j%3)*.007
        x, z = math.sin(angle)*.106, math.cos(angle)*.106
        height = .319 + (j%4)*.044
        model.ring(x,.15,z,.008,.007,height-.15,7,6)
        color = (15,5,3,13,9,4)[index]
        for k in range(5):
            a = math.tau*k/5
            model.ring(x+math.sin(a)*size*.72,height,z+math.cos(a)*size*.72,size*.46,size*.58,.03,color,6)
        model.ring(x,height+.005,z,size*.37,size*.45,.034,10,8)


def robot(model, label):
    if label == "CraftServo":
        model.ring(0,0,0,.29,.24,.09,0)
        model.box(0,.09,0,.31,.69,.24,1)
        model.ring(0,.78,0,.175,.16,.16,8,8)
        model.box(0,.835,.154,.19,.032,.012,2)
        for x in (-.219,.219):
            model.box(x,.14,0,.11,.53,.19,0)
        return
    index = (DOCKS if label in DOCKS else BODIES).index(label)
    accent = (2,5,3,10)[index]
    if label in DOCKS:
        model.ring(0,0,0,.35,.31,.08,0,16)
        model.ring(0,.08,0,.31,.28,.075,8,16)
        model.box(0,.155,-.184,.37,.23,.12,1)
        model.box(0,.296,-.12,.22,.029,.011,accent)
        return
    if index < 2:
        model.ring(0,.018,0,.208,.213,.095,0,16)
        model.ring(0,.113,0,.211,.175,.105,accent,16)
        model.box(0,.174,.155,.18,.026,.036,11)
    else:
        model.ring(0,0,0,.09,.211,.118,0,12)
        model.ring(0,.118,0,.22,.145,.14,accent,12)
        model.box(0,.163,.173,.16,.029,.017,11)
        model.vertices = [(x, z, y + .34) for x,z,y in model.vertices]


def resource(path, kind, group, instance):
    return dict(file=path.relative_to(STAGE).as_posix(), type=kind, group=group,
                instance=instance, sha256=sha256(path.read_bytes()).hexdigest())


def build_one(label, texture):
    # Keep the private product identities tied to the existing recipe and save contracts.
    prefix = "Elanvr.OFB0350.Accessory." if label in BODIES else "Elanvr.OpenForBusiness.Workbenches."
    keys = {field: fnv(prefix + label + "." + field)
            for field in ("OBJD","OBJK","Model","Footprint","Slots","Name","Description")}
    model, slots = Model(), []
    if label in STATIONS:
        bench(model, STATIONS[label][0])
        slots = [("RoutingSlot_0",(0,0,.82),False,True),("ContainmentSlot_0",(0,.932,.03),True,False)]
        bounds = (-.94,-.43,.94,.43)
    elif label in DOCKS or label in BODIES or label == "CraftServo":
        robot(model, label)
        if label in DOCKS:
            slots = [("RoutingSlot_0",(0,0,.61),False,False),
                     ("ContainmentSlot_0",(0,.156 if label in DOCKS[:2] else .018,.02),True,False)]
        bounds = (-.35,-.35,.35,.35) if label in DOCKS else (-.19,-.19,.19,.19)
    elif label in BOUQUETS:
        bouquet(model, BOUQUETS.index(label))
        bounds = (-.12,-.12,.12,.12)
    else:
        toy(model, PROPS.get(label, label))
        radius = .525 if label == "CraftTwirl" else .29 if label.startswith("CraftSprinkler") else .17
        bounds = (-radius,-radius,radius,radius)
    assert model.faces
    out = MODELS / label
    def target(ext):
        return out.with_suffix("." + ext)
    def hexkey(key):
        return f"{keys[key]:016X}"

    rig = SkeletonRig()
    rig.read(io.BytesIO((DONORS / "NativeSign.rig").read_bytes()))
    anchor = next(bone for bone in rig.bones if bone.name == "transformBone")
    routes = []
    for name, position, container, reverse in slots:
        bone = Bone(rig)
        bone.name, bone.parent, bone.position, bone.flags = name, anchor, position, anchor.flags
        bone.orientation = (0,1,0,0) if reverse else (0,0,0,1)
        rig.bones.append(bone)
        bone.opposite = bone
        sign = -1 if reverse else 1
        x,y,z = position
        routes.append(dict(slot_hash=FNV32.hash(name), bone_hash=FNV32.hash(name), container=container,
                           matrix=[sign,0,0,x,0,1,0,y,0,0,sign,z]))
    sink = io.BytesIO()
    rig.write(sink)
    target("rig").write_bytes(sink.getvalue())
    write_json(target("slots.json"), routes)
    write_json(target("geometry.json"), model.data())
    write_json(target("skin.json"), [dict(name=anchor.name, hash=FNV32.hash(anchor.name),
                                         inverse=[1,0,0,0,1,0,0,0,1,0,0,0])])
    items = [resource(target("rig"), 0x8EAF13DE, 0, keys["Model"])]
    for ext, kind, group in [("modl",0x01661233,0x18000001),("mlod",0x01D10F34,0x18000000)]:
        native = DONORS / f"{kind:08X}_{group:08X}_0000000018D0EFEE.bin"
        run("ClothingMeshTool","convert",native,target("geometry.json"),target(ext),
            hexkey("Model"),f"{texture:016X}",0,"animated-register",target("skin.json"))
        items.append((target(ext), kind, group, keys["Model"]))
    if label in BODIES or label in PROPS:
        run("CommercialPhysicsTool", "footprint", NATIVE / "Dresser_2D1880D46FE4B5A5.ftpt",
            target("ftpt"), hexkey("Footprint"), 0)
    else:
        run("WorkbenchPhysicsTool0350", NATIVE / "Dresser_2D1880D46FE4B5A5.ftpt",
            target("ftpt"), hexkey("Footprint"), *bounds)
    run("CommercialPhysicsTool","slots",NATIVE / "Dresser_8DA50A85609E4ACC.rslt",
        target("rslt"),hexkey("Slots"),target("slots.json"))
    run("CommercialPhysicsTool","proxy",NATIVE / "Dresser.vpxy",target("vpxy"),
        hexkey("Model"),hexkey("Footprint"),hexkey("Slots"),target("modl"))
    run("CommercialCatalogTool",NATIVE / "Dresser.objd",NATIVE / "Dresser.objk",out,label,
        hexkey("Name"),hexkey("Description"),hexkey("OBJK"),
        STATIONS.get(label, (0,1))[1],hexkey("Model"),
        "WorkbenchRobotBody" if label in BODIES else "BusinessAnimationProp" if label in PROPS else label, "floor",
        "catalog" if label in STATIONS else "hidden")
    items.extend((target(ext), kind, group, keys[field]) for ext,kind,group,field in [
        ("ftpt",0xD382BF57,0,"Footprint"),("rslt",0xD3044521,0,"Slots"),
        ("vpxy",0x736884F1,0x18000001,"Model"),("objd",0x319E4F1D,0,"OBJD"),
        ("objk",0x02DC343F,0,"OBJK")])
    solar, _ = shadows(label, keys["Model"])
    items.extend((MODELS / spec["file"], spec["type"], spec["group"], spec["instance"]) for spec in solar)
    return dict(label=label, keys=keys, routes=routes, triangles=len(model.faces),
                resources=[items[0], *(resource(*item) for item in items[1:])])


def main():
    MODELS.mkdir(parents=True, exist_ok=True)
    shadow_tool.OUT = MODELS
    texture = fnv("Elanvr.OFB0350.Workshop.AuthorPalette")
    palette = Image.new("RGBA",(64,64))
    for y in range(64):
        for x in range(64):
            rgb = COLORS[(y//16)*4 + x//16]
            offset = ((x*17 + y*31) % 7) - 3
            palette.putpixel((x,y),tuple(max(0,min(255,p + offset)) for p in rgb) + (255,))
    dds = MODELS / "WorkshopPalette.dds"
    dds.write_bytes(encode(palette))
    objects = []
    for label in (*STATIONS, *PRODUCTS):
        obj = build_one(label, texture)
        objects.append(obj)
        print(label, obj["triangles"], "triangles", flush=True)
    mappings = [(fnv("OFB_" + obj["label"]), obj["keys"]["OBJD"]) for obj in objects]
    ngmp = MODELS / "WorkshopProducts.ngmp"
    ngmp.write_bytes(struct.pack("<II", 1, len(mappings)) +
                     b"".join(struct.pack("<QQ", *mapping) for mapping in mappings))
    resources = [resource(dds,0x00B2D882,0,texture),resource(ngmp,0xF3A38370,0,fnv("Elanvr.OFB0350.AuthorProducts"))]
    resources.extend(res for obj in objects for res in obj["resources"])
    assert len({(res["type"],res["group"],res["instance"]) for res in resources}) == len(resources)
    write_json(STAGE/"models.json",dict(objects=objects, resources=resources, authored=True))
    print(len(objects), "workshop models,", len(resources), "resources")


if __name__ == "__main__":
    main()

