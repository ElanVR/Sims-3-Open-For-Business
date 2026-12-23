using System;
using System.Collections.Generic;
namespace Elanvr.OpenForBusiness
{
 public sealed class PerkChoice {public PerkTrack Track;public int Level;public PerkChoice(PerkTrack track,int level){Track=track;Level=level;}}
 // Selection is provisional until the original dialog's green check is clicked.
 public sealed class PerkSelection
 {
  private readonly int[] mOwned;private readonly int mPoints;
  public readonly List<PerkChoice> Pending=new List<PerkChoice>();
  public PerkSelection(int[] owned,int points){mOwned=(int[])owned.Clone();mPoints=Math.Max(0,points);}
  public int Available {get{return Math.Max(0,mPoints-Pending.Count);}}
  public bool Owned(PerkTrack track,int level){return level<mOwned[(int)track];}
  public bool Chosen(PerkTrack track,int level){foreach(PerkChoice p in Pending)if(p.Track==track&&p.Level==level)return true;return false;}
  public bool Toggle(PerkTrack track,int level){int n=(int)track;if(n<0||n>=5||level<0||level>=5||Owned(track,level))return false;if(Chosen(track,level)){Pending.RemoveAll(delegate(PerkChoice p){return p.Track==track&&p.Level>=level;});return true;}int next=mOwned[n];foreach(PerkChoice p in Pending)if(p.Track==track)next++;if(Available==0||level!=next)return false;Pending.Add(new PerkChoice(track,level));return true;}
  public static bool CanCommit(int[] owned,int points,IList<PerkChoice> choices){if(owned==null||owned.Length!=5||choices==null||choices.Count==0||points<choices.Count)return false;int[] levels=(int[])owned.Clone();foreach(PerkChoice p in choices){if(p==null||(int)p.Track<0||(int)p.Track>=5||p.Level<0||p.Level>=5||levels[(int)p.Track]!=p.Level)return false;levels[(int)p.Track]++;}return true;}
 }
}
