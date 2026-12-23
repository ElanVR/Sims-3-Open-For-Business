using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Metadata;

[XmlElementName("texturecompositor")]
public class TextureCompositor
{
	public enum PatternSize
	{
		Default,
		Large
	}

	public enum VarType
	{
		kVarType_Boolean,
		kVarType_Int8,
		kVarType_Int16,
		kVarType_Int32,
		kVarType_Int64,
		kVarType_UInt8,
		kVarType_UInt16,
		kVarType_UInt32,
		kVarType_UInt64,
		kVarType_Float,
		kVarType_RectFloat,
		kVarType_Vector4,
		kVarType_ResourceKey,
		kVarType_String
	}

	[XmlElementName("renderTargets")]
	public enum RenderTargets
	{
		RenderTarget_A = 35560658,
		RenderTarget_B = 35560660
	}

	[XmlElementName("renderTextures")]
	public enum RenderTextures
	{
		RenderTexture_A = 35560659,
		RenderTexture_B = 35560661
	}

	[XmlElementName("shaderModels")]
	public enum ShaderModels
	{
		SM_1_0 = 0,
		SM_1_1 = 1,
		SM_2_0 = 2,
		SM_3_0 = 3,
		SM_Highest = int.MaxValue
	}

	[XmlElementName("stepKinds")]
	public enum StepKinds
	{
		None,
		ColorFill,
		DrawImage,
		DrawFabric,
		ChannelSelect,
		HSVShift,
		SkinTone,
		HairTone,
		SetTarget,
		CASPickData,
		RemappedChannelSelect
	}

	public const uint kLowestDetailLevel = 0u;

	public const uint kHighestDetailLevel = 3u;

	public const uint kVersion = 8u;

	private ITextureStep[] mSteps = new ITextureStep[0];

	private Complate mSourceComplate;

	private Complate.TexturePart mSourceTexturePart;

	private Complate.TextureDestination mSourceTextureDest;

	private PatternSize mTargetSize;

	private CASPartFlags mPartType;

	private ResKeyTable mKeyTable;

	public uint mGroupIdFlags;

	public Complate.TextureDestination SourceTextureDest
	{
		get
		{
			return mSourceTextureDest;
		}
		set
		{
			mSourceTextureDest = value;
		}
	}

	public Complate.TexturePart SourceTexturePart
	{
		get
		{
			return mSourceTexturePart;
		}
		set
		{
			mSourceTexturePart = value;
		}
	}

	public CASPartFlags PartType
	{
		get
		{
			return mPartType;
		}
		set
		{
			mPartType = value;
		}
	}

	public PatternSize TargetSize
	{
		get
		{
			return mTargetSize;
		}
		set
		{
			mTargetSize = value;
		}
	}

	public Complate SourceComplate
	{
		get
		{
			return mSourceComplate;
		}
		set
		{
			mSourceComplate = value;
		}
	}

	public ITextureStep[] Steps
	{
		get
		{
			return mSteps;
		}
		set
		{
			mSteps = value;
		}
	}

	public void AddStep(ITextureStep step)
	{
		step.Parent = this;
		ITextureStep[] array = new ITextureStep[mSteps.Length + 1];
		Array.Copy(mSteps, array, mSteps.Length);
		array[mSteps.Length] = step;
		mSteps = array;
	}

	public void RemoveStep(ITextureStep step)
	{
		ArrayList arrayList = new ArrayList(mSteps);
		arrayList.Remove(step);
		mSteps = (ITextureStep[])arrayList.ToArray(typeof(ITextureStep));
	}

