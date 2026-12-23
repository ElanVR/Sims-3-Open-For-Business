using System;

namespace Sims3.UI;

public abstract class DrawableBase : IDisposable
{
	public enum ControlStates
	{
		kNormal,
		kDisabled,
		kHighlighted,
		kActive,
		kCheckedNormal,
		kCheckedDisabled,
		kCheckedHighlighted,
		kCheckedActive
	}

	protected uint mDrawableHandle;

	internal uint DrawableHandle => mDrawableHandle;

	public DrawableBase(uint DrawableHandle)
	{
		mDrawableHandle = DrawableHandle;
	}

	~DrawableBase()
	{
		Dispose(fromDtor: true);
	}

	public override bool Equals(object obj)
	{
		if (obj == null)
		{
			return false;
		}
		if (!(obj is DrawableBase drawableBase))
		{
			return false;
		}
		return DrawableHandle == drawableBase.DrawableHandle;
	}

	public override int GetHashCode()
	{
		return (int)DrawableHandle;
	}

	public static bool operator ==(DrawableBase a, DrawableBase b)
	{
		if (object.ReferenceEquals(a, b))
		{
			return true;
		}
		if ((object)a == null || (object)b == null)
		{
			return false;
		}
		return a.DrawableHandle == b.DrawableHandle;
	}

	public static bool operator !=(DrawableBase a, DrawableBase b)
	{
		return !(a == b);
	}

	private void Dispose(bool fromDtor)
	{
		if (mDrawableHandle != 0)
		{
			UIManager.DestroyDrawable(this);
			mDrawableHandle = 0u;
		}
		if (!fromDtor)
		{
			GC.SuppressFinalize(this);
		}
	}

	public virtual void Dispose()
	{
		Dispose(fromDtor: false);
	}
}
