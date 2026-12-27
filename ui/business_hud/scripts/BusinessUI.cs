using System;
using System.Collections.Generic;
using Sims3.Gameplay;
using Sims3.Gameplay.Abstracts;
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Autonomy;
using Sims3.Gameplay.CAS;
using Sims3.Gameplay.Core;
using Sims3.Gameplay.Interactions;
using Sims3.Gameplay.RealEstate;
using Sims3.Gameplay.Objects.Register;
using Sims3.Gameplay.Objects.FoodObjects;
using Sims3.SimIFace;
using Sims3.UI;

namespace Elanvr.OpenForBusiness
{
    // Original TS2 business artwork and geometry, hosted by TS3's UI engine.
    public static class BusinessUI
    {
        public const string HeaderName="Elanvr/OpenForBusiness:Name",HeaderState="Elanvr/OpenForBusiness:State";
        internal static string[] JobNames { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Caja"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reposición"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Limpieza"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricación"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cocina"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Estilismo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gerente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Camarero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Recepción"),LemonadePost,MasseusePost,VenuePosts.Label(StaffJob.Bartender),VenuePosts.Label(StaffJob.Barista),VenuePosts.Label(StaffJob.DJ)}; } }
        private static string[] BadgeNames { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Caja"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reposición"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cosmetología"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Flores"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Juguetes"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Robótica")}; } }
        private static string[] PerkNames { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Dinero"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Conexiones"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Percepción"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Motivación"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Proveedores")}; } }
        private static string[] PerkEffects { get { return new string[]{global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cinco ayudas económicas únicas"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Reputación, contactos y análisis de presupuesto"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ánimo, interés, comprador potencial y persuasión"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ánimo individual, discurso y recuperación del equipo"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Descuento de proveedores al reponer objetos del catálogo")}; } }
        public static ObjectPicker.RowInfo Row(object item,string name,string state){return new ObjectPicker.RowInfo(item,new List<ObjectPicker.ColumnInfo>{new ObjectPicker.TextColumn(name),new ObjectPicker.TextColumn(state)});}
        public static ObjectPicker.RowInfo Person(object item,SimDescription sim,string state){if(sim==null)return Row(item,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sim no disponible"),state);return new ObjectPicker.RowInfo(item,new List<ObjectPicker.ColumnInfo>{new ObjectPicker.ThumbAndTextColumn(sim.GetThumbnailKey(ThumbnailSize.Large,0),sim.FullName),new ObjectPicker.TextColumn(state)});}
        public static ObjectPicker.RowInfo ObjectRow(object item,GameObject obj,string name,string state){return obj==null?Row(item,name,state):new ObjectPicker.RowInfo(item,new List<ObjectPicker.ColumnInfo>{new ObjectPicker.ThumbAndTextColumn(obj.GetThumbnailKey(),name),new ObjectPicker.TextColumn(state)});}
        public static object Pick(string title,List<ObjectPicker.RowInfo> rows){return Pick(title,new List<ObjectPicker.TabInfo>{new ObjectPicker.TabInfo("",title,rows)});}
        public static object Pick(string title,List<ObjectPicker.TabInfo> tabs){if(!Bootstrap.Ready)return null;List<ObjectPicker.RowInfo> result=ObjectPickerDialog.Show(title,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seleccionar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Volver"),tabs,new List<ObjectPicker.HeaderInfo>{new ObjectPicker.HeaderInfo(HeaderName,HeaderName,310),new ObjectPicker.HeaderInfo(HeaderState,HeaderState,270)},1);return result==null||result.Count==0?null:result[0].Item;}
        private static string Action(string title,params string[] actions){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(string s in actions)rows.Add(Row(s,global::Elanvr.OpenForBusiness.OFBLocalization.Text(s),""));return Pick(title,rows) as string;}
        private static int? Number(string title,string prompt,int current,int min,int max){string value=StringInputDialog.Show(title,prompt,current.ToString(),true,9);int result;if(value==null||!int.TryParse(value,out result))return null;return Math.Max(min,Math.Min(max,result));}
        public static string BadgeSummary(TalentData t){string text="";for(int n=0;n<7;n++){int b=t.Badge((BadgeKind)n);if(b>0)text+=(text.Length==0?"":" · ")+BadgeNames[n]+" "+b;}return text.Length==0?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin insignias"):text;}
        public static string StaffRank(StaffData employee){return BusinessManagers.IsManager(employee)?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gerente"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleado");}
        // 0.38.28 (user 10/12/2026): fixed posts are named after the object: "Vendedor de limonada", "Fabricante de robots",
        // "Fabricante de juguetes", "Florista". Falls back to the task when the employee holds no post on the business lot.
        public static string StaffPost(BusinessData b,StaffData e)
        {
            if(e==null)return string.Empty;if(e.OnBreak||e.Unassigned||b==null)return StaffTask(e);bool held=false;
            try{
                Lot lot=Registry.Lot(b);if(lot!=null){
                    foreach(Sims3.Gameplay.Objects.ElanvrBusiness.LemonadeStand s in lot.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.LemonadeStand>())if(s.AssignedOperatorId==e.SimId)return LemonadePost;
                    held=true;
                    if(e.Job==StaffJob.Craft)foreach(Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench w in lot.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench>())if(w.AssignedEmployeeId==e.SimId)return WorkbenchPost(w.Kind);
                    foreach(Sims3.Gameplay.Objects.ElanvrBusiness.MassageTable t in lot.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.MassageTable>())if(t.AssignedMasseuseId==e.SimId)return MasseusePost;
                    if(VenuePosts.Post(b,e)!=null)return JobNames[(int)e.Job];
                }
            }catch(ResetException){throw;}catch(Exception){}
            if(held&&PostJob(e.Job))return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin asignar");
            return StaffTask(e);
        }
        // 0.38.31: tasks that belong to one object (the stand, the table); given and removed there.
        public static bool PostJob(StaffJob job){return job==StaffJob.Lemonade||job==StaffJob.Masseuse||VenueRules.Is(job);}
        // "Quitar asignación" on the stand or the table: the employee keeps no task of that object.
        public static void PostCleared(BusinessData b,ulong id,StaffJob job)
        {StaffData e=b==null||id==0?null:b.Employee(id);if(e!=null&&e.Job==job){e.Unassigned=true;e.Job=StaffJob.Sales;Bootstrap.Trace("STAFF_POST_CLEARED; employee="+id+"; job="+job);}}
        // A fixed post (stand, table) waits at High priority; an order or social the player queues (UserDirected
        // or above) must get through: the waiting loop yields, and the service does not push the post back at High
        // priority (which would cancel that social) until it has finished. 'own' are the post's own interactions.
        // Employees an owner is walking up to with an order (EmployeeOrder.Run): their post must not take them back meanwhile.
        public static System.Collections.Generic.List<ulong> Ordering{get{return StaffOrders.Pending;}}
        public static bool Called(Sim sim,params Type[] own)
        {
            if(sim==null||sim.InteractionQueue==null)return false;
            if(sim.SimDescription!=null&&Ordering.Contains(sim.SimDescription.SimDescriptionId))return true;
            foreach(InteractionInstance i in sim.InteractionQueue.InteractionList){
                if(i==null||i.GetPriority().Level<InteractionPriorityLevel.UserDirected)continue;
                bool mine=false;if(own!=null)foreach(Type t in own)if(t.IsInstanceOfType(i))mine=true;
                if(!mine)return true;
            }
            return false;
        }
        public static string LemonadePost{get{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Vendedor de limonada");}}
        public static string LemonadeAssign{get{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar vendedor de limonada");}}
        public static string MasseusePost{get{return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Masajista");}}
        // 0.38.30 (user, 10/12/2026: «asignar a sims a una cosa y luego cambiarlo a otra a veces no lo desvincula
        // correctamente»): an employee holds ONE fixed post. Every player assignment releases him from every other
        // post on the business lot (stand, workbench, massage table, salon chair, preferred register); keep is the
        // object he is being assigned to (null for a plain job). Posted at the stand or the table, a register,
        // workbench or salon job falls back to Sales so his info never names the post he left.
        public static void ReleasePosts(BusinessData b,ulong id,object keep)
        {
            if(b==null||id==0)return;StaffData e=b.Employee(id);string released="";
            GameObject keepObject=keep as GameObject;
            if(e!=null&&e.PreferredRegisterId!=0&&(keepObject==null||keepObject.ObjectId.Value!=e.PreferredRegisterId)){e.PreferredRegisterId=0;released+="register,";}
            if(e!=null&&e.VenuePostId!=0&&(keepObject==null||keepObject.ObjectId.Value!=e.VenuePostId)){e.VenuePostId=0;released+="venue,";VenuePosts.Leave(VenuePosts.SimOf(id));}
            Lot lot=Registry.Lot(b);
            if(lot!=null){
                foreach(Sims3.Gameplay.Objects.ElanvrBusiness.LemonadeStand s in lot.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.LemonadeStand>())if(s!=keep&&s.AssignedOperatorId==id){s.AssignedOperatorId=0;released+="stand,";}
                foreach(Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench w in lot.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.OFBWorkbench>())if(w!=keep&&w.AssignedEmployeeId==id){w.AssignedEmployeeId=0;w.AssignedRecipeId=0;w.AssignedPreset=0;w.AssignedName=w.AssignedDescription=null;released+="workbench,";}
                foreach(Sims3.Gameplay.Objects.ElanvrBusiness.MassageTable t in lot.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.MassageTable>())if(t!=keep&&t.AssignedMasseuseId==id){t.AssignedMasseuseId=0;released+="table,";}
                foreach(Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair c in lot.GetObjects<Sims3.Gameplay.Objects.ElanvrBusiness.SalonChair>())if(c!=keep&&c.AssignedStylist==id){c.AssignedStylist=0;released+="chair,";}
            }
            // 0.38.31: a post given at its object puts an employee left "Sin asignar" back to work
            // (bench 20261210_165238: the register kept him unassigned and idle).
            if(e!=null&&keepObject!=null&&e.Unassigned){e.Unassigned=false;released+="unassigned,";}
            // 0.38.31: a stand/table task never outlives its post. Leaving it (another object, a job, "Sin asignar")
            // drops it to the neutral task; the caller then sets the new one (Dirección > Asignar, a register...).
            if(e!=null&&PostJob(e.Job)&&!(keep is Sims3.Gameplay.Objects.ElanvrBusiness.LemonadeStand&&e.Job==StaffJob.Lemonade)&&!(keep is Sims3.Gameplay.Objects.ElanvrBusiness.MassageTable&&e.Job==StaffJob.Masseuse)&&!VenuePosts.Holds(keep,e.Job)){released+="job:"+e.Job+">Sales,";e.Job=StaffJob.Sales;}
            // 0.38.31: the stand and the table are tasks of their own (no more "Ventas" underneath).
            if(e!=null&&(keep is Sims3.Gameplay.Objects.ElanvrBusiness.LemonadeStand||keep is Sims3.Gameplay.Objects.ElanvrBusiness.MassageTable)){StaffJob job=keep is Sims3.Gameplay.Objects.ElanvrBusiness.LemonadeStand?StaffJob.Lemonade:StaffJob.Masseuse;if(e.Job!=job||e.Unassigned)released+="job:"+(e.Unassigned?"none":e.Job.ToString())+">"+job+",";e.Job=job;e.Unassigned=false;}
            StaffJob venue;if(e!=null&&VenuePosts.Job(keep,out venue)){if(e.Job!=venue||e.Unassigned)released+="job:"+(e.Unassigned?"none":e.Job.ToString())+">"+venue+",";e.Job=venue;e.Unassigned=false;}
            if(released.Length>0)Bootstrap.Trace("STAFF_POST_RELEASE; employee="+id+"; keep="+(keep==null?"job":keep.GetType().Name)+"; released="+released);
        }
        public static string WorkbenchPost(WorkbenchKind k){return k==WorkbenchKind.Robotics?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricante de robots"):k==WorkbenchKind.Flowers?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Florista"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Fabricante de juguetes");}
        public static string WorkbenchAssign(WorkbenchKind k){return k==WorkbenchKind.Robotics?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar fabricante de robótica"):k==WorkbenchKind.Flowers?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar florista"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar fabricante de juguetes");}
        public static string StaffTask(StaffData employee){return employee.OnBreak?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Descanso"):employee.Unassigned?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin asignar"):JobNames[(int)employee.Job];}
        // One staff picker for every business object (user, 10/12/2026): photo, current assignment and badges
        // of the staff of the object's business, present or not. Returns the chosen SimDescriptionId (ulong),
        // ClearAssignment for the optional clear row, or null.
        public const string HeaderAssignment="Elanvr/OpenForBusiness/Localization:E21E4BDC45F2EA0C",HeaderBadges="Elanvr/OpenForBusiness/Localization:6A49DF9ED245FF8C";
        public static readonly object ClearAssignment=new object();
        public static string Title(string pie){return (pie??string.Empty).TrimEnd('.','…',' ');}
        private static ObjectPicker.RowInfo StaffRow(ulong id,SimDescription sim,string assignment){return new ObjectPicker.RowInfo(id,new List<ObjectPicker.ColumnInfo>{new ObjectPicker.ThumbAndTextColumn(sim.GetThumbnailKey(ThumbnailSize.Large,0),sim.FullName),new ObjectPicker.TextColumn(assignment),new ObjectPicker.TextColumn(BadgeSummary(Registry.Talents(id)))});}
        public static object AssignStaff(Sim actor,string title,BusinessData b,Predicate<SimDescription> allow,Predicate<ulong> here,string clear,string clearState,bool includeActor)
        {
            if(!Bootstrap.Ready||b==null)return null;string assigned=global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignado aquí");List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();List<StaffPickerDialog.Entry> entries=new List<StaffPickerDialog.Entry>();
            if(includeActor&&actor!=null&&actor.SimDescription!=null&&b.Employee(actor.SimDescription.SimDescriptionId)==null&&(allow==null||allow(actor.SimDescription))){ulong self=actor.SimDescription.SimDescriptionId;bool mine=here!=null&&here(self);string text=mine?assigned:StaffRankOwner();rows.Add(StaffRow(self,actor.SimDescription,text));entries.Add(new StaffPickerDialog.Entry{Item=self,Id=self,Sim=actor.SimDescription,Assignment=text,Here=mine});}
            foreach(StaffData e in b.Employees){if(e.Quit)continue;SimDescription d=SimDescription.Find(e.SimId);if(d==null||allow!=null&&!allow(d))continue;bool mine=here!=null&&here(e.SimId);string text=mine?assigned:StaffPost(b,e);rows.Add(StaffRow(e.SimId,d,text));entries.Add(new StaffPickerDialog.Entry{Item=e.SimId,Id=e.SimId,Sim=d,Assignment=text,Here=mine});}
            if(rows.Count==0){Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Primero contrata un empleado desde el teléfono o la computadora."),true);return null;}
            // 0.38.28: the native list + card window (design A); the 0.38.27 ObjectPicker stays as the fallback.
            bool shown=false;object chosen=null;
            try{chosen=StaffPickerDialog.Show(Title(title),b,entries,clear);shown=true;}
            catch(ResetException){throw;}
            catch(Exception ex){Bootstrap.Error("Staff picker window",ex);}
            if(shown){if(chosen==null||!Bootstrap.Ready||!Registry.Data.Businesses.Contains(b))return null;if(chosen is ulong){StaffData e=b.Employee((ulong)chosen);if(e!=null&&e.Quit)return null;}return chosen;}
            // ObjectPicker picks each column's layout from the FIRST row: a text-only first cell hides every photo
            // (bench 20261210_083323). The clear row goes last, as a thumb-and-text cell without a thumbnail.
            if(clear!=null)rows.Add(new ObjectPicker.RowInfo(ClearAssignment,new List<ObjectPicker.ColumnInfo>{new ObjectPicker.ThumbAndTextColumn(new ThumbnailKey(),clear,0f,false),new ObjectPicker.TextColumn(clearState??global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin asignar")),new ObjectPicker.TextColumn(string.Empty)}));
            List<ObjectPicker.RowInfo> result=ObjectPickerDialog.Show(title,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Seleccionar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Volver"),new List<ObjectPicker.TabInfo>{new ObjectPicker.TabInfo("",title,rows)},new List<ObjectPicker.HeaderInfo>{new ObjectPicker.HeaderInfo(HeaderName,HeaderName,250),new ObjectPicker.HeaderInfo(HeaderAssignment,HeaderAssignment,150),new ObjectPicker.HeaderInfo(HeaderBadges,HeaderBadges,180)},1);
            if(result==null||result.Count==0||!Bootstrap.Ready||!Registry.Data.Businesses.Contains(b))return null;object item=result[0].Item;
            if(item is ulong){StaffData e=b.Employee((ulong)item);if(e!=null&&e.Quit)return null;}
            return item;
        }
        private static string StaffRankOwner(){return global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sin asignar");}
        public static bool Valid(Sim a,BusinessData b){return Bootstrap.Ready&&a!=null&&!a.HasBeenDestroyed&&Registry.Data.Businesses.Contains(b)&&Registry.Owns(a,b)&&Market.OwnsLot(a,Registry.Lot(b));}
        // Ownership authorizes explicit remote management. The live tracker
        // and scene tools always belong to the active actor's physical lot.
        public static bool ValidLocal(Sim actor,BusinessData business)
        {return Valid(actor,business)&&actor.LotCurrent!=null&&actor.LotCurrent==Registry.Lot(business)&&Registry.At(actor.LotCurrent)==business;}
        public static BusinessData Local(Sim actor)
        {BusinessData business=actor==null?null:Registry.At(actor.LotCurrent);return ValidLocal(actor,business)?business:null;}
        private static void OpenManagement(Sim actor,BusinessData business)
        {if(!Valid(actor,business))return;if(BusinessContext.Valid(actor,business))BusinessHud.Show(actor,business);else RemoteManagement(actor,business);}
        private static void RemoteManagement(Sim actor,BusinessData business)
        {
            int generation=Bootstrap.Generation;
            while(generation==Bootstrap.Generation&&Valid(actor,business)){
                Lot lot=Registry.Lot(business);if(lot==null)return;
                List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();
                rows.Add(Row("Info",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Información del negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · {1} · rango {2}",MixedBusiness.Description(business),lot.Name,business.Rank)));
                foreach(string command in new string[]{business.Open?"Cerrar negocio":"Abrir negocio","Ver movimientos","Contratar empleado","Convocar empleados","Enviar personal a casa","Precios","Horario","Gestión de gerentes","Configuración","Cambiar responsable"})rows.Add(Row(command,global::Elanvr.OpenForBusiness.OFBLocalization.Text(command),business.Name));
                if(MixedBusiness.HasDining(business))rows.Add(Row("Carta del restaurante",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Carta del restaurante"),lot.Name));
                string chosen=Pick(LotName(lot).Length==0?business.Name:business.Name+" · "+LotName(lot),rows)as string;
                if(chosen==null||generation!=Bootstrap.Generation||!Valid(actor,business))return;
                if(chosen=="Info")SimpleMessageDialog.Show(business.Name,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Solar: {0}\n{1} · {2}\nRango: {3} · Fidelidad: {4} estrellas\nBeneficio acumulado: §{5}\nEmpleados: {6}",lot.Name,MixedBusiness.Description(business),(business.Open?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abierto"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cerrado")),business.Rank,business.TotalStars,business.Profit,Market.EmployeeCount(business)));
                else Execute(actor,business,chosen,0);
            }
        }
        // 0.40.10 (user, TS2 difference 19): as with the TS2 telephone, a teenager may own and run a business at home; other lots need an adult.
        public static bool AgeAllows(SimDescription sim,Lot lot,Lot home){return sim!=null&&(sim.YoungAdultOrAbove||sim.TeenOrAbove&&sim.IsHuman&&lot!=null&&lot==home);}
        public static bool CanCreate(Sim actor,Lot lot)
        {BusinessData prior=Registry.At(lot);return Bootstrap.Ready&&actor!=null&&!actor.HasBeenDestroyed&&actor.SimDescription!=null&&lot!=null&&AgeAllows(actor.SimDescription,lot,actor.LotHome)&&Market.OwnsLot(actor,lot)&&(prior==null||prior.PublicCommunity);}
        // 0.38.24: a lot without a name (bench 20261210_035302 showed "abrir un negocio en ?") falls back to its street address;
        // 0.38.26: with neither, callers say "este solar" (user, 10/12/2026) instead of the native lot type ("No se permiten visitantes").
        public static string LotName(Lot lot){if(lot==null)return string.Empty;string n=lot.Name;if(string.IsNullOrEmpty(n))n=lot.Address;return n??string.Empty;}
        public static bool ConfirmCreation(Sim actor,Lot lot)
        {
            if(!CanCreate(actor,lot))return false;int generation=Bootstrap.Generation;
            string text=lot.IsCommunityLot||lot!=actor.LotHome?(LotName(lot).Length==0?OFBLocalization.Text("¿Seguro que quieres abrir un negocio en este solar?"):OFBLocalization.Text("¿Seguro que quieres abrir un negocio en {0}?",LotName(lot))):OFBLocalization.Text("¿Quieres poner en marcha un negocio en casa que sea propiedad de {0}? Para abrir un negocio en un solar comunitario de tu propiedad, usa Bienes Inmuebles en una computadora.",actor.SimDescription.FullName);
            return TwoButtonDialog.Show(text,OFBLocalization.Text("Sí"),OFBLocalization.Text("No"))&&generation==Bootstrap.Generation&&CanCreate(actor,lot);
        }
        public static bool OpenOwnedCommunity(Sim actor)
        {
            if(actor==null||!Bootstrap.Ready)return false;int generation=Bootstrap.Generation;List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();
            foreach(Lot lot in LotManager.AllLots)if(lot.IsCommunityLot&&CanCreate(actor,lot))rows.Add(Row(lot,LotName(lot),OFBLocalization.Text("Propiedad del hogar")));
            if(rows.Count==0){SimpleMessageDialog.Show(OFBLocalization.Text("Abrir Negocio en solar comunitario propio"),OFBLocalization.Text("Tu unidad doméstica no tiene solares comunitarios disponibles para abrir un negocio."));return false;}
            Lot chosen=Pick(OFBLocalization.Text("Abrir Negocio en solar comunitario propio"),rows) as Lot;
            if(chosen==null||generation!=Bootstrap.Generation||!chosen.IsCommunityLot||!ConfirmCreation(actor,chosen))return false;
            BusinessData business=Market.Create(actor,chosen,BusinessKind.Retail,LotName(chosen).Length==0?OFBLocalization.Text("Negocio de {0}",actor.SimDescription.FullName):LotName(chosen));if(business==null)return false;Market.SetPriceBand(business,3,false);
            if(BusinessManagers.OwnerPresent(business))Market.SetOpen(business,true);OpenManagement(actor,business);return true;
        }
        // Immediate creation from phone or a business fixture follows one
        // registration, price, opening and HUD sequence. Create alone is neutral.
        public static bool StartBusiness(Sim actor,Lot lot)
        {
            if(!Bootstrap.Ready||actor==null||lot==null||actor.LotCurrent!=lot||!ConfirmCreation(actor,lot)||actor.LotCurrent!=lot)return false;
            BusinessData business=Market.Create(actor,lot,BusinessKind.Retail,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Negocio de {0}",actor.SimDescription.FullName));if(business==null)return false;
            Market.SetPriceBand(business,3,false);if(!Market.SetOpen(business,true))return false;
            BusinessHud.Show(actor,business);Bootstrap.Trace("BUSINESS_STARTED; lot="+business.LotId+"; owner="+business.OwnerSimId+"; open="+business.Open);return true;
        }
        public static void PhoneAction(Sim actor,int command){PhoneAction(actor,command,actor==null?null:actor.LotCurrent);}
        // 0.38.19: lot = the device's lot (the Sim's lot for a cell phone); registration works on any lot the household owns.
        public static void PhoneAction(Sim actor,int command,Lot lot)
        {
            if(command==4){CheckInBusiness(actor);return;}
            if(actor==null||lot==null)return;
            BusinessData b=Registry.At(lot);
            if(command==0){if(actor.LotCurrent!=lot||Registry.At(lot)!=null||!CanCreate(actor,lot))return;
                // Registration is neutral; the lot offers all configured services.
                if(!Bootstrap.Ready||actor.LotCurrent!=lot||Registry.At(lot)!=null)return;
                StartBusiness(actor,lot);return;}
            if(!Valid(actor,b))return;
            if(command==1)Hire(actor,b);
            else if(command==2&&Market.IsHomeBusiness(b)&&TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Cerrar definitivamente {0}? Se liquidarán los salarios y se retirarán las etiquetas de venta. Tus objetos y el solar se conservarán.",b.Name),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Sí"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("No"))){if(Valid(actor,b))Market.Unregister(b);}
            else if(command==3)BusinessHud.Show(actor,b);
        }
        public static void Prices(Sim actor,BusinessData b,bool all){if(!Valid(actor,b))return;int? band=BusinessDialog.Price(actor,b,all);if(band.HasValue&&Valid(actor,b))Market.SetPriceBand(b,band.Value,all);}
        public static void RestaurantPrices(Sim actor,BusinessData b){if(!Valid(actor,b))return;int? band=BusinessDialog.Price(actor,b,true,true);if(band.HasValue&&Valid(actor,b))b.RestaurantPricePercent=BusinessPresentation.PriceBands[band.Value];}
        public static void Show(Sim actor,Lot clicked){
            BusinessData local=Registry.At(clicked);if(Valid(actor,local)){OpenManagement(actor,local);return;}
            int generation=Bootstrap.Generation;
            while(Bootstrap.Ready&&generation==Bootstrap.Generation){
                List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();
                foreach(BusinessData b in Registry.Data.Businesses)if(b.World==(int)GameUtils.GetCurrentWorld()&&Registry.Owns(actor,b))rows.Add(Row(b,b.Name,global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0} · {1} · rango {2} · {3}",MixedBusiness.Description(b),(Registry.Lot(b)==null?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Solar no disponible"):Registry.Lot(b).Name),b.Rank,(b.Open?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abierto"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cerrado")))));
                if(clicked!=null&&Market.OwnsLot(actor,clicked)&&Registry.At(clicked)==null)rows.Add(Row("Create",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Registrar negocio en {0}",clicked.Name),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Propiedad del hogar")));
                if(actor.LotHome!=null&&actor.LotHome!=clicked&&Registry.At(actor.LotHome)==null)rows.Add(Row("Home",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abrir negocio en casa"),actor.LotHome.Name));
                rows.Add(Row("OwnedCommunity",OFBLocalization.Text("Abrir Negocio en solar comunitario propio"),OFBLocalization.Text("Propiedad del hogar")));rows.Add(Row("Remove",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Preparar desinstalación"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Revisar o preparar la retirada del mod")));
                object selected=Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abren Negocios · Mis negocios"),rows);if(selected==null||!Bootstrap.Ready||generation!=Bootstrap.Generation)return;
                BusinessData existing=selected as BusinessData;if(existing!=null){if(generation==Bootstrap.Generation)OpenManagement(actor,existing);return;}
                string command=selected as string;if(command=="Remove"){ModRemoval.ShowMenu(actor);return;}Lot lot=command=="Home"?actor.LotHome:clicked;
                if(command=="OwnedCommunity"){OpenOwnedCommunity(actor);return;}if(lot==null||!Market.OwnsLot(actor,lot)||Registry.At(lot)!=null)continue;
                // No exclusive business type is selected.
                string name=StringInputDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Nuevo negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Nombre del negocio"),lot.Name,false,60);if(string.IsNullOrEmpty(name))continue;
                if(!ConfirmCreation(actor,lot))continue;BusinessData added=Market.Create(actor,lot,BusinessKind.Retail,name.Trim());if(added!=null){OpenManagement(actor,added);return;}
            }
        }
        public static void AcquirePerk(Sim actor,BusinessData b,PerkTrack track,int level)
        {if(Valid(actor,b)&&Registry.Talents(b.OwnerSimId).Perks[(int)track]==level)BuyPerk(actor,b,track);}
        public static void ApplyPerks(Sim actor,BusinessData b,List<PerkChoice> choices)
        {
            if(!Valid(actor,b))return;TalentData t=Registry.Talents(b.OwnerSimId);if(!PerkSelection.CanCommit(t.Perks,t.PerkPoints,choices))return;
            BusinessPerkRuntime.Acquired(Registry.Owner(b)==null?SimDescription.Find(b.OwnerSimId):Registry.Owner(b).SimDescription);
            foreach(PerkChoice p in choices){t.Spend(p.Track);Bootstrap.Trace("PERK_ACQUIRED; owner="+b.OwnerSimId+"; lot="+b.LotId+"; track="+p.Track+"; level="+t.Perks[(int)p.Track]+"; points="+t.PerkPoints);if(p.Track==PerkTrack.Cash){int cash=BusinessRules.CashRewards[p.Level];Registry.Household(b).ModifyFamilyFunds(cash);}}
        }
        public static void Execute(Sim actor,BusinessData b,string command,ulong employeeId)
        {
            if(!Valid(actor,b))return;StaffData e=b.Employee(employeeId);
            if(command=="Abrir negocio"||command=="Cerrar negocio")Market.SetOpen(b,command=="Abrir negocio");
            else if(command=="Enviar personal a casa")Market.DismissStaff(b);
            else if(command=="Convocar empleados")Market.CallStaff(b);
            else if(command=="Contratar empleado")Hire(actor,b);
            else if(command=="Precios")Prices(actor,b,true);
            else if(command=="Configuración")Configure(actor,b);
            else if(command=="Horario")Schedule(actor,b);
            else if(command=="Gestión de gerentes")Managers(actor,b);
            else if(command=="Cambiar responsable")Owner(actor,b);
            else if(command=="Poner a la venta")SaleTool.Start(actor,b);
            else if(command=="Del inventario")Import(actor,b);
            else if(command=="Carta del restaurante")Menu(actor,b);
            else if(command=="Cocinar")Services.RequestCook(actor,b);
            else if(command=="Servicio de estilismo")Crafting.ChooseMakeover(actor,b);
            else if(command=="Trabajar en caja"){ShoppingRegister register=Market.Register(b);if(register!=null)actor.InteractionQueue.Add(WorkRegister.Singleton.CreateInstance(register,actor,new InteractionPriority(InteractionPriorityLevel.UserDirected),false,true));}
            else if(command=="Ver movimientos")Ledger(b);
            else if(command=="Retirar negocio"&&TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Retirar {0}? Se conservarán el solar y sus objetos.",b.Name),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Retirar"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar")))Market.Unregister(b);
            else if(e!=null){
                if(command=="Asignar tarea"){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();for(int n=0;n<JobNames.Length;n++)if(n!=(int)StaffJob.Manager&&!PostJob((StaffJob)n))rows.Add(Row((StaffJob)n,JobNames[n],global::Elanvr.OpenForBusiness.OFBLocalization.Text("Tarea principal")));object chosen=Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Asignar tarea"),rows);if(Valid(actor,b)&&!e.Quit&&chosen is StaffJob){ReleasePosts(b,e.SimId,null);e.Job=(StaffJob)chosen;}}
                else if(command=="Salario −§5"||command=="Salario +§5"){Market.SettleWage(b,e);e.HourlyWage=BusinessRules.ClampWage(e.HourlyWage+(command=="Salario +§5"?5:-5));}
                else if(command=="Descanso"){e.OnBreak=true;e.AutomaticNeedBreak=false;e.BreakUntil=Bootstrap.Now+30;BusinessSession session=Market.Session(b,false);if(session!=null)session.ReleaseEmployee(e.SimId);}
                else if(command=="Enviar a casa")Market.SendEmployeeHome(b,e);
                else if(command=="Promover a gerente"||command=="Degradar a empleado"||command=="Encargarse del negocio"||command=="Dejar de encargarse del negocio"){
                    SimDescription description=SimDescription.Find(e.SimId);Sim target=description==null?null:description.CreatedSim;BusinessData current;StaffData staff;
                    if(!ValidLocal(actor,b)||target==null||!EmployeeManagement.Context(actor,target,out current,out staff)||current!=b||staff!=e)return;
                    if(command=="Promover a gerente")BusinessManagers.Promote(b,e);
                    else if(command=="Degradar a empleado")BusinessManagers.Demote(b,e);
                    else BusinessManagers.SetMindStore(b,e,command=="Encargarse del negocio");
                }
                else if(command=="Despedir"&&TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("¿Despedir a este empleado y liquidar su salario pendiente?"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Despedir"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar"))){if(Valid(actor,b)){SimDescription fired=SimDescription.Find(e.SimId);Market.SendEmployeeHome(b,e);e.Quit=true;EmployeeFeelings.Order(b,actor.SimDescription,fired,"Fire",EmployeeFeelings.TakesItWell(actor.SimDescription,fired,true));}}
            }
        }
        public static void Stock(Sim actor,StockData stock)
        {BusinessData business=Registry.ForStock(stock);if(stock!=null&&!stock.Removed&&Valid(actor,business))PetPriceDialog.ShowStock(actor,business,stock.ClickTarget);}
        private static void Mark(Sim actor,BusinessData b){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(GameObject obj in Registry.Lot(b).GetObjects<GameObject>())if(Market.CanMark(obj)&&Registry.StockFor(obj)==null&&obj.InWorld&&obj.UseCount==0)rows.Add(ObjectRow(obj,obj,obj.CatalogName,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Valor §{0}",obj.Value)));GameObject selected=Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Poner mercancía a la venta"),rows) as GameObject;if(selected!=null&&Valid(actor,b))Market.Mark(b,selected);}
        private static void Import(Sim actor,BusinessData b){
            List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(GameObject obj in actor.Inventory.FindAll<GameObject>(false))if(Market.CanMark(obj)&&Market.IsCrafted(obj)&&Registry.StockFor(obj)==null)rows.Add(ObjectRow(obj,obj,obj.CatalogName,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Mover al negocio; no se crea una copia")));
            GameObject selected=Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Añadir mercancía del inventario"),rows) as GameObject;if(selected==null||!Valid(actor,b)||actor.LotCurrent!=Registry.Lot(b))return;
            Inventory inventory=Inventory.ParentInventory(selected);if(inventory==null||!inventory.TryToRemove(selected))return;
            Vector3 pos=actor.Position,forward=actor.ForwardVector;if(!GlobalFunctions.FindGoodLocationNearby(selected,ref pos,ref forward)){inventory.TryToAdd(selected);return;}
            selected.SetPosition(pos);selected.SetForward(forward);selected.AddToWorld();if(selected.LotCurrent!=Registry.Lot(b)||Market.Mark(b,selected)==null)inventory.TryToMove(selected);
        }
        private static void Hire(Sim actor,BusinessData b){List<ulong> chosen=BusinessDialog.Hire(actor,b);if(!Valid(actor,b))return;int hired=0;foreach(ulong id in chosen)if(Market.Hire(b,SimDescription.Find(id)))hired++;if(chosen.Count>0)Bootstrap.Notify(actor,global::Elanvr.OpenForBusiness.OFBLocalization.Text("Empleados contratados: {0}. Personal: {1}.",hired,Market.EmployeeCount(b)),hired!=chosen.Count);}
        private static void Configure(Sim actor,BusinessData b){string action=Action(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Configuración"),"Cambiar nombre","Precios de la carta","Precios de mercancía","Precio del servicio","Entrada por hora",b.AdmissionEnabled?"Desactivar entrada de pago":"Activar entrada de pago","Reposición automática","Preparar desinstalación");
            if(action=="Cambiar nombre"){string name=StringInputDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Nombre del negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Nombre"),b.Name,false,60);if(!string.IsNullOrEmpty(name))b.Name=name.Trim();}
            else if(action=="Precios de mercancía")Prices(actor,b,true);
            else if(action=="Precios de la carta")RestaurantPrices(actor,b);
            else if(action=="Activar entrada de pago"||action=="Desactivar entrada de pago"){MixedBusinessRules.Migrate(b);b.AdmissionEnabled=action=="Activar entrada de pago";}
            else if(action=="Precio del servicio"&&SalonService.HasChairs(b))SalonService.ConfigurePrices(actor,b);
            else if(action=="Precio del servicio"){int? price=Number(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Precio por servicio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Por cambio de imagen; el restaurante usa su propia carta"),b.ServicePrice,1,100000);if(price.HasValue)b.ServicePrice=price.Value;}
            else if(action=="Entrada por hora"){int? price=Number(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Entrada"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Pago por hora simulada dentro del local"),b.AdmissionHourly,1,999999);if(price.HasValue)b.AdmissionHourly=price.Value;}
            else if(action=="Reposición automática")b.AutoRestock=!b.AutoRestock;
            else if(action=="Preparar desinstalación")ModRemoval.ShowMenu(actor);
        }
        private static void Schedule(Sim actor,BusinessData b)
        {
            int generation=Bootstrap.Generation;string action=Action(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Horario"),"Apertura automática","Hora de apertura","Hora de cierre","Gestión de gerentes");
            if(action==null||generation!=Bootstrap.Generation||!Valid(actor,b))return;
            if(action=="Apertura automática")b.AutomaticHours=!b.AutomaticHours;
            else if(action=="Gestión de gerentes")Managers(actor,b);
            else{int? value=Number(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Horario"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Hora de 0 a 23"),action=="Hora de apertura"?b.OpenHour:b.CloseHour,0,23);if(value.HasValue&&generation==Bootstrap.Generation&&Valid(actor,b)){if(action=="Hora de apertura")BusinessScheduleRules.SetAllHours(b,value.Value,-1);else BusinessScheduleRules.SetAllHours(b,-1,value.Value);}}
        }
        public static void CheckInBusiness(Sim actor)
        {
            if(!BusinessManagers.CanCheckIn(actor))return;int generation=Bootstrap.Generation;List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();
            foreach(BusinessData business in Registry.Data.Businesses)if(Valid(actor,business)&&business.World==(int)GameUtils.GetCurrentWorld()&&BusinessManagers.CallAvailable(business))rows.Add(Row(business,business.Name,Registry.Lot(business).Name+" · "+(business.Open?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Abierto"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cerrado"))));
            BusinessData chosen=Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar negocio con el gerente"),rows)as BusinessData;
            if(chosen==null||generation!=Bootstrap.Generation||!Valid(actor,chosen)||!BusinessManagers.HasAssignedManager(chosen))return;
            BusinessManagerCall.Queue(actor,chosen);
        }
        private static void Managers(Sim actor,BusinessData b)
        {
            int generation=Bootstrap.Generation;
            while(generation==Bootstrap.Generation&&Valid(actor,b)){
                List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();rows.Add(Row("Report",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Informe del gerente"),b.Name));
                if(BusinessManagers.CallAvailable(b))rows.Add(Row("CheckIn",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Consultar negocio con el gerente"),b.Name));
                foreach(StaffData candidate in b.Employees)if(!candidate.Quit){SimDescription candidateDescription=SimDescription.Find(candidate.SimId);string state=StaffRank(candidate)+" · "+StaffPost(b,candidate);rows.Add(Person(candidate,candidateDescription,state));}
                object chosen=Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gestión de gerentes · {0}",b.Name),rows);if(chosen==null||generation!=Bootstrap.Generation||!Valid(actor,b))return;
                if(chosen as string=="Report"){SimpleMessageDialog.Show(b.Name,BusinessManagers.Report(b));continue;}
                if(chosen as string=="CheckIn"){BusinessManagerCall.Queue(actor,b);return;}
                StaffData employee=chosen as StaffData;if(employee==null||employee.Quit||b.Employee(employee.SimId)!=employee)continue;
                SimDescription description=SimDescription.Find(employee.SimId);Sim target=description==null?null:description.CreatedSim;BusinessData current;StaffData currentEmployee;
                if(!ValidLocal(actor,b)||target==null||!EmployeeManagement.Context(actor,target,out current,out currentEmployee)||current!=b||currentEmployee!=employee){SimpleMessageDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Gestión de gerentes"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Acércate al empleado en el negocio para cambiar su rango o encargarle la gestión."));continue;}
                List<ObjectPicker.RowInfo> actions=new List<ObjectPicker.RowInfo>();
                if(BusinessManagers.CanPromote(b,employee))actions.Add(Row("Promover a gerente",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ascender a gerente"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Conserva su tarea y su salario pactado")));
                if(BusinessManagers.IsManager(employee)){actions.Add(Row("Degradar a empleado",global::Elanvr.OpenForBusiness.OFBLocalization.Text("Degradar a empleado"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Conserva su tarea y su salario pactado")));string command=employee.ManagerMindStore?"Dejar de encargarse del negocio":"Encargarse del negocio";actions.Add(Row(command,global::Elanvr.OpenForBusiness.OFBLocalization.Text(command),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Coordinar a los empleados")));}
                if(actions.Count==0){SimpleMessageDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ascenso a gerente"),!Registry.Lot(b).IsCommunityLot?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Solo se puede ascender a gerente en un negocio de un solar comunitario."):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Necesita cinco niveles de insignia en total. Oro cuenta como tres y plata como dos."));continue;}
                string action=Pick(description.FullName,actions)as string;if(action!=null&&generation==Bootstrap.Generation&&Valid(actor,b))Execute(actor,b,action,employee.SimId);
            }
        }
        private static void Owner(Sim actor,BusinessData b){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();foreach(SimDescription d in actor.Household.SimDescriptions)if(AgeAllows(d,Registry.Lot(b),actor.LotHome)&&!d.IsDead)rows.Add(Person(d,d,d.SimDescriptionId==b.OwnerSimId?global::Elanvr.OpenForBusiness.OFBLocalization.Text("Responsable actual"):global::Elanvr.OpenForBusiness.OFBLocalization.Text("Las ventajas personales no se duplican")));SimDescription chosen=Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Responsable del negocio"),rows)as SimDescription;if(chosen!=null&&Valid(actor,b)&&chosen.Household==actor.Household&&!chosen.IsDead){Market.SetOpen(b,false);Market.DismissStaff(b);b.OwnerSimId=chosen.SimDescriptionId;b.Record(Bootstrap.Now,new global::Elanvr.OpenForBusiness.LedgerText("Cambio de responsable: {0}",chosen.FullName),0);}}
        private static void Ledger(BusinessData b){List<ObjectPicker.RowInfo> rows=new List<ObjectPicker.RowInfo>();for(int n=b.Ledger.Count-1;n>=0;n--){LedgerEntry entry=b.Ledger[n];rows.Add(Row(entry,entry.DisplayDescription,(entry.Amount>=0?"+":"")+"§"+entry.Amount));}Pick(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cuentas · Beneficio §{0} · Stock §{1} · Salarios §{2}",b.Profit,b.StockExpenses,b.WageExpenses),rows);}
        private static void BuyPerk(Sim actor,BusinessData b,PerkTrack track){TalentData talents=Registry.Talents(b.OwnerSimId);int level=talents.Perks[(int)track];if(level>=5||talents.PerkPoints<=0){SimpleMessageDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("Ventaja del negocio"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Esta rama está completa o no tienes puntos disponibles."));return;}if(!TwoButtonDialog.Show(global::Elanvr.OpenForBusiness.OFBLocalization.Text("{0}\n{1}\nConsume un punto de ventaja.",BusinessRules.PerkNames[(int)track][level],BusinessRules.PerkDescriptions[(int)track][level]),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Adquirir"),global::Elanvr.OpenForBusiness.OFBLocalization.Text("Cancelar")))return;if(!Valid(actor,b))return;BusinessPerkRuntime.Acquired(SimDescription.Find(b.OwnerSimId));if(!talents.Spend(track))return;Bootstrap.Trace("PERK_ACQUIRED; owner="+b.OwnerSimId+"; lot="+b.LotId+"; track="+track+"; level="+talents.Perks[(int)track]+"; points="+talents.PerkPoints);if(track==PerkTrack.Cash){int cash=BusinessRules.CashRewards[level];Registry.Household(b).ModifyFamilyFunds(cash);}}
        private static void Menu(Sim actor,BusinessData b){RestaurantMenuDialog.Show(actor,b);}
    }
}
