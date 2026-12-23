using System;
using System.Collections.Generic;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Only packaged, authored initial labels are eligible. Apply before controller
 // data binding, once per window object, so user names and live values stay data.
 public static class OFBLayoutLocalization
 {
  private sealed class Entry
  {
   public readonly uint Id;public readonly bool Tooltip;public readonly string Source;
   public Entry(uint id,bool tooltip,string source){Id=id;Tooltip=tooltip;Source=source;}
  }
  private sealed class PreparedRoot
  {
   public readonly WeakReference Root;public readonly string Layout;
   public PreparedRoot(WindowBase root,string layout){Root=new WeakReference(root);Layout=layout;}
  }
  private static readonly List<PreparedRoot> Prepared=new List<PreparedRoot>();
  private static readonly Dictionary<string,Entry[]> Labels=new Dictionary<string,Entry[]>
  {
   {"Elanvr.OpenForBusiness.Hire",new Entry[]{
    new Entry(0xd0fb155bu,false,"Habilidades"),
    new Entry(0xd0fb150bu,false,"Sin insignias"),
    new Entry(0xd0fb155au,false,"Insignias de talento"),
    new Entry(0xd0fb1509u,false,"Sims restantes que puedes contratar: 8"),
    new Entry(0xd0fb1508u,false,"Sims disponibles para contratar"),
   }},
   {"Elanvr.OpenForBusiness.Panel",new Entry[]{
    new Entry(0xd0fb1194u,false,"Motivación"),
    new Entry(0xd0fb1193u,false,"Al por mayor"),
    new Entry(0xd0fb1192u,false,"Dinero"),
    new Entry(0xd0fb1191u,false,"Percepción"),
    new Entry(0xd0fb1190u,false,"Conexiones"),
    new Entry(0xd0fb1105u,false,"Puntos disponibles"),
    new Entry(0xd0fb1102u,false,"Elegir un extra de negocio"),
   }},
   {"Elanvr.OpenForBusiness.Price",new Entry[]{
    new Entry(0xd0fb1550u,false,"Normal"),
    new Entry(0xd0fb1508u,false,"Ajustar precio"),
   }},
   {"Elanvr.OpenForBusiness.Tracker",new Entry[]{
    new Entry(0xd0fb1004u,false,"Nivel: 0"),
    new Entry(0xd0fb1371u,false,"15% sobre el coste mayorista"),
    new Entry(0xd0fb1370u,false,"Normal"),
    new Entry(0xd0fb1a14u,false,"Poner objetos a la venta a:"),
    new Entry(0xd0fb1290u,false,"Tu negocio no tiene clientes."),
    new Entry(0xd0fb1a13u,false,"Fidelidad del cliente"),
    new Entry(0xd0fb1157u,false,"Sin insignias de talento."),
    new Entry(0xd0fb1152u,false,"Tu negocio no tiene empleados.\nContrata desde Negocio… en el teléfono o la computadora."),
    new Entry(0xd0fb1a12u,false,"Empleados"),
    new Entry(0xd0fb1326u,false,"Sesión actual"),
    new Entry(0xd0fb1325u,false,"Caja acumulada:"),
    new Entry(0xd0fb1a11u,false,"Historial de caja"),
    new Entry(0xd0fb1a10u,false,"Información del negocio"),
   }},
   {"Elanvr.OpenForBusiness.RestaurantMenu",new Entry[]{
    new Entry(0xd0fb3052u,false,"Cocina:"),
    new Entry(0xd0fb300au,false,"Menú actual"),
    new Entry(0xd0fb3009u,false,"Platos disponibles"),
    new Entry(0xd0fb3008u,false,"Planificar menú"),
   }},
   {"Elanvr.OpenForBusiness.TalentEmpty",new Entry[]{
    new Entry(0xd0fb6018u,false,"Este Sim todavía no tiene insignias de talento."),
   }},
   {"Elanvr.OpenForBusiness.ClothingCollection",new Entry[]{
    new Entry(0xd0fb8008u,false,"Armario adquirido"),
    new Entry(0xd0fb8020u,false,"Conjunto"),
    new Entry(0xd0fb8021u,false,"Parte superior"),
    new Entry(0xd0fb8022u,false,"Parte inferior"),
    new Entry(0xd0fb8023u,false,"Calzado"),
   }},
   {"Elanvr.OpenForBusiness.ClothingTry",new Entry[]{
    new Entry(0xd0fb9008u,false,"Probarse ropa"),
   }},
   {"Elanvr.OpenForBusiness.ClothingBuy",new Entry[]{
    new Entry(0xd0fb9008u,false,"Comprar ropa"),
    new Entry(0xd0fb9006u,false,"0 prendas en la cesta"),
    new Entry(0xd0fb9007u,false,"§0 en total"),
    new Entry(0xd0fb9081u,false,"Existencias"),
    new Entry(0xd0fb9058u,false,"Cargando vista 3D..."),
   }},
   {"Elanvr.OpenForBusiness.ClothingStyle",new Entry[]{
    new Entry(0xd0fb9008u,false,"Cambiar estilo de vestir"),
    new Entry(0xd0fb9058u,false,"Cargando vista 3D..."),
   }},
   {"Elanvr.OpenForBusiness.Awning.Catalog",new Entry[]{
    new Entry(0xd0fb9023u,true,"Construir toldos · arrastra un rectángulo"),
    new Entry(0xd0fb9024u,true,"Borrar toldos · arrastra o mantén Ctrl"),
    new Entry(0xd0fb9020u,true,"Deshacer toldos"),
    new Entry(0xd0fb9021u,true,"Rehacer toldos"),
    new Entry(0xd0fb9011u,false,"Toldos · selecciona un estilo y arrastra"),
   }},
   {"Elanvr.OpenForBusiness.Uniform",new Entry[]{
    new Entry(0xd0fba008u,false,"Planificar uniforme de trabajo"),
    new Entry(0xd0fba058u,false,"Cargando vista 3D..."),
   }},
   {"Elanvr.OpenForBusiness.SalonAppearance",new Entry[]{
    new Entry(0xd0fbc007u,false,"Peinado y color"),
    new Entry(0xd0fbc031u,false,"Quitar"),
    new Entry(0xd0fbc030u,false,"Zona"),
    new Entry(0xd0fbc058u,false,"Cargando vista 3D..."),
    new Entry(0xd0fbc008u,false,"Cambiar apariencia"),
   }},
  };
  public static void Prepare(WindowBase root,string layout)
  {
   if(root==null||root.Disposed||layout==null)return;Entry[] labels;
   if(!Labels.TryGetValue(layout,out labels))return;
   for(int n=Prepared.Count-1;n>=0;n--)
   {
    WindowBase old=Prepared[n].Root.Target as WindowBase;
    if(old==null||old.Disposed){Prepared.RemoveAt(n);continue;}
    if(object.ReferenceEquals(root,old)&&Prepared[n].Layout==layout)return;
   }
   Prepared.Add(new PreparedRoot(root,layout));
   foreach(Entry label in labels)
   {
    WindowBase control=root.ID==label.Id?root:root.GetChildByID(label.Id,true);
    if(control==null||control.Disposed)continue;
    string value=label.Tooltip?control.TooltipText:control.Caption;
    if(!string.Equals(value,label.Source,StringComparison.Ordinal))continue;
    string text=OFBLocalization.Text(label.Source);
    if(label.Tooltip)control.TooltipText=text;else control.Caption=text;
   }
  }
 }
}