	private void WriteProperty(string name, object value, BinaryWriter writer)
	{
		uint value2 = ResourceUtils.HashString32(name);
		writer.Write(value2);
		if (value == null)
		{
			writer.Write(value: true);
			return;
		}
		writer.Write(value: false);
		ASCIIEncoding aSCIIEncoding = new ASCIIEncoding();
		Type type = value.GetType();
		switch (Type.GetTypeCode(type))
		{
		case TypeCode.Boolean:
			writer.Write((byte)0);
			writer.Write((bool)value);
			break;
		case TypeCode.Byte:
			writer.Write((byte)5);
			writer.Write((byte)value);
			break;
		case TypeCode.Char:
			writer.Write((byte)6);
			writer.Write((char)value);
			break;
		case TypeCode.Int16:
			writer.Write((byte)2);
			writer.Write((short)value);
			break;
		case TypeCode.Int32:
			writer.Write((byte)3);
			writer.Write((int)value);
			break;
		case TypeCode.Int64:
			writer.Write((byte)4);
			writer.Write((long)value);
			break;
		case TypeCode.Object:
			if (type == typeof(RectWrap))
			{
				writer.Write((byte)10);
				RectWrap rectWrap = (RectWrap)value;
				writer.Write(rectWrap.topLeft.x);
				writer.Write(rectWrap.topLeft.y);
				writer.Write(rectWrap.bottomRight.x);
				writer.Write(rectWrap.bottomRight.y);
			}
			else if (type == typeof(Vec4Wrap))
			{
				writer.Write((byte)11);
				Vec4Wrap vec4Wrap = (Vec4Wrap)value;
				writer.Write(vec4Wrap.v3.x);
				writer.Write(vec4Wrap.v3.y);
				writer.Write(vec4Wrap.v3.z);
				writer.Write(vec4Wrap.w);
			}
			else if (type == typeof(ShaderModels))
			{
				uint num = 4294901760u;
				num = (ShaderModels)value switch
				{
					ShaderModels.SM_1_0 => num | 0x100, 
					ShaderModels.SM_1_1 => num | 0x101, 
					ShaderModels.SM_2_0 => num | 0x200, 
					ShaderModels.SM_3_0 => num | 0x300, 
					_ => uint.MaxValue, 
				};
				writer.Write((byte)7);
				writer.Write(num);
			}
			else if (type == typeof(RenderTextures))
			{
				uint value3 = 0u;
				switch ((RenderTextures)value)
				{
				case RenderTextures.RenderTexture_A:
					value3 = 35560659u;
					break;
				case RenderTextures.RenderTexture_B:
					value3 = 35560661u;
					break;
				}
				writer.Write((byte)7);
				writer.Write(value3);
			}
			else if (type == typeof(RenderTargets))
			{
				uint value4 = 0u;
				switch ((RenderTargets)value)
				{
				case RenderTargets.RenderTarget_A:
					value4 = 35560658u;
					break;
				case RenderTargets.RenderTarget_B:
					value4 = 35560660u;
					break;
				}
				writer.Write((byte)7);
				writer.Write(value4);
			}
			else if (type == typeof(StepKinds))
			{
				uint value5 = (uint)value;
				writer.Write((byte)7);
				writer.Write(value5);
			}
			else if (type == typeof(DrawableTextureStep.ColorWrite))
			{
				uint value6 = (uint)value;
				writer.Write((byte)7);
				writer.Write(value6);
			}
			else if (type == typeof(DrawableTextureStep.BlendFactor))
			{
				uint value7 = (uint)value;
				writer.Write((byte)7);
				writer.Write(value7);
			}
			else if (type == typeof(ResourceKey))
			{
				ResourceKey newKey = (ResourceKey)value;
				writer.Write((byte)12);
				writer.Write((byte)mKeyTable.AddKey(newKey));
			}
			break;
		case TypeCode.SByte:
			writer.Write((byte)1);
			writer.Write((sbyte)value);
			break;
		case TypeCode.Single:
			writer.Write((byte)9);
			writer.Write((float)value);
			break;
		case TypeCode.String:
		{
			int byteCount = aSCIIEncoding.GetByteCount((string)value);
			writer.Write((byte)13);
			writer.Write((ushort)byteCount);
			if (byteCount > 0)
			{
				byte[] bytes = aSCIIEncoding.GetBytes((string)value);
				writer.Write(bytes);
			}
			break;
		}
		case TypeCode.UInt16:
			writer.Write((byte)6);
			writer.Write((ushort)value);
			break;
		case TypeCode.UInt32:
			writer.Write((byte)7);
			writer.Write((uint)value);
			break;
		case TypeCode.UInt64:
			writer.Write((byte)8);
			writer.Write((ulong)value);
			break;
		case TypeCode.DBNull:
		case TypeCode.Double:
		case TypeCode.Decimal:
		case TypeCode.DateTime:
		case (TypeCode)17:
			break;
		}
	}

