using System.IO;using UnityEngine;
namespace BCR.IPL.Data{
public static class TeamDatabaseLoader{
public static TeamDatabase Load(){
var resource=Resources.Load<TextAsset>("Data/teams");
if(resource!=null)return Parse(resource.text);
var p=Path.Combine(Application.streamingAssetsPath,"Data/teams.json");
if(Application.platform==RuntimePlatform.Android){Debug.LogError("Android roster resource missing: Resources/Data/teams.json");return new TeamDatabase();}
if(!File.Exists(p)){Debug.LogError("Missing offline roster JSON: "+p);return new TeamDatabase();}
try{return Parse(File.ReadAllText(p));}catch(System.Exception e){Debug.LogError(e);return new TeamDatabase();}
}
static TeamDatabase Parse(string json){try{return JsonUtility.FromJson<TeamDatabase>(json)??new TeamDatabase();}catch(System.Exception e){Debug.LogError("Invalid roster JSON: "+e);return new TeamDatabase();}}
}}