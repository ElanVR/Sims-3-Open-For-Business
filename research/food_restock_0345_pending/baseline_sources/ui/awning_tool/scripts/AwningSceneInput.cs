using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Sims3.SimIFace;
using Sims3.UI;
namespace Elanvr.OpenForBusiness
{
 // Lease the native scene dispatch slots while the awning tool owns input.
 // Replacing each delegate IN PLACE preserves other mods' order and handlers.
 // SceneMgrWindow's forwarding flags are also used by the live hand tool and
 // can change asynchronously; they must not decide whether this tool gets LMB.
 internal sealed class AwningSceneInput : IDisposable
 {
  private sealed class Lease
  {
   public object Glue;public FieldInfo Field;public Delegate Original,Replacement;
   public void Restore()
   {
    List<Delegate> current=Field.GetValue(Glue)as List<Delegate>;if(current==null)return;
    List<Delegate> next=new List<Delegate>(current);int i=next.IndexOf(Replacement);
    if(i>=0){next[i]=Original;Field.SetValue(Glue,next);}
   }
  }
  private readonly List<Lease> Leases=new List<Lease>();
  private SceneMgrWindow Scene;
  private readonly ScenePickHandler Down,Move,Up;
  private readonly Sims3.Gameplay.Function Cancel,Right;
  private readonly UIEventHandler<UITriggerEventArgs> Key;
  private UIEventHandler<UIMouseEventArgs> NativeMouse;
  private UIEventHandler<UIFocusChangeEventArgs> NativeFocus;
  private UIEventHandler<UITriggerEventArgs> NativeKey,NativeKeyUp;
  private bool Releasing,Captured,Disposed;
  private readonly uint PreviousCursor;
  private Button UndoButton,RedoButton;private bool PreviousUndoEnabled,PreviousRedoEnabled;
  private Sims3.Gameplay.Function UndoAction,RedoAction,NavigationExit;
  internal AwningSceneInput(SceneMgrWindow scene,ScenePickHandler down,ScenePickHandler move,ScenePickHandler up,Sims3.Gameplay.Function cancel,Sims3.Gameplay.Function right,UIEventHandler<UITriggerEventArgs> key)
  {
   Scene=scene;Down=down;Move=move;Up=up;Cancel=cancel;Right=right;Key=key;PreviousCursor=scene.CursorID;
   try{
    NativeMouse=(UIEventHandler<UIMouseEventArgs>)Bind(6,"SceneMgrWindow_MouseMessage",new UIEventHandler<UIMouseEventArgs>(Mouse));
    Bind(7,"SceneMgrWindow_MouseMessage",new UIEventHandler<UIMouseEventArgs>(Mouse));
    Bind(8,"SceneMgrWindow_MouseMessage",new UIEventHandler<UIMouseEventArgs>(Mouse));
    NativeFocus=(UIEventHandler<UIFocusChangeEventArgs>)Bind(27,"SceneMgrWindow_FocusLost",new UIEventHandler<UIFocusChangeEventArgs>(Focus));
    NativeKey=(UIEventHandler<UITriggerEventArgs>)Bind(24,"OnTriggerDown",new UIEventHandler<UITriggerEventArgs>(Trigger));
    NativeKeyUp=(UIEventHandler<UITriggerEventArgs>)Bind(25,"OnTriggerUp",new UIEventHandler<UITriggerEventArgs>(TriggerUp));
    Cursor(false,true);Bootstrap.Trace("AWNING_INPUT_ARMED; leases="+Leases.Count);
   }catch{Dispose();throw;}
  }
  private Delegate Bind(uint eventId,string method,Delegate replacement)
  {return Bind(Scene,Scene,typeof(SceneMgrWindow),eventId,method,replacement);}
  private Delegate Bind(WindowBase window,object target,Type declaringType,uint eventId,string method,Delegate replacement)
  {
   const BindingFlags all=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
   FieldInfo registry=typeof(UIManager).GetField("mEventRegistry",BindingFlags.NonPublic|BindingFlags.Static);
   PropertyInfo handle=typeof(WindowBase).GetProperty("WinHandle",all);
   IDictionary windows=registry==null?null:registry.GetValue(null)as IDictionary;
   object data=windows==null||handle==null?null:windows[handle.GetValue(window,null)];
   FieldInfo callbacks=data==null?null:data.GetType().GetField("EventTypesAndCallbacks",all);
   IDictionary events=callbacks==null?null:callbacks.GetValue(data)as IDictionary;
   object glue=events==null?null:events[eventId];FieldInfo field=null;
   for(Type t=glue==null?null:glue.GetType();t!=null&&field==null;t=t.BaseType)field=t.GetField("mEventHandlers",all|BindingFlags.DeclaredOnly);
   List<Delegate> current=field==null?null:field.GetValue(glue)as List<Delegate>;
   if(current==null)throw new InvalidOperationException("No se reconoce la entrada de escena: "+eventId);
   List<Delegate> next=new List<Delegate>(current);
   for(int i=0;i<next.Count;i++)if((target==null||object.ReferenceEquals(next[i].Target,target))&&next[i].Method.DeclaringType==declaringType&&next[i].Method.Name==method){
    Delegate original=next[i];next[i]=replacement;field.SetValue(glue,next);Leases.Add(new Lease{Glue=glue,Field=field,Original=original,Replacement=replacement});return original;
   }
   throw new InvalidOperationException("La entrada nativa ya está sustituida: "+method+"/"+eventId);
  }
  // The build puck buttons invoke UserToolGeneric(100/101) directly; scene
  // trigger interception cannot redirect them. Lease their native click slots
  // with the same copy-on-write policy used for scene input.
  internal void LeaseHistory(BuildController controller,Sims3.Gameplay.Function undo,Sims3.Gameplay.Function redo)
  {
   if(Disposed||controller==null||controller.Disposed||UndoButton!=null)throw new InvalidOperationException("No se puede enlazar el historial de toldos.");
   Button nativeUndo=controller.GetChildByID(738,true)as Button,nativeRedo=controller.GetChildByID(739,true)as Button;
   if(nativeUndo==null||nativeRedo==null)throw new InvalidOperationException("Faltan los botones nativos de historial.");
   UndoButton=nativeUndo;RedoButton=nativeRedo;
   PreviousUndoEnabled=UndoButton.Enabled;PreviousRedoEnabled=RedoButton.Enabled;UndoAction=undo;RedoAction=redo;
   // Sims3.UI.Button.Click registers event 678582774 in the installed UI DLL.
   Bind(UndoButton,controller,typeof(BuildController),678582774,"OnUndoClick",new UIEventHandler<UIButtonClickEventArgs>(UndoClick));
   Bind(RedoButton,controller,typeof(BuildController),678582774,"OnRedoClick",new UIEventHandler<UIButtonClickEventArgs>(RedoClick));
  }
  // Replace the native callback at its dispatch position so cleanup happens
  // BEFORE the next category/mode starts, even if no Main.Tick is delivered.
  internal void LeaseNavigation(BuildController controller,Sims3.Gameplay.Function exit)
  {
   NavigationExit=exit;
   LeaseExit(controller.GetChildByID(115904816,true)as Button,controller,typeof(BuildController),"OnCatalogBackButtonClick");
   for(uint id=4096;id<=4120;id++)LeaseExit(controller.GetChildByID(id,true)as Button,controller,typeof(BuildController),"OnToolSelectionPuckButtonClick");
   Type puck=typeof(BuildController).Assembly.GetType("Sims3.UI.Hud.PuckController");
   if(puck!=null){LeaseExit(controller.GetChildByID(2415915008u+2563,true)as Button,null,puck,"OnBuyClick");LeaseExit(controller.GetChildByID(2415915008u+2564,true)as Button,null,puck,"OnLiveClick");}
  }
  private void LeaseExit(Button button,object target,Type type,string method)
  {
   if(button==null)return;
   UIEventHandler<UIButtonClickEventArgs> original=null;
   UIEventHandler<UIButtonClickEventArgs> replacement=delegate(WindowBase sender,UIButtonClickEventArgs e){
    UIEventHandler<UIButtonClickEventArgs> next=original;Sims3.Gameplay.Function exit=NavigationExit;
    try{Bootstrap.Trace("AWNING_NAVIGATION; button="+sender.ID+"; native="+method);if(exit!=null)exit();}finally{next(sender,e);}
   };
   original=(UIEventHandler<UIButtonClickEventArgs>)Bind(button,target,type,678582774,method,replacement);
  }
  private void UndoClick(WindowBase sender,UIButtonClickEventArgs e)
  {e.Handled=true;if(!Disposed&&UndoAction!=null)UndoAction();}
  private void RedoClick(WindowBase sender,UIButtonClickEventArgs e)
  {e.Handled=true;if(!Disposed&&RedoAction!=null)RedoAction();}
  internal void UpdateHistory(bool canUndo,bool canRedo)
  {if(Disposed)return;if(UndoButton!=null&&!UndoButton.Disposed)UndoButton.Enabled=canUndo;if(RedoButton!=null&&!RedoButton.Disposed)RedoButton.Enabled=canRedo;}
  private void Mouse(WindowBase sender,UIMouseEventArgs e)
  {
   if(Disposed||Scene==null)return;
   if(Scene.IgnoreMouseFromCamera||(e.Modifiers&(Modifiers.kModifierMaskAlt|Modifiers.kModifierMaskMMB))!=0){NativeMouse(sender,e);return;}
   if(e.MouseKey==MouseKeys.kMouseRight){e.Handled=true;if(e.Type==7)Right();return;}
   if(e.Type!=8&&e.MouseKey!=MouseKeys.kMouseLeft){NativeMouse(sender,e);return;}
   ScenePickArgs pick=Scene.GetPickArgs();pick.mMouseEvent=e;e.Handled=true;
   try{
    if(e.Type==6){Captured=true;UIManager.SetCaptureTarget(InputContext.kICMouse,Scene);Down(Scene,ref pick);}
    else if(e.Type==7){
     // Commit BEFORE ReleaseCapture can notify focus/capture listeners.
     try{if(InScene)Up(Scene,ref pick);else Cancel();}finally{Release();}
    }
    else Move(Scene,ref pick);
   }catch(Exception ex){Release();Bootstrap.Error("Awning.Input",ex);Cancel();}
  }
  private void Focus(WindowBase sender,UIFocusChangeEventArgs e)
  {if(e.InputContext!=InputContext.kICMouse){NativeFocus(sender,e);return;}if(!Releasing){Captured=false;Cancel();}}
  private void Trigger(WindowBase sender,UITriggerEventArgs e)
  {
   Key(sender,e);if(e.Handled)return;
   if(e.TriggerCode>=0x02551010&&e.TriggerCode<=0x02551016){e.Handled=true;return;}
   NativeKey(sender,e);
  }
  private void TriggerUp(WindowBase sender,UITriggerEventArgs e)
  {if(e.TriggerCode==0x02551000||e.TriggerCode==0x02551001||e.TriggerCode==0x02551003||e.TriggerCode>=0x02551010&&e.TriggerCode<=0x02551016){e.Handled=true;return;}NativeKeyUp(sender,e);}
  internal bool InScene
  {get{WindowBase w=UIManager.GetWindowFromPoint(UIManager.GetCursorPosition());for(int i=0;w!=null&&i<32;i++,w=w.Parent)if(w==Scene)return true;return false;}}
  internal void Release()
  {
   if(!Captured||Scene==null)return;Captured=false;if(Scene.Disposed)return;Releasing=true;
   try{if(UIManager.GetCaptureTarget(InputContext.kICMouse)==Scene)UIManager.ReleaseCapture(InputContext.kICMouse,Scene);}finally{Releasing=false;}
  }
  internal void Cursor(bool erase,bool valid)
  {if(Scene==null||Scene.Disposed)return;UIManager.SetOverrideCursor(0);Scene.CursorID=valid?(erase?0x05aed105u:0x05aed10au):0x0653e104u;}
  private static void ReleaseSafely(string stage,Sims3.Gameplay.Function action)
  {try{action();}catch(Exception ex){Bootstrap.Error("Awning.InputRelease."+stage,ex);}}
  public void Dispose()
  {
   if(Disposed)return;Disposed=true;
   ReleaseSafely("Capture",Release);
   for(int i=Leases.Count-1;i>=0;i--)ReleaseSafely("Delegate",Leases[i].Restore);Leases.Clear();NavigationExit=null;
   ReleaseSafely("Undo",delegate{if(UndoButton!=null&&!UndoButton.Disposed)UndoButton.Enabled=PreviousUndoEnabled;});
   ReleaseSafely("Redo",delegate{if(RedoButton!=null&&!RedoButton.Disposed)RedoButton.Enabled=PreviousRedoEnabled;});
   UndoButton=RedoButton=null;UndoAction=RedoAction=null;
   ReleaseSafely("Cursor",delegate{if(Scene!=null&&!Scene.Disposed){Scene.CursorID=PreviousCursor;UIManager.SetOverrideCursor(0);}});Scene=null;
  }
 }
}
