// Generated from independently parsed final Buy/Build catalog; hidden props excluded.
using Sims3.Gameplay.Abstracts;using Sims3.SimIFace;using Sims3.Gameplay.Objects.ElanvrBusiness;
namespace Elanvr.OpenForBusiness{public static class FixtureCatalog{
public static readonly ulong[] VisibleProducts=new ulong[]{0x001CEDFF9491A0F1UL,0x12844A795B5E3D92UL,0x13993FB9F77B9468UL,0x2B7456FF2CF04CDFUL,0x47C8C3595105F71EUL,0x508CDBFFD6146595UL,0x592B3C14A105E40DUL,0x5C752135784E3D00UL,0x606B38CF0795C54EUL,0x642CAF73AFC35DC3UL,0x6CE7931D3AFF64DFUL,0x6F3687C3379739F3UL,0x76D39540C420C868UL,0x8280E496DBB7DAC8UL,0x835C74CFB56E28DBUL,0x869450294DC4E167UL,0x8ABFC95284CD1B94UL,0xCA216BABA0CF1E4DUL,0x989B2F9797586185UL,0x9930B4B2705DA8CBUL,0x9A018CEE51A28766UL,0xB0AD40D787552ECBUL,0xB364C9DA9ED65730UL,0xBC04B514DB92531FUL,0xD494A2434108B00FUL,0xD5776B613C30B617UL,0xD7101B81F3F76088UL,0xD819D1FC3B5DF808UL,0xE6B9B62C776E6C61UL,0xE80FE87DF7A5D7C9UL,0xEF019F9ABC8ECB7CUL,0xF0DD5A40126BC0A8UL,0xF257CFD4542F3CD0UL};
public static readonly ulong[] HiddenAwningProducts=new ulong[]{0x032F81F9B7D066D0UL,0x0562A4EEA10653BBUL,0x05CB51663688034AUL,0x08C0966F9F9DCABFUL,0x0C2318DDE67694DEUL,0x0D39BD87DDCBC156UL,0x0DA75F71FE3911D1UL,0x0F68A71DBD96D5CEUL,0x10815BCA64ACC9C3UL,0x18BD7BD4168B8409UL,0x19F9931B0BB2B978UL,0x1A0906F8B7C4B28CUL,0x1D369AEC54B96D48UL,0x203B5BD369E13C59UL,0x249BD6CAE8C0257EUL,0x24D4378386DC77DCUL,0x29EF56B001BB5E8BUL,0x2B056FB200C92657UL,0x2C0445F6F79A4002UL,0x2E688DC83FE97012UL,0x2ECFF6108FBEC063UL,0x34C4C995E91C1C45UL,0x3841AAE0B355DD96UL,0x3DAAAC2103F57D33UL,0x401CC8EC7B0554CDUL,0x4133F1EE7A14EA79UL,0x430D1B6B826E0FE6UL,0x4327BEBF4A5642C4UL,0x4610D45297941D9FUL,0x4A8AFB6AD5C3C736UL,0x4AF79D54F62F64B1UL,0x4F6123E3501D1E32UL,0x52C6137487A0C1E4UL,0x541C5899373002C2UL,0x572041804C5662CBUL,0x57FE21B4CE6249EFUL,0x582AF6CB778642CEUL,0x5A6990C7B1352BBDUL,0x60670ED52964EFBCUL,0x679D766A0BAE7B0FUL,0x6834DB8EBA9B168DUL,0x6F1C92489FCA11D5UL,0x745C53FD3993CD89UL,0x753D91CAAD712D47UL,0x75A7DF21DACCFC0CUL,0x7658469B7CFA6C7AUL,0x78D5731577C1B6C8UL,0x7B56DF6CA59277FBUL,0x803AAEF40BC86EFEUL,0x866CFBCEBDE4EA33UL,0x868A74A698B7DC91UL,0x86A447DB23D16FD7UL,0x87A31E201AA28982UL,0x87B8C39F974C7768UL,0x97B9CEAAA92B7E9DUL,0x9BBBA1159E0D9E4DUL,0x9DB74CB8215B429CUL,0x9FA83162196A7F94UL,0xAD29D456B5838935UL,0xAD5AB1A1DFFA09E0UL,0xB28DCFADA5678027UL,0xB3C9CEF49A8E8C4EUL,0xB5FD217AB867135BUL,0xB60868F0D43D753DUL,0xB72EFE85D2129C70UL,0xBC05E6FE4C6D393CUL,0xBE5ABAF1E8AA6FF8UL,0xBE6A2ECF94BC690CUL,0xC0E33D594F6785E1UL,0xCABB6A71C2D25B55UL,0xCFFB2C265C9C1709UL,0xD0656DCDD491F682UL,0xD0DC69F3D07976C7UL,0xD30DBC72D73F5510UL,0xD3311DE76CB676E3UL,0xD4744B3E9ACA0048UL,0xDA4E73702C3F1BF4UL,0xDA8B9C722A950D20UL,0xDCA2D2B7904D9416UL,0xE20BD3F7E0ED33B3UL,0xE2294CCFBBC02611UL,0xE243200446D9B957UL,0xE325BA7DF2E76067UL,0xE43F6F4EC26EEB9AUL,0xE47DF0C357FD0B4DUL,0xE59519C5570CA0F9UL,0xEC978F4E167EB42AUL,0xF1AB28AD1E3965D3UL,0xF3C24BBA2D14D4B2UL,0xF931F2444693A465UL,0xFBAAF8D4E0A0C2D8UL};
public static bool TrySlot(ShopDisplay display,Slot slot,out Vector3 position,out float capacity){position=Vector3.Zero;capacity=0;if(display==null||display.Product==null)return false;switch(display.Product.ProductResourceKey.InstanceId){
case 0xB364C9DA9ED65730UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.27247530f,0.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.27247530f,0.50000000f,0.09369595f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.00000001f,0.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.00000001f,0.50000000f,0.09369595f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(-0.27247536f,0.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(-0.27247536f,0.50000000f,0.09369595f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.20247865f,0.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0xA820F8A1u:position=new Vector3(0.20402420f,0.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0xA820F8AEu:position=new Vector3(0.00000000f,0.50000000f,-0.06255395f);capacity=0.85f;return true;
case 0xA820F8AFu:position=new Vector3(0.27247530f,1.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.27247530f,1.50000000f,0.09369595f);capacity=0.34f;return true;
case 0x52E76ED4u:position=new Vector3(-0.00000001f,1.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0x52E76ED7u:position=new Vector3(-0.00000001f,1.50000000f,0.09369595f);capacity=0.34f;return true;
case 0x52E76ED6u:position=new Vector3(-0.27247536f,1.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0x52E76ED1u:position=new Vector3(-0.27247536f,1.50000000f,0.09369595f);capacity=0.34f;return true;
case 0x52E76ED0u:position=new Vector3(-0.20247865f,1.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0x52E76ED3u:position=new Vector3(0.20402420f,1.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0x52E76ED2u:position=new Vector3(0.00000000f,1.50000000f,-0.06255395f);capacity=0.85f;return true;
}break;
case 0xD819D1FC3B5DF808UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.21749997f,0.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.21795909f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.09250003f,0.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.09250003f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.06229612f,0.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0xA820F8A3u:position=new Vector3(0.06249997f,0.50000000f,-0.06249993f);capacity=0.85f;return true;
case 0xA820F8A0u:position=new Vector3(0.21749997f,1.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A1u:position=new Vector3(0.21795909f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8AEu:position=new Vector3(-0.09250003f,1.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8AFu:position=new Vector3(-0.09250003f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.06229612f,1.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0x52E76ED4u:position=new Vector3(0.06249997f,1.50000000f,-0.06249993f);capacity=0.85f;return true;
}break;
case 0xE80FE87DF7A5D7C9UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.21740665f,0.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.21786577f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.09259336f,0.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.09259336f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.06220279f,0.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0xA820F8A3u:position=new Vector3(0.06240664f,0.50000000f,-0.06249993f);capacity=0.85f;return true;
case 0xA820F8A0u:position=new Vector3(0.21740665f,1.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A1u:position=new Vector3(0.21786577f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8AEu:position=new Vector3(-0.09259336f,1.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8AFu:position=new Vector3(-0.09259336f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.06220279f,1.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0x52E76ED4u:position=new Vector3(0.06240664f,1.50000000f,-0.06249993f);capacity=0.85f;return true;
}break;
case 0x8280E496DBB7DAC8UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.27247530f,0.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.27247530f,0.50000000f,0.09369595f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.00000001f,0.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.00000001f,0.50000000f,0.09369595f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(-0.27247536f,0.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(-0.27247536f,0.50000000f,0.09369595f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.20247865f,0.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0xA820F8A1u:position=new Vector3(0.20402420f,0.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0xA820F8AEu:position=new Vector3(0.00000000f,0.50000000f,-0.06255395f);capacity=0.85f;return true;
case 0xA820F8AFu:position=new Vector3(0.27247530f,1.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.27247530f,1.50000000f,0.09369595f);capacity=0.34f;return true;
case 0x52E76ED4u:position=new Vector3(-0.00000001f,1.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0x52E76ED7u:position=new Vector3(-0.00000001f,1.50000000f,0.09369595f);capacity=0.34f;return true;
case 0x52E76ED6u:position=new Vector3(-0.27247536f,1.50000000f,-0.21880405f);capacity=0.34f;return true;
case 0x52E76ED1u:position=new Vector3(-0.27247536f,1.50000000f,0.09369595f);capacity=0.34f;return true;
case 0x52E76ED0u:position=new Vector3(-0.20247865f,1.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0x52E76ED3u:position=new Vector3(0.20402420f,1.50000000f,-0.06255395f);capacity=0.48f;return true;
case 0x52E76ED2u:position=new Vector3(0.00000000f,1.50000000f,-0.06255395f);capacity=0.85f;return true;
}break;
case 0xF257CFD4542F3CD0UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.21749997f,0.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.21795909f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.09250003f,0.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.09250003f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.06229612f,0.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0xA820F8A3u:position=new Vector3(0.06249997f,0.50000000f,-0.06249993f);capacity=0.85f;return true;
case 0xA820F8A0u:position=new Vector3(0.21749997f,1.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A1u:position=new Vector3(0.21795909f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8AEu:position=new Vector3(-0.09250003f,1.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8AFu:position=new Vector3(-0.09250003f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.06229612f,1.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0x52E76ED4u:position=new Vector3(0.06249997f,1.50000000f,-0.06249993f);capacity=0.85f;return true;
}break;
case 0x001CEDFF9491A0F1UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.21740665f,0.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.21786577f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.09259336f,0.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.09259336f,0.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.06220279f,0.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0xA820F8A3u:position=new Vector3(0.06240664f,0.50000000f,-0.06249993f);capacity=0.85f;return true;
case 0xA820F8A0u:position=new Vector3(0.21740665f,1.50000000f,-0.21749993f);capacity=0.34f;return true;
case 0xA820F8A1u:position=new Vector3(0.21786577f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0xA820F8AEu:position=new Vector3(-0.09259336f,1.50000000f,-0.21854601f);capacity=0.34f;return true;
case 0xA820F8AFu:position=new Vector3(-0.09259336f,1.50000000f,0.09250007f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.06220279f,1.50000000f,-0.06229608f);capacity=0.48f;return true;
case 0x52E76ED4u:position=new Vector3(0.06240664f,1.50000000f,-0.06249993f);capacity=0.85f;return true;
}break;
case 0xE6B9B62C776E6C61UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.27247530f,1.07201827f,-0.09337119f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.27247530f,1.07201827f,0.21883962f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(0.00000001f,1.07201827f,-0.09337119f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(0.00000000f,1.07201827f,0.22352098f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(-0.27247536f,1.07201827f,-0.09337119f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(-0.27247536f,1.07201827f,0.21883962f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.20435651f,1.07201827f,0.06273423f);capacity=0.48f;return true;
case 0xA820F8A1u:position=new Vector3(0.20402420f,1.07201827f,0.06273423f);capacity=0.48f;return true;
case 0xA820F8AEu:position=new Vector3(0.00000000f,1.07201827f,0.06273434f);capacity=0.85f;return true;
case 0xA820F8AFu:position=new Vector3(0.27247530f,0.50000000f,-0.09337112f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.27247530f,0.50000000f,0.21883970f);capacity=0.34f;return true;
case 0x52E76ED4u:position=new Vector3(0.00000001f,0.50000000f,-0.09337112f);capacity=0.34f;return true;
case 0x52E76ED7u:position=new Vector3(0.00000000f,0.50000000f,0.22352106f);capacity=0.34f;return true;
case 0x52E76ED6u:position=new Vector3(-0.27247536f,0.50000000f,-0.09337112f);capacity=0.34f;return true;
case 0x52E76ED1u:position=new Vector3(-0.27247536f,0.50000000f,0.21883970f);capacity=0.34f;return true;
case 0x52E76ED0u:position=new Vector3(-0.20435651f,0.50000000f,0.06273431f);capacity=0.48f;return true;
case 0x52E76ED3u:position=new Vector3(0.20402420f,0.50000000f,0.06273431f);capacity=0.48f;return true;
case 0x52E76ED2u:position=new Vector3(0.00000000f,0.50000000f,0.06273442f);capacity=0.85f;return true;
}break;
case 0x606B38CF0795C54EUL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.27283437f,0.50000000f,-0.27200001f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.27283437f,0.50000000f,0.27040717f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(0.00026869f,0.50000000f,-0.27200001f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(0.00026869f,0.50000000f,0.27040717f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(-0.27229699f,0.50000000f,-0.27200001f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(-0.27229699f,0.50000000f,0.27040717f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.15946259f,0.50000000f,-0.00016959f);capacity=0.48f;return true;
case 0xA820F8A1u:position=new Vector3(0.16053740f,0.50000000f,-0.00016959f);capacity=0.48f;return true;
case 0xA820F8AEu:position=new Vector3(0.00053740f,0.50000000f,-0.00000000f);capacity=0.85f;return true;
}break;
case 0xBC04B514DB92531FUL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.27283437f,0.50000000f,-0.27200001f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.27283437f,0.50000000f,0.27040717f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(0.00026869f,0.50000000f,-0.27200001f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(0.00026869f,0.50000000f,0.27040717f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(-0.27229699f,0.50000000f,-0.27200001f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(-0.27229699f,0.50000000f,0.27040717f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.15946259f,0.50000000f,-0.00016959f);capacity=0.48f;return true;
case 0xA820F8A1u:position=new Vector3(0.16053740f,0.50000000f,-0.00016959f);capacity=0.48f;return true;
case 0xA820F8AEu:position=new Vector3(0.00053740f,0.50000000f,-0.00000000f);capacity=0.85f;return true;
}break;
case 0x869450294DC4E167UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(0.27256566f,0.08726458f,-0.27095786f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(0.27256566f,0.08726458f,0.17117934f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.00000001f,0.08726458f,-0.27095786f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.00000001f,0.08726458f,0.17117934f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(-0.27256569f,0.08726458f,-0.27095786f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(-0.27256569f,0.08726458f,0.17117934f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.13628285f,0.08726458f,-0.05007990f);capacity=0.48f;return true;
case 0xA820F8A1u:position=new Vector3(0.13628282f,0.08726458f,-0.05007990f);capacity=0.48f;return true;
case 0xA820F8AEu:position=new Vector3(0.00000000f,0.08726458f,-0.05007990f);capacity=0.85f;return true;
case 0xA820F8AFu:position=new Vector3(0.27256566f,0.94999999f,-0.27095786f);capacity=0.34f;return true;
case 0x52E76ED5u:position=new Vector3(0.27256566f,0.94999999f,0.17117934f);capacity=0.34f;return true;
case 0x52E76ED4u:position=new Vector3(-0.00000001f,0.94999999f,-0.27095786f);capacity=0.34f;return true;
case 0x52E76ED7u:position=new Vector3(-0.00000001f,0.94999999f,0.17117934f);capacity=0.34f;return true;
case 0x52E76ED6u:position=new Vector3(-0.27256569f,0.94999999f,-0.27095786f);capacity=0.34f;return true;
case 0x52E76ED1u:position=new Vector3(-0.27256569f,0.94999999f,0.17117934f);capacity=0.34f;return true;
case 0x52E76ED0u:position=new Vector3(-0.13628285f,0.94999999f,-0.05007990f);capacity=0.48f;return true;
case 0x52E76ED3u:position=new Vector3(0.13628282f,0.94999999f,-0.05007990f);capacity=0.48f;return true;
case 0x52E76ED2u:position=new Vector3(0.00000000f,0.94999999f,-0.05007990f);capacity=0.85f;return true;
case 0x52E76EDDu:position=new Vector3(0.00000000f,0.94999999f,-0.00000000f);capacity=1.05f;return true;
}break;
case 0xB0AD40D787552ECBUL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(-0.27247530f,0.03548685f,0.11934967f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(-0.27247530f,0.03548685f,-0.24674974f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(0.00000001f,0.03548685f,0.11934967f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(0.00000001f,0.03548685f,-0.24674974f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.27247536f,0.03548685f,0.11934967f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(0.27247536f,0.03548685f,-0.24674974f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(0.20247865f,0.03548685f,-0.07157465f);capacity=0.48f;return true;
case 0xA820F8A1u:position=new Vector3(-0.20402420f,0.03548685f,-0.07157465f);capacity=0.48f;return true;
case 0xA820F8AEu:position=new Vector3(-0.00000000f,0.03548685f,-0.07157465f);capacity=0.85f;return true;
}break;
case 0xD5776B613C30B617UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(-0.25000000f,1.45500000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(-0.25000000f,1.19636000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(0.00000000f,1.29168000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(0.00000000f,1.18327000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.25000000f,1.05509000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(0.25000000f,1.02129000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.37500000f,1.45500000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_6
case 0xA820F8A1u:position=new Vector3(-0.12500000f,1.41049000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_7
case 0xA820F8AEu:position=new Vector3(0.12500000f,1.17338000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_8
case 0xA820F8AFu:position=new Vector3(0.37500000f,1.00500000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_9
case 0x52E76ED5u:position=new Vector3(-0.37500000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_10
case 0x52E76ED4u:position=new Vector3(-0.25000000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_11
case 0x52E76ED7u:position=new Vector3(-0.12500000f,1.36067000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_12
case 0x52E76ED6u:position=new Vector3(0.00000000f,1.28236000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_13
case 0x52E76ED1u:position=new Vector3(0.12500000f,1.17024000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_14
case 0x52E76ED0u:position=new Vector3(0.25000000f,1.05509000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_15
case 0x52E76ED3u:position=new Vector3(0.37500000f,1.00500000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_16
case 0x52E76ED2u:position=new Vector3(-0.37500000f,1.19636000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_17
case 0x52E76EDDu:position=new Vector3(-0.12500000f,1.19636000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_18
case 0x52E76EDCu:position=new Vector3(0.12500000f,1.11323000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_19
case 0x4FE76A1Cu:position=new Vector3(0.37500000f,1.00495000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_20
}break;
case 0x13993FB9F77B9468UL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(-0.25000000f,1.45500000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(-0.25000000f,1.19636000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(0.00000000f,1.45500000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(0.00000000f,1.19636000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.25000000f,1.45500000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(0.25000000f,1.19636000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(-0.37500000f,1.45500000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_6
case 0xA820F8A1u:position=new Vector3(-0.12500000f,1.45500000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_7
case 0xA820F8AEu:position=new Vector3(0.12500000f,1.45500000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_8
case 0xA820F8AFu:position=new Vector3(0.37500000f,1.45500000f,0.22000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_9
case 0x52E76ED5u:position=new Vector3(-0.37500000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_10
case 0x52E76ED4u:position=new Vector3(-0.25000000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_11
case 0x52E76ED7u:position=new Vector3(-0.12500000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_12
case 0x52E76ED6u:position=new Vector3(0.00000000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_13
case 0x52E76ED1u:position=new Vector3(0.12500000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_14
case 0x52E76ED0u:position=new Vector3(0.25000000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_15
case 0x52E76ED3u:position=new Vector3(0.37500000f,1.36189000f,0.06000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_16
case 0x52E76ED2u:position=new Vector3(-0.37500000f,1.19636000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_17
case 0x52E76EDDu:position=new Vector3(-0.12500000f,1.19636000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_18
case 0x52E76EDCu:position=new Vector3(0.12500000f,1.19636000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_19
case 0x4FE76A1Cu:position=new Vector3(0.37500000f,1.19636000f,-0.10000000f);capacity=0.34f;return true; // 0.39.3 ContainmentSlot_20
}break;
case 0x2B7456FF2CF04CDFUL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(-0.22000000f,0.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(-0.22000000f,1.00042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.22000000f,1.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.22000000f,2.00042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.22000000f,0.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(0.22000000f,1.00042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(0.22000000f,1.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A1u:position=new Vector3(0.22000000f,2.00042000f,-0.20000000f);capacity=0.34f;return true;
}break;
case 0x592B3C14A105E40DUL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(-0.22000000f,0.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(-0.22000000f,1.00042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(-0.22000000f,1.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(-0.22000000f,2.00042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(0.22000000f,0.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(0.22000000f,1.00042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A0u:position=new Vector3(0.22000000f,1.50042000f,-0.20000000f);capacity=0.34f;return true;
case 0xA820F8A1u:position=new Vector3(0.22000000f,2.00042000f,-0.20000000f);capacity=0.34f;return true;
}break;
case 0xEF019F9ABC8ECB7CUL:switch((uint)slot){
case 0xA820F8A6u:position=new Vector3(-0.10000000f,0.52817000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A7u:position=new Vector3(-0.10000000f,0.52817000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A4u:position=new Vector3(0.50000000f,0.52817000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A5u:position=new Vector3(0.50000000f,0.52817000f,-0.10000000f);capacity=0.34f;return true;
case 0xA820F8A2u:position=new Vector3(1.10000000f,0.52817000f,0.22000000f);capacity=0.34f;return true;
case 0xA820F8A3u:position=new Vector3(1.10000000f,0.52817000f,-0.10000000f);capacity=0.34f;return true;
}break;
}return false;}}}
