using Microsoft.EntityFrameworkCore;    // for UseNpgsql
using RigPulse.Data;                    // for RigPulseDbContext

// prepare the web app
var builder = WebApplication.CreateBuilder(args);

// adds a description page of your API
builder.Services.AddOpenApi();

//put the database connection in the toolbox
builder.Services.AddDbContext<RigPulseDbContext>(o => 
    o.UseNpgsql(builder.Configuration.GetConnectionString("Db")));  // Use postgreSQL at Db

var app = builder.Build();      // the app now exists

if (app.Environment.IsDevelopment())    // Only in this Pc, not online
{
    app.MapOpenApi();
}

app.Run();  // Start listening