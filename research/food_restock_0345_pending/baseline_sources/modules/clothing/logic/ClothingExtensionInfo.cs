// Additional scenes; approved clothing/carry graphs remain unchanged.
namespace Elanvr.OpenForBusiness { public static class ClothingExtensionInfo {
public static bool TryPhase(string graph,string phase,out int markers,out double duration){ markers=-1;duration=0;
if(graph=="ElanvrOFBClothingReturn"&&phase=="Enter"){markers=0;duration=0;return true;}
if(graph=="ElanvrOFBClothingReturn"&&phase=="PutBack"){markers=2;duration=1.7333334237337112;return true;}
if(graph=="ElanvrOFBClothingReturn"&&phase=="Exit"){markers=0;duration=0;return true;}
if(graph=="ElanvrOFBClothingReturnChild"&&phase=="Enter"){markers=0;duration=0;return true;}
if(graph=="ElanvrOFBClothingReturnChild"&&phase=="PutBack"){markers=2;duration=1.7666667588055134;return true;}
if(graph=="ElanvrOFBClothingReturnChild"&&phase=="Exit"){markers=0;duration=0;return true;}
if(graph=="ElanvrOFBClothingMirror"&&phase=="Enter"){markers=0;duration=0;return true;}
if(graph=="ElanvrOFBClothingMirror"&&phase=="Exit"){markers=0;duration=0;return true;}
if(graph=="ElanvrOFBClothingMirror"&&phase=="Casual"){markers=1;duration=2.316;return true;}
if(graph=="ElanvrOFBClothingMirror"&&phase=="Teeth"){markers=1;duration=3.3;return true;}
if(graph=="ElanvrOFBClothingMirror"&&phase=="Twist"){markers=1;duration=2.175;return true;}
return false;}}}