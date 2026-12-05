using Microsoft.EntityFrameworkCore;
using Raheeq.Core;

namespace Raheeq.Infrastructure;

public sealed class SyncImportService(DbContextOptions<RaheeqDbContext> options)
{
 public async Task<SyncResult> ImportAsync(SyncBatch batch,CancellationToken ct=default)
 {
  var acknowledged=new List<Guid>();var conflicts=new List<Guid>();
  await using var db=new RaheeqDbContext(options);await using var tx=await db.Database.BeginTransactionAsync(ct);
  foreach(var incoming in batch.Orders)
  {
   var current=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==incoming.Id,ct);
   if(current is null){db.Orders.Add(incoming);acknowledged.Add(incoming.Id);}
   else if(current.Version==incoming.Version)acknowledged.Add(incoming.Id);else conflicts.Add(incoming.Id);
  }
  foreach(var incoming in batch.Expenses)
  {
   var current=await db.Expenses.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==incoming.Id,ct);
   if(current is null){db.Expenses.Add(incoming);acknowledged.Add(incoming.Id);}else if(current.Version==incoming.Version)acknowledged.Add(incoming.Id);else conflicts.Add(incoming.Id);
  }
  foreach(var incoming in batch.Purchases)
  {
   var current=await db.Purchases.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==incoming.Id,ct);
   if(current is null){db.Purchases.Add(incoming);acknowledged.Add(incoming.Id);}else if(current.Version==incoming.Version)acknowledged.Add(incoming.Id);else conflicts.Add(incoming.Id);
  }
  if(conflicts.Count>0){await tx.RollbackAsync(ct);return new([],conflicts);}
  await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new(acknowledged,[]);
 }
}
