// Existing small regression executables do not model the TS3 routing engine.
// The dedicated 0.30.15 gate executes EmployeeRouting and native PushSimsStatic.
using Sims3.Gameplay.Actors;
using Sims3.Gameplay.Interactions;
namespace Sims3.Gameplay.Interfaces
{
 public enum BePushedCanCancelResult{Disallow,AllowForHigherPriority,Allow}
 public interface IBePushedCanCancel{BePushedCanCancelResult CanBePushedCancel(Sim pusher);}
}
namespace Elanvr.OpenForBusiness
{
 public static class EmployeeRouting
 {
  public delegate bool ResumeCheck();
  public static bool IsYield(object action){return false;}
  public static bool Pending(Sim actor){return false;}
  public static bool YieldIdle(Sim actor,object duty){return false;}
  public static Sims3.Gameplay.Interfaces.BePushedCanCancelResult Permit(object duty,Sim actor,Sim pusher,bool safe,ResumeCheck resume){return Sims3.Gameplay.Interfaces.BePushedCanCancelResult.Disallow;}
  public static void Maintain(){}public static void Stop(){}
 }
}
