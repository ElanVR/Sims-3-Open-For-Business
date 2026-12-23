using System;
namespace Elanvr.OpenForBusiness
{
    [Flags]
    public enum CustomerActivity { None=0, Shopping=1, Dining=2, Styling=4, Admission=8 }

    public static class MixedBusinessRules
    {
        // Kind remains serialized solely so old saves can migrate. Facilities
        // determine the services; an old venue alone implies paid admission.
        public static void Migrate(BusinessData business)
        {
            if(business==null||business.MixedServicesVersion>0)return;
            business.AdmissionEnabled=business.Kind==BusinessKind.Venue;
            business.MixedServicesVersion=1;
        }
        public static CustomerActivity Choose(CustomerActivity current,CustomerActivity completed,CustomerActivity offered,bool hungry,int roll)
        {
            if(current!=CustomerActivity.None&&(offered&current)!=0&&(completed&current)==0)return current;
            CustomerActivity available=offered&~completed;
            if(hungry&&(available&CustomerActivity.Dining)!=0)return CustomerActivity.Dining;
            CustomerActivity[] services={CustomerActivity.Shopping,CustomerActivity.Dining,CustomerActivity.Styling};
            int count=0;foreach(CustomerActivity service in services)if((available&service)!=0)count++;
            if(count==0)return (offered&CustomerActivity.Shopping)!=0?CustomerActivity.Shopping:(available&CustomerActivity.Admission)!=0?CustomerActivity.Admission:CustomerActivity.None;
            int selected=(roll&int.MaxValue)%count;
            foreach(CustomerActivity service in services)if((available&service)!=0&&selected--==0)return service;
            return CustomerActivity.None;
        }
        public static bool CanStartService(bool dining,bool pending,bool queued,bool completed,int unpaidItems)
        {return !dining&&!pending&&!queued&&!completed&&unpaidItems==0;}
    }
}
