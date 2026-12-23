using System;
using System.Collections.Generic;
using System.IO;
using s3pi.Interfaces;
using s3pi.Settings;

namespace s3pi.GenericRCOLResource;

public class VPXY : ARCOLBlock
{
	public abstract class Entry : AHandlerElement, IEquatable<Entry>
	{
		private const int recommendedApiVersion = 1;

		public abstract DependentList<TGIBlock> ParentTGIBlocks { get; set; }

		public override int RecommendedApiVersion => 1;

		public override List<string> ContentFields
		{
			get
			{
				List<string> contentFields = AApiVersionedFields.GetContentFields(requestedApiVersion, GetType());
				contentFields.Remove("ParentTGIBlocks");
				return contentFields;
			}
		}

		public virtual string Value => ValueBuilder;

		protected Entry(int APIversion, EventHandler handler)
			: base(APIversion, handler)
		{
		}

		public static Entry CreateEntry(int APIversion, EventHandler handler, Stream s, DependentList<TGIBlock> ParentTGIBlocks)
		{
			BinaryReader binaryReader = new BinaryReader(s);
			byte b = binaryReader.ReadByte();
			return b switch
			{
				0 => (Entry)new Entry00(APIversion, handler, 0, binaryReader.ReadByte(), s, ParentTGIBlocks), 
				1 => new Entry01(APIversion, handler, 1, binaryReader.ReadInt32(), ParentTGIBlocks), 
				_ => throw new InvalidDataException($"Unknown EntryType 0x{b:X2} at 0x{s.Position:X8}"), 
			};
		}

		internal abstract void UnParse(Stream s);

		public abstract bool Equals(Entry other);

		public override bool Equals(object obj)
		{
			if (!(obj is Entry))
			{
				return false;
			}
			return Equals(obj as Entry);
		}

		public abstract override int GetHashCode();
	}

	public class Entry00 : Entry
	{
		private DependentList<TGIBlock> _ParentTGIBlocks;

		private byte entryID;

		private Int32IndexList tgiIndexes;

		public override DependentList<TGIBlock> ParentTGIBlocks
		{
			get
			{
				return _ParentTGIBlocks;
			}
			set
			{
				if (_ParentTGIBlocks != value)
				{
					_ParentTGIBlocks = value;
					if (tgiIndexes != null)
					{
						tgiIndexes.ParentTGIBlocks = _ParentTGIBlocks;
					}
				}
			}
		}

		public byte EntryID
		{
			get
			{
				return entryID;
			}
			set
			{
				if (entryID != value)
				{
					entryID = value;
					OnElementChanged();
				}
			}
		}

		public Int32IndexList TGIIndexes
		{
			get
			{
				return tgiIndexes;
			}
			set
			{
				if (tgiIndexes != value)
				{
					tgiIndexes = ((value == null) ? value : new Int32IndexList(handler, value, 255L, ReadByte, WriteByte)
					{
						ParentTGIBlocks = _ParentTGIBlocks
					});
					OnElementChanged();
				}
			}
		}

		public Entry00(int APIversion, EventHandler handler, DependentList<TGIBlock> ParentTGIBlocks = null)
			: this(APIversion, handler, 0, 0, new Int32IndexList(null, -1L), ParentTGIBlocks)
		{
		}

		public Entry00(int APIversion, EventHandler handler, Entry00 basis, DependentList<TGIBlock> ParentTGIBlocks = null)
			: this(APIversion, handler, 0, basis.entryID, basis.tgiIndexes, ParentTGIBlocks ?? basis._ParentTGIBlocks)
		{
		}

		public Entry00(int APIversion, EventHandler handler, byte entryType, byte entryID, Stream s, DependentList<TGIBlock> ParentTGIBlocks = null)
			: base(APIversion, handler)
		{
			_ParentTGIBlocks = ParentTGIBlocks;
			this.entryID = entryID;
			tgiIndexes = new Int32IndexList(handler, s, 255L, ReadByte, WriteByte, _ParentTGIBlocks);
		}

