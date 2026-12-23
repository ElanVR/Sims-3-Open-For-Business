namespace Sims3.UI;

public sealed class Responder
{
	public enum GameSubState
	{
		LiveMode,
		BuildMode,
		BuyMode,
		CASFullMode,
		CASDresserMode,
		CASMirrorMode,
		CASTattooMode,
		CASStylistMode,
		CASTackMode,
		CASCollarMode,
		CASSurgeryFaceMode,
		CASSurgeryBodyMode,
		ShoppingMode,
		CareerSelectionMode,
		EditTown,
		PlayFlow,
		BluePrint,
		Count,
		None
	}

	private static IResponder mResponder;

	public static IResponder Instance
	{
		get
		{
			return mResponder;
		}
		set
		{
			mResponder = value;
		}
	}
}
