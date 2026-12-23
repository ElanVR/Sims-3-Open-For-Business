"""Build a single 0.35.0 replacement from the verified user-provided base."""

import argparse
from hashlib import sha256
import io
import json
from pathlib import Path
import struct
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))
from build_workbench_authored_models_0350 import STAGE, STATIONS, TOOLS, write_json
from build_localization_stbl_0300 import read_table
from dbpf import read_index, read_resource
from package_mod import fnv, script_resource

BASE = STAGE.parent / "baseline/Elanvr_OpenForBusiness_TS3.package"
BASE_HASH = "305c475998eb1e89ec1606dcf1335623f21c60dad10f217955233e6cd44e18a4"
DEFAULT = Path("D:/TS3_Modding_Releases/Abren_Negocios_TS3_0.35.0/Elanvr_OpenForBusiness_TS3.package")
VERSION = "0.35.0.0"
SCRIPT = 0x073faa07
STBL = 0x220557da
BUILDBUY = 0x319e4f1d
OBJK = 0x02dc343f


def digest(path):
    h = sha256()
    with path.open("rb") as handle:
        for block in iter(lambda: handle.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def table(path):
    entries = read_index(path)
    indexed = {entry[:3]: entry for entry in entries}
    assert len(entries) == len(indexed), path
    return indexed


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def check_build():
    build = ROOT / "build"
    assembly = build / "Elanvr_OpenForBusiness.dll"
    compiled = read_json(build / "compile_manifest.json")
    dll_hash = digest(assembly)
    assert compiled["version"] == VERSION and dll_hash == compiled["assembly_sha256"]
    assert all(digest(ROOT / name) == expected for name, expected in compiled["sources"].items())
    stamp = read_json(build / "ticket_0_21_2_stamp.json")
    assert stamp["status"] == "PASS" and stamp["test_suites"] == 59
    assert stamp["assembly_sha256"] == dll_hash
    assert stamp["report_sha256"] == digest(build / "ticket_0_21_2_tests.json")
    return assembly.read_bytes(), dll_hash, stamp


def check_workshop_models(models):
    folder = STAGE / "models"
    catalog = subprocess.check_output([str(TOOLS / "CatalogRepairTool.exe"), "cataloginfo", str(folder)], text=True)
    inventory = {entry["file"]: entry for entry in map(json.loads,catalog.splitlines())}
    serialized_slots = subprocess.check_output(
        [str(TOOLS / "WorkbenchSlotsProbe0350.exe"),
         *(str(folder / (obj["label"] + ".rslt")) for obj in models["objects"])], text=True)
    slots = {Path(entry["file"]).stem: entry for entry in json.loads(serialized_slots)}
    assert len(slots) == len(models["objects"])
    actual_draws = 0
    policy = {obj["label"] for obj in models["objects"]}
    assert set(STATIONS).issubset(policy)
    assert set(inventory) == {label + ".objd" for label in policy}
    for obj in models["objects"]:
        label, keys = obj["label"], obj["keys"]
        expected_slots = {row["slot_hash"]: (row["bone_hash"],row["matrix"],row["container"])
                          for row in obj["routes"]}
        got_slots = {row["slot"]: (row["bone"],row["matrix"],kind == "containers")
                     for kind in ("routes","containers") for row in slots[label][kind]}
        assert got_slots == expected_slots, label
        entry = inventory[label + ".objd"]
        assert entry["name_guid"] == keys["Name"] and entry["desc_guid"] == keys["Description"], entry
        assert entry["visible"] == (label in STATIONS), entry
        objk = (folder / (label + ".objk")).read_bytes()
        expected_class = "WorkbenchRobotBody" if label.endswith("Body") else label
        if label in {"WorkbenchFlyingKite","WorkbenchFlyingDarkKite","WorkbenchSpinningToy",
                     "WorkbenchMovingTruck","WorkbenchMovingRobot"}:
            expected_class = "BusinessAnimationProp"
        assert ("Sims3.Gameplay.Objects.ElanvrBusiness." + expected_class).encode("utf-8") in objk
        geo = read_json(folder / (label + ".geometry.json"))[0]
        positions = [(-x,y,z) for x,z,y in geo["vertices"]]
        expected = [positions[i] for face in geo["faces"] for i in face]
        assert len(expected) == obj["triangles"] * 3
        for lod in ("modl","mlod"):
            raw = subprocess.check_output([str(TOOLS / "ClothingMeshTool.exe"), "geometry",
                                          str(folder / (label + "." + lod))], text=True)
            meshes = [mesh for mesh in json.loads(raw) if mesh["indices"]]
            assert len(meshes) == 1, label
            mesh = meshes[0]
            got = [mesh["vertices"][index]["position"] for index in mesh["indices"]]
            assert len(got) == len(expected), (label,lod)
            assert max(sum((a-b)**2 for a,b in zip(early,serialized)) for early,serialized in zip(expected,got)) < 1e-6, (label,lod)
            actual_draws += 1
    return actual_draws


def new_resources(base):
    models = read_json(STAGE / "models.json")
    strings = read_json(STAGE / "text.json")
    assert models["authored"] and strings["authored"]
    records = [*models["resources"], *strings["resources"]]
    result = {}
    for spec in records:
        key = (spec["type"],spec["group"],spec["instance"])
        path = (STAGE / spec["file"]).resolve()
        assert path.is_relative_to(STAGE.resolve()) and key not in result and key not in base
        assert digest(path) == spec["sha256"], path
        result[key] = path.read_bytes()

    for obj in models["objects"]:
        keys = obj["keys"]
        for kind, group, field in [
            (BUILDBUY,0,"OBJD"),(OBJK,0,"OBJK"),(0x8eaf13de,0,"Model"),
            (0xd382bf57,0,"Footprint"),(0xd3044521,0,"Slots"),
            (0x736884f1,0x18000001,"Model"),(0x01661233,0x18000001,"Model"),
            (0x01d10f34,0x18000000,"Model"),(0x01d10f34,0x18010000,"Model"),
            (0x01d10f34,0x18010001,"Model"),
        ]:
            assert (kind,group,keys[field]) in result, (obj["label"], kind, group)

    raw = result[(0xf3a38370,0,fnv("Elanvr.OFB0350.AuthorProducts"))]
    scheme, count = struct.unpack_from("<II",raw)
    aliases = dict(struct.iter_unpack("<QQ",raw[8:]))
    assert scheme == 1 and count == len(aliases) == len(models["objects"])
    assert aliases == {fnv("OFB_" + obj["label"]):obj["keys"]["OBJD"] for obj in models["objects"]}
    catalogs = {key for obj in models["objects"] for key in (obj["keys"]["Name"], obj["keys"]["Description"])}
    tables = {key[2] >> 56: read_table(value) for key,value in result.items() if key[0] == STBL}
    assert set(tables) == set(range(23))
    assert all(catalogs <= rows.keys() and rows.keys() == tables[0].keys() and all(rows.values()) for rows in tables.values())
    for key, entry in base.items():
        if key[0] == STBL and key[2] >> 56 in tables:
            original = read_table(read_resource(BASE,entry))
            assert not original.keys() & tables[key[2] >> 56].keys(), key
    return result, len(models["objects"]), check_workshop_models(models), len(tables[0])


def pack(base, extra, script, replacement, dest):
    index = []

    def append(handle, key, raw, memory, flags):
        handle.write(bytes(-handle.tell() % 4))
        offset = handle.tell()
        handle.write(raw)
        kind, group, instance = key
        index.append(struct.pack("<8I",kind,group,instance >> 32,instance & 0xffffffff,offset,
                                 len(raw) | 0x80000000,memory,flags))

    with BASE.open("rb") as source, dest.open("xb") as output:
        output.write(bytes(96))
        for key, entry in base.items():
            if key == script:
                append(output,key,replacement,len(replacement),0x10000)
            else:
                _,_,_,offset,size,memory,flags = entry
                source.seek(offset)
                raw = source.read(size)
                assert len(raw) == size
                append(output,key,raw,memory,flags)
        for key, raw in sorted(extra.items()):
            append(output,key,raw,len(raw),0x10000)
        output.write(bytes(-output.tell() % 4))
        start = output.tell()
        output.write(bytes(4))
        for row in index:
            output.write(row)
        header = bytearray(96)
        header[:4] = b"DBPF"
        struct.pack_into("<II",header,4,2,0)
        for position, value in [(36,len(index)),(44,4 + len(index)*32),(60,3),(64,start)]:
            struct.pack_into("<I",header,position,value)
        output.seek(0)
        output.write(header)


def round_trip(path, base, extra, script, replacement):
    indexed = table(path)
    assert set(indexed) == set(base) | set(extra)
    with BASE.open("rb") as source, path.open("rb") as packaged:
        for key, entry in indexed.items():
            packaged.seek(entry[3])
            raw = packaged.read(entry[4])
            if key == script:
                assert raw == replacement
            elif key in extra:
                assert raw == extra[key]
            else:
                before = base[key]
                source.seek(before[3])
                assert raw == source.read(before[4]) and entry[4:] == before[4:], key
    return len(indexed)


def main():
    cli = argparse.ArgumentParser()
    cli.add_argument("--out", type=Path, default=DEFAULT)
    args = cli.parse_args()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    assert not args.out.exists(), args.out
    assert digest(BASE) == BASE_HASH
    base = table(BASE)
    script, = [key for key in base if key[0] == SCRIPT]
    dll, dll_hash, stamp = check_build()
    replacement = script_resource(dll)
    print("Base, assembly and 59 regression suites verified", flush=True)
    extra, objects, draws, keys_per_locale = new_resources(base)
    pending = args.out.with_suffix(".package.pending")
    pack(base,extra,script,replacement,pending)
    n = round_trip(pending,base,extra,script,replacement)
    package_hash = digest(pending)
    pending.rename(args.out)
    write_json(args.out.with_suffix(".manifest.json"), dict(
        status="PASS", version=VERSION, package_sha256=package_hash, assembly_sha256=dll_hash,
        base_sha256=BASE_HASH, package_resources=n, unchanged_base_resources=len(base)-1,
        added_resources=len(extra), authored_models=objects, independently_decoded_main_lods=draws,
        locale_tables_added=23, keys_per_locale=keys_per_locale, regression_suites=stamp["test_suites"],
        native_game_executed=False,
    ))
    print(f"PASS: {n} resources, {len(base)-1} unchanged, {len(extra)} added, {objects} authored models", flush=True)
    print(str(args.out), flush=True)


if __name__ == "__main__":
    main()

