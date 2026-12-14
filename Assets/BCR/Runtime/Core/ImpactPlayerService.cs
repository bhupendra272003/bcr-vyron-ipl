using System.Linq;using System.Collections.Generic;using BCR.IPL.Data;
namespace BCR.IPL.Core{
public static class ImpactPlayerService{
public static bool TryApplyAtInningsBreak(TeamData team,List<PlayerData> bench,string impactPlayerId,bool atInningsBreak,bool alreadyUsed,out PlayerData replaced,out string reason){
replaced=null;reason=string.Empty;
if(!atInningsBreak){reason="Impact Player can only be introduced at the innings break.";return false;}
if(alreadyUsed){reason="This franchise has already used its Impact Player.";return false;}
if(team==null||team.players==null||team.players.Count!=11){reason="An Impact Player requires an active XI of exactly 11 players.";return false;}
if(bench==null){reason="Bench is unavailable.";return false;}
var incoming=bench.FirstOrDefault(p=>p.id==impactPlayerId);
if(incoming==null||string.IsNullOrWhiteSpace(incoming.id)||team.players.Any(p=>p.id==incoming.id)){reason="The selected Impact Player is not available on the bench.";return false;}
int bowlingNow=team.players.Count(SquadRules.IsBowlingOption);
int overseasNow=team.players.Count(p=>p.isOverseas);
int keepersNow=team.players.Count(p=>p.role==PlayerRole.WicketKeeper);
var outgoing=team.players.Where(p=>{
int bowlingAfter=bowlingNow-(SquadRules.IsBowlingOption(p)?1:0)+(SquadRules.IsBowlingOption(incoming)?1:0);
int overseasAfter=overseasNow-(p.isOverseas?1:0)+(incoming.isOverseas?1:0);
int keepersAfter=keepersNow-(p.role==PlayerRole.WicketKeeper?1:0)+(incoming.role==PlayerRole.WicketKeeper?1:0);
return bowlingAfter>=SquadRules.MinBowlingOptionsXI&&overseasAfter<=SquadRules.MaxOverseasXI&&(keepersNow==0||keepersAfter>=1);
}).OrderBy(p=>SquadRules.IsBowlingOption(p)?1:0).ThenBy(p=>p.ratings==null?0:p.ratings.Overall).FirstOrDefault();
if(outgoing==null){reason="No legal outgoing player preserves the five-bowler and four-overseas limits.";return false;}
int index=team.players.FindIndex(p=>p.id==outgoing.id);
if(index<0){reason="The outgoing player could not be found in the active XI.";return false;}
team.players[index]=incoming;bench.Remove(incoming);bench.Add(outgoing);
incoming.currentTeamId=team.id;outgoing.currentTeamId=team.id;replaced=outgoing;
reason=incoming.fullName+" replaces "+outgoing.fullName;
return true;
}
}
}