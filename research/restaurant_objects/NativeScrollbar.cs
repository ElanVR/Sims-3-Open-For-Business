namespace Sims3.UI
{
	public class Scrollbar : WindowBase
	{
		public enum ScrollbarEvents : uint
		{
			kEventScrollbarValueChanged = 2398144733u
		}

		protected new enum PropertyID : uint
		{
			kPropScrollbarDrawable = 4005670919u,
			kPropScrollbarValue = 4005675009u,
			kPropScrollbarMinValue = 4005675010u,
			kPropScrollbarUpperBoundValue = 4005675011u,
			kPropScrollbarVisibleRange = 4005675012u,
			kPropScrollbarPageOverlap = 4005675013u,
			kPropScrollbarArrowDelta = 4005675014u,
			kPropScrollbarOrientation = 4005675015u,
			kPropScrollbarMinThumbSize = 4005675016u,
			kPropScrollbarStateFlags = 4005675017u,
			kPropScrollbarTargetValue = 4005675018u
		}

		protected enum ScrollbarStateFlags : uint
		{
			kMaskScrollbarStateFlagsSmoothScrolling = 1u,
			kMaskScrollbarStateFlagsScrollToIncrement
		}

		public enum ScrollbarComponents : uint
		{
			Background,
			DecArrow,
			DecArea,
			Thumb,
			ThumbContainer,
			IncArea,
			IncArrow
		}

		public enum ScrollbarOrientation : uint
		{
			Horizontal = 1u,
			Vertical
		}

		public class ScrollbarDrawable : DrawableBase
		{
			protected enum PropertyID : uint
			{
				kPropScrollbarDrawableImages = 2940393756u
			}

			internal const uint ClassId = 251872823u;

			public UIImage this[ScrollbarComponents componentID]
			{
				get
				{
					return UIManager.GetImageProperty(DrawableHandle, 2940393756u, (uint)componentID);
				}
				set
				{
					UIManager.SetImageProperty(DrawableHandle, 2940393756u, (uint)componentID, value);
				}
			}

			public ScrollbarDrawable(uint drawableHandle)
				: base(drawableHandle)
			{
			}
		}

		internal const uint ClassId = 2398322029u;

		public ScrollbarOrientation Orientation
		{
			get
			{
				return (ScrollbarOrientation)UIManager.GetUInt32Property(WinHandle, 4005675015u);
			}
		}

		public int Value
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675009u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675009u, (uint)value);
			}
		}

		public int TargetValue
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675018u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675018u, (uint)value);
			}
		}

		public int MinValue
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675010u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675010u, (uint)value);
			}
		}

		public int UpperBoundValue
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675011u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675011u, (uint)value);
			}
		}

		public int VisibleRange
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675012u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675012u, (uint)value);
			}
		}

		public int PageOverlap
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675013u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675013u, (uint)value);
			}
		}

		public int ArrowDelta
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675014u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675014u, (uint)value);
			}
		}

		public int MinThumbSize
		{
			get
			{
				return (int)UIManager.GetUInt32Property(WinHandle, 4005675016u);
			}
			set
			{
				UIManager.SetUInt32Property(WinHandle, 4005675016u, (uint)value);
			}
		}

		public bool SmoothScrolling
		{
			get
			{
				return UIManager.GetFlagProperty(WinHandle, 4005675017u, 1u);
			}
			set
			{
				UIManager.SetFlagProperty(WinHandle, 4005675017u, 1u, value);
			}
		}

		public bool ScrollToIncrement
		{
			get
			{
				return UIManager.GetFlagProperty(WinHandle, 4005675017u, 2u);
			}
			set
			{
				UIManager.SetFlagProperty(WinHandle, 4005675017u, 2u, value);
			}
		}

		public DrawableBase Drawable
		{
			get
			{
				return UIManager.GetDrawableProperty(WinHandle, 4005670919u, 0u);
			}
		}

		public event UIEventHandler<UIValueChangedEventArgs> ScrollbarValueChange
		{
			add
			{
				UIManager.RegisterEvent(this, 2398144733u, value);
			}
			remove
			{
				UIManager.DeRegisterEvent(this, 2398144733u, value);
			}
		}

		protected internal Scrollbar(uint winHandle)
			: base(winHandle)
		{
		}

		internal static Scrollbar Create(uint winHandle)
		{
			return new Scrollbar(winHandle);
		}

		public bool AtTop()
		{
			return Value == 0;
		}

		public bool AtBottom()
		{
			return Value == UpperBoundValue - VisibleRange;
		}
	}
}
