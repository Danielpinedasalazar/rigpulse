using RigPulse.Simulator; // I want to use code from my simulator folder

// var = C# guesses the type
// builder = the thing that prepares the app to run
// Host = .NET's app starter
// args = extra words typed agter dotnet run
var builder = Host.CreateApplicationBuilder(args);

builder.Services  // Services = the app's toolbox
    .AddOptions<SimulatorOptions>()     //add my settings class. < > means "of"
    // Bind = fill it
    // GetSection = take the "Simulator" part of appsettings.json
    .Bind(builder.Configuration.GetSection(SimulatorOptions.SectionName))
    // Validate = a rule. "o" = a name for the settings
    // => = "check this"
    //If the rule is false, show the message
    .Validate(o => o.MachineCount is >= 1 and <= 3, "Simulator:MachineCount must be between 1 and 3.")
    .Validate(o => o.IntervalMs >= 100, "Simulator:IntervalMs must be at least 100.")
    .ValidateOnStart();     // check the rules when the app starts

builder.Services.AddHostedService<Worker>();    // Run worker in the backgroung

// settings for the API address (same pattern as SimulatorOptions)
builder.Services 
    .AddOptions<ApiOptions>()
    .Bind(builder.Configuration.GetSection(ApiOptions.SectionName))
    .Validate(o => o.BatchSeconds >= 1, "Api:BatchSeconds must be at least 1.")
    .ValidateOnStart();

// AddHttpClient = "build an HttpClient for RigPulseApiClient, and hand it to
// that class whenever it asks for one".
// The lambda runs once to set the base address from settings.
builder.Services.AddHttpClient<RigPulseApiClient>((serviceProvider, client) =>
{
    // read the Api settings
    var api = serviceProvider
        .GetRequiredService<Microsoft.Extensions.Options.IOptions<ApiOptions>>().Value;

    // so "/api/runs" later becomes "http://localhost:8080/api/runs"
    client.BaseAddress = new Uri(api.BaseUrl);
});

var host = builder.Build();     // finish preparing: now the app exists
host.Run();     // Start it. It runs until Crtl + C