		public Entry00(int APIversion, EventHandler handler, byte entryType, byte entryID, IEnumerable<int> tgiIndexes, DependentList<TGIBlock> ParentTGIBlocks = null)
			: base(APIversion, handler)
		{
			_ParentTGIBlocks = ParentTGIBlocks;
			this.entryID = entryID;
			this.tgiIndexes = new Int32IndexList(handler, tgiIndexes, 255L, ReadByte, WriteByte, _ParentTGIBlocks);
		}

		internal override void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			binaryWriter.Write((byte)0);
			binaryWriter.Write(entryID);
			if (tgiIndexes == null)
			{
				tgiIndexes = new Int32IndexList(handler, 255L, ReadByte, WriteByte);
			}
			tgiIndexes.UnParse(s);
			tgiIndexes.ParentTGIBlocks = ParentTGIBlocks;
		}

		private static int ReadByte(Stream s)
		{
			return new BinaryReader(s).ReadByte();
		}

		private static void WriteByte(Stream s, int count)
		{
			new BinaryWriter(s).Write((byte)count);
		}

		public override bool Equals(Entry other)
		{
			if (other.GetType() == GetType() && (other as Entry00).entryID == entryID)
			{
				return (other as Entry00).tgiIndexes == tgiIndexes;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return entryID.GetHashCode() ^ tgiIndexes.GetHashCode();
		}
	}

	public class Entry01 : Entry
	{
		private int tgiIndex;

		public override DependentList<TGIBlock> ParentTGIBlocks { get; set; }

		[TGIBlockListContentField("ParentTGIBlocks")]
		public int TGIIndex
		{
			get
			{
				return tgiIndex;
			}
			set
			{
				if (tgiIndex != value)
				{
					tgiIndex = value;
					if (handler != null)
					{
						handler(this, EventArgs.Empty);
					}
				}
			}
		}

		public Entry01(int APIversion, EventHandler handler, DependentList<TGIBlock> ParentTGIBlocks = null)
			: this(APIversion, handler, 1, 0, ParentTGIBlocks)
		{
		}

		public Entry01(int APIversion, EventHandler handler, Entry01 basis, DependentList<TGIBlock> ParentTGIBlocks = null)
			: this(APIversion, handler, 1, basis.tgiIndex, ParentTGIBlocks ?? basis.ParentTGIBlocks)
		{
		}

		public Entry01(int APIversion, EventHandler handler, byte entryType, int tgiIndex, DependentList<TGIBlock> ParentTGIBlocks = null)
			: base(APIversion, handler)
		{
			this.ParentTGIBlocks = ParentTGIBlocks;
			this.tgiIndex = tgiIndex;
		}

		internal override void UnParse(Stream s)
		{
			BinaryWriter binaryWriter = new BinaryWriter(s);
			binaryWriter.Write((byte)1);
			binaryWriter.Write(tgiIndex);
		}

		public override bool Equals(Entry other)
		{
			if (other.GetType() == GetType())
			{
				return (other as Entry01).tgiIndex == tgiIndex;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return tgiIndex.GetHashCode();
		}
	}

	public class EntryList : DependentList<Entry>
	{
		private DependentList<TGIBlock> _ParentTGIBlocks;

		public DependentList<TGIBlock> ParentTGIBlocks
		{
			get
			{
				return _ParentTGIBlocks;
			}
			set
			{
				if (_ParentTGIBlocks == value)
				{
					return;
				}
				_ParentTGIBlocks = value;
				using Enumerator enumerator = GetEnumerator();
				while (enumerator.MoveNext())
				{
					Entry current = enumerator.Current;
					current.ParentTGIBlocks = _ParentTGIBlocks;
				}
			}
		}

		public EntryList(EventHandler handler)
			: base(handler, 255L)
		{
		}

		public EntryList(EventHandler handler, Stream s)
			: base(handler, s, 255L)
		{
		}

		public EntryList(EventHandler handler, IEnumerable<Entry> le)
			: base(handler, le, 255L)
		{
		}

		protected override int ReadCount(Stream s)
		{
			return new BinaryReader(s).ReadByte();
		}

		protected override void WriteCount(Stream s, int count)
		{
			new BinaryWriter(s).Write((byte)count);
		}

		protected override Entry CreateElement(Stream s)
		{
			return Entry.CreateEntry(0, elementHandler, s, ParentTGIBlocks);
		}

