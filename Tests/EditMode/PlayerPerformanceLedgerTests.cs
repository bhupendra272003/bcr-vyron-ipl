using NUnit.Framework;
using IPLLegends.Players;
using IPLLegends.Rules;
namespace IPLLegends.Tests
{
 public sealed class PlayerPerformanceLedgerTests
 {
  private static DeliveryOutcome Ball(string striker,string bowler,int runs=0,ExtraType extra=ExtraType.None)
   =>new DeliveryOutcome{strikerId=striker,bowlerId=bowler,batterRuns=runs,extraType=extra};
  [Test] public void CompletedMaidenOverIsRecordedOnlyOnceAndSurvivesSnapshot()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("maiden-match");
   for(int i=0;i<6;i++) l.RegisterDelivery(Ball("batter","bowler"),"home","away");
   Assert.IsTrue(l.RegisterCompletedOver("maiden-match|I1|O1","bowler","away",6,0));
   Assert.IsFalse(l.RegisterCompletedOver("maiden-match|I1|O1","bowler","away",6,0));
   var restored=PlayerPerformanceLedger.FromSnapshot(l.ExportSnapshot());
   Assert.AreEqual(1,restored.GetPlayerMatchHistory("bowler")[0].maidens);
   Assert.IsFalse(restored.RegisterCompletedOver("maiden-match|I1|O1","bowler","away",6,0));
  }
  [Test] public void CompletedOverWithConcededRunsIsNotAMaiden()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("non-maiden");
   for(int i=0;i<6;i++) l.RegisterDelivery(Ball("batter","bowler"),"home","away");
   Assert.IsFalse(l.RegisterCompletedOver("non-maiden|I1|O1","bowler","away",6,1));
   Assert.AreEqual(0,l.GetPlayerMatchHistory("bowler")[0].maidens);
  }
  [Test] public void IncompleteOverCannotBeMarkedAsMaiden()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("partial-over");
   Assert.Throws<System.ArgumentOutOfRangeException>(() => l.RegisterCompletedOver("partial-over|I1|O1","bowler","away",5,0));
  }
  [Test] public void OrangeAndPurpleCapsAggregateFromOutcomes()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(Ball("a","x",4),"home","away");l.RegisterDelivery(Ball("a","x",6),"home","away");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="b",bowlerId="x",isWicket=true,wicketKind=WicketKind.Bowled,dismissedPlayerId="b"},"home","away");
   Assert.AreEqual("a",l.GetLeaderboard(PerformanceCategory.OrangeCap)[0].performance.playerId);
   Assert.AreEqual("x",l.GetLeaderboard(PerformanceCategory.PurpleCap)[0].performance.playerId);
   Assert.AreEqual(10,l.GetLeaderboard(PerformanceCategory.OrangeCap)[0].performance.runs);
  }
  [Test] public void BoundariesAndStrikeRateUseBallsFaced()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(Ball("a","x",4),"home","away");l.RegisterDelivery(Ball("a","x",6),"home","away");
   l.RegisterDelivery(Ball("a","x",0,ExtraType.Wide),"home","away");
   var p=l.GetLeaderboard(PerformanceCategory.MostFours)[0].performance;
   Assert.AreEqual(1,p.fours);Assert.AreEqual(1,p.sixes);Assert.AreEqual(2,p.ballsFaced);Assert.AreEqual(500f,p.StrikeRate,0.01f);
  }
  [Test] public void DotBallAndMaidenLeaderboardsRankSeasonTotals()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("leaderboard-maiden");
   for(int i=0;i<6;i++) l.RegisterDelivery(Ball("batter","bowler"),"home","away");
   l.RegisterCompletedOver("leaderboard-maiden|I1|O1","bowler","away",6,0);
   Assert.AreEqual("bowler",l.GetLeaderboard(PerformanceCategory.MostDotBalls)[0].performance.playerId);
   Assert.AreEqual(6,l.GetLeaderboard(PerformanceCategory.MostDotBalls)[0].performance.dotBalls);
   Assert.AreEqual("bowler",l.GetLeaderboard(PerformanceCategory.MostMaidens)[0].performance.playerId);
   Assert.AreEqual(1,l.GetLeaderboard(PerformanceCategory.MostMaidens)[0].performance.maidens);
  }
  [Test] public void FieldingCreditsGoToNamedFielder()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="a",bowlerId="x",isWicket=true,wicketKind=WicketKind.Caught,dismissedPlayerId="a",fielderId="f"},"home","away");
   Assert.AreEqual(1,l.GetLeaderboard(PerformanceCategory.TopFielder)[0].performance.catches);
  }
  [Test] public void EqualPrimaryValuesShareLeaderboardRank()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("tie-match");
   l.RegisterDelivery(Ball("batter-b","bowler",4),"team-b","team-x");
   l.RegisterDelivery(Ball("batter-a","bowler",4),"team-a","team-x");
   var board=l.GetLeaderboard(PerformanceCategory.OrangeCap);
   Assert.AreEqual(2,board.Count);
   Assert.AreEqual(board[0].rank,board[1].rank);
   Assert.AreEqual(1,board[0].rank);
  }
  [Test] public void TeamFilterRestrictsLeaderboard()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(Ball("a","x",6),"home","away");l.RegisterDelivery(Ball("b","y",4),"other","opponent");
   Assert.AreEqual("a",l.GetLeaderboard(PerformanceCategory.OrangeCap,"home")[0].performance.playerId);
  }
  [Test] public void TournamentRankingCombinesPlayerAcrossTeamRecords()
  {
   var l=new PlayerPerformanceLedger();
   l.BeginMatch("m1");l.RegisterDelivery(Ball("traveller","x",20),"team-a","team-b");
   l.BeginMatch("m2");l.RegisterDelivery(Ball("traveller","y",30),"team-c","team-d");
   var all=l.GetLeaderboard(PerformanceCategory.OrangeCap);
   Assert.AreEqual(1,all.Count);Assert.AreEqual(50,all[0].performance.runs);
   Assert.AreEqual(1,l.GetLeaderboard(PerformanceCategory.OrangeCap,"team-a").Count);
  }
  [Test] public void NonStrikerRunOutCountsAsDismissal()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterBatterParticipation("striker","home");l.RegisterBatterParticipation("runner","home");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="striker",bowlerId="bowler",isWicket=true,
    wicketKind=WicketKind.RunOut,dismissedPlayerId="runner",fielderId="fielder"},"home","away");
   l.EndInnings("striker","runner");
   PlayerPerformanceRecord runner=null;
   foreach(var player in l.Players) if(player.playerId=="runner") runner=player;
   Assert.IsNotNull(runner);Assert.AreEqual(1,runner.dismissals);Assert.AreEqual(0,runner.notOuts);
   Assert.AreEqual(1,l.GetPlayerMatchHistory("runner").Count);
  }
  [Test] public void NoBallByesRecordNoBallAndOnlyPenaltyAsBowlerRuns()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");
   l.RegisterDelivery(new DeliveryOutcome{strikerId="a",bowlerId="x",extraType=ExtraType.Bye,extraRuns=2,isNoBall=true},"home","away");
   PlayerPerformanceRecord row=null;
   foreach(var p in l.Players) if(p.playerId=="x") row=p;
   Assert.IsNotNull(row);Assert.AreEqual(1,row.noBalls);Assert.AreEqual(1,row.runsConceded);
   Assert.AreEqual(0,row.legalBallsBowled);
  }
  [Test] public void EconomyQualificationExcludesSmallSamples()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("m1");l.RegisterDelivery(Ball("a","x",1),"home","away");
   Assert.IsEmpty(l.GetLeaderboard(PerformanceCategory.BestEconomy));
   Assert.IsNotEmpty(l.GetLeaderboard(PerformanceCategory.BestEconomy,null,10,1));
  }
  [Test] public void RegisteringRosterNamesDoesNotCreatePhantomMatchAppearances()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("roster-names");
   l.RegisterPlayerDisplayName("reserve","home","Reserve Player");
   Assert.IsEmpty(l.GetPlayerMatchHistory("reserve"));
   Assert.AreEqual(0,l.GetLeaderboard(PerformanceCategory.OrangeCap).Count);
  }
  [Test] public void FirstPerformanceRowInheritsNameRegisteredBeforePlayerEnters()
  {
   var l=new PlayerPerformanceLedger();l.BeginMatch("late-entry");
   l.RegisterPlayerDisplayName("late-batter","home","Late Batter");
   l.RegisterDelivery(Ball("late-batter","bowler",4),"home","away");
   var history=l.GetPlayerMatchHistory("late-batter");
   Assert.AreEqual(1,history.Count);
   Assert.AreEqual("Late Batter",history[0].displayName);
  }

  [Test] public void MultiMatchSeasonTotalsSurviveSnapshotRestore()
  {
   var l=new PlayerPerformanceLedger();
   l.BeginMatch("season-match-1");
   for(int i=0;i<5;i++) l.RegisterDelivery(Ball("season-batter","season-bowler",4),"home","away");
   l.EndInnings("season-batter","other-batter");
   l.BeginMatch("season-match-2");
   for(int i=0;i<5;i++) l.RegisterDelivery(Ball("season-batter","season-bowler",6),"home","away");
   l.EndInnings("season-batter","other-batter");
   var restored=PlayerPerformanceLedger.FromSnapshot(l.ExportSnapshot());
   Assert.AreEqual(50,restored.GetLeaderboard(PerformanceCategory.OrangeCap)[0].performance.runs);
   Assert.AreEqual(2,restored.GetPlayerMatchHistory("season-batter").Count);
   Assert.IsFalse(restored.HasOpenInnings);
  }

 }
}