	public ArrayList GetDependencyList()
	{
		return GetDependencyList(this);
	}

	private static ArrayList GetDependencyList(TextureCompositor obj)
	{
		throw new NotImplementedException("Not supported in Mono");
	}

	public ArrayList GetAssetResourceNameList()
	{
		return new ArrayList();
	}

	public byte[] ExportData(Dictionary<ResourceKey, TextureCompositor> embeddedPatterns, ResKeyTable table, ISKUUtils skuUtils)
	{
		MemoryStream memoryStream = new MemoryStream();
		BinaryWriter binaryWriter = new BinaryWriter(memoryStream);
		mKeyTable = ((table == null) ? new ResKeyTable() : table);
		bool flag = mKeyTable != table;
		if (embeddedPatterns != null)
		{
			binaryWriter.Write((byte)embeddedPatterns.Count);
			foreach (KeyValuePair<ResourceKey, TextureCompositor> embeddedPattern in embeddedPatterns)
			{
				byte value = (byte)mKeyTable.AddKey(embeddedPattern.Key);
				byte[] array = embeddedPattern.Value.ExportData(null, mKeyTable, skuUtils);
				binaryWriter.Write(value);
				binaryWriter.Write((uint)array.Length);
				binaryWriter.Write(array, 0, array.Length);
			}
		}
		else
		{
			binaryWriter.Write((byte)0);
		}
		binaryWriter.Write((int)mTargetSize);
		binaryWriter.Write((int)mPartType);
		binaryWriter.Write(value: false);
		binaryWriter.Write(mSteps.Length);
		binaryWriter.Write(value: false);
		ITextureStep[] array2 = mSteps;
		foreach (ITextureStep textureStep in array2)
		{
			WriteProperty("id", textureStep.Id, binaryWriter);
			WriteProperty("uivisible", textureStep.UIVisible, binaryWriter);
			WriteProperty("minshadermodel", textureStep.MinShaderModel, binaryWriter);
			WriteProperty("skipshadermodel", textureStep.SkipShaderModel, binaryWriter);
			WriteProperty("mindetaillevel", textureStep.MinDetailLevel, binaryWriter);
			WriteProperty("skipdetaillevel", textureStep.SkipDetailLevel, binaryWriter);
			WriteProperty("description", textureStep.Description, binaryWriter);
			if (textureStep is DrawableTextureStep)
			{
				DrawableTextureStep drawableTextureStep = textureStep as DrawableTextureStep;
				WriteProperty("colorwrite", drawableTextureStep.ColorOutput, binaryWriter);
				WriteProperty("destrect", drawableTextureStep.DestRect, binaryWriter);
				WriteProperty("enableblending", drawableTextureStep.EnableBlending, binaryWriter);
				if (drawableTextureStep.EnableBlending)
				{
					WriteProperty("srcblend", drawableTextureStep.SrcBlend, binaryWriter);
					WriteProperty("dstblend", drawableTextureStep.DstBlend, binaryWriter);
				}
				if (drawableTextureStep.MaskBias != 0f)
				{
					WriteProperty("maskbias", drawableTextureStep.MaskBias, binaryWriter);
					WriteProperty("maskselect", drawableTextureStep.MaskSelect, binaryWriter);
					if (drawableTextureStep.MaskSettings == "RenderTexture_A" || drawableTextureStep.MaskSettings == "RenderTexture_B")
					{
						RenderTextures renderTextures = (RenderTextures)Enum.Parse(typeof(RenderTextures), drawableTextureStep.MaskSettings);
						uint num = (uint)renderTextures;
						WriteProperty("masksource", num, binaryWriter);
					}
					else if (drawableTextureStep.MaskSettings != string.Empty)
					{
						string maskSettings = drawableTextureStep.MaskSettings;
						if (maskSettings.Contains("\\"))
						{
							try
							{
								string fileBase = MetadataUtilities.GetFileBase(maskSettings);
								ResourceKey resourceKey = ResourceKey.CreateTextureKey(fileBase, drawableTextureStep.MaskGroup);
								if (skuUtils != null)
								{
									uint productIdFromAssetPath = skuUtils.GetProductIdFromAssetPath(maskSettings);
									resourceKey.GroupId = ContentCategoryHandler.ModifyGroupId(resourceKey.GroupId, 0u, productIdFromAssetPath);
								}
								WriteProperty("maskkey", resourceKey, binaryWriter);
							}
							catch (Exception)
							{
							}
						}
						else
						{
							string[] array3 = maskSettings.Split(':');
							if (array3 == null || array3.Length != 4)
							{
								throw new ArgumentException("invalid resource key:  " + maskSettings);
							}
							ResourceKey resourceKey2 = new ResourceKey(Convert.ToUInt64(array3[3], 16), Convert.ToUInt32(array3[1], 16), Convert.ToUInt32(array3[2], 16));
							WriteProperty("maskkey", resourceKey2, binaryWriter);
						}
					}
				}
			}
			if (textureStep is SamplingTextureStep)
			{
				SamplingTextureStep samplingTextureStep = textureStep as SamplingTextureStep;
				WriteProperty("rotation", samplingTextureStep.Rotation, binaryWriter);
				WriteProperty("sourcerect", samplingTextureStep.SourceRect, binaryWriter);
				WriteProperty("enablefiltering", samplingTextureStep.EnableFiltering, binaryWriter);
			}
			if (textureStep is TextureStepDrawImage)
			{
				TextureStepDrawImage textureStepDrawImage = (TextureStepDrawImage)textureStep;
				if (textureStepDrawImage.ImageSettings == "RenderTexture_A" || textureStepDrawImage.ImageSettings == "RenderTexture_B")
				{
					RenderTextures renderTextures2 = (RenderTextures)Enum.Parse(typeof(RenderTextures), textureStepDrawImage.ImageSettings);
					uint num2 = (uint)renderTextures2;
					WriteProperty("imagesource", num2, binaryWriter);
				}
				else if (textureStepDrawImage.ImageSettings != string.Empty)
				{
					string imageSettings = textureStepDrawImage.ImageSettings;
					if (imageSettings.Contains("\\"))
					{
						try
						{
							string fileBase2 = MetadataUtilities.GetFileBase(imageSettings);
							ResourceKey resourceKey3 = ResourceKey.CreateTextureKey(fileBase2, textureStepDrawImage.ImageGroup);
							if (skuUtils != null)
							{
								uint productIdFromAssetPath2 = skuUtils.GetProductIdFromAssetPath(imageSettings);
								resourceKey3.GroupId = ContentCategoryHandler.ModifyGroupId(resourceKey3.GroupId, 0u, productIdFromAssetPath2);
							}
							WriteProperty("imagekey", resourceKey3, binaryWriter);
						}
						catch (Exception)
						{
						}
					}
					else
					{
						string[] array4 = imageSettings.Split(':');
						if (array4 == null || array4.Length != 4)
						{
							throw new ArgumentException("invalid resource key:  " + imageSettings);
						}
						ResourceKey resourceKey4 = new ResourceKey(Convert.ToUInt64(array4[3], 16), Convert.ToUInt32(array4[1], 16), Convert.ToUInt32(array4[2], 16));
						WriteProperty("imagekey", resourceKey4, binaryWriter);
					}
				}
			}
			switch (textureStep.StepKind)
			{
			case StepKinds.SetTarget:
			{
				TextureStepSetTarget textureStepSetTarget = (TextureStepSetTarget)textureStep;
				uint renderTarget = (uint)textureStepSetTarget.RenderTarget;
				WriteProperty("rendertarget", renderTarget, binaryWriter);
				break;
			}
			case StepKinds.ColorFill:
			{
				TextureStepColorFill textureStepColorFill = (TextureStepColorFill)textureStep;
				WriteProperty("color", textureStepColorFill.Color, binaryWriter);
				break;
			}
			case StepKinds.DrawImage:
				_ = (TextureStepDrawImage)textureStep;
				break;
			case StepKinds.RemappedChannelSelect:
			{
				TextureStepRemappedChannelSelect textureStepRemappedChannelSelect = (TextureStepRemappedChannelSelect)textureStep;
				WriteProperty("reverseMap", textureStepRemappedChannelSelect.ReverseMap, binaryWriter);
				break;
			}
			case StepKinds.ChannelSelect:
			{
				TextureStepChannelSelect textureStepChannelSelect = (TextureStepChannelSelect)textureStep;
				WriteProperty("channelselect", textureStepChannelSelect.ChannelSelect, binaryWriter);
				break;
			}
			case StepKinds.HSVShift:
			{
				TextureStepHSVShift textureStepHSVShift = (TextureStepHSVShift)textureStep;
				WriteProperty("hsvshift", new Vec4Wrap
				{
					v3 = 
					{
						x = textureStepHSVShift.HueShift,
						y = textureStepHSVShift.SaturationShift,
						z = textureStepHSVShift.ValueShift
					},
					w = 0f
				}, binaryWriter);
				break;
			}
			case StepKinds.DrawFabric:
			{
				TextureStepDrawFabric textureStepDrawFabric = (TextureStepDrawFabric)textureStep;
				WriteProperty("defaultcolor", textureStepDrawFabric.DefaultColor, binaryWriter);
				WriteProperty("width", textureStepDrawFabric.Width, binaryWriter);
				WriteProperty("height", textureStepDrawFabric.Height, binaryWriter);
				if (textureStepDrawFabric.FabricKey.InstanceId != 0)
				{
					WriteProperty("defaultfabric", textureStepDrawFabric.FabricKey, binaryWriter);
				}
				else if (textureStepDrawFabric.FabricName != string.Empty)
				{
					ulong inst = ResourceUtils.HashString64(textureStepDrawFabric.FabricName);
					ResourceKey resourceKey5 = new ResourceKey(inst, 54635721u, textureStepDrawFabric.FabricGroup);
					WriteProperty("defaultfabric", resourceKey5, binaryWriter);
				}
				break;
			}
			case StepKinds.SkinTone:
				_ = (TextureStepSkinTone)textureStep;
				break;
			case StepKinds.HairTone:
				_ = (TextureStepHairTone)textureStep;
				break;
			case StepKinds.CASPickData:
				_ = (TextureStepCASPickData)textureStep;
				break;
			}
			binaryWriter.Write(0u);
		}
		binaryWriter.Flush();
		byte[] array5 = new byte[memoryStream.Length];
		Array.Copy(memoryStream.GetBuffer(), array5, memoryStream.Length);
		memoryStream = new MemoryStream();
		binaryWriter = new BinaryWriter(memoryStream);
		binaryWriter.Write(8u);
		binaryWriter.Write(array5.Length);
		binaryWriter.Write(array5, 0, array5.Length);
		if (flag)
		{
			binaryWriter.Write((byte)mKeyTable.Count);
			foreach (ResourceKey key in mKeyTable.KeyList)
			{
				binaryWriter.Write(key.InstanceId);
				binaryWriter.Write(key.GroupId);
				binaryWriter.Write(key.TypeId);
			}
		}
		else
		{
			binaryWriter.Write(0);
		}
		binaryWriter.Flush();
		array5 = new byte[memoryStream.Length];
		Array.Copy(memoryStream.GetBuffer(), array5, memoryStream.Length);
		mKeyTable = null;
		return array5;
	}
}
