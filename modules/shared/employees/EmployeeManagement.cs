using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Interactions;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // Queue original commands without interrupting a linked service.
    public sealed class EmployeeManagement : ImmediateInteraction<Sim,Sim>
    {
        public enum Command { Assign, Unassign, Wage, Break, Resume, Home, Promote, Demote, Fire, Uniform, RemoveUniform, MindStore, StopMindStore, LayOff }
        private static string[] Names { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cambiar salario"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tomarse un descanso"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Volver al trabajo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Enviar a casa el resto de la jornada"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ascender a dirección"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Degradar dirección"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("¡A la calle!"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Elegir uniforme"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Llevar ropa informal"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Atención, tienda"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dejar de encargarse del negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Prescindir de empleado")}; } }
        [DoesntRequireTuning]
        public sealed class Definition : ImmediateInteractionDefinition<Sim,Sim,EmployeeManagement>
        {
            public Command Action; public StaffJob Job;
            public Definition(){} public Definition(Command action,StaffJob job){Action=action;Job=job;}
            public override string[] GetPath(bool female){return Action==Command.MindStore||Action==Command.StopMindStore?new string[0]:Action==Command.Assign?new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dirección..."),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar...")}:new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dirección...")};}
            protected override string GetInteractionName(Sim a,Sim t,InteractionObjectPair p){return Action==Command.Assign&&BusinessUI.PostJob(Job)?BusinessUI.JobNames[(int)Job]:Action==Command.Assign?new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vender artículos"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ser cajero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reponer artículos"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ordenar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricar para el negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ser chef"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ser estilista"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gerente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ser camarero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ser encargado de comedor")}[(int)Job]:Names[(int)Action];}
            public string Label(Sim actor,Sim target){return GetInteractionName(actor,target,null);}
            public bool Available(Sim actor,Sim target){GreyedOutTooltipCallback tip=null;return Test(actor,target,false,ref tip);}
            protected override bool Test(Sim a,Sim t,bool autonomous,ref GreyedOutTooltipCallback tip)
            {
                BusinessData b;StaffData employee;if(autonomous||!Context(a,t,out b,out employee))return false;
                if(Action==Command.Assign)return Job!=StaffJob.Manager&&(employee.Unassigned||employee.Job!=Job);
                if(Action==Command.Unassign)return !employee.Unassigned;
                if(Action==Command.Resume)return employee.OnBreak||employee.Unassigned;
                if(Action==Command.Break)return !employee.OnBreak&&!employee.SentHome;
                if(Action==Command.Home)return !employee.SentHome;
                if(Action==Command.Promote)return BusinessManagers.CanPromote(b,employee);
                if(Action==Command.Demote)return BusinessManagers.IsManager(employee);
                if(Action==Command.MindStore)return BusinessManagers.IsManager(employee)&&!employee.ManagerMindStore;
                if(Action==Command.StopMindStore)return BusinessManagers.IsManager(employee)&&employee.ManagerMindStore;
                if(Action==Command.RemoveUniform)return employee.HasUniform;
                return true;
            }
        }
        public static void Bind(Sim sim)
        {
            if(sim.Interactions!=null)foreach(InteractionObjectPair pair in new List<InteractionObjectPair>(sim.Interactions))if(pair!=null&&pair.InteractionDefinition is Definition)sim.RemoveInteractionByType(new Definition());
            foreach(Command command in Enum.GetValues(typeof(Command)))
                if(command==Command.Assign){foreach(StaffJob job in Enum.GetValues(typeof(StaffJob)))if(job!=StaffJob.Manager&&!BusinessUI.PostJob(job))sim.AddInteraction(new Definition(command,job));}
                else sim.AddInteraction(new Definition(command,StaffJob.Sales));
        }
        public static bool Context(Sim actor,Sim target,out BusinessData b,out StaffData employee)
        {
            b=null;employee=null;if(!Bootstrap.Ready||actor==null||target==null||actor==target||actor.SimDescription==null||target.SimDescription==null||!actor.SimDescription.TeenOrAbove||actor.HasBeenDestroyed||target.HasBeenDestroyed||actor.LotCurrent==null||actor.LotCurrent!=target.LotCurrent)return false;
            b=Registry.At(target.LotCurrent);if(b==null)return false;employee=b.Employee(target.SimDescription.SimDescriptionId);if(employee==null)return false;
            return BusinessManagers.CanDirect(actor,b,employee);
        }
        protected override bool Run(){Definition definition=InteractionDefinition as Definition;return definition!=null&&EmployeeOrder.Queue(Actor,Target,definition);}
        internal static bool Apply(Sim Actor,Sim Target,Definition d,EmployeeOrder order)
        {
            try{
                BusinessData b;StaffData employee;if(d==null||!d.Available(Actor,Target)||!Context(Actor,Target,out b,out employee))return false;
                // Rank and coordination requests do not interrupt a linked service.
                if(d.Action==Command.Promote)return BusinessManagers.Promote(b,employee);
                if(d.Action==Command.Demote)return BusinessManagers.Demote(b,employee);
                if(d.Action==Command.MindStore||d.Action==Command.StopMindStore)return BusinessManagers.SetMindStore(b,employee,d.Action==Command.MindStore);
                BusinessSession session=Market.Session(b,false);
                if(d.Action!=Command.Wage&&Busy(b,employee)){Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Espera a que termine el servicio para cambiar las tareas de este empleado."),false);return true;}
                if(d.Action==Command.Wage){BusinessData expected=b;StaffData expectedEmployee=employee;int generation=Bootstrap.Generation;int wage=order.Wage;if(wage>=0&&generation==Bootstrap.Generation&&Context(Actor,Target,out b,out employee)&&b==expected&&employee==expectedEmployee){Market.SettleWage(b,employee);employee.HourlyWage=BusinessRules.ClampWage(wage);}return true;}
                if(d.Action==Command.Fire||d.Action==Command.LayOff){BusinessData expected=b;StaffData expectedEmployee=employee;int generation=Bootstrap.Generation;if(generation==Bootstrap.Generation&&Context(Actor,Target,out b,out employee)&&b==expected&&employee==expectedEmployee&&!Busy(b,employee)){Market.SendEmployeeHome(b,employee);employee.Quit=true;}return true;}
                if(d.Action==Command.Home){Market.SendEmployeeHome(b,employee);return true;}
                if(d.Action==Command.Uniform){if(order.Uniform!=null)EmployeeUniforms.Assign(Target,b,employee,order.Uniform);return true;}
                if(d.Action==Command.RemoveUniform){RestoreUniform(Target,employee);employee.HasUniform=false;employee.BusinessUniformId=0;return true;}
                if(session!=null)session.ReleaseEmployee(employee.SimId,d.Action==Command.Break);
                // 0.38.30: a job the player gives releases the fixed posts (BusinessUI.ReleasePosts); a manager's order does not.
                if(d.Action==Command.Assign){if(Actor.IsSelectable)BusinessUI.ReleasePosts(b,employee.SimId,null);employee.Job=d.Job;employee.Unassigned=false;}
                else if(d.Action==Command.Unassign){if(Actor.IsSelectable)BusinessUI.ReleasePosts(b,employee.SimId,null);employee.Unassigned=true;}
                else if(d.Action==Command.Break){EmployeeNeeds.StartBreak(employee,Bootstrap.Now,false);}
                else if(d.Action==Command.Resume){employee.Unassigned=false;if(EmployeeNeeds.Resume(Target,b,employee,Bootstrap.Now)){employee.OnBreak=false;employee.AutomaticNeedBreak=false;}else Bootstrap.Notify(Actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Primero debe atender sus necesidades urgentes; después volverá a su tarea."),false);}
                
                return true;
            }catch(ResetException){throw;}catch(Exception ex){Bootstrap.Error("EmployeeManagement",ex);return false;}
        }
        internal static string BusyText(BusinessData b,StaffData employee)
        {BusinessSession session=Market.Session(b,false);return "checkoutReserved="+(session!=null&&session.CheckoutReserved(employee.SimId))+"; restaurantReserved="+RestaurantFlow.ReservedWorker(employee.SimId)+"; salonReserved="+SalonService.ReservedWorker(employee.SimId)+"; massage="+Massaging(employee);}
        internal static bool Busy(BusinessData b,StaffData employee)
        {BusinessSession session=Market.Session(b,false);return (session!=null&&session.CheckoutReserved(employee.SimId))||RestaurantFlow.ReservedWorker(employee.SimId)||SalonService.ReservedWorker(employee.SimId)||Massaging(employee);}
        private static bool Massaging(StaffData employee)
        {
#if GAME
            return ManagerMassage.Serving(employee.SimId);
#else
            return false;
#endif
        }
        private static void ChooseUniform(Sim actor,Sim target,BusinessData b,StaffData employee)
        {
            int generation=Bootstrap.Generation;BusinessUniformData chosen=BusinessUniformDialog.Show(actor,target,b,employee);
            BusinessData current;StaffData currentEmployee;
            if(chosen==null||generation!=Bootstrap.Generation||!Context(actor,target,out current,out currentEmployee)||current!=b||currentEmployee!=employee)return;
            if(Busy(b,employee))return;
            EmployeeUniforms.Assign(target,b,employee,chosen);
        }
        public static void ApplyUniform(Sim sim,StaffData employee)
        {
            if(employee.BusinessUniformId!=0){EmployeeUniforms.Apply(sim,employee);return;}
            if(sim==null||!employee.HasUniform||employee.UniformApplied||employee.SentHome)return;
            OutfitCategories category=(OutfitCategories)employee.UniformCategory;if(employee.UniformIndex<0||sim.SimDescription.GetOutfitCount(category)<=employee.UniformIndex)return;
            employee.OriginalOutfitCategory=(int)sim.CurrentOutfitCategory;employee.OriginalOutfitIndex=sim.CurrentOutfitIndex;
            employee.UniformApplied=sim.SwitchToOutfitWithoutSpin(category,employee.UniformIndex);
        }
        public static void RestoreUniform(Sim sim,StaffData employee)
        {
            if(employee.BusinessUniformId!=0||employee.UniformOutfitInstance!=0){EmployeeUniforms.Restore(sim,employee);return;}
            if(!employee.UniformApplied)return;employee.UniformApplied=false;
            if(sim!=null&&sim.SimDescription.GetOutfitCount((OutfitCategories)employee.OriginalOutfitCategory)>employee.OriginalOutfitIndex)sim.SwitchToOutfitWithoutSpin((OutfitCategories)employee.OriginalOutfitCategory,employee.OriginalOutfitIndex);
        }
    }
}
