using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Raheeq.Core;

namespace Raheeq.Infrastructure;

public sealed class MetaMarketingClient(HttpClient http)
{
 public const string ApiVersion = "v26.0";
 public async Task<IReadOnlyList<AdvertisingInsight>> GetDailyAdInsightsAsync(string accountId, string token, DateOnly since, DateOnly until, CancellationToken ct=default)
 {
  if(!accountId.StartsWith("act_",StringComparison.Ordinal))accountId="act_"+accountId;
  var fields="ad_id,ad_name,spend,impressions,reach,frequency,ctr,cpc,cpm,actions";
  var range=Uri.EscapeDataString($"{{\"since\":\"{since:yyyy-MM-dd}\",\"until\":\"{until:yyyy-MM-dd}\"}}");
  var next=$"https://graph.facebook.com/{ApiVersion}/{accountId}/insights?level=ad&time_increment=1&limit=100&fields={fields}&time_range={range}&access_token={Uri.EscapeDataString(token)}";
  var result=new List<AdvertisingInsight>();
  while(!string.IsNullOrWhiteSpace(next))
  {
   using var response=await http.GetAsync(next,ct); var json=await response.Content.ReadAsStringAsync(ct);
   if(!response.IsSuccessStatusCode)throw new InvalidOperationException(ParseError(json));
   var page=JsonSerializer.Deserialize<Page>(json)??new();
   foreach(var row in page.Data)
   {
    var conversations=row.Actions?.Where(x=>x.ActionType.Contains("messaging",StringComparison.OrdinalIgnoreCase)).Sum(x=>Parse(x.Value));
    result.Add(new AdvertisingInsight{EntityId=row.AdId??"unknown",Name=row.AdName??"غير متاح",ReportingDate=DateOnly.Parse(row.DateStart,CultureInfo.InvariantCulture),Spend=Parse(row.Spend),Impressions=ParseLong(row.Impressions),Reach=ParseLong(row.Reach),Conversations=conversations});
   }
   next=page.Paging?.Next;
  }
  return result;
 }
 private static decimal Parse(string? x)=>decimal.TryParse(x,NumberStyles.Any,CultureInfo.InvariantCulture,out var n)?n:0m;
 private static long? ParseLong(string? x)=>long.TryParse(x,out var n)?n:null;
 private static string ParseError(string json){try{return JsonDocument.Parse(json).RootElement.GetProperty("error").GetProperty("message").GetString()??"Meta API error";}catch{return "Meta API error";}}
 private sealed class Page{[JsonPropertyName("data")]public List<Row> Data{get;set;}=[];[JsonPropertyName("paging")]public Paging? Paging{get;set;}}
 private sealed class Paging{[JsonPropertyName("next")]public string? Next{get;set;}}
 private sealed class Row{[JsonPropertyName("ad_id")]public string? AdId{get;set;}[JsonPropertyName("ad_name")]public string? AdName{get;set;}[JsonPropertyName("date_start")]public string DateStart{get;set;}="";[JsonPropertyName("spend")]public string? Spend{get;set;}[JsonPropertyName("impressions")]public string? Impressions{get;set;}[JsonPropertyName("reach")]public string? Reach{get;set;}[JsonPropertyName("actions")]public List<ActionRow>? Actions{get;set;}}
 private sealed class ActionRow{[JsonPropertyName("action_type")]public string ActionType{get;set;}="";[JsonPropertyName("value")]public string? Value{get;set;}}
}
