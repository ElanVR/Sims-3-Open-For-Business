using System;
using System.Collections.Generic;
using System.Globalization;

namespace Elanvr.OpenForBusiness
{
    // 0.39.5: timing of the mod's own work (maintenance steps, per-frame UI handlers, deferred tasks).
    // It only measures while OFBDEBUG is on (two clock reads per call) and writes the totals once a real minute.
    public static class OFBPerf
    {
        private sealed class Row{public long Count,Ticks,Max;}
        private static readonly Dictionary<string,Row> Rows=new Dictionary<string,Row>();
        private static DateTime Next=DateTime.MinValue,Since=DateTime.MinValue;
        public static bool On{get{return OFBDebug.Enabled;}}
        public static long Start(){return OFBDebug.Enabled?DateTime.UtcNow.Ticks:0;}
        public static void Stop(string label,long start)
        {
            if(start==0)return;long now=DateTime.UtcNow.Ticks,spent=now-start;Row r;
            if(!Rows.TryGetValue(label,out r)){r=new Row();Rows[label]=r;}r.Count++;r.Ticks+=spent;if(spent>r.Max)r.Max=spent;
            Flush(new DateTime(now,DateTimeKind.Utc));
        }
        private static string sLap;
        // Line-by-line probe: time since the previous mark goes to the previous mark's label.
        public static long Mark(string label,long t){if(t!=0&&sLap!=null)Stop(sLap,t);sLap=label;return label==null?0:Start();}
        public static void Run(string label,Sims3.Gameplay.Function action){long t=Start();try{action();}finally{Stop(label,t);}}
        private static string Ms(long ticks){return (ticks/10000.0).ToString("0.##",CultureInfo.InvariantCulture);}
        private static void Flush(DateTime now)
        {
            if(Since==DateTime.MinValue){Since=now;Next=now.AddSeconds(60);return;}
            if(now<Next)return;double window=(now-Since).TotalSeconds;Next=now.AddSeconds(60);Since=now;
            List<KeyValuePair<string,Row>> list=new List<KeyValuePair<string,Row>>(Rows);Rows.Clear();
            list.Sort(delegate(KeyValuePair<string,Row> a,KeyValuePair<string,Row> b){return b.Value.Ticks.CompareTo(a.Value.Ticks);});
            long total=0;foreach(KeyValuePair<string,Row> p in list)total+=p.Value.Ticks;
            Bootstrap.Trace("PERF_WINDOW; seconds="+window.ToString("0.#",CultureInfo.InvariantCulture)+"; labels="+list.Count+"; totalMs="+Ms(total)+"; perSecondMs="+(window<=0?"0":(total/10000.0/window).ToString("0.##",CultureInfo.InvariantCulture)));
            for(int i=0;i<list.Count&&i<30;i++){Row r=list[i].Value;Bootstrap.Trace("PERF; label="+list[i].Key+"; calls="+r.Count+"; totalMs="+Ms(r.Ticks)+"; avgMs="+Ms(r.Ticks/Math.Max(1,r.Count))+"; maxMs="+Ms(r.Max));}
        }
    }
}
