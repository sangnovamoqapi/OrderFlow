using Microsoft.EntityFrameworkCore;
using OrderFlow.Api.Data;
using OrderFlow.Api.Middleware;
using OrderFlow.Api.Options;
using OrderFlow.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// PHASE 1: REGISTER SERVICES
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

builder.Services.Configure<OrderFlowOptions>(
    builder.Configuration.GetSection(OrderFlowOptions.SectionName));

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        ctx.ProblemDetails.Extensions["correlationId"] = ctx.HttpContext.TraceIdentifier;
    };
});

builder.Services.AddAuthentication().AddJwtBearer();
builder.Services.AddAuthorization();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<TenantContext>();
builder.Services.AddScoped<TenantResolutionMiddleware>();
builder.Services.AddScoped<RequestTracker>();
builder.Services.AddScoped<OrderTrackerConsumer>();
builder.Services.AddTransient<GuidGenerator>();
builder.Services.AddSingleton<Func<GuidGenerator>>(
    sp => () => sp.GetRequiredService<GuidGenerator>());
builder.Services.AddTransient<DisposableTracker>();
builder.Services.AddSingleton<ApplicationMetrics>();
builder.Services.AddSingleton<RootServiceLeakDemo>();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("OrderFlowDb")));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// PHASE 2: BUILD & ORDER PIPELINE
var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<TenantResolutionMiddleware>();

// PHASE 3: MAP ENDPOINTS & RUN
app.MapControllers();
app.Run();

//var builder = WebApplication.CreateBuilder(args);

//// Add services to the container.

//builder.Services.AddControllers();
//// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

//var app = builder.Build();

//// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.MapOpenApi();
//}

//app.UseHttpsRedirection();

//app.UseAuthorization();

//app.MapControllers();

//app.Run();
