using System;
using Sims3.SimIFace;

namespace Sims3.UI;

public class Button : WindowBase
{
	public enum ButtonEvents : uint
	{
		kEventButtonClick = 678582774u
	}

	public enum ButtonTypes : uint
	{
		Standard = 1u,
		Toggle,
		Radio
	}

	protected new enum PropertyID : uint
	{
		kPropButtonDrawable = 4005670919u,
		kPropButtonStateFlags = 4005679105u,
		kPropButtonType = 4005679107u,
		kPropButtonGroupID = 4005679109u
	}

	[Flags]
	public enum ButtonStateFlags : uint
	{
		kMaskButtonStateFlagsEnabled = 1u,
		kMaskButtonStateFlagsDepressed = 2u,
		kMaskButtonStateFlagsSelected = 4u,
		kMaskButtonStateFlagsHighlighted = 8u,
		kMaskButtonStateFlagsActive = 0x10u
	}

	public class ButtonDrawable : DrawableBase
	{
		protected enum PropertyID : uint
		{
			kPropButtonDrawableImage = 255510366u
		}

		internal const uint ClassId = 1325614686u;

		public UIImage ButtonImage
		{
			get
			{
				return UIManager.GetImageProperty(DrawableHandle, 255510366u, 0u);
			}
			set
			{
				UIManager.SetImageProperty(DrawableHandle, 255510366u, 0u, value);
			}
		}

		public ButtonDrawable(uint drawableHandle)
			: base(drawableHandle)
		{
		}
	}

	internal const uint ClassId = 4008698563u;

	public bool Highlighted
	{
		get
		{
			return UIManager.GetFlagProperty(WinHandle, 4005679105u, 8u);
		}
		set
		{
			UIManager.SetFlagProperty(WinHandle, 4005679105u, 8u, value);
		}
	}

	public bool Depressed
	{
		get
		{
			return UIManager.GetFlagProperty(WinHandle, 4005679105u, 2u);
		}
		set
		{
			UIManager.SetFlagProperty(WinHandle, 4005679105u, 2u, value);
		}
	}

	public bool Selected
	{
		get
		{
			return UIManager.GetFlagProperty(WinHandle, 4005679105u, 4u);
		}
		set
		{
			UIManager.SetFlagProperty(WinHandle, 4005679105u, 4u, value);
		}
	}

	public ButtonTypes ButtonType
	{
		get
		{
			return (ButtonTypes)UIManager.GetUInt32Property(WinHandle, 4005679107u);
		}
		set
		{
			UIManager.SetUInt32Property(WinHandle, 4005679107u, (uint)value);
		}
	}

	public override bool Enabled
	{
		get
		{
			return base.Enabled;
		}
		set
		{
			base.Enabled = value;
			UIManager.SetFlagProperty(WinHandle, 4005679105u, 1u, value);
		}
	}

	public uint ButtonGroupID
	{
		get
		{
			return UIManager.GetUInt32Property(WinHandle, 4005679109u);
		}
		set
		{
			UIManager.SetUInt32Property(WinHandle, 4005679109u, value);
		}
	}

	public DrawableBase Drawable => UIManager.GetDrawableProperty(WinHandle, 4005670919u, 0u);

	public event UIEventHandler<UIButtonClickEventArgs> Click
	{
		add
		{
			UIManager.RegisterEvent(this, 678582774u, value);
		}
		remove
		{
			UIManager.DeRegisterEvent(this, 678582774u, value);
		}
	}

	protected internal Button(uint winHandle)
		: base(winHandle)
	{
		MouseDown -= MouseDownEventForSound;
		MouseDown += MouseDownEventForSound;
	}

	internal static Button Create(uint winHandle)
	{
		return new Button(winHandle);
	}

	internal override void Revive(uint winHandle)
	{
		base.Revive(winHandle);
		MouseDown -= MouseDownEventForSound;
		MouseDown += MouseDownEventForSound;
	}

	private static void MouseDownEventForSound(WindowBase sender, UIMouseEventArgs args)
	{
	}

	public void AutoSize()
	{
		UIManager.ButtonAutoSize(this);
	}

	public bool SetImageThumbnail(ResourceKey ImageKey, ThumbnailSize size)
	{
		bool result = false;
		UIImage uIImage = null;
		if (ImageKey != ResourceKey.kInvalidResourceKey)
		{
			ResourceKey objectDescKey = new ResourceKey(ImageKey.InstanceId, 3692018064u, 0u);
			ThumbnailKey thumbnailKey = new ThumbnailKey(objectDescKey, size);
			uIImage = UIUtils.GetUIImageFromThumbnailKey(thumbnailKey);
		}
		ImageDrawable imageDrawable = Drawable as ImageDrawable;
		if (imageDrawable != null)
		{
			imageDrawable.Image = uIImage;
			Invalidate();
			result = uIImage != null;
		}
		else
		{
			StdDrawable stdDrawable = Drawable as StdDrawable;
			if (stdDrawable != null)
			{
				stdDrawable[DrawableBase.ControlStates.kNormal] = uIImage;
				Invalidate();
				result = uIImage != null;
			}
			else if (uIImage != null)
			{
				uIImage.Dispose();
			}
		}
		return result;
	}
}