		protected override void WriteElement(Stream s, Entry element)
		{
			element.UnParse(s);
		}

		public override void Add(Entry item)
		{
			item.ParentTGIBlocks = _ParentTGIBlocks;
			base.Add(item);
		}

		public override void Add(Type elementType)
		{
			if (elementType.IsAbstract)
			{
				throw new ArgumentException("Must pass a concrete element type.", "elementType");
			}
			if (!typeof(Entry).IsAssignableFrom(elementType))
			{
				throw new ArgumentException("The element type must belong to the generic type of the list.", "elementType");
			}
			Entry newElement = Activator.CreateInstance(elementType, 0, elementHandler, _ParentTGIBlocks) as Entry;
			base.Add(newElement);
		}
	}

	private static bool checking = s3pi.Settings.Settings.Checking;

	private uint tag = (uint)AApiVersionedFields.FOURCC("VPXY");

	private uint version = 4u;

	private EntryList entryList;

	private byte tc02 = 2;

	private BoundingBox bounds;

	private byte[] unused = new byte[4];

	private byte modular;

	private int ftptIndex;

	private TGIBlockList tgiBlockList;

	[ElementPriority(2)]
	public override string Tag => "VPXY";

	[ElementPriority(3)]
	public override uint ResourceType => 1936229617u;

	[ElementPriority(11)]
	public uint Version => version;

