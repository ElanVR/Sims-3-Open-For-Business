using System;
using System.Collections.Generic;
using System.IO;
using s3pi.Interfaces;
using s3pi.Settings;

namespace s3pi.GenericRCOLResource;

public class RSLT : ARCOLBlock
{
	public class SlotOffset : AHandlerElement, IEquatable<SlotOffset>
	{
		private const int recommendedApiVersion = 1;

		private int slotIndex = -1;

		private Vertex position;

		private Vertex rotation;

		public override int RecommendedApiVersion => 1;

		public override List<string> ContentFields => AApiVersionedFields.GetContentFields(requestedApiVersion, GetType());

		public int SlotIndex
		{
			get
			{
				return slotIndex;
			}
			set
			{
				if (slotIndex != value)
				{
					slotIndex = value;
					OnElementChanged();
				}
			}
		}

		public Vertex Position
		{
			get
			{
				return position;
			}
			set
			{
				if (position != value)
				{
					position = value;
					OnElementChanged();
				}
			}
		}

		public Vertex Rotation
		{
			get
			{
				return rotation;
			}
			set
			{
				if (rotation != value)
				{
					rotation = value;
					OnElementChanged();
				}
			}
		}

		public string Value => ValueBuilder;

		public SlotOffset(int APIversion, EventHandler handler)
			: this(APIversion, handler, -1, new Vertex(0, null), new Vertex(0, null))
		{
		}

		public SlotOffset(int APIversion, EventHandler handler, SlotOffset basis)
			: this(APIversion, handler, basis.slotIndex, basis.position, basis.rotation)
		{
		}

		public SlotOffset(int APIversion, EventHandler handler, int slotIndex, Vertex position, Vertex rotation)
			: base(APIversion, handler)
		{
			this.slotIndex = slotIndex;
			this.position = new Vertex(requestedApiVersion, handler, position);
			this.rotation = new Vertex(requestedApiVersion, handler, rotation);
		}

		public SlotOffset(int APIversion, EventHandler handler, Stream s)
			: base(APIversion, handler)
		{
			Parse(s);
		}

		private void Parse(Stream s)
		{
			BinaryReader binaryReader = new BinaryReader(s);
			slotIndex = binaryReader.ReadInt32();
			position = new Vertex(requestedApiVersion, handler, s);
			rotation = new Vertex(requestedApiVersion, handler, s);
		}

		internal void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			binaryWriter.Write(slotIndex);
			if (position == null)
			{
				position = new Vertex(requestedApiVersion, handler);
			}
			position.UnParse(s);
			if (rotation == null)
			{
				rotation = new Vertex(requestedApiVersion, handler);
			}
			rotation.UnParse(s);
		}

