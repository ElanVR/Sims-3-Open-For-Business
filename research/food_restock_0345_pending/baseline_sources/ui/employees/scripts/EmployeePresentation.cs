namespace Elanvr.OpenForBusiness
{
    public static class EmployeePresentation
    {
        public static uint MoraleColor(int satisfaction){return satisfaction>=70?0xff66e644u:satisfaction>=45?0xfff3df42u:satisfaction>=20?0xffff9438u:0xffee4444u;}
    }
}
