"""Write native TS3 indexed position curves without a second quantization.

The existing s3py reader supports VECTOR3_INDEXED; its writer has an incomplete
indexed-float-table branch. Keep this isolated writer local to the new overlay.
Quaternion curves retain the native packed representation and event ownership.
"""
import copy,struct,math
from s3py.io import StreamWriter,StreamPtr
from s3py.animation import CurveDataInfo,CurveType,CurveDataType

class PreciseObjectClip:
    def __init__(self,clip):self.__dict__.update(clip.__dict__)
    def write(self,stream,resources=None):
        s=StreamWriter(stream);curves=[];floats=[];lookup={}
        def indexed(value):
            if not math.isfinite(value):raise ValueError('Non-finite object position')
            raw=struct.pack('<f',abs(value))
            if raw not in lookup:
                if len(floats)>=65536:raise ValueError('Native indexed float table exceeds ushort range')
                lookup[raw]=len(floats);floats.append(struct.unpack('<f',raw)[0])
            return lookup[raw]
        for track in self.tracks:
            for curve in track:
                cdi=CurveDataInfo();cdi.frame_count=len(curve.frames);cdi.flags=copy.copy(curve.flags)
                cdi.flags.static=False;cdi.type=curve.type;cdi.track_key=track.track_key
                if curve.type==CurveType.POSITION:
                    # Native movement-rule type 0x0103: curve=position,
                    # unquantized indexed floats. Packed positions use 0x0112.
                    cdi.flags.type=CurveDataType.VECTOR3_INDEXED;cdi.flags.unknown=0;cdi.offset=0.;cdi.scale=1.
                    for frame in curve.frames:
                        for value in frame.data:indexed(value)
                else:cdi.process_frames(curve.frames)
                curves.append((cdi,curve.frames))
        s.chars('_pilC3S_');s.u32(self.version);s.u32(self.unknown1);s.f32(self.frame_duration);s.u16(self.max_frame_count);s.u16(self.unknown2)
        s.u32(len(curves));s.u32(len(floats));curve_ptr=StreamPtr.begin_write(s);frame_ptr=StreamPtr.begin_write(s);name_ptr=StreamPtr.begin_write(s);source_ptr=StreamPtr.begin_write(s)
        curve_ptr.end()
        for cdi,frames in curves:cdi.write(stream)
        name_ptr.end();s.zs(self.name);source_ptr.end();s.zs(self.source_file_name)
        frame_ptr.end()
        for value in floats:s.f32(value)
        for cdi,frames in curves:
            cdi.frame_data_ptr.end()
            for frame in frames:
                if cdi.flags.type==CurveDataType.VECTOR3_INDEXED:
                    flags=frame.flags<<4
                    for axis,value in enumerate(frame.data):
                        if value<0:flags|=1<<axis
                    s.u16(frame.frame_index);s.u16(flags)
                    for value in frame.data:s.u16(indexed(value))
                else:frame.write(stream,cdi,[])
        return self
