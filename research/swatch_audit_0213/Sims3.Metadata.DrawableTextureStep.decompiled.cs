using System;
using System.Collections;
using Sims3.SimIFace;

namespace Sims3.Metadata;

public abstract class DrawableTextureStep : BaseTextureStep
{
	[XmlElementName("ColorWrite")]
	public enum ColorWrite
	{
		Red = 1,
		Green = 2,
		Blue = 4,
		Alpha = 8,
		Color = 7,
		All = 15
	}

	[XmlElementName("BlendFactor")]
	public enum BlendFactor
	{
		Zero,
		One,
		SrcColor,
		InvSrcColor,
		SrcAlpha,
		InvSrcAlpha,
		DestAlpha,
		InvDestAlpha,
		DestColor,
		InvDestColor,
		SrcAlphaSat,
		BlendFactor,
		InvBlendFactor
	}

	protected ColorWrite mColorOutput = ColorWrite.All;

	protected BlendFactor mSrcBlend = BlendFactor.One;

	protected BlendFactor mDstBlend;

	protected bool mbEnableBlending;

	protected RectWrap mDestRect = new RectWrap(0f, 0f, 1f, 1f);

	protected Vec4Wrap mMaskSelect = default;

	protected string mMaskSettings = "";

	protected uint mMaskGroup;

	protected float mMaskBias;

	public float MaskBias
	{
		get
		{
			return mMaskBias;
		}
		set
		{
			mMaskBias = value;
		}
	}

	public Vec4Wrap MaskSelect
	{
		get
		{
			return mMaskSelect;
		}
		set
		{
			mMaskSelect = value;
		}
	}

	public string MaskSettings
	{
		get
		{
			return mMaskSettings;
		}
		set
		{
			mMaskSettings = value;
		}
	}

	public uint MaskGroup
	{
		get
		{
			return mMaskGroup;
		}
		set
		{
			mMaskGroup = value;
		}
	}

	public RectWrap DestRect
	{
		get
		{
			return mDestRect;
		}
		set
		{
			mDestRect = value;
		}
	}

	public bool EnableBlending
	{
		get
		{
			return mbEnableBlending;
		}
		set
		{
			mbEnableBlending = value;
		}
	}

	public ColorWrite ColorOutput
	{
		get
		{
			return mColorOutput;
		}
		set
		{
			mColorOutput = value;
		}
	}

	public BlendFactor SrcBlend
	{
		get
		{
			return mSrcBlend;
		}
		set
		{
			mSrcBlend = value;
		}
	}

	public BlendFactor DstBlend
	{
		get
		{
			return mDstBlend;
		}
		set
		{
			mDstBlend = value;
		}
	}

	public override ArrayList Properties => base.Properties;

	public override void Init(Complate.TextureStep complateStep, uint groupId)
	{
		base.Init(complateStep, groupId);
		if (complateStep.HasDetail("colorWrite"))
		{
			mColorOutput = (ColorWrite)Enum.Parse(typeof(ColorWrite), complateStep["colorWrite"]);
		}
		if (complateStep.HasDetail("enableBlending"))
		{
			mbEnableBlending = bool.Parse(complateStep["enableBlending"]);
		}
		if (complateStep.HasDetail("srcBlend"))
		{
			mSrcBlend = (BlendFactor)Enum.Parse(typeof(BlendFactor), complateStep["srcBlend"]);
		}
		if (complateStep.HasDetail("dstBlend"))
		{
			mDstBlend = (BlendFactor)Enum.Parse(typeof(BlendFactor), complateStep["dstBlend"]);
		}
		if (complateStep.HasDetail("destRect"))
		{
			string[] array = complateStep["destRect"].Split(',');
			mDestRect.topLeft.x = float.Parse(array[0]);
			mDestRect.topLeft.y = float.Parse(array[1]);
			mDestRect.bottomRight.x = float.Parse(array[2]);
			mDestRect.bottomRight.y = float.Parse(array[3]);
		}
		if (complateStep.HasDetail("maskBias"))
		{
			mMaskBias = float.Parse(complateStep["maskBias"]);
			if (complateStep.HasDetail("maskSelect"))
			{
				string[] array2 = complateStep["maskSelect"].Split(',');
				mMaskSelect.v3.x = float.Parse(array2[0]);
				mMaskSelect.v3.y = float.Parse(array2[1]);
				mMaskSelect.v3.z = float.Parse(array2[2]);
				mMaskSelect.w = float.Parse(array2[3]);
			}
			if (complateStep.HasDetail("mask"))
			{
				mMaskSettings = complateStep["mask"];
			}
			if (complateStep.HasDetail("maskGroup"))
			{
				mMaskGroup = uint.Parse(complateStep["maskGroup"]);
			}
		}
	}
}
