using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
namespace BCR.IPL.Data{
public static class TeamDatabaseLoader{
static readonly Regex RoleNameField=new Regex("(\\"role\\"\\s*:\\s*)\\"([A-Za-z]+)\\"",RegexOptions.Compiled);
public static TeamDatabase Load(){
var resource=Resources.Load<TextAsset>("Data/teams");
if(resource!=null)return ParseJson(resource.text);
var p=Path.Combine(Application.streamingAssetsPath,"Data/teams.json");
if(Application.platform==RuntimePlatform.Android){Debug.LogError("Android roster resource missing: Resources/Data/teams.json");return new TeamDatabase();}
if(!File.Exists(p)){Debug.LogError("Missing offline roster JSON: "+p);return new TeamDatabase();}
try{return ParseJson(File.ReadAllText(p));}catch(Exception e){Debug.LogError(e);return new TeamDatabase();}
}
public static TeamDatabase ParseJson(string json){
try{
if(string.IsNullOrWhiteSpace(json))throw new FormatException("Roster JSON is empty.");
string normalized=RoleNameField.Replace(json,match=>{
if(!Enum.TryParse<PlayerRole>(match.Groups[2].Value,true,out var role)||!Enum.IsDefined(typeof(PlayerRole),role))
throw new FormatException("Unknown player role: "+match.Groups[2].Value);
return match.Groups[1].Value+((int)role).ToString(System.Globalization.CultureInfo.InvariantCulture);
});
return JsonUtility.FromJson<TeamDatabase>(normalized)??new TeamDatabase();
}catch(Exception e){Debug.LogError("Invalid roster JSON: "+e);return new TeamDatabase();}
}
}}