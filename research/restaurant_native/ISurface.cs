using Sims3.Gameplay.Interfaces;
using Sims3.SimIFace;
using Sims3.SimIFace.CustomContent;

namespace Sims3.Gameplay.ObjectComponents
{
	[Persistable]
	public interface ISurface : IGameObject, IScriptObject, IScriptLogic, IHasScriptProxy, IObjectUI, IExportableContent, ISmashableObjectWhileBurning
	{
		SurfacePair Surface { get; }

		SurfaceTypes GetSoundMaterial(uint index);

		void SetSoundMaterial(uint index, SurfaceTypes soundMaterial);
	}
}
