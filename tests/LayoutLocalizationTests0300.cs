using System;
using System.Collections.Generic;
using System.Text;
using Sims3.UI;
using Sims3.SimIFace;
using Elanvr.OpenForBusiness;
public static class LayoutLocalizationTests0300
{
 private static int Assertions;
 private static void Check(bool value,string message){Assertions++;if(!value)throw new Exception(message);}
 private static void Equal(object a,object b,string message){Check(object.Equals(a,b),message+" expected="+a+" actual="+b);}
 private static string Geometry(WindowBase root)
 {StringBuilder s=new StringBuilder();s.Append(root.ID).Append(':').Append(root.AreaLiteral).Append(':').Append(root.Area.Width).Append(':').Append(root.Area.Height);foreach(WindowBase c in root.Children)s.Append("[").Append(Geometry(c)).Append("]");return s.ToString();}
 private static WindowBase Control(WindowBase root,uint id){return root.ID==id?root:root.GetChildByID(id,true);}
 private static void EveryPackagedLabel()
 {
  foreach(string locale in new string[]{"en-US","ja-JP","es-ES"})
  {
   StringTable.CurrentLocale=locale;
   foreach(string layout in LayoutLocalizationFixtures0300.LayoutNames)
   {
    WindowBase root=LayoutLocalizationFixtures0300.Build(layout);string geometry=Geometry(root);
    WindowBase foreign=new WindowBase();foreign.ID=0x12345;foreign.Caption="Empleados";foreign.TooltipText="Habilidades";root.Children.Add(foreign);
    string stableGeometry=Geometry(root);Ts2Skin.PrepareLayout(root,layout);
    foreach(LayoutLabel0300 label in LayoutLocalizationFixtures0300.Labels)
    {
     if(label.Layout!=layout)continue;WindowBase c=Control(root,label.Id);string text=label.Tooltip?c.TooltipText:c.Caption;
     Equal(locale=="es-ES"?label.Source:locale+":"+label.Source,text,"packaged label "+layout+" "+label.Id+" "+locale);
    }
    Equal(stableGeometry,Geometry(root),"layout geometry unchanged");Equal("Empleados",foreign.Caption,"unknown Sim/business name unchanged");Equal("Habilidades",foreign.TooltipText,"foreign tooltip unchanged");
    // After initialization even a value equal to the original literal belongs
    // to the controller/user. Repeated skin preparation must leave it alone.
    foreach(LayoutLabel0300 label in LayoutLocalizationFixtures0300.Labels)if(label.Layout==layout){WindowBase c=Control(root,label.Id);if(label.Tooltip)c.TooltipText=label.Source;else c.Caption=label.Source;}
    int calls=StringTable.Lookups;Ts2Skin.PrepareLayout(root,layout);Equal(calls,StringTable.Lookups,"one initializer perroot");
    foreach(LayoutLabel0300 label in LayoutLocalizationFixtures0300.Labels)if(label.Layout==layout){WindowBase c=Control(root,label.Id);Equal(label.Source,label.Tooltip?c.TooltipText:c.Caption,"user data equal original text preserved after binding");}
    // Every opening creates a new object even if ControlID is identical.
    root.Disposed=true;WindowBase next=LayoutLocalizationFixtures0300.Build(layout);Ts2Skin.PrepareLayout(next,layout);
    foreach(LayoutLabel0300 label in LayoutLocalizationFixtures0300.Labels)if(label.Layout==layout){WindowBase c=Control(next,label.Id);Equal(locale=="es-ES"?label.Source:locale+":"+label.Source,label.Tooltip?c.TooltipText:c.Caption,"reopening localizes samecontrolID");}
   }
  }
 }
 private static void DataGuards()
 {
  StringTable.CurrentLocale="en-US";string name="Elanvr.OpenForBusiness.Tracker";
  WindowBase root=LayoutLocalizationFixtures0300.Build(name);
  foreach(LayoutLabel0300 label in LayoutLocalizationFixtures0300.Labels)if(label.Layout==name){WindowBase c=Control(root,label.Id);if(label.Tooltip)c.TooltipText="Ana {0} / Mi negocio";else c.Caption="Ana {0} / Mi negocio";}
  OFBLayoutLocalization.Prepare(root,name);
  foreach(LayoutLabel0300 label in LayoutLocalizationFixtures0300.Labels)if(label.Layout==name){WindowBase c=Control(root,label.Id);Equal("Ana {0} / Mi negocio",label.Tooltip?c.TooltipText:c.Caption,"bound dynamic data never localized");}
  WindowBase wrong=LayoutLocalizationFixtures0300.Build(name);OFBLayoutLocalization.Prepare(wrong,"foreign layout");Equal("Nivel: 0",Control(wrong,0xd0fb1004).Caption,"unknown layout no mutation");
  WindowBase missing=new WindowBase();missing.ID=123;OFBLayoutLocalization.Prepare(missing,name);Check(true,"missing controls safe");
  WindowBase disposed=LayoutLocalizationFixtures0300.Build(name);disposed.Disposed=true;OFBLayoutLocalization.Prepare(disposed,name);Equal("Nivel: 0",Control(disposed,0xd0fb1004).Caption,"disposed root untouched");
  OFBLayoutLocalization.Prepare(null,name);OFBLayoutLocalization.Prepare(root,null);Check(true,"null safe");
  // Two live windows with the same root ID do not share initialization state.
  WindowBase a=LayoutLocalizationFixtures0300.Build("Elanvr.OpenForBusiness.Hire"),b=LayoutLocalizationFixtures0300.Build("Elanvr.OpenForBusiness.Price");
  OFBLayoutLocalization.Prepare(a,"Elanvr.OpenForBusiness.Hire");OFBLayoutLocalization.Prepare(b,"Elanvr.OpenForBusiness.Price");Equal("en-US:Normal",Control(b,0xd0fb1550).Caption,"shared IDs distinguished by window reference and layout");
 }
 [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
 private static WeakReference TransientRoot()
 {
  WindowBase root=LayoutLocalizationFixtures0300.Build("Elanvr.OpenForBusiness.Price");
  OFBLayoutLocalization.Prepare(root,"Elanvr.OpenForBusiness.Price");return new WeakReference(root);
 }
 private static void WeakLifetime()
 {
  WeakReference reference=TransientRoot();GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();
  Check(!reference.IsAlive,"initializer does not retain closed window objects");
 }
 public static void Main(){LayoutLocalizationFixtures0300.Register();EveryPackagedLabel();DataGuards();WeakLifetime();Console.WriteLine(Assertions+" layout localization assertions passed");}
}