		public bool Equals(SlotOffset other)
		{
			if (slotIndex == other.slotIndex && position == other.position)
			{
				return rotation == other.rotation;
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is SlotOffset))
			{
				return false;
			}
			return Equals(obj as SlotOffset);
		}

		public override int GetHashCode()
		{
			return slotIndex.GetHashCode() ^ position.GetHashCode() ^ rotation.GetHashCode();
		}
	}

	public class SlotOffsetList : DependentList<SlotOffset>
	{
		public SlotOffsetList(EventHandler handler)
			: base(handler, -1L)
		{
		}

		public SlotOffsetList(EventHandler handler, Stream s)
			: base((EventHandler)null, -1L)
		{
			elementHandler = handler;
			Parse(s);
			base.handler = handler;
		}

		public SlotOffsetList(EventHandler handler, IEnumerable<SlotOffset> lsf)
			: base(handler, lsf, -1L)
		{
		}

		protected override SlotOffset CreateElement(Stream s)
		{
			return new SlotOffset(0, elementHandler, s);
		}

		protected override void WriteElement(Stream s, SlotOffset element)
		{
			element.UnParse(s);
		}

		public override void Add()
		{
			if (Count < MaxSize)
			{
				base.Add();
			}
		}
	}

	public class TransformElement : AHandlerElement, IEquatable<TransformElement>
	{
		private const int recommendedApiVersion = 1;

		private float rot1;

		private float rot2;

		private float rot3;

		private float pos;

		public override int RecommendedApiVersion => 1;

		public override List<string> ContentFields => AApiVersionedFields.GetContentFields(requestedApiVersion, GetType());

		[ElementPriority(1)]
		public float Rot1
		{
			get
			{
				return rot1;
			}
			set
			{
				if (rot1 != value)
				{
					rot1 = value;
					OnElementChanged();
				}
			}
		}

		[ElementPriority(2)]
		public float Rot2
		{
			get
			{
				return rot2;
			}
			set
			{
				if (rot2 != value)
				{
					rot2 = value;
					OnElementChanged();
				}
			}
		}

		[ElementPriority(3)]
		public float Rot3
		{
			get
			{
				return rot3;
			}
			set
			{
				if (rot3 != value)
				{
					rot3 = value;
					OnElementChanged();
				}
			}
		}

		[ElementPriority(4)]
		public float Pos
		{
			get
			{
				return pos;
			}
			set
			{
				if (pos != value)
				{
					pos = value;
					OnElementChanged();
				}
			}
		}

		public virtual string Value => $"Rot1: {rot1}; Rot2: {rot2}; Rot3: {rot3}; Pos: {pos}";

		public TransformElement(int APIversion, EventHandler handler)
			: base(APIversion, handler)
		{
		}

		public TransformElement(int APIversion, EventHandler handler, TransformElement basis)
			: this(APIversion, handler, basis.rot1, basis.rot2, basis.rot3, basis.pos)
		{
		}

		public TransformElement(int APIversion, EventHandler handler, float rot1, float rot2, float rot3, float pos)
			: base(APIversion, handler)
		{
			this.rot1 = rot1;
			this.rot2 = rot2;
			this.rot3 = rot3;
			this.pos = pos;
		}

		public TransformElement(int APIversion, EventHandler handler, Stream s)
			: base(APIversion, handler)
		{
			Parse(s);
		}

		private void Parse(Stream s)
		{
			BinaryReader binaryReader = new BinaryReader(s);
			rot1 = binaryReader.ReadSingle();
			rot2 = binaryReader.ReadSingle();
			rot3 = binaryReader.ReadSingle();
			pos = binaryReader.ReadSingle();
		}

		internal void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			binaryWriter.Write(rot1);
			binaryWriter.Write(rot2);
			binaryWriter.Write(rot3);
			binaryWriter.Write(pos);
		}

		public bool Equals(TransformElement other)
		{
			if (rot1 == other.rot1 && rot2 == other.rot2 && rot3 == other.rot3)
			{
				return pos == other.pos;
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is TransformElement))
			{
				return false;
			}
			return Equals(obj as TransformElement);
		}

		public override int GetHashCode()
		{
			return rot1.GetHashCode() ^ rot2.GetHashCode() ^ rot3.GetHashCode() ^ pos.GetHashCode();
		}
	}

	public class Part : AHandlerElement, IEquatable<Part>
	{
		private const int recommendedApiVersion = 1;

		protected uint slotName;

		protected uint boneName;

		private TransformElement tX;

		private TransformElement tY;

		private TransformElement tZ;

		public override int RecommendedApiVersion => 1;

		public override List<string> ContentFields => AApiVersionedFields.GetContentFields(requestedApiVersion, GetType());

		[ElementPriority(1)]
		public uint SlotName
		{
			get
			{
				return slotName;
			}
			set
			{
				if (slotName != value)
				{
					slotName = value;
					OnElementChanged();
				}
			}
		}

		[ElementPriority(2)]
		public uint BoneName
		{
			get
			{
				return boneName;
			}
			set
			{
				if (boneName != value)
				{
					boneName = value;
					OnElementChanged();
				}
			}
		}

		[ElementPriority(4)]
		public TransformElement X
		{
			get
			{
				return tX;
			}
			set
			{
				if (tX != value)
				{
					tX = new TransformElement(requestedApiVersion, handler, value);
					OnElementChanged();
				}
			}
		}

		[ElementPriority(5)]
		public TransformElement Y
		{
			get
			{
				return tY;
			}
			set
			{
				if (tY != value)
				{
					tY = new TransformElement(requestedApiVersion, handler, value);
					OnElementChanged();
				}
			}
		}

		[ElementPriority(6)]
		public TransformElement Z
		{
			get
			{
				return tZ;
			}
			set
			{
				if (tZ != value)
				{
					tZ = new TransformElement(requestedApiVersion, handler, value);
					OnElementChanged();
				}
			}
		}

		public virtual string Value => ValueBuilder;

		public Part(int APIversion, EventHandler handler)
			: base(APIversion, handler)
		{
			tX = new TransformElement(requestedApiVersion, handler);
			tY = new TransformElement(requestedApiVersion, handler);
			tZ = new TransformElement(requestedApiVersion, handler);
		}

		public Part(int APIversion, EventHandler handler, Part basis)
			: this(APIversion, handler, basis.slotName, basis.boneName, basis.tX, basis.tY, basis.tZ)
		{
		}

		public Part(int APIversion, EventHandler handler, uint slotName, uint boneName, TransformElement tX, TransformElement tY, TransformElement tZ)
			: base(APIversion, handler)
		{
			this.slotName = slotName;
			this.boneName = boneName;
			this.tX = new TransformElement(requestedApiVersion, handler, tX);
			this.tY = new TransformElement(requestedApiVersion, handler, tY);
			this.tZ = new TransformElement(requestedApiVersion, handler, tZ);
		}

		public bool Equals(Part other)
		{
			if (slotName.Equals(other.slotName) && boneName.Equals(other.boneName) && tX.Equals(other.tX) && tY.Equals(other.tY))
			{
				return tZ.Equals(other.tZ);
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is Part))
			{
				return false;
			}
			return Equals(obj as Part);
		}

		public override int GetHashCode()
		{
			return slotName.GetHashCode() ^ boneName.GetHashCode() ^ tX.GetHashCode() ^ tY.GetHashCode() ^ tZ.GetHashCode();
		}
	}

	public class PartList : DependentList<Part>
	{
		public PartList(EventHandler handler)
			: base(handler, -1L)
		{
		}

		public PartList(EventHandler handler, Stream s, int count)
			: base((EventHandler)null, -1L)
		{
			elementHandler = handler;
			Parse(s, count);
			base.handler = handler;
		}

		public PartList(EventHandler handler, IEnumerable<Part> lsb)
			: base(handler, lsb, -1L)
		{
		}

		protected void Parse(Stream s, int count)
		{
			uint[] array = new uint[count];
			uint[] array2 = new uint[count];
			BinaryReader binaryReader = new BinaryReader(s);
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = binaryReader.ReadUInt32();
			}
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j] = binaryReader.ReadUInt32();
			}
			for (int k = 0; k < count; k++)
			{
				Add(new Part(0, elementHandler, array[k], array2[k], new TransformElement(0, elementHandler, s), new TransformElement(0, elementHandler, s), new TransformElement(0, elementHandler, s)));
			}
		}

		public override void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			for (int i = 0; i < Count; i++)
			{
				binaryWriter.Write(this[i].SlotName);
			}
			for (int j = 0; j < Count; j++)
			{
				binaryWriter.Write(this[j].BoneName);
			}
			for (int k = 0; k < Count; k++)
			{
				if (this[k].X == null)
				{
					this[k].X = new TransformElement(0, handler);
				}
				this[k].X.UnParse(s);
				if (this[k].Y == null)
				{
					this[k].Y = new TransformElement(0, handler);
				}
				this[k].Y.UnParse(s);
				if (this[k].Z == null)
				{
					this[k].Z = new TransformElement(0, handler);
				}
				this[k].Z.UnParse(s);
			}
		}

		protected override Part CreateElement(Stream s)
		{
			throw new NotImplementedException();
		}

		protected override void WriteElement(Stream s, Part element)
		{
			throw new NotImplementedException();
		}
	}

	[Flags]
	public enum SlotPlacement : uint
	{
		None = 1u,
		Small = 8u,
		Medium = 0x10u,
		Large = 0x20u,
		Sim = 0x100u,
		Chair = 0x200u,
		CounterSink = 0x400u,
		EndTable = 0x800u,
		Stool = 0x1000u,
		CounterAppliance = 0x2000u,
		Functional = 0x40000u,
		Decorative = 0x80000u,
		Upgrade = 0x1000000u,
		Vertical = 0x2000000u,
		PlacementOnly = 0x4000000u,
		CardinalRotation = 0x10000000u,
		FullRotation = 0x20000000u,
		AlwaysUp = 0x40000000u
	}

	public class SlottedPart : Part, IEquatable<SlottedPart>
	{
		private SlotPlacement slotPlacementFlags;

		[ElementPriority(3)]
		public SlotPlacement SlotPlacementFlags
		{
			get
			{
				return slotPlacementFlags;
			}
			set
			{
				if (slotPlacementFlags != value)
				{
					slotPlacementFlags = value;
					OnElementChanged();
				}
			}
		}

		public SlottedPart(int APIversion, EventHandler handler)
			: base(APIversion, handler)
		{
		}

		public SlottedPart(int APIversion, EventHandler handler, SlottedPart basis)
			: base(APIversion, handler, basis)
		{
			slotPlacementFlags = basis.slotPlacementFlags;
		}

		public SlottedPart(int APIversion, EventHandler handler, uint slotName, uint boneName, SlotPlacement slotPlacementFlags, TransformElement tX, TransformElement tY, TransformElement tZ)
			: base(APIversion, handler, slotName, boneName, tX, tY, tZ)
		{
			this.slotPlacementFlags = slotPlacementFlags;
		}

		public bool Equals(SlottedPart other)
		{
			if (Equals((Part)other))
			{
				return slotPlacementFlags.Equals(other.slotPlacementFlags);
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is SlottedPart))
			{
				return false;
			}
			return Equals(obj as SlottedPart);
		}

		public override int GetHashCode()
		{
			return base.GetHashCode() ^ slotPlacementFlags.GetHashCode();
		}
	}

	public class SlottedPartList : DependentList<SlottedPart>
	{
		public SlottedPartList(EventHandler handler)
			: base(handler, -1L)
		{
		}

		public SlottedPartList(EventHandler handler, Stream s, int count)
			: base((EventHandler)null, -1L)
		{
			elementHandler = handler;
			Parse(s, count);
			base.handler = handler;
		}

		public SlottedPartList(EventHandler handler, IEnumerable<SlottedPart> lsbp)
			: base(handler, lsbp, -1L)
		{
		}

		protected void Parse(Stream s, int count)
		{
			uint[] array = new uint[count];
			uint[] array2 = new uint[count];
			uint[] array3 = new uint[count];
			BinaryReader binaryReader = new BinaryReader(s);
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = binaryReader.ReadUInt32();
			}
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j] = binaryReader.ReadUInt32();
			}
			for (int k = 0; k < array3.Length; k++)
			{
				array3[k] = binaryReader.ReadUInt32();
			}
			for (int l = 0; l < count; l++)
			{
				Add(new SlottedPart(0, elementHandler, array[l], array2[l], (SlotPlacement)array3[l], new TransformElement(0, elementHandler, s), new TransformElement(0, elementHandler, s), new TransformElement(0, elementHandler, s)));
			}
		}

		public override void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			for (int i = 0; i < Count; i++)
			{
				binaryWriter.Write(this[i].SlotName);
			}
			for (int j = 0; j < Count; j++)
			{
				binaryWriter.Write(this[j].BoneName);
			}
			for (int k = 0; k < Count; k++)
			{
				binaryWriter.Write((uint)this[k].SlotPlacementFlags);
			}
			for (int l = 0; l < Count; l++)
			{
				if (this[l].X == null)
				{
					this[l].X = new TransformElement(0, handler);
				}
				this[l].X.UnParse(s);
				if (this[l].Y == null)
				{
					this[l].Y = new TransformElement(0, handler);
				}
				this[l].Y.UnParse(s);
				if (this[l].Z == null)
				{
					this[l].Z = new TransformElement(0, handler);
				}
				this[l].Z.UnParse(s);
			}
		}

		protected override SlottedPart CreateElement(Stream s)
		{
			throw new NotImplementedException();
		}

		protected override void WriteElement(Stream s, SlottedPart element)
		{
			throw new NotImplementedException();
		}
	}

	public class ConeElement : AHandlerElement, IEquatable<ConeElement>
	{
		private const int recommendedApiVersion = 1;

		private float radius;

		private float angle;

		public override int RecommendedApiVersion => 1;

		public override List<string> ContentFields => AApiVersionedFields.GetContentFields(requestedApiVersion, GetType());

		public ConeElement(int APIversion, EventHandler handler)
			: base(APIversion, handler)
		{
		}

		public ConeElement(int APIversion, EventHandler handler, ConeElement basis)
			: this(APIversion, handler, basis.radius, basis.angle)
		{
		}

		public ConeElement(int APIversion, EventHandler handler, float radius, float angle)
			: base(APIversion, handler)
		{
			this.radius = radius;
			this.angle = angle;
		}

		public ConeElement(int APIversion, EventHandler handler, Stream s)
			: base(APIversion, handler)
		{
			Parse(s);
		}

		private void Parse(Stream s)
		{
			BinaryReader binaryReader = new BinaryReader(s);
			radius = binaryReader.ReadSingle();
			angle = binaryReader.ReadSingle();
		}

		internal void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			binaryWriter.Write(radius);
			binaryWriter.Write(angle);
		}

		public bool Equals(ConeElement other)
		{
			if (angle.Equals(other.angle))
			{
				return radius.Equals(other.radius);
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is Part))
			{
				return false;
			}
			return Equals(obj as Part);
		}

		public override int GetHashCode()
		{
			return angle.GetHashCode() ^ radius.GetHashCode();
		}
	}

	public class ConePart : AHandlerElement, IEquatable<ConePart>
	{
		private const int recommendedApiVersion = 1;

		protected uint slotName;

		protected uint boneName;

		private TransformElement tX;

		private TransformElement tY;

		private TransformElement tZ;

		private ConeElement cone;

		public override int RecommendedApiVersion => 1;

		public override List<string> ContentFields => AApiVersionedFields.GetContentFields(requestedApiVersion, GetType());

		[ElementPriority(1)]
		public uint SlotName
		{
			get
			{
				return slotName;
			}
			set
			{
				if (slotName != value)
				{
					slotName = value;
					OnElementChanged();
				}
			}
		}

		[ElementPriority(2)]
		public uint BoneName
		{
			get
			{
				return boneName;
			}
			set
			{
				if (boneName != value)
				{
					boneName = value;
					OnElementChanged();
				}
			}
		}

		[ElementPriority(4)]
		public TransformElement X
		{
			get
			{
				return tX;
			}
			set
			{
				if (tX != value)
				{
					tX = new TransformElement(requestedApiVersion, handler, value);
					OnElementChanged();
				}
			}
		}

		[ElementPriority(5)]
		public TransformElement Y
		{
			get
			{
				return tY;
			}
			set
			{
				if (tY != value)
				{
					tY = new TransformElement(requestedApiVersion, handler, value);
					OnElementChanged();
				}
			}
		}

		[ElementPriority(6)]
		public TransformElement Z
		{
			get
			{
				return tZ;
			}
			set
			{
				if (tZ != value)
				{
					tZ = new TransformElement(requestedApiVersion, handler, value);
					OnElementChanged();
				}
			}
		}

		[ElementPriority(7)]
		public ConeElement Cone
		{
			get
			{
				return cone;
			}
			set
			{
				if (cone != value)
				{
					cone = new ConeElement(requestedApiVersion, handler, value);
					OnElementChanged();
				}
			}
		}

		public virtual string Value => ValueBuilder;

		public ConePart(int APIversion, EventHandler handler)
			: base(APIversion, handler)
		{
			tX = new TransformElement(requestedApiVersion, handler);
			tY = new TransformElement(requestedApiVersion, handler);
			tZ = new TransformElement(requestedApiVersion, handler);
		}

		public ConePart(int APIversion, EventHandler handler, ConePart basis)
			: this(APIversion, handler, basis.slotName, basis.boneName, basis.tX, basis.tY, basis.tZ, basis.cone)
		{
		}

		public ConePart(int APIversion, EventHandler handler, uint slotName, uint boneName, TransformElement tX, TransformElement tY, TransformElement tZ, ConeElement cone)
			: base(APIversion, handler)
		{
			this.slotName = slotName;
			this.boneName = boneName;
			this.tX = new TransformElement(requestedApiVersion, handler, tX);
			this.tY = new TransformElement(requestedApiVersion, handler, tY);
			this.tZ = new TransformElement(requestedApiVersion, handler, tZ);
			this.cone = new ConeElement(requestedApiVersion, handler, cone);
		}

		public bool Equals(ConePart other)
		{
			if (slotName.Equals(other.slotName) && boneName.Equals(other.boneName) && tX.Equals(other.tX) && tY.Equals(other.tY) && tZ.Equals(other.tZ))
			{
				return cone.Equals(other.cone);
			}
			return false;
		}

		public override bool Equals(object obj)
		{
			if (!(obj is Part))
			{
				return false;
			}
			return Equals(obj as Part);
		}

		public override int GetHashCode()
		{
			return slotName.GetHashCode() ^ boneName.GetHashCode() ^ tX.GetHashCode() ^ tY.GetHashCode() ^ tZ.GetHashCode() ^ cone.GetHashCode();
		}
	}

	public class ConePartList : DependentList<ConePart>
	{
		public ConePartList(EventHandler handler)
			: base(handler, -1L)
		{
		}

		public ConePartList(EventHandler handler, Stream s, int count)
			: base((EventHandler)null, -1L)
		{
			elementHandler = handler;
			Parse(s, count);
			base.handler = handler;
		}

		public ConePartList(EventHandler handler, IEnumerable<ConePart> lsb)
			: base(handler, lsb, -1L)
		{
		}

		protected void Parse(Stream s, int count)
		{
			uint[] array = new uint[count];
			uint[] array2 = new uint[count];
			TransformElement[][] array3 = new TransformElement[count][];
			ConeElement[] array4 = new ConeElement[count];
			BinaryReader binaryReader = new BinaryReader(s);
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = binaryReader.ReadUInt32();
			}
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j] = binaryReader.ReadUInt32();
			}
			for (int k = 0; k < array3.Length; k++)
			{
				array3[k] = new TransformElement[3];
				array3[k][0] = new TransformElement(0, elementHandler, s);
				array3[k][1] = new TransformElement(0, elementHandler, s);
				array3[k][2] = new TransformElement(0, elementHandler, s);
			}
			for (int l = 0; l < array4.Length; l++)
			{
				array4[l] = new ConeElement(0, elementHandler, s);
			}
			for (int m = 0; m < count; m++)
			{
				Add(new ConePart(0, elementHandler, array[m], array2[m], array3[m][0], array3[m][1], array3[m][2], array4[m]));
			}
		}

		public override void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			for (int i = 0; i < Count; i++)
			{
				binaryWriter.Write(this[i].SlotName);
			}
			for (int j = 0; j < Count; j++)
			{
				binaryWriter.Write(this[j].BoneName);
			}
			for (int k = 0; k < Count; k++)
			{
				if (this[k].X == null)
				{
					this[k].X = new TransformElement(0, handler);
				}
				this[k].X.UnParse(s);
				if (this[k].Y == null)
				{
					this[k].Y = new TransformElement(0, handler);
				}
				this[k].Y.UnParse(s);
				if (this[k].Z == null)
				{
					this[k].Z = new TransformElement(0, handler);
				}
				this[k].Z.UnParse(s);
			}
			for (int l = 0; l < Count; l++)
			{
				if (this[l].Cone == null)
				{
					this[l].Cone = new ConeElement(0, handler);
				}
				this[l].Cone.UnParse(s);
			}
		}

		protected override ConePart CreateElement(Stream s)
		{
			throw new NotImplementedException();
		}

		protected override void WriteElement(Stream s, ConePart element)
		{
			throw new NotImplementedException();
		}
	}

	private const string TAG = "RSLT";

	private static bool checking = s3pi.Settings.Settings.Checking;

	private uint tag = (uint)AApiVersionedFields.FOURCC("RSLT");

	private uint version = 4u;

	private PartList routes;

	private SlotOffsetList routeOffsets;

	private SlottedPartList containers;

	private SlotOffsetList containerOffsets;

	private PartList effects;

	private SlotOffsetList effectOffsets;

	private PartList inverseKineticsTargets;

	private SlotOffsetList inverseKineticsTargetOffsets;

	private ConePartList cones;

	private SlotOffsetList coneOffsets;

	[ElementPriority(2)]
	public override string Tag => "RSLT";

	[ElementPriority(3)]
	public override uint ResourceType => 3540272417u;

	[ElementPriority(11)]
	public uint Version
	{
		get
		{
			return version;
		}
		set
		{
			if (version != value)
			{
				version = value;
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(12)]
	public PartList Routes
	{
		get
		{
			return routes;
		}
		set
		{
			if (routes != value)
			{
				routes = new PartList(handler, value);
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(13)]
	public SlotOffsetList RouteOffsets
	{
		get
		{
			return routeOffsets;
		}
		set
		{
			if (routeOffsets != value)
			{
				routeOffsets = ((value == null) ? null : new SlotOffsetList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(14)]
	public SlottedPartList Containers
	{
		get
		{
			return containers;
		}
		set
		{
			if (containers != value)
			{
				containers = ((value == null) ? null : new SlottedPartList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(15)]
	public SlotOffsetList ContainerOffsets
	{
		get
		{
			return containerOffsets;
		}
		set
		{
			if (containerOffsets != value)
			{
				containerOffsets = ((value == null) ? null : new SlotOffsetList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(16)]
	public PartList Effects
	{
		get
		{
			return effects;
		}
		set
		{
			if (effects != value)
			{
				effects = ((value == null) ? null : new PartList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(17)]
	public SlotOffsetList EffectOffsets
	{
		get
		{
			return effectOffsets;
		}
		set
		{
			if (effectOffsets != value)
			{
				effectOffsets = ((value == null) ? null : new SlotOffsetList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(18)]
	public PartList InverseKineticsTargets
	{
		get
		{
			return inverseKineticsTargets;
		}
		set
		{
			if (inverseKineticsTargets != value)
			{
				inverseKineticsTargets = ((value == null) ? null : new PartList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(19)]
	public SlotOffsetList InverseKineticsTargetOffsets
	{
		get
		{
			return inverseKineticsTargetOffsets;
		}
		set
		{
			if (inverseKineticsTargetOffsets != value)
			{
				inverseKineticsTargetOffsets = ((value == null) ? null : new SlotOffsetList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(20)]
	public ConePartList Cones
	{
		get
		{
			return cones;
		}
		set
		{
			if (cones != value)
			{
				cones = ((value == null) ? null : new ConePartList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(21)]
	public SlotOffsetList ConeOffsets
	{
		get
		{
			return coneOffsets;
		}
		set
		{
			if (coneOffsets != value)
			{
				coneOffsets = ((value == null) ? null : new SlotOffsetList(handler, value));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	public string Value => ValueBuilder;

	public RSLT(int APIversion, EventHandler handler)
		: base(APIversion, handler, null)
	{
	}

	public RSLT(int APIversion, EventHandler handler, Stream s)
		: base(APIversion, handler, s)
	{
	}

	public RSLT(int APIversion, EventHandler handler, RSLT basis)
		: base(APIversion, handler, null)
	{
		version = basis.version;
		routes = new PartList(handler, basis.routes);
		routeOffsets = ((basis.routeOffsets == null) ? null : new SlotOffsetList(handler, basis.routeOffsets));
		containers = ((basis.containers == null) ? null : new SlottedPartList(handler, basis.containers));
		containerOffsets = ((basis.containerOffsets == null) ? null : new SlotOffsetList(handler, basis.containerOffsets));
		effects = ((basis.effects == null) ? null : new PartList(handler, basis.effects));
		effectOffsets = ((basis.effectOffsets == null) ? null : new SlotOffsetList(handler, basis.effectOffsets));
		inverseKineticsTargets = ((basis.inverseKineticsTargets == null) ? null : new PartList(handler, basis.inverseKineticsTargets));
		inverseKineticsTargetOffsets = ((basis.inverseKineticsTargetOffsets == null) ? null : new SlotOffsetList(handler, basis.inverseKineticsTargetOffsets));
	}

	protected override void Parse(Stream s)
	{
		BinaryReader binaryReader = new BinaryReader(s);
		tag = binaryReader.ReadUInt32();
		if (checking && tag != (uint)AApiVersionedFields.FOURCC("RSLT"))
		{
			throw new InvalidDataException(string.Format("Invalid Tag read: '{0}'; expected: '{1}'; at 0x{2:X8}", AApiVersionedFields.FOURCC(tag), "RSLT", s.Position));
		}
		version = binaryReader.ReadUInt32();
		int num = binaryReader.ReadInt32();
		int num2 = binaryReader.ReadInt32();
		int num3 = binaryReader.ReadInt32();
		int num4 = binaryReader.ReadInt32();
		int num5 = binaryReader.ReadInt32();
		if (checking && num5 != 0)
		{
			throw new InvalidDataException($"Expected zero, read 0x{num5:X8} at 0x{s.Position:X8}");
		}
		routes = new PartList(handler, s, num);
		if (num == 0)
		{
			routeOffsets = new SlotOffsetList(handler);
		}
		else
		{
			routeOffsets = new SlotOffsetList(handler, s);
		}
		containers = new SlottedPartList(handler, s, num2);
		if (num2 == 0)
		{
			containerOffsets = new SlotOffsetList(handler);
		}
		else
		{
			containerOffsets = new SlotOffsetList(handler, s);
		}
		effects = new PartList(handler, s, num3);
		if (num3 == 0)
		{
			effectOffsets = new SlotOffsetList(handler);
		}
		else
		{
			effectOffsets = new SlotOffsetList(handler, s);
		}
		inverseKineticsTargets = new PartList(handler, s, num4);
		if (num4 == 0)
		{
			inverseKineticsTargetOffsets = new SlotOffsetList(handler);
		}
		else
		{
			inverseKineticsTargetOffsets = new SlotOffsetList(handler, s);
		}
		cones = new ConePartList(handler, s, num5);
		if (num5 == 0)
		{
			coneOffsets = new SlotOffsetList(handler);
		}
		else
		{
			coneOffsets = new SlotOffsetList(handler, s);
		}
	}

	public override Stream UnParse()
	{
		MemoryStream memoryStream = new MemoryStream();
		BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(tag);
		binaryWriter.Write(version);
		if (routes == null)
		{
			routes = new PartList(handler);
		}
		binaryWriter.Write(routes.Count);
		if (containers == null)
		{
			containers = new SlottedPartList(handler);
		}
		binaryWriter.Write(containers.Count);
		if (effects == null)
		{
			effects = new PartList(handler);
		}
		binaryWriter.Write(effects.Count);
		if (inverseKineticsTargets == null)
		{
			inverseKineticsTargets = new PartList(handler);
		}
		binaryWriter.Write(inverseKineticsTargets.Count);
		if (cones == null)
		{
			cones = new ConePartList(handler);
		}
		binaryWriter.Write(cones.Count);
		routes.UnParse(memoryStream);
		if (routes.Count > 0)
		{
			routeOffsets.UnParse(memoryStream);
		}
		containers.UnParse(memoryStream);
		if (containers.Count > 0)
		{
			containerOffsets.UnParse(memoryStream);
		}
		effects.UnParse(memoryStream);
		if (effects.Count > 0)
		{
			effectOffsets.UnParse(memoryStream);
		}
		inverseKineticsTargets.UnParse(memoryStream);
		if (inverseKineticsTargets.Count > 0)
		{
			inverseKineticsTargetOffsets.UnParse(memoryStream);
		}
		cones.UnParse(memoryStream);
		if (cones.Count > 0)
		{
			coneOffsets.UnParse(memoryStream);
		}
		return memoryStream;
	}
}