	[ElementPriority(12)]
	public EntryList Entries
	{
		get
		{
			return entryList;
		}
		set
		{
			if (entryList != value)
			{
				entryList = ((value == null) ? null : new EntryList(OnRCOLChanged, value)
				{
					ParentTGIBlocks = tgiBlockList
				});
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(13)]
	public byte TC02 => tc02;

	[ElementPriority(14)]
	public BoundingBox Bounds
	{
		get
		{
			return bounds;
		}
		set
		{
			if (bounds != value)
			{
				bounds = new BoundingBox(requestedApiVersion, handler, value);
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(15)]
	public byte[] Unused
	{
		get
		{
			return (byte[])unused.Clone();
		}
		set
		{
			if (value.Length != unused.Length)
			{
				throw new ArgumentLengthException("Unused", unused.Length);
			}
			if (!Extensions.Equals(unused, value))
			{
				unused = ((value == null) ? null : ((byte[])value.Clone()));
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[ElementPriority(16)]
	public bool Modular
	{
		get
		{
			return modular != 0;
		}
		set
		{
			if (Modular != value)
			{
				modular = (byte)(value ? 1u : 0u);
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	[TGIBlockListContentField("TGIBlocks")]
	[ElementPriority(17)]
	public int FTPTIndex
	{
		get
		{
			return ftptIndex;
		}
		set
		{
			if (modular == 0)
			{
				throw new InvalidOperationException();
			}
			if (ftptIndex != value)
			{
				ftptIndex = value;
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	public TGIBlockList TGIBlocks
	{
		get
		{
			return tgiBlockList;
		}
		set
		{
			if (!tgiBlockList.Equals(value))
			{
				tgiBlockList = ((value == null) ? null : new TGIBlockList(OnRCOLChanged, value, addEight: false, ignoreTgiSize: false));
				if (entryList != null)
				{
					entryList.ParentTGIBlocks = tgiBlockList;
				}
				OnRCOLChanged(this, EventArgs.Empty);
			}
		}
	}

	public string Value => ValueBuilder;

	public VPXY(int APIversion, EventHandler handler)
		: base(APIversion, handler, null)
	{
	}

	public VPXY(int APIversion, EventHandler handler, Stream s)
		: base(APIversion, handler, s)
	{
	}

	public VPXY(int APIversion, EventHandler handler, VPXY basis)
		: this(APIversion, handler, basis.version, basis.entryList, basis.tc02, basis.bounds, basis.unused, basis.modular, basis.ftptIndex, basis.tgiBlockList)
	{
	}

	public VPXY(int APIversion, EventHandler handler, uint version, IEnumerable<Entry> entryList, byte tc02, BoundingBox bounds, byte[] unused, byte modular, int ftptIndex, IEnumerable<TGIBlock> tgiBlockList)
		: base(APIversion, handler, null)
	{
		this.version = version;
		if (checking && version != 4)
		{
			throw new ArgumentException($"Invalid Version: 0x{version:X8}; expected 0x00000004");
		}
		this.entryList = ((entryList == null) ? null : new EntryList(OnRCOLChanged, entryList));
		this.tc02 = tc02;
		if (checking && tc02 != 2)
		{
			throw new ArgumentException($"Invalid TC02: 0x{tc02:X2}; expected 0x02");
		}
		this.bounds = new BoundingBox(requestedApiVersion, handler, bounds);
		this.unused = (byte[])unused.Clone();
		if (checking && unused.Length != 4)
		{
			throw new ArgumentLengthException("Unused", 4);
		}
		this.modular = modular;
		if (modular != 0)
		{
			this.ftptIndex = ftptIndex;
		}
		this.tgiBlockList = ((tgiBlockList == null) ? null : new TGIBlockList(OnRCOLChanged, tgiBlockList, addEight: false, ignoreTgiSize: false));
		if (this.entryList != null)
		{
			this.entryList.ParentTGIBlocks = this.tgiBlockList;
		}
	}

	protected override void Parse(Stream s)
	{
		BinaryReader binaryReader = new BinaryReader(s);
		tag = binaryReader.ReadUInt32();
		if (checking && tag != (uint)AApiVersionedFields.FOURCC("VPXY"))
		{
			throw new InvalidDataException($"Invalid Tag read: '{AApiVersionedFields.FOURCC(tag)}'; expected: 'VPXY'; at 0x{s.Position:X8}");
		}
		version = binaryReader.ReadUInt32();
		if (checking && version != 4)
		{
			throw new InvalidDataException($"Invalid Version read: 0x{version:X8}; expected 0x00000004; at 0x{s.Position:X8}");
		}
		long tgiPosn = binaryReader.ReadUInt32() + s.Position;
		long tgiSize = binaryReader.ReadUInt32();
		entryList = new EntryList(OnRCOLChanged, s);
		tc02 = binaryReader.ReadByte();
		if (checking && tc02 != 2)
		{
			throw new InvalidDataException($"Invalid TC02 read: 0x{tc02:X2}; expected 0x02; at 0x{s.Position:X8}");
		}
		bounds = new BoundingBox(requestedApiVersion, handler, s);
		unused = binaryReader.ReadBytes(4);
		if (checking && unused.Length != 4)
		{
			throw new EndOfStreamException($"Unused: expected 4 bytes, read {unused.Length}.");
		}
		modular = binaryReader.ReadByte();
		if (modular != 0)
		{
			ftptIndex = binaryReader.ReadInt32();
		}
		else
		{
			ftptIndex = 0;
		}
		tgiBlockList = new TGIBlockList(OnRCOLChanged, s, tgiPosn, tgiSize, addEight: false, ignoreTgiSize: true);
		entryList.ParentTGIBlocks = tgiBlockList;
	}

	public override Stream UnParse()
	{
		MemoryStream memoryStream = new MemoryStream();
		BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(tag);
		binaryWriter.Write(version);
		long position = memoryStream.Position;
		binaryWriter.Write(0u);
		binaryWriter.Write(0u);
		if (entryList == null)
		{
			entryList = new EntryList(OnRCOLChanged)
			{
				ParentTGIBlocks = tgiBlockList
			};
		}
		entryList.UnParse(memoryStream);
		binaryWriter.Write(tc02);
		if (bounds == null)
		{
			bounds = new BoundingBox(requestedApiVersion, handler);
		}
		bounds.UnParse(memoryStream);
		binaryWriter.Write(unused);
		binaryWriter.Write(modular);
		if (modular != 0)
		{
			binaryWriter.Write(ftptIndex);
		}
		if (tgiBlockList == null)
		{
			tgiBlockList = new TGIBlockList(OnRCOLChanged, addEight: false, ignoreTgiSize: false);
		}
		tgiBlockList.UnParse(memoryStream, position);
		entryList.ParentTGIBlocks = tgiBlockList;
		return memoryStream;
	}
